using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SystemQMS.Constants;
using SystemQMS.Hubs;
using SystemQMS.Models;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.CountersDto;

namespace SystemQMS.Services
{
    public class CounterTicketSvc : ICounterTicketSvc
    {
        private readonly MyDbContext _context;
        private readonly IScheduleSvc _scheduleSvc;
        private readonly IConfiguration _configuration;
        private readonly IAudioMappingSvc _audioMappingSvc;
        private readonly IHubContext<QmsHub> _hubContext;

        public CounterTicketSvc(MyDbContext context, IScheduleSvc scheduleSvc, IConfiguration configuration, IAudioMappingSvc audioMappingSvc, IHubContext<QmsHub> hubContext)
        {
            _context = context;
            _scheduleSvc = scheduleSvc;
            _configuration = configuration;
            _audioMappingSvc = audioMappingSvc;
            _hubContext = hubContext;
        }

        // OPR-02: GỌI 1 SỐ KẾ TIẾP (Ưu tiên isPriority, né TransferPending, check giờ)
        public async Task<(bool Success, string Message, TicketOperationResponseDto? Data)> CallNextTicketAsync(int counterId, int userId, int unitId)
        {
            var counter = await _context.Counters.FirstOrDefaultAsync(c => c.Id == counterId && c.UnitId == unitId);
            if (counter == null || counter.Status == CounterStatus.Closed)
                return (false, "Counter is closed, not available for calling tickets.", null);

            // Bốc vé: Waiting, né TransferPending, ưu tiên vé isPriority lên trước
            var ticket = await _context.Tickets
                .Where(s => s.CounterId == counterId
                         && s.UnitId == unitId
                         && s.Status == StickerStatus.Waiting
                         && s.Stage != StickerStage.TransferPending)
                .OrderByDescending(s => s.IsPriority)
                .ThenBy(s => s.IssuanceTime)
                .FirstOrDefaultAsync();

            if (ticket == null)
                return (false, "There are currently no more queue numbers waiting at this counter.", null);

            bool inWorkingHours = await _scheduleSvc.IsWithinOperatingHoursAsync(ticket.ServiceId, unitId);
            if (!inWorkingHours)
                return (false, "The service of this ticket is currently outside the operating hours.", null);

            ticket.Status = StickerStatus.Processing;
            ticket.Stage = StickerStage.Processing;
            ticket.UserId = userId;
            ticket.UseTime = DateTimeOffset.UtcNow;

            counter.Status = CounterStatus.Serving;
            await _context.SaveChangesAsync();

            await QmsHub.SendToUnitAndCounterAsync(_hubContext, unitId, counterId, "TicketChanged", new
            {
                unitId,
                counterId,
                sttId = ticket.SttId,
                ticketNumber = ticket.TicketNumber,
                status = ticket.Status
            });

            var audioEvent = await _audioMappingSvc.BuildAudioCallEventAsync(counter, ticket.TicketNumber);
            await QmsHub.SendToUnitAndCounterAsync(_hubContext, unitId, counterId, "OnCallNumberAudio", audioEvent);

            var response = MapToDto(ticket, counter.CounterName, null, null);
            response.audioTemplateId = audioEvent.TemplateId;
            response.audioSequence = audioEvent.AudioFiles;

            return (true, $"Calling ticket {ticket.SttId}.", response);
        }

        // OPR-03 & OPR-08: GỌI NHIỀU SỐ CÙNG LÚC (Lấy batch từ cấu hình, mặc định 6)

        public async Task<(bool Success, string Message, List<TicketOperationResponseDto> Data)> CallMultipleTicketsAsync(int counterId, int userId, int unitId)
        {
            var counter = await _context.Counters.FirstOrDefaultAsync(c => c.Id == counterId && c.UnitId == unitId);
            if (counter == null || counter.Status == CounterStatus.Closed)
                return (false, "Counter is closed, not available for calling tickets.", new List<TicketOperationResponseDto>());

            int batchSize = _configuration.GetValue<int>("CounterOpSettings:MaxCallBatch", 6);

            var tickets = await _context.Tickets
                .Where(s => s.CounterId == counterId
                         && s.UnitId == unitId
                         && s.Status == StickerStatus.Waiting
                         && s.Stage != StickerStage.TransferPending)
                .OrderByDescending(s => s.IsPriority)
                .ThenBy(s => s.IssuanceTime)
                .Take(batchSize)
                .ToListAsync();

            if (!tickets.Any())
                return (false, "Not enough tickets available for calling.", new List<TicketOperationResponseDto>());

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                foreach (var t in tickets)
                {
                    t.Status = StickerStatus.Processing;
                    t.Stage = StickerStage.Processing;
                    t.UserId = userId;
                    t.UseTime = DateTimeOffset.UtcNow;
                }

                counter.Status = CounterStatus.Serving;
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                await QmsHub.SendToUnitAndCounterAsync(_hubContext, unitId, counterId, "TicketChanged", new
                {
                    unitId,
                    counterId,
                    ticketNumbers = tickets.Select(t => t.TicketNumber).ToList()
                });

                var response = new List<TicketOperationResponseDto>();
                foreach (var t in tickets)
                {
                    var mapped = MapToDto(t, counter.CounterName, null, null);
                    var audioEvent = await _audioMappingSvc.BuildAudioCallEventAsync(counter, t.TicketNumber);
                    await QmsHub.SendToUnitAndCounterAsync(_hubContext, unitId, counterId, "OnCallNumberAudio", audioEvent);

                    mapped.audioTemplateId = audioEvent.TemplateId;
                    mapped.audioSequence = audioEvent.AudioFiles;
                    response.Add(mapped);
                }

                return (true, $"Called {tickets.Count} tickets successfully.", response);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return (false, $"System error while calling tickets: {ex.Message}", new List<TicketOperationResponseDto>());
            }
        }

        // OPR-04: HOÀN THÀNH LƯỢT PHỤC VỤ (Chặn vé TransferPending)

        public async Task<(bool Success, string Message, TicketOperationResponseDto? Data)> CompleteTicketAsync(int counterId, string sttId, int userId, int unitId)
        {
            var ticket = await _context.Tickets.Include(t => t.Service).FirstOrDefaultAsync(s => s.SttId == sttId && s.CounterId == counterId && s.UnitId == unitId);
            if (ticket == null) return (false, "Ticket not found in the specified counter.", null);

            // Chặn hoàn thành nếu vé đang trong tiến trình chuyển giao
            if (ticket.Stage == StickerStage.TransferPending)
                return (false, "Ticket is in the process of transferring, cannot complete.", null);

            if (ticket.Status != StickerStatus.Processing)
                return (false, "Only tickets in the processing status can be completed.", null);

            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserId == userId && u.UnitId == unitId);
            if (user == null) return (false, "User not found in the specified unit.", null);

            ticket.Status = StickerStatus.Completed;
            ticket.Stage = "ACCEPTED";
            ticket.UserId = userId;
            ticket.UseTime = DateTimeOffset.UtcNow;

            var ticketHistory = await _context.Ticket.FirstOrDefaultAsync(t => t.TicketNumber == ticket.TicketNumber && t.CounterId == counterId);
            if (ticketHistory == null)
            {
                // Tạo bản ghi lịch sử nếu chưa tồn tại
                _context.Ticket.Add(CreateHistoryRecord(ticket, "DONE", user.Username ?? user.Name));
            }
            else
            {
                // Cập nhật bản ghi lịch sử nếu đã tồn tại
                ticketHistory.Status = "DONE";
            }

            var hasOtherProcessing = await _context.Tickets.AnyAsync(s => s.CounterId == counterId && s.UnitId == unitId && s.Status == StickerStatus.Processing && s.SttId != sttId);
            var counter = await _context.Counters.FirstOrDefaultAsync(c => c.Id == counterId && c.UnitId == unitId);
            if (counter != null && !hasOtherProcessing)
            {
                counter.Status = CounterStatus.Idle;
            }

            await _context.SaveChangesAsync();
            await QmsHub.SendToUnitAndCounterAsync(_hubContext, unitId, counterId, "TicketChanged", new
            {
                unitId,
                counterId,
                sttId = ticket.SttId,
                ticketNumber = ticket.TicketNumber,
                status = ticket.Status
            });
            return (true, $"ticket successfully completed: {ticket.SttId}.", MapToDto(ticket, counter?.CounterName, user.Name, ticket.Service?.ServiceName));
        }


        // OPR-05: BỎ QUA / KHÁCH VẮNG MẶT (Chặn vé TransferPending)

        public async Task<(bool Success, string Message, TicketOperationResponseDto? Data)> SkipTicketAsync(int counterId, string sttId, int userId, SkipTicketRequestDto? dto, int unitId)
        {
            var ticket = await _context.Tickets.FirstOrDefaultAsync(s => s.SttId == sttId && s.CounterId == counterId && s.UnitId == unitId);
            if (ticket == null) return (false, "Cannot find the ticket in the specified counter.", null);

            // Chặn bỏ qua nếu vé đang chờ phản hồi chuyển giao
            if (ticket.Stage == StickerStage.TransferPending)
                return (false, "Ticket is in the process of transferring, cannot mark as absent.", null);

            if (ticket.Status != StickerStatus.Processing)
                return (false, "Only tickets in the processing status can be skipped.", null);

            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserId == userId && u.UnitId == unitId);
            if (user == null) return (false, "User not found in the specified unit.", null);

            ticket.Status = "WAITING";
            ticket.Stage = "ASSIGNED";
            ticket.UserId = userId;
            ticket.UseTime = DateTimeOffset.UtcNow;

            

            _context.Ticket.Add(CreateHistoryRecord(ticket, "ABSENT", user.Username ?? user.Name));

            var hasOtherProcessing = await _context.Tickets.AnyAsync(s => s.CounterId == counterId && s.UnitId == unitId && s.Status == StickerStatus.Processing && s.SttId != sttId);
            var counter = await _context.Counters.FirstOrDefaultAsync(c => c.Id == counterId && c.UnitId == unitId);
            if (counter != null && !hasOtherProcessing)
            {
                counter.Status = CounterStatus.Idle;
            }

            await _context.SaveChangesAsync();
            await QmsHub.SendToUnitAndCounterAsync(_hubContext, unitId, counterId, "TicketChanged", new
            {
                unitId,
                counterId,
                sttId = ticket.SttId,
                ticketNumber = ticket.TicketNumber,
                status = ticket.Status
            });
            return (true, $"Successfully recorded absent customer for ticket {ticket.SttId}.", MapToDto(ticket, counter?.CounterName, null, null));
        }

        private static Ticket CreateHistoryRecord(Tickets ticket, string result, string? staffName)
        {
            return new Ticket
            {
                TicketNumber = ticket.TicketNumber,
                ServiceId = ticket.ServiceId,
                CounterId = ticket.CounterId,
                Status = result,
                HandledBy = staffName,
                CreatedAt = ticket.UseTime.UtcDateTime,
                UsedAt = ticket.UseTime.UtcDateTime
            };
        }


        // OPR-06: GỌI LẠI VÉ (Chỉ gọi lại vé đang Processing hoặc vừa Absent)

        public async Task<(bool Success, string Message, TicketOperationResponseDto? Data)> RecallTicketAsync(int counterId, string sttId, int userId, int unitId)
        {
            var ticket = await _context.Tickets.Include(t => t.Service).FirstOrDefaultAsync(s => s.SttId == sttId && s.CounterId == counterId && s.UnitId == unitId);
            if (ticket == null) return (false, "Cannot find the ticket in the specified counter.", null);

            if (ticket.Stage == StickerStage.TransferPending)
                return (false, "Cannot recall a ticket that is in the process of transferring.", null);

            if (ticket.Status != StickerStatus.Processing && ticket.Status != StickerStatus.Absent)
                return (false, "Only tickets in the processing status or recently absent can be recalled.", null);

            ticket.Status = StickerStatus.Processing;
            ticket.Stage = StickerStage.Processing;
            ticket.UserId = userId;
            ticket.UseTime = DateTimeOffset.UtcNow;

            var counter = await _context.Counters.FirstOrDefaultAsync(c => c.Id == counterId && c.UnitId == unitId);
            if (counter != null) counter.Status = CounterStatus.Serving;

            await _context.SaveChangesAsync();
            await QmsHub.SendToUnitAndCounterAsync(_hubContext, unitId, counterId, "TicketChanged", new
            {
                unitId,
                counterId,
                sttId = ticket.SttId,
                ticketNumber = ticket.TicketNumber,
                status = ticket.Status
            });

            var response = MapToDto(ticket, counter?.CounterName, null, ticket.Service?.ServiceName);
            if (counter != null)
            {
                var audioEvent = await _audioMappingSvc.BuildAudioCallEventAsync(counter, ticket.TicketNumber);
                await QmsHub.SendToUnitAndCounterAsync(_hubContext, unitId, counterId, "OnCallNumberAudio", audioEvent);

                response.audioTemplateId = audioEvent.TemplateId;
                response.audioSequence = audioEvent.AudioFiles;
            }

            return (true, $"Successfully recalled ticket {ticket.SttId}.", response);
        }

        // Helper Map Entity sang DTO
        private static TicketOperationResponseDto MapToDto(Tickets ticket, string? counterName, string? staffName, string? serviceName)
        {
            return new TicketOperationResponseDto
            {
                sttId = ticket.SttId,
                ticketNumber = ticket.TicketNumber,
                serviceId = ticket.ServiceId,
                serviceName = serviceName,
                counterId = ticket.CounterId,
                counterName = counterName ?? string.Empty,
                userId = ticket.UserId,
                staffName = staffName,
                status = ticket.Status,
                stage = ticket.Stage,
                isPriority = ticket.IsPriority,
                issuanceTime = ticket.IssuanceTime,
                useTime = ticket.UseTime
            };
        }
    }
}