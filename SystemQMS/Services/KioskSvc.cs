using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Data;
using SystemQMS.Constants;
using SystemQMS.Hubs;
using SystemQMS.Models;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.KioskDto;

namespace SystemQMS.Services
{
    public class KioskSvc : IKioskSvc
    {
        private readonly MyDbContext _context;
        private readonly IHubContext<QmsHub> _hubContext;

        public KioskSvc(MyDbContext context, IHubContext<QmsHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }

        private static (DateTimeOffset Start, DateTimeOffset End) GetVietnamDayRange()
        {
            var timeZone = GetVietnamTimeZone();

            var localNow = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone);
            var localStart = new DateTime(localNow.Year, localNow.Month, localNow.Day, 0, 0, 0, DateTimeKind.Unspecified);
            var start = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(localStart, timeZone));
            var end = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(localStart.AddDays(1), timeZone));
            return (start, end);
        }

        private static TimeZoneInfo GetVietnamTimeZone()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
            }
        }

        private static int ExtractNumber(string? ticketNumber)
        {
            if (string.IsNullOrWhiteSpace(ticketNumber)) return 0;

            // Ticket numbers use D4 formatting and the configured value is capped
            // at 6 digits. Pick that numeric segment so suffixes (including digits)
            // do not become part of the sequence number.
            var digitGroups = global::System.Text.RegularExpressions.Regex
                .Matches(ticketNumber, @"\d+")
                .Select(match => match.Value)
                .Where(value => value.Length is >= 4 and <= 6)
                .ToList();

            return digitGroups.Count > 0 &&
                   int.TryParse(digitGroups[0], out var number)
                ? number
                : 0;
        }

        public List<ServiceKioskDto> GetServiceKiosks(string kioskDeviceId)
        {
            var kioskIsAvailable = _context.Devices.Any(d =>
                d.DeviceId == kioskDeviceId &&
                d.DeviceType.ToUpper() == "KIOSK" &&
                d.StatusActive == "AVAILABLE");
            if (!kioskIsAvailable)
                throw new KeyNotFoundException("No available kiosk device found.");

            var (startOfDay, startOfNextDay) = GetVietnamDayRange();
            var currentTime = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, GetVietnamTimeZone()).TimeOfDay;

            // Truy xuất trực tiếp từ bảng services và map luôn ra DTO trong 1 câu Query duy nhất
            var serviceKiosks = _context.Services
                // 1. Lọc các dịch vụ thuộc Kiosk này và đang hoạt động
                .Where(s => s.Devices.Any(d =>
                                d.DeviceId == kioskDeviceId &&
                                d.UnitId == s.UnitId)
                            && s.IsActive == true)
                .Select(s => new
                {
                    Service = s,
                    // 1. KSK-07: Kiểm tra xem có lịch làm việc cho dịch vụ này không
                    HashWorkingShedule = _context.Shedules.Any(sh =>
                    sh.ServiceId == s.Id &&
                    sh.StartTime <= currentTime &&
                    sh.EndTime > currentTime),

                    // 2. KSK-01: Kiểm tra xem có quầy nào đang mở cho dịch vụ này không
                    HasOpenCounter = s.Counters.Any(c =>
                    c.UnitId == s.UnitId &&
                    c.IsActive == true &&
                    c.Status == "Idle" &&
                    c.Users.Any(u => u.UnitId == s.UnitId && u.IsActive)),

                    // 3. KSK-01: STT cấp gần nhất trong ngày
                    LatestStickerId = _context.Tickets
                        .Where(st => st.ServiceId == s.Id &&
                                     st.UnitId == s.UnitId &&
                                     st.IssuanceTime >= startOfDay &&
                                     st.IssuanceTime < startOfNextDay)
                        .OrderByDescending(st => st.IssuanceTime)
                        .Select(st => st.TicketNumber)
                        .FirstOrDefault(),

                    // 4. KSK-03: Tính số lượng vé đang chờ
                    WaitingCount = _context.Tickets
                        .Count(st => st.ServiceId == s.Id &&
                                     st.UnitId == s.UnitId &&
                                     st.IssuanceTime >= startOfDay &&
                                     st.IssuanceTime < startOfNextDay &&
                                     st.Status == "WAITING")
                })
                .ToList();

            // Map kết quả ra List<ServiceKioskDto>
            var resultList = serviceKiosks.Select(data => new ServiceKioskDto
            {
                id = data.Service.Id,
                serviceId = data.Service.ServiceId,
                serviceName = data.Service.ServiceName,
                statusActive = "AVAILABLE", // Đã lọc isActive == true ở trên
                isDisabled = !data.HashWorkingShedule,
                isBlurred = data.HashWorkingShedule && !data.HasOpenCounter,
                LastSTT = data.LatestStickerId ?? "Chưa có",
                lastMinutes = data.Service.AverageTime * data.WaitingCount
            }).ToList();

            return resultList;
        }

        public async Task<KioskDisplayConfigDto> GetDisplayConfigAsync(string kioskDeviceId)
        {
            var device = await _context.Devices.FirstOrDefaultAsync(d =>
                d.DeviceId == kioskDeviceId &&
                d.DeviceType.ToUpper() == "KIOSK" &&
                d.StatusActive == "AVAILABLE");
            if (device == null)
                throw new KeyNotFoundException("No available kiosk device found.");

            var unit = await _context.Units
                .Include(u => u.UnitConfig)
                .FirstOrDefaultAsync(u => u.UnitId == device.UnitId);
            if (unit == null)
                throw new KeyNotFoundException("Unit for the kiosk device not found.");

            return new KioskDisplayConfigDto
            {
                unitName = unit.UnitName,
                bannerText = unit.UnitConfig?.BannerText ?? string.Empty
            };
        }


        public async Task<TicketReceiptDto> CreateTicketAsync(
            int serviceId,
            string kioskDeviceId)
        {
            if (string.IsNullOrWhiteSpace(kioskDeviceId))
                throw new ArgumentException("Kiosk device ID is required.");

            const int maxAttempts = 3;

            TicketReceiptDto? receipt = null;
            int committedUnitId = 0;
            int committedCounterId = 0;

            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable
                    );

                try
                {
                    // Tính lại thời gian cho mỗi lần thử
                    await Task.Delay(5000);
                    var now = DateTimeOffset.UtcNow;
                    var (startOfDay, startOfNextDay) = GetVietnamDayRange();
                    var endOfDay = startOfNextDay.AddTicks(-1);

                    var nay = TimeZoneInfo.ConvertTime(
                        now,
                        GetVietnamTimeZone()
                    ).TimeOfDay;

                    var service = await _context.Services
                        .FirstOrDefaultAsync(s => s.Id == serviceId);

                    if (service == null || !service.IsActive)
                        throw new InvalidOperationException(
                            "Service is unavailable."
                        );

                    var loginkiosk = await _context.Devices.FirstOrDefaultAsync(d =>
                        d.DeviceId == kioskDeviceId &&
                        d.UnitId == service.UnitId &&
                        d.DeviceType.ToUpper() == "KIOSK" &&
                        d.StatusActive == "AVAILABLE" &&
                        d.SessionTokenHash != null && 
                        d.SessionExpiresAt > now
                    );
                     if(loginkiosk == null)
                        throw new InvalidOperationException(
                            "Kiosk device is not logged in or its session has expired."
                        );

                    var kiosk = await _context.Devices.FirstOrDefaultAsync(d =>
                        d.DeviceId == kioskDeviceId &&
                        d.UnitId == service.UnitId &&
                        d.DeviceType.ToUpper() == "KIOSK" &&
                        d.StatusActive == "AVAILABLE" &&
                        d.Services.Any(s => s.Id == serviceId)
                    );

                    if (kiosk == null)
                        throw new KeyNotFoundException(
                            "Kiosk device is not authorized to issue tickets for this service."
                        );

                    var hasWorkingSchedule = await _context.Shedules.AnyAsync(sh =>
                        sh.ServiceId == serviceId &&
                        sh.StartTime <= nay &&
                        sh.EndTime > nay
                    );

                    if (!hasWorkingSchedule)
                        throw new InvalidOperationException(
                            "Service is currently outside operating hours."
                        );

                    var openCounters = await _context.Counters
                        .Where(c =>
                            c.UnitId == service.UnitId &&
                            c.IsActive &&
                            c.Status == CounterStatus.Idle &&
                            c.Services.Any(s =>
                                s.Id == serviceId &&
                                s.UnitId == service.UnitId
                            )
                        )
                        .OrderBy(c => c.Id)
                        .ToListAsync();

                    if (openCounters.Count == 0)
                        throw new InvalidOperationException(
                            "No counter is currently available for this service."
                        );

                    var counterIds = openCounters.Select(c => c.Id).ToList();

                    var assignedStaff = await _context.Users
                        .Where(u =>
                            u.UnitId == service.UnitId &&
                            u.CounterId.HasValue &&
                            counterIds.Contains(u.CounterId.Value) &&
                            u.IsActive
                        )
                        .OrderBy(u => u.CounterId)
                        .ThenBy(u => u.UserId)
                        .Select(u => new { u.UserId, u.CounterId })
                        .FirstOrDefaultAsync();

                    if (assignedStaff == null)
                        throw new InvalidOperationException(
                            "Counter is open, but no active staff is assigned."
                        );

                    var counter = openCounters.First(
                        c => c.Id == assignedStaff.CounterId
                    );

                    // 1. Lấy quy tắc cấp số
                    var rule = await _context.NumberFomulars
                        .FirstOrDefaultAsync(r => r.ServiceId == serviceId);

                    if (rule == null)
                        throw new InvalidOperationException(
                            "Ticket numbering rule has not been configured for this service."
                        );

                    var numberSettings = await _context.TicketNumberSettings
                        .FirstOrDefaultAsync(x => x.UnitId == service.UnitId);

                    // 2. Đọc lại danh sách số đã cấp trong ngày
                    // Luôn truy vấn lại khi Retry
                    var todayTicketNumbers = await _context.Tickets
                        .Where(st =>
                            st.ServiceId == serviceId &&
                            st.UnitId == service.UnitId &&
                            st.IssuanceTime >= startOfDay &&
                            st.IssuanceTime < startOfNextDay
                        )
                        .Select(st => st.TicketNumber)
                        .ToListAsync();

                    int nextNumber;
                    int endNumber;
                    var useSystemRange = string.Equals(
                        numberSettings?.RangeMode,
                        "system",
                        StringComparison.OrdinalIgnoreCase);

                    if (useSystemRange)
                    {
                        var start = numberSettings!.SystemStartNumber;
                        if (numberSettings.SystemCurrentNumber < start - 1 ||
                            numberSettings.SystemCurrentNumber > numberSettings.SystemEndNumber)
                        {
                            numberSettings.SystemCurrentNumber = start - 1;
                        }

                        nextNumber = numberSettings.SystemCurrentNumber + 1;
                        endNumber = numberSettings.SystemEndNumber;
                    }
                    else
                    {
                        var lastNumber = todayTicketNumbers
                            .Select(ExtractNumber)
                            .DefaultIfEmpty(rule.StartNumber - 1)
                            .Max();

                        nextNumber = Math.Max(rule.StartNumber, lastNumber + 1);
                        endNumber = rule.IsDailyLimitEnabled
                            ? rule.DailyEndNumber ?? rule.EndNumber
                            : rule.EndNumber;
                    }

                    // 3. Kiểm tra hết số
                    if (nextNumber > endNumber)
                        throw new InvalidOperationException(
                            $"Service {service.ServiceName} has reached its ticket number limit."
                        );

                    // 4. Định dạng số
                    string formattedNumber = nextNumber.ToString("D4");
                    var prefix = "";
                    var suffix = "";
                    var prefixMode = numberSettings?.PrefixMode ?? "prefix";
                    var configuredCodeOrPrefix = numberSettings?.UseServiceCode == true
                        ? service.ServiceId
                        : (!string.IsNullOrWhiteSpace(rule.Prefix)
                            ? rule.Prefix
                            : rule.FirstName);

                    switch (prefixMode.ToLowerInvariant())
                    {
                        case "none":
                            break;
                        case "suffix":
                            suffix = numberSettings?.CustomPrefix?.Trim() ?? "";
                            break;
                        case "custom":
                            prefix = numberSettings?.CustomPrefix?.Trim() ?? "";
                            break;
                        case "prefix":
                        default:
                            prefix = configuredCodeOrPrefix?.Trim() ?? "";
                            break;
                    }

                    string fullTicketNumber = $"{prefix}{formattedNumber}{suffix}";

                    if (useSystemRange)
                    {
                        numberSettings!.SystemCurrentNumber = nextNumber;
                    }

                    // 5. Tính thời gian chờ
                    int? estimatedWait = null;

                    if (service.AverageTime > 0)
                    {
                        var waitingCount = await _context.Tickets.CountAsync(st =>
                            st.ServiceId == serviceId &&
                            st.UnitId == service.UnitId &&
                            st.Status == "WAITING" &&
                            st.IssuanceTime >= startOfDay &&
                            st.IssuanceTime < startOfNextDay
                        );

                        estimatedWait = service.AverageTime * waitingCount;
                    }

                    // 6. Tạo ticket
                    var newSticker = new Tickets
                    {
                        SttId = Guid.NewGuid().ToString(),
                        UnitId = service.UnitId,
                        ServiceId = service.Id,
                        TicketNumber = fullTicketNumber,
                        IssuanceTime = now.ToUniversalTime(),
                        UseTime = endOfDay.ToUniversalTime(),
                        CounterId = counter.Id,
                        UserId = assignedStaff.UserId,
                        Status = "WAITING",
                        Stage = "WAITING_ASSIGN"
                    };

                    _context.Tickets.Add(newSticker);

                    await _context.SaveChangesAsync();

                    // 7. Commit
                    await transaction.CommitAsync();

                    // Chỉ lưu kết quả, chưa gửi SignalR ở đây
                    committedUnitId = service.UnitId;
                    committedCounterId = counter.Id;

                    receipt = new TicketReceiptDto
                    {
                        ticketNumber = fullTicketNumber,
                        serviceName = service.ServiceName,
                        issuedAt = newSticker.IssuanceTime,
                        expiresAt = newSticker.UseTime,
                        waitMinutes = estimatedWait,
                        qrValue = $"https://yourdomain.com/evaluate?stt={fullTicketNumber}&unit={service.UnitId}"
                    };

                    // Thành công thì thoát vòng Retry
                    break;
                }
                catch (Exception ex) when (IsSerializationFailure(ex))
                {
                    // Rollback transaction bị xung đột
                    try
                    {
                        await transaction.RollbackAsync();
                    }
                    catch
                    {
                        // Transaction có thể đã bị PostgreSQL hủy
                    }

                    if (attempt == maxAttempts)
                        throw;

                    // Delay tăng dần: 200ms, 400ms
                    await Task.Delay(200 * attempt);

                    // Vòng lặp tiếp tục, tạo transaction mới
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }

            if (receipt == null)
                throw new InvalidOperationException(
                    "Unable to issue a ticket after multiple attempts."
                );

            // Chỉ gửi SignalR đúng một lần sau khi Commit thành công
            await QmsHub.SendToUnitAndCounterAsync(_hubContext, committedUnitId, committedCounterId, "TicketChanged", new
            {
                unitId = committedUnitId,
                counterId = committedCounterId,
                ticketNumber = receipt.ticketNumber
            });

            return receipt;
        }


        private static bool IsSerializationFailure(Exception ex)
        {
            var current = ex;

            while (current != null)
            {
                if (current is PostgresException pg &&
                    pg.SqlState == "40001")
                {
                    return true;
                }

                current = current.InnerException;
            }

            return false;
        }


        public async Task<List<KioskCounterOptionDto>> GetCounterOptionsAsync(string kioskDeviceId)
        {
            var device = await _context.Devices.FirstOrDefaultAsync(d =>
                d.DeviceId == kioskDeviceId &&
                d.DeviceType.ToUpper() == "KIOSK" &&
                d.StatusActive == "AVAILABLE");
            if (device == null)
                throw new KeyNotFoundException("No available kiosk device found.");

            return await _context.Counters
                .Where(c => c.UnitId == device.UnitId &&
                            c.IsActive &&
                            c.Services.Any(s => s.IsActive &&
                                s.Devices.Any(d => d.Id == device.Id)))
                .OrderBy(c => c.CounterName)
                .Select(c => new KioskCounterOptionDto
                {
                    value = c.Id,
                    label = c.CounterName ?? c.CounterId
                })
                .ToListAsync();
        }

        public async Task SubmitRatingAsync(KioskRatingRequest request)
        {
            if (request.Time is < 1 or > 4 ||
                request.Attitude is < 1 or > 4 ||
                request.Facility is < 1 or > 4 ||
                request.Satisfaction is < 1 or > 4)
                throw new ArgumentException("Rating score must be between 1 and 4.");

            var device = await _context.Devices.FirstOrDefaultAsync(d =>
                d.DeviceId == request.DeviceId &&
                d.DeviceType.ToUpper() == "KIOSK" &&
                d.StatusActive == "AVAILABLE");
            if (device == null)
                throw new KeyNotFoundException("No available kiosk device found.");

            var (startOfDay, startOfNextDay) = GetVietnamDayRange();
            var matchingTickets = await _context.Tickets
                .Include(t => t.Evaluations)
                .Where(t => t.UnitId == device.UnitId &&
                            t.TicketNumber == request.TicketNumber.Trim() &&
                            t.IssuanceTime >= startOfDay &&
                            t.IssuanceTime < startOfNextDay)
                .ToListAsync();

            if (matchingTickets.Count == 0)
                throw new KeyNotFoundException("Ticket number not found for today.");
            if (matchingTickets.Count > 1)
                throw new InvalidOperationException("Duplicate ticket number detected; please contact staff.");

            var ticket = matchingTickets[0];
            if (ticket.CounterId != request.CounterId)
                throw new InvalidOperationException("Selected counter does not match the ticket number.");
            if (ticket.Evaluations.Any())
                throw new InvalidOperationException("This ticket number has already been reviewed.");

            var templateCode = await _context.UnitConfigs
                .Where(config => config.UnitId == device.UnitId && config.ActiveReviewTemplateId != null)
                .Select(config => config.ActiveReviewTemplate!.Code)
                .FirstOrDefaultAsync() ?? string.Empty;

            _context.Evaluations.Add(new Evaluation
            {
                UnitId = device.UnitId,
                SttId = ticket.SttId,
                ServiceId = ticket.ServiceId,
                CounterId = ticket.CounterId,
                TemplateId = templateCode,
                TimeMark = request.Time,
                AttitudeMark = request.Attitude,
                MaterialMark = request.Facility,
                SatisfedMark = request.Satisfaction,
                Orther = request.Comment.Trim(),
                GuestPhone = string.Empty,
                GuestName = string.Empty,
                EvaluationTime = DateTimeOffset.UtcNow
            });
            await _context.SaveChangesAsync();
        }

        public bool ReportDeviceStatus(string kioskDeviceId, string status)
        {
            var device = _context.Devices.FirstOrDefault(d => d.DeviceId == kioskDeviceId);
            if (device != null)
            {

                device.StatusConnect = status;
                // Nếu lỗi in, theo tài liệu KSK-05, Kiosk tự chuyển sang màn hình bảo trì.
                _context.SaveChanges();
                return true;
            }
            return false;
        }
    }
}
