using Microsoft.EntityFrameworkCore;
using SystemQMS.Constants;
using SystemQMS.Models;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.CountersDto;

namespace SystemQMS.Services
{
    public class CounterSessionSvc : ICounterSessionSvc
    {
        private readonly MyDbContext _context;

        public CounterSessionSvc(MyDbContext context)
        {
            _context = context;
        }

        public async Task<(bool Success, string Message, CounterSessionResponseDto? Data)> OpenSessionAsync(int counterId, OpenSessionRequestDto dto, int unitId)
        {
            var counter = await _context.Counters.FirstOrDefaultAsync(c => c.Id == counterId && c.UnitId == unitId);
            if (counter == null) return (false, $"Counter with ID = {counterId} not found.", null);

            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == dto.userId && u.UnitId == unitId && u.IsActive);
            if (user == null) return (false, "Staff account does not exist or has been locked.", null);

            if (counter.UnitId != user.UnitId) return (false, "Staff member does not belong to the unit managing this counter.", null);


            var currentStaff = await _context.Users.FirstOrDefaultAsync(u => u.CounterId == counterId && u.UnitId == unitId && u.UserId != dto.userId);
            if (currentStaff != null) return (false, $"Counter is currently staffed by '{currentStaff.Username}'.", null);

            if (user.CounterId > 0 && user.CounterId != counterId)
                return (false, $"Staff member already has an open session at Counter ID = {user.CounterId}. Please log out from the previous counter first.", null);

            user.CounterId = counterId;
            counter.Status = CounterStatus.Idle;

            await _context.SaveChangesAsync();

            return (true, $"Counter session opened successfully for staff '{user.Username}'.", new CounterSessionResponseDto
            {
                counterId = counter.Id,
                counterCode = counter.CounterId,
                counterName = counter.CounterName ?? "Quầy giao dịch",
                status = counter.Status,
                isActive = counter.IsActive,
                currentUserId = user.UserId,
                currentUserName = user.Username,
                sessionStartTime = DateTimeOffset.UtcNow
            });
        }

        public async Task<(bool Success, string Message)> CloseSessionAsync(int counterId, int userId, int unitId)
        {
            var counter = await _context.Counters.FirstOrDefaultAsync(c => c.Id == counterId && c.UnitId == unitId);
            if (counter == null) return (false, "Counter not found.");

            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId && u.UnitId == unitId && u.CounterId == counterId);
            if (user == null) return (false, "Staff member is not assigned to a session at this counter.");

            user.CounterId = 0;
            counter.Status = CounterStatus.Closed;
            await _context.SaveChangesAsync();
            return (true, "Counter session closed and logged out successfully.");
        }

        public async Task<CounterSessionResponseDto?> GetCurrentSessionAsync(int counterId, int unitId)
        {
            var counter = await _context.Counters.AsNoTracking().FirstOrDefaultAsync(c => c.Id == counterId && c.UnitId == unitId);
            if (counter == null) return null;

            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.CounterId == counterId && u.UnitId == unitId);
            return new CounterSessionResponseDto
            {
                counterId = counter.Id,
                counterCode = counter.CounterId,
                counterName = counter.CounterName ?? "Trống",
                status = counter.Status,
                isActive = counter.IsActive,
                currentUserId = user?.UserId,
                currentUserName = user?.Username,
                sessionStartTime = DateTimeOffset.UtcNow
            };
        }

        public async Task<(bool Success, string Message)> CloseCounterAsync(int counterId, int unitId)
        {
            var counter = await _context.Counters.FirstOrDefaultAsync(c => c.Id == counterId && c.UnitId == unitId);
            if (counter == null) return (false, "Counter not found.");

            // 1. Chặn đóng quầy nếu có yêu cầu chuyển vé đang ở trạng thái Pending[cite: 3]
            bool hasPendingTransfer = await _context.CounterChanges
                .AnyAsync(cc => cc.CounterIdSender == counterId && cc.Status == CounterChangeStatus.Pending);

            if (hasPendingTransfer)
            {
                return (false, "Cannot close counter! There is a pending ticket transfer request waiting for another counter to accept (Pending).");
            }

            // 2. Chỉ chuyển status runtime sang Closed, giữ nguyên cờ isActive
            counter.Status = CounterStatus.Closed;
            await _context.SaveChangesAsync();
            return (true, "Counter closed successfully.");
        }

        public async Task<(bool Success, string Message)> OpenCounterAsync(int counterId, int unitId)
        {
            var counter = await _context.Counters.FirstOrDefaultAsync(c => c.Id == counterId && c.UnitId == unitId);
            if (counter == null) return (false, "Counter not found.");

            if (!counter.IsActive)
                return (false, "Counter is disabled in admin configuration (isActive = false) and cannot be opened.");

            counter.Status = CounterStatus.Idle;
            await _context.SaveChangesAsync();
            return (true, "Counter opened successfully and is ready to serve customers.");
        }
    }
}