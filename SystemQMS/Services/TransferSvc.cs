using Microsoft.EntityFrameworkCore;
using SystemQMS.Constants;
using SystemQMS.Models;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.TransfersDto;

namespace SystemQMS.Services
{
    public class TransferSvc : ITransferSvc
    {
        private readonly MyDbContext _context;
        private readonly ILogger<TransferSvc> _logger;

        public TransferSvc(MyDbContext context, ILogger<TransferSvc> logger)
        {
            _context = context;
            _logger = logger;
        }

        private static TransferResponse ToResponse(CounterChange change) => new()
        {
            id = change.Id,
            sttId = change.SttId,
            counterIdSender = change.CounterIdSender,
            counterIdReceive = change.CounterIdReceive,
            status = change.Status,
            createTime = change.CreateTime
        };

        // OPR-07: tạo yêu cầu chuyển phiếu.
        // CounterChange Pending + stage TransferPending trong 1 transaction
        public async Task<List<TransferResponse>> CreateTransferAsync(
            int counterId, TransferRequest request, int unitId, CancellationToken ct = default)
        {
            var sender = await _context.Counters.FirstOrDefaultAsync(c => c.Id == counterId && c.UnitId == unitId, ct);
            if (sender == null)
                throw new KeyNotFoundException("Source counter does not exist.");
            if (!sender.IsActive || sender.Status == CounterStatus.Closed)
                throw new ArgumentException("Source counter is closed and cannot transfer tickets.");

            if (request.toCounterId == counterId)
                throw new ArgumentException("Destination counter must be different from the source counter.");

            var receiver = await _context.Counters.FirstOrDefaultAsync(c => c.Id == request.toCounterId && c.UnitId == unitId, ct);
            if (receiver == null)
                throw new ArgumentException("Destination counter does not exist.");
            if (!receiver.IsActive || receiver.Status == CounterStatus.Closed
                || receiver.Status == CounterStatus.PausedAccepting)
                throw new ArgumentException("Destination counter is not active.");

            var sttIds = (request.sttIds ?? new List<string>())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct()
                .ToList();
            if (sttIds.Count == 0)
                throw new ArgumentException("No tickets selected for transfer.");

            var stickers = await _context.Tickets
                .Where(s => sttIds.Contains(s.SttId) && s.CounterId == counterId && s.UnitId == unitId)
                .ToListAsync(ct);
            if (stickers.Count != sttIds.Count)
                throw new ArgumentException("One or more tickets do not exist or do not belong to the source counter.");

            foreach (var sticker in stickers)
            {
                // SRS: chuyển được cả phiếu đang chờ lẫn phiếu đang xử lý
                if (sticker.Status != StickerStatus.Waiting
                    && sticker.Status != StickerStatus.Processing)
                    throw new ArgumentException($"Ticket {sticker.SttId} is not in Waiting or Processing status.");
                if (sticker.Stage == StickerStage.TransferPending)
                    throw new ArgumentException($"Ticket {sticker.SttId} is already waiting for another counter's response.");
            }

            var now = DateTimeOffset.UtcNow;
            var changes = new List<CounterChange>();

            await using var transaction = await _context.Database.BeginTransactionAsync(ct);
            try
            {
                foreach (var sticker in stickers)
                {
                    var change = new CounterChange
                    {
                        SttId = sticker.SttId,
                        CounterIdSender = counterId,
                        CounterIdReceive = request.toCounterId,
                        Status = CounterChangeStatus.Pending,
                        CreateTime = now
                    };
                    _context.CounterChanges.Add(change);
                    changes.Add(change);

                    sticker.Stage = StickerStage.TransferPending;
                    if (request.isPriority == true)
                        sticker.IsPriority = true;
                }

                await _context.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            }
            catch
            {
                await transaction.RollbackAsync(ct);
                throw;
            }

            _logger.LogInformation(
                "Created counter transfer request: From={From}, To={To}, Count={Count}",
                counterId, request.toCounterId, changes.Count);

            return changes.Select(ToResponse).ToList();
        }

        // OPR-07: danh sách yêu cầu đang chờ quầy này tiếp nhận
        public async Task<List<TransferResponse>> GetPendingTransfersAsync(
            int counterId, int unitId, CancellationToken ct = default)
        {
            if (!await _context.Counters.AnyAsync(c => c.Id == counterId && c.UnitId == unitId, ct))
                throw new KeyNotFoundException("Counter does not exist.");

            var pending = await _context.CounterChanges.AsNoTracking()
                .Where(cc => cc.CounterIdReceive == counterId
                             && cc.Status == CounterChangeStatus.Pending)
                .OrderByDescending(cc => cc.CreateTime)
                .ToListAsync(ct);

            return pending.Select(ToResponse).ToList();
        }

        // OPR-07: quầy nhận bấm đồng ý/từ chối
        public async Task<TransferResponse> ActionAsync(
            int transferId, string action, int unitId, CancellationToken ct = default)
        {
            var change = await _context.CounterChanges
                .Include(c => c.CounterSender)
                .Include(c => c.CounterReceiver)
                .FirstOrDefaultAsync(c =>
                    c.Id == transferId &&
                    c.CounterSender != null &&
                    c.CounterSender.UnitId == unitId &&
                    c.CounterReceiver != null &&
                    c.CounterReceiver.UnitId == unitId,
                    ct);
            if (change == null)
                throw new KeyNotFoundException("Transfer request does not exist.");
            if (change.Status != CounterChangeStatus.Pending)
                throw new ArgumentException("Transfer request has already been processed.");

            if (string.Equals(action, "Accept", StringComparison.OrdinalIgnoreCase))
            {
                await ApplyAcceptAsync(_context, change, isAuto: false, ct);
                _logger.LogInformation("Accepted counter transfer: TransferId={TransferId}, SttId={SttId}",
                    change.Id, change.SttId);
            }
            else if (string.Equals(action, "Reject", StringComparison.OrdinalIgnoreCase))
            {
                await ApplyRejectAsync(_context, change, ct);
                _logger.LogInformation("Rejected counter transfer: TransferId={TransferId}, SttId={SttId}",
                    change.Id, change.SttId);
            }
            else
            {
                throw new ArgumentException("Invalid action. Only Accept or Reject is allowed.");
            }

            return ToResponse(change);
        }

        // Hàm lõi dùng chung cho cả nút bấm Accept lẫn job timeout (AutoAccepted)
        public static async Task ApplyAcceptAsync(
            MyDbContext context, CounterChange change, bool isAuto, CancellationToken ct = default)
        {
            var sticker = await context.Tickets.FirstOrDefaultAsync(s => s.SttId == change.SttId, ct);
            if (sticker == null)
                throw new KeyNotFoundException("Ticket does not exist.");
           
            bool wasProcessing = sticker.Status == StickerStatus.Processing;

            sticker.CounterId = change.CounterIdReceive;
            sticker.Stage = StickerStage.Accepted;
            sticker.Status = StickerStatus.Waiting;

            // Nếu không phải là phiếu ưu tiên, thì cập nhật thời gian phát hành
            if (!sticker.IsPriority)
                sticker.IssuanceTime = DateTimeOffset.UtcNow;

            change.Status = isAuto ? CounterChangeStatus.AutoAccepted : CounterChangeStatus.Accepted;

            // Quầy gửi mất phiếu Processing cuối cùng thì hết trạng thái đang phục vụ
            if (wasProcessing)
            {
                bool senderStillProcessing = await context.Tickets.AnyAsync(
                    s => s.CounterId == change.CounterIdSender
                         && s.Status == StickerStatus.Processing
                         && s.SttId != sticker.SttId, ct);
                if (!senderStillProcessing)
                {
                    var sender = await context.Counters
                        .FirstOrDefaultAsync(c => c.Id == change.CounterIdSender, ct);
                    if (sender != null && sender.Status == CounterStatus.Serving)
                        sender.Status = CounterStatus.Idle;
                }
            }

            await context.SaveChangesAsync(ct);
        }

        // Từ chối: phiếu ở nguyên quầy gửi, quay lại hàng chờ bình thường
        public static async Task ApplyRejectAsync(
            MyDbContext context, CounterChange change, CancellationToken ct = default)
        {
            var sticker = await context.Tickets.FirstOrDefaultAsync(s => s.SttId == change.SttId, ct);
            if (sticker == null)
                throw new KeyNotFoundException("Ticket does not exist.");

            sticker.Stage = StickerStage.Waiting;
            change.Status = CounterChangeStatus.Rejected;
            await context.SaveChangesAsync(ct);
        }
    }
}
