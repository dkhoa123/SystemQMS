using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using SystemQMS.Constants;
using SystemQMS.Hubs;
using SystemQMS.Models;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.PageResultDto;
using SystemQMS.ViewModels.QueueDto;

namespace SystemQMS.Services
{
    public class QueueSvc : IQueueSvc
    {
        private const int MaxPageSize = 100;

        private readonly MyDbContext _context;
        private readonly ILogger<QueueSvc> _logger;
        private readonly IHubContext<QmsHub> _hubContext;
        private readonly IAudioMappingSvc _audioMappingSvc;

        public QueueSvc(
            MyDbContext context,
            ILogger<QueueSvc> logger,
            IHubContext<QmsHub> hubContext,
            IAudioMappingSvc audioMappingSvc)
        {
            _context = context;
            _logger = logger;
            _hubContext = hubContext;
            _audioMappingSvc = audioMappingSvc;
        }

        public CounterStateResponse GetStatesCounter(int counterId, int unitId)
        {
            var counter = _context.Counters.AsNoTracking()
                   .FirstOrDefault(c => c.Id == counterId && c.UnitId == unitId);
            if (counter == null)
                throw new KeyNotFoundException("Quầy không tồn tại");
            return new CounterStateResponse
            {
                issued = _context.Tickets.Count(s => s.CounterId == counter.Id && s.UnitId == unitId && s.Service != null && s.Service.UnitId == unitId && s.Status == "PROCESSING"),
                waiting = _context.Tickets.Count(s => s.CounterId == counter.Id && s.UnitId == unitId && s.Service != null && s.Service.UnitId == unitId && s.Status == "WAITING"),
                used = _context.Tickets.Count(s => s.CounterId == counter.Id && s.UnitId == unitId && s.Service != null && s.Service.UnitId == unitId && s.Status == "USED"),
                skipped = _context.Tickets.Count(s => s.CounterId == counter.Id && s.UnitId == unitId && s.Service != null && s.Service.UnitId == unitId && s.Status == "SKIPPED"),
                cancelled = _context.Tickets.Count(s => s.CounterId == counter.Id && s.UnitId == unitId && s.Service != null && s.Service.UnitId == unitId && s.Status == "CANCELLED")
            };
        }

        public PageResultDto<QueueTicketDto> GetCounterTickets(FilterQueueDto filter, int unitId, int counterId)
        {
            if (!_context.Counters.Any(c => c.Id == counterId && c.UnitId == unitId))
                throw new KeyNotFoundException("Quầy không tồn tại");

            var query = _context.Tickets
                .Include(s => s.Service)
                .Where(t =>
                    t.UnitId == unitId &&
                    t.CounterId == counterId &&
                    t.Service != null &&
                    t.Service.UnitId == unitId)
                .AsNoTracking();

            if (!string.IsNullOrEmpty(filter.keyword))
            {
                query = query.Where(s => s.SttId.Contains(filter.keyword) ||
                s.TicketNumber.Contains(filter.keyword));
            }
            if (!string.IsNullOrEmpty(filter.status))
            {
                query = query.Where(s => s.Status == filter.status);
            }
            if(filter.startDate.HasValue)
            {
                query = query.Where(s => s.IssuanceTime >= filter.startDate);
            }
            if(filter.endDate.HasValue)
            {
                var endDate = filter.endDate.Value.Date.AddDays(1);

                query = query.Where(s =>
                    s.IssuanceTime < endDate);
            }

            // Đếm tổng số bản ghi sau khi lọc
            int totalRecords = query.Count();

            int page = Math.Max(1, filter.page); // Đảm bảo trang tối thiểu là 1
            int pageSize = Math.Max(1, filter.pageSize); // Đảm bảo kích thước trang tối thiểu là 1

            var tickets = query
                .OrderByDescending(s => s.IssuanceTime)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var data = tickets.Select(s => new QueueTicketDto
            {
                id = s.SttId,
                number = s.TicketNumber,
                issuedAt = s.IssuanceTime.ToString("yyyy-MM-dd HH:mm:ss"),
                serviceName = s.Service != null ? s.Service.ServiceName : null,
                status = s.Stage,
                
            });
            return new PageResultDto<QueueTicketDto>
            {
                items = data.ToList(),
                page = page,
                pageSize = pageSize,
                total = totalRecords,
            };
        }
        public List<HistoryItemResponse> GetCounterHistory(int counterId, int unitId)
        {
            if (!_context.Counters.Any(c => c.Id == counterId && c.UnitId == unitId))
                throw new KeyNotFoundException("Quầy không tồn tại");

            var sticker = _context.Ticket
        .AsNoTracking()
        .Where(s => s.CounterId == counterId && s.Service != null && s.Service.UnitId == unitId)
        .OrderByDescending(s => s.UsedAt)
        .Select(s => new HistoryItemResponse
        {
            id = s.Id.ToString(),
            number = s.TicketNumber,
            serviceName = s.Service != null ? s.Service.ServiceName : null,
            staffName = s.HandledBy,
            result = s.Status
        })
        .ToList();
            return sticker;
        }

        private const string StageWaiting = "WAITING_ASSIGN";
        private const string StageProcessing = "WAITING_ACCEPT";


        // Gọi đúng một vé theo SttId
        public QueueTicketDto CallTicket(int counterId, string sttId, int unitId)
        {
            var counter = _context.Counters.AsNoTracking()
                .FirstOrDefault(c => c.Id == counterId && c.UnitId == unitId)
                ?? throw new KeyNotFoundException("Quầy không tồn tại");

            var ticket = _context.Tickets
                .Include(t => t.Service)
                .FirstOrDefault(
                t => t.SttId == sttId && 
                t.UnitId == unitId && 
                t.CounterId == counterId &&
                t.Service != null &&
                t.Service.UnitId == unitId)
                ?? throw new KeyNotFoundException("Không tìm thấy số thứ tự");

            if(ticket.Stage != "ACCEPTED")
            {

            ticket.CounterId = counterId;
            ticket.Status = StickerStatus.Processing;
            ticket.Stage = StageProcessing;

            _context.SaveChanges();
                EmitCallSignalR(unitId, counter, new[] { ticket });

                return ToDto(ticket);
            }
            else
            {
                throw new InvalidOperationException("Số thứ tự không ở trạng thái chờ hoặc đã được gán cho quầy khác.");
            }
        }

        // Gọi N số kế tiếp trong hàng chờ, theo thứ tự cấp số
        public List<QueueTicketDto> CallNext(int counterId, int count, int unitId)
        {
            var counter = _context.Counters.AsNoTracking()
                .FirstOrDefault(c => c.Id == counterId && c.UnitId == unitId)
                ?? throw new KeyNotFoundException("Quầy không tồn tại");

            var tickets = _context.Tickets
                .Include(t => t.Service)
                .Where(t =>
                    t.Stage == StageWaiting &&
                    t.UnitId == unitId &&
                    t.CounterId == counterId &&
                    t.Service != null &&
                    t.Service.UnitId == unitId)
                .OrderBy(t => t.IssuanceTime)
                .Take(count)
                .ToList();

            foreach (var t in tickets)
            {
                t.CounterId = counterId;
                t.Status = StickerStatus.Processing;
                t.Stage = StageProcessing;
            }

            _context.SaveChanges();
            if (tickets.Count > 0)
            {
                EmitCallSignalR(unitId, counter, tickets);
            }

            return tickets.Select(ToDto).ToList();
        }

        private void EmitCallSignalR(int unitId, Counter counter, IReadOnlyCollection<Tickets> tickets)
        {
            QmsHub.SendToUnitAndCounterAsync(_hubContext, unitId, counter.Id, "TicketChanged", new
            {
                unitId,
                counterId = counter.Id,
                ticketNumbers = tickets.Select(t => t.TicketNumber).ToList()
            }).GetAwaiter().GetResult();

            foreach (var ticket in tickets)
            {
                var audioEvent = _audioMappingSvc.BuildAudioCallEventAsync(counter, ticket.TicketNumber)
                    .GetAwaiter().GetResult();
                QmsHub.SendToUnitAndCounterAsync(_hubContext, unitId, counter.Id, "OnCallNumberAudio", audioEvent)
                    .GetAwaiter().GetResult();
            }
        }

        private static QueueTicketDto ToDto(Tickets t) => new()
        {
            id = t.SttId,
            number = t.TicketNumber,
            issuedAt = t.IssuanceTime.ToString("yyyy-MM-dd HH:mm:ss"),
            serviceName = t.Service?.ServiceName,
            status = t.Stage,
        };
    }
}
