using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Text.RegularExpressions;
using SystemQMS.Constants;
using SystemQMS.Models;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.CountersDto;
using SystemQMS.ViewModels.DspDto;
using SystemQMS.ViewModels.PageResultDto;

namespace SystemQMS.Services
{
    public class CounterSvc : ICounterSvc
    {
        private readonly MyDbContext _context;
        private readonly ILogger<CounterSvc> _logger;

        public CounterSvc(MyDbContext context, ILogger<CounterSvc> logger)
        {
            _context = context;
            _logger = logger;
        }

        // CNT-01: danh sách quầy, lọc theo trạng thái + tìm kiếm
        public PageResultDto<CounterResponse> GetCountersAsync(FilterCounterDto filter, int unitId)
        {
            var query = _context.Counters
                .Include(c => c.Services.Where(s => s.UnitId == unitId))
                .Include(c => c.Devices.Where(d => d.UnitId == unitId))
                .Where(c => c.UnitId == unitId)
                .AsQueryable();

            if (!string.IsNullOrEmpty(filter.keyword))
            {
                query = query.Where(c =>
                    c.CounterName.Contains(filter.keyword) ||
                    c.Devices.Any(d => d.UnitId == unitId && d.DeviceName.Contains(filter.keyword)));
            }

            if(!string.IsNullOrEmpty(filter.serviceName))
            {
                query = query.Where(c => c.Services.Any(s =>
                    s.UnitId == unitId && s.ServiceName == filter.serviceName));
            }

            if(!string.IsNullOrEmpty(filter.use))
            {
                if (filter.use == "IN_USE")
                {
                    query = query.Where(c => c.Services.Any(s => s.UnitId == unitId));
                }
                else if (filter.use == "FREE")
                {
                    query = query.Where(c => !c.Services.Any(s => s.UnitId == unitId));
                }
            }

            // Đếm tổng số bản ghi sau khi lọc
            int totalRecords = query.Count();

            int page = Math.Max(1, filter.page); // Đảm bảo trang tối thiểu là 1
            int pageSize = Math.Max(1, filter.pageSize); // Đảm bảo kích thước trang tối thiểu là 1

            // Lấy dữ liệu theo trang
            var counters = query
                .OrderBy(c => c.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var data = counters.Select(c => new CounterResponse
            {
                id = c.Id.ToString(),
                name = c.CounterName,

                deviceCode = c.Devices.Any()
                        ? c.Devices.First().DeviceName
                        : null,

                inUse = c.Status,

                services = c.Services
                     .Select(s => s.ServiceName)
                     .ToList()

            }).ToList();

            return new PageResultDto<CounterResponse>
            {
                items = data,
                page = page,
                pageSize = pageSize,
                total = totalRecords
            };
        }

        public CounterResponse? GetCounterById(int id, int unitId)
        {
            var counter = _context.Counters
                .AsNoTracking()
                .Include(c => c.Services.Where(s => s.UnitId == unitId))
                .Include(c => c.Devices.Where(d => d.UnitId == unitId))
                .FirstOrDefault(c => c.Id == id && c.UnitId == unitId);

            if (counter == null)
                return null;

            return new CounterResponse
            {
                id = counter.Id.ToString(),
                name = counter.CounterName,
                deviceCode = counter.Devices.FirstOrDefault()?.DeviceId,
                inUse = counter.Status,
                services = counter.Services.Select(s => s.ServiceName).ToList()
            };
        }

        // CNT-05 
        public async Task DeleteCounterAsync(int id, int unitId, CancellationToken ct = default)
        {
            var counter = await _context.Counters
                .Include(c => c.Services)
                .FirstOrDefaultAsync(c => c.Id == id && c.UnitId == unitId, ct);
            if (counter == null)
            {
                _logger.LogWarning("Failed to delete counter: CounterId={CounterId} not found", id);
                throw new KeyNotFoundException("Counter does not exist.");
            }

            if (await _context.Tickets.AnyAsync(s => s.CounterId == id && s.UnitId == unitId, ct))
            {
                _logger.LogWarning("Failed to delete counter: CounterId={CounterId} already has issued tickets", id);
                throw new ArgumentException("Counter already has issued tickets and cannot be deleted.");
            }

            if (await _context.Users.AnyAsync(u => u.CounterId == id && u.UnitId == unitId, ct))
            {
                _logger.LogWarning("Failed to delete counter: CounterId={CounterId} has assigned staff", id);
                throw new ArgumentException("Counter has assigned staff and cannot be deleted.");
            }

            _context.Counters.Remove(counter);
            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
            {
                // Chỉ bắt lỗi FK (23503); lỗi DB khác phải nổi lên thành 500 để còn thấy log
                _logger.LogWarning(ex, "Failed to delete counter: CounterId={CounterId} has newly created referenced data", id);
                throw new ArgumentException("Counter has related data and cannot be deleted.");
            }

            _logger.LogInformation("Counter deleted: CounterId={CounterId}, UnitId={UnitId}", id, counter.UnitId);
        }

        
    }
}