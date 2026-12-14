using Microsoft.EntityFrameworkCore;
using SystemQMS.Models;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.IntergrationsDto;

namespace SystemQMS.Services
{
    public class SlotSvc : ISlotSvc
    {
        private readonly MyDbContext _context;

        public SlotSvc(MyDbContext context)
        {
            _context = context;
        }

        public async Task<ReserveSlotResponse> ReserveSlotAsync(int unitId, ReserveSlotRequest request)
        {
            using var transaction = await _context.Database.BeginTransactionAsync(global::System.Data.IsolationLevel.Serializable);

            try
            {
                var unitConfig = await _context.UnitConfigs.FirstOrDefaultAsync(u => u.UnitId == unitId);
                if (unitConfig == null)
                {
                    return new ReserveSlotResponse { IsSuccess = false, Message = "Unit configuration not found." };
                }

                int maxGuests = unitConfig.MaxGuestsPerSlot ?? 0;
                if (maxGuests <= 0)
                {
                    return new ReserveSlotResponse { IsSuccess = false, Message = "Maximum slots per time slot is not configured." };
                }

                var currentBookingsCount = await _context.Bookings
                    .Where(b => b.ServiceId == request.ServiceId &&
                                b.TimeDate == request.TimeDate &&
                                b.Status != "Cancelled" && b.Status != "Expired")
                    .CountAsync();

                if (currentBookingsCount >= maxGuests)
                {
                    return new ReserveSlotResponse { IsSuccess = false, Message = "This time slot is full. Please choose another time slot." };
                }

                if (unitConfig.MaxBookingsPerUserDaily.HasValue)
                {
                    var userDailyBookings = await _context.Bookings
                        .Where(b => b.GuestId == request.GuestId && b.Date.Date == request.Date.Date && b.Status != "Cancelled")
                        .CountAsync();

                    if (userDailyBookings >= unitConfig.MaxBookingsPerUserDaily.Value)
                    {
                        return new ReserveSlotResponse { IsSuccess = false, Message = "You have reached the daily booking limit." };
                    }
                }

                var newBooking = new Booking
                {
                    GuestId = request.GuestId,
                    ServiceId = request.ServiceId,
                    Date = request.Date,
                    TimeDate = request.TimeDate,
                    Status = "Reserved",
                    SttId = "TEMP_" + Guid.NewGuid().ToString().Substring(0, 8),
                    ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(10)
                };

                _context.Bookings.Add(newBooking);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                return new ReserveSlotResponse
                {
                    IsSuccess = true,
                    Message = "Slot reserved successfully.",
                    BookingId = newBooking.Id
                };
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return new ReserveSlotResponse { IsSuccess = false, Message = $"An error occurred: {ex.Message}" };
            }
        }
    }
}