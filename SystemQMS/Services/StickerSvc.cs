using ClosedXML.Excel;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SystemQMS.Hubs;
using SystemQMS.Models;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.PageResultDto;
using SystemQMS.ViewModels.TicketDto;

namespace SystemQMS.Services
{
    public class StickerSvc : IStickerSvc
    {
        private readonly MyDbContext _context;
        private readonly IHubContext<QmsHub> _hubContext;

        public StickerSvc(MyDbContext context, IHubContext<QmsHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }
        private static TimeZoneInfo GetVietnamTimeZone()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(
                    "SE Asia Standard Time"
                );
            }
            catch
            {
                return TimeZoneInfo.FindSystemTimeZoneById(
                    "Asia/Ho_Chi_Minh"
                );
            }
        }

        private static (DateTimeOffset Start, DateTimeOffset End)
            GetVietnamDayRange()
        {
            var vnTimeZone = GetVietnamTimeZone();

            var now = TimeZoneInfo.ConvertTime(
                DateTimeOffset.UtcNow,
                vnTimeZone
            );

            var localStart = new DateTime(
                now.Year,
                now.Month,
                now.Day,
                0, 0, 0,
                DateTimeKind.Unspecified
            );

            var localEnd = localStart.AddDays(1);

            var start = new DateTimeOffset(
                TimeZoneInfo.ConvertTimeToUtc(
                    localStart,
                    vnTimeZone
                )
            );

            var end = new DateTimeOffset(
                TimeZoneInfo.ConvertTimeToUtc(
                    localEnd,
                    vnTimeZone
                )
            );

            return (start, end);
        }

        private static int ExtractNumber(string ticketNumber)
        {
            if (string.IsNullOrWhiteSpace(ticketNumber))
                return 0;

            var digits = new string(
                ticketNumber
                    .Reverse()
                    .TakeWhile(char.IsDigit)
                    .Reverse()
                    .ToArray()
            );

            return int.TryParse(digits, out var number)
                ? number
                : 0;
        }

        private async Task<int> GetCurrentNumberAsync(
    int unitId,
    int serviceId,
    bool resetDaily)
        {
            var query = _context.Tickets
                .Where(x =>
                    x.UnitId == unitId &&
                    x.ServiceId == serviceId
                );

            if (resetDaily)
            {
                var (start, end) = GetVietnamDayRange();

                query = query.Where(x =>
                    x.IssuanceTime >= start &&
                    x.IssuanceTime < end
                );
            }

            var ticketNumbers = await query
                .Select(x => x.TicketNumber)
                .ToListAsync();

            return ticketNumbers
                .Select(ExtractNumber)
                .DefaultIfEmpty(0)
                .Max();
        }

        public TicketStatisticsDto GetStatistics(int unitId)
        {
            var tickets = _context.Tickets.Where(t => t.UnitId == unitId);
            var ticketStatistics = new TicketStatisticsDto
            {
                totalIssued = tickets.Count(),
                waiting = tickets.Count(t => t.Status == "WAITING"),
                inUse = tickets.Count(t => t.Status == "COMPLETED"),
                skipped = tickets.Count(t => t.Status == "SKIPPED")
            };
            return ticketStatistics;
        }

        public PageResultDto<GetTicketDto> GetTickets(FilterTicketDto filter, int unitId)
        {
            var query = _context.Tickets
                .AsNoTracking()
                .Where(t => t.UnitId == unitId)
                .Include(t => t.Service)
                .Include(t => t.Users)
                .Include(t => t.Counter)
                .AsQueryable();
            if (!string.IsNullOrEmpty(filter.keyword))
            {
                query = query.Where(t => t.SttId.Contains(filter.keyword));
            }
            if(!string.IsNullOrEmpty(filter.serviceName))
            {
                query = query.Where(t =>
                    t.Service != null &&
                    t.Service.UnitId == unitId &&
                    t.Service.ServiceName.Contains(filter.serviceName));
            }
            if(!string.IsNullOrEmpty(filter.status))
            {
                query = query.Where(t => t.Status == filter.status);
            }
            if(filter.startDate.HasValue)
            {
                query = query.Where(t => t.IssuanceTime >= filter.startDate);
            }
            if(filter.endDate.HasValue)
            {
                query = query.Where(t => t.IssuanceTime <= filter.endDate);
            }

            var tickets = query
                .OrderByDescending(s => s.IssuanceTime)
                .Skip((filter.page - 1) * filter.pageSize)
                .Take(filter.pageSize)
                .ToList();

            var ticketDtos = tickets.Select(t => new GetTicketDto
            {
                id = t.SttId.ToString(),
                ticketNumber = t.TicketNumber,
                serviceName = t.Service?.UnitId == unitId
                    ? t.Service.ServiceName
                    : "Service does not belong to this unit",
                issuedTime = t.IssuanceTime.ToString(),
                usedTime = t.UseTime.ToString(),
                status = t.Status,
                staffName = t.Users?.UnitId == unitId
                    ? t.Users.Name
                    : "Account does not belong to this unit",
                counterName = t.Counter?.UnitId == unitId
                    ? t.Counter.CounterName
                    : "Counter does not belong to this unit"
            }).ToList();

            return new PageResultDto<GetTicketDto>
            {
                items = ticketDtos,
                total = query.Count(),
                page = filter.page,
                pageSize = filter.pageSize
            };
        }
        private static bool IsDailySequence(string? sequenceMode)
        {
            return string.Equals(
                sequenceMode,
                "Daily",
                StringComparison.OrdinalIgnoreCase
            )
            || string.Equals(
                sequenceMode,
                "Ngay",
                StringComparison.OrdinalIgnoreCase
            )
            || string.Equals(
                sequenceMode,
                "Hằng ngày",
                StringComparison.OrdinalIgnoreCase
            )
            || string.Equals(
                sequenceMode,
                "DailyReset",
                StringComparison.OrdinalIgnoreCase
            );
        }
        public async Task<List<TicketRuleDto>> GetRulesAsync(
    int unitId)
        {
            var formulas = await _context.NumberFomulars
                .AsNoTracking()
                .Include(x => x.Service)
                .Where(x => x.Service.UnitId == unitId)
                .ToListAsync();

            var result = new List<TicketRuleDto>();

            foreach (var formula in formulas)
            {
                // SequenceMode cần đối chiếu với giá trị thực tế trong DB.
                bool resetDaily = IsDailySequence(
                    formula.SequenceMode
                );

                var currentNumber = await GetCurrentNumberAsync(
                    unitId,
                    formula.ServiceId,
                    resetDaily
                );

                result.Add(new TicketRuleDto
                {
                    Id = formula.Id,

                    ServiceId = formula.ServiceId,

                    ServiceName = formula.Service.ServiceName,

                    Prefix = formula.FirstName + formula.LastName,

                    StartNumber = formula.StartNumber,

                    EndNumber = formula.EndNumber,

                    CurrentNumber = currentNumber,

                    ResetDaily = resetDaily
                });
            }

            return result;
        }
        public async Task<bool> UpdateRangeAsync(
    int unitId,
    UpdateTicketRangeDto request)
        {
            if (request.StartNumber < 1)
                throw new ArgumentException(
                    "Start number must be greater than 0."
                );

            if (request.EndNumber < request.StartNumber)
                throw new ArgumentException(
                    "End number must be greater than or equal to start number."
                );

            var formulas = await _context.NumberFomulars
                .Include(x => x.Service)
                .Where(x => x.Service.UnitId == unitId)
                .ToListAsync();

            if (!formulas.Any())
                return false;

            foreach (var formula in formulas)
            {
                formula.StartNumber = request.StartNumber;
                formula.EndNumber = request.EndNumber;
            }

            await _context.SaveChangesAsync();

            return true;
        }
        public async Task<TicketResponseDto> IssueTicketAsync(
    int unitId,
    int userId,
    IssueTicketRequest request)
        {
            if (request.ServiceId <= 0)
                throw new ArgumentException("Invalid service.");

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // 1. Kiểm tra tài khoản đăng nhập
                var user = await _context.Users
                    .FirstOrDefaultAsync(x =>
                        x.UserId == userId &&
                        x.UnitId == unitId &&
                        x.IsActive
                    );

                if (user == null)
                    throw new Exception(
                        "Account not found or has been locked."
                    );

                // 2. Kiểm tra dịch vụ
                var service = await _context.Services
                    .FirstOrDefaultAsync(x =>
                        x.Id == request.ServiceId &&
                        x.UnitId == unitId &&
                        x.IsActive
                    );

                if (service == null)
                    throw new Exception(
                        "Service does not exist or is inactive."
                    );

                // 3. Lấy quy tắc cấp số
                var formula = await _context.NumberFomulars
                    .FirstOrDefaultAsync(x =>
                        x.ServiceId == request.ServiceId
                    );

                if (formula == null)
                    throw new Exception(
                        "Ticket numbering rule has not been configured for this service."
                    );

                // 4. Khóa theo UnitId + ServiceId.
                // PostgreSQL sẽ giữ khóa đến khi transaction kết thúc.
                long lockKey =
                    ((long)unitId << 32) | (uint)request.ServiceId;

                await _context.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT pg_advisory_xact_lock({lockKey})"
                );

                // 5. Kiểm tra lại quy tắc sau khi lấy khóa
                formula = await _context.NumberFomulars
                    .FirstAsync(x =>
                        x.ServiceId == request.ServiceId
                    );

                bool resetDaily = IsDailySequence(
                    formula.SequenceMode
                );

                // 6. Lấy số hiện tại
                int currentNumber = await GetCurrentNumberAsync(
                    unitId,
                    request.ServiceId,
                    resetDaily
                );

                // ---> ĐẶT DELAY TEST Ở ĐÂY (Ví dụ: 3 - 5 giây) <---
                await Task.Delay(5000);

                // 7. Xác định số kết thúc
                int endNumber = formula.EndNumber;

                if (resetDaily && formula.IsDailyLimitEnabled)
                {
                    endNumber = formula.DailyEndNumber
                        ?? formula.EndNumber;
                }

                // 8. Sinh số tiếp theo
                int nextNumber = currentNumber == 0
                    ? formula.StartNumber
                    : currentNumber + 1;

                if (nextNumber < formula.StartNumber)
                    nextNumber = formula.StartNumber;

                if (nextNumber > endNumber)
                    throw new Exception(
                        "No more ticket numbers available in the configured range."
                    );

                // 9. Tạo mã số
                string prefix =
                    formula.FirstName + formula.LastName;

                string ticketNumber =
                    prefix + nextNumber.ToString("D4");

                // 10. Kiểm tra CounterId
                var counter = await _context.Counters
                    .FirstOrDefaultAsync(x =>
                        x.Id == user.CounterId &&
                        x.UnitId == unitId
                    );

                if (counter == null)
                    throw new Exception(
                        "Account is not assigned to a valid counter."
                    );

                // 11. Thời gian cấp số
                var now = DateTimeOffset.UtcNow;

                // 12. Tạo vé
                var ticket = new Tickets
                {
                    SttId = Guid.NewGuid().ToString(),

                    UnitId = unitId,

                    ServiceId = service.Id,

                    CounterId = counter.Id,

                    UserId = user.UserId,

                    TicketNumber = ticketNumber,

                    IssuanceTime = now,

                    CallTime = null,

                    UseTime = now,

                    RecallCount = 0,

                    IsPriority = false,

                    Stage = "WAITING_ASSIGN",

                    Status = "WAITING"
                };

                _context.Tickets.Add(ticket);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                await QmsHub.SendToUnitAndCounterAsync(_hubContext, unitId, counter.Id, "TicketChanged", new
                {
                    unitId,
                    counterId = counter.Id,
                    ticketNumber = ticket.TicketNumber
                });

                // 13. Trả dữ liệu
                return new TicketResponseDto
                {
                    Id = ticket.SttId,

                    TicketNumber = ticket.TicketNumber,

                    ServiceName = service.ServiceName,

                    IssueTime = ticket.IssuanceTime,

                    Status = ticket.Status
                };
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
