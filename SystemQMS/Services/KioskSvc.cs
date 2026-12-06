using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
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
            var digits = new string(ticketNumber.Reverse().TakeWhile(char.IsDigit).Reverse().ToArray());
            return int.TryParse(digits, out var number) ? number : 0;
        }

        public List<ServiceKioskDto> GetServiceKiosks(string kioskDeviceId)
        {
            var kioskIsAvailable = _context.Devices.Any(d =>
                d.DeviceId == kioskDeviceId &&
                d.DeviceType.ToUpper() == "KIOSK" &&
                d.StatusActive == "AVAILABLE");
            if (!kioskIsAvailable)
                throw new KeyNotFoundException("Không tìm thấy thiết bị kiosk khả dụng.");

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
                        .Select(st => st.SttId)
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
                throw new KeyNotFoundException("Không tìm thấy thiết bị kiosk khả dụng.");

            var unit = await _context.Units
                .Include(u => u.UnitConfig)
                .FirstOrDefaultAsync(u => u.UnitId == device.UnitId);
            if (unit == null)
                throw new KeyNotFoundException("Không tìm thấy đơn vị của thiết bị kiosk.");

            return new KioskDisplayConfigDto
            {
                unitName = unit.UnitName,
                bannerText = unit.UnitConfig?.BannerText ?? string.Empty
            };
        }

        public async Task<TicketReceiptDto> CreateTicketAsync(int serviceId, string kioskDeviceId)
        {
            if (string.IsNullOrWhiteSpace(kioskDeviceId))
                throw new ArgumentException("Thiếu mã thiết bị kiosk.");

            var now = DateTimeOffset.UtcNow;
            var (startOfDay, startOfNextDay) = GetVietnamDayRange();
            var endOfDay = startOfNextDay.AddTicks(-1);

            // Dùng Transaction để khóa dòng, chống cấp trùng số khi bốc số đồng thời
            using var transaction = await _context.Database.BeginTransactionAsync(global::System.Data.IsolationLevel.Serializable); try
            {
                var nay = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, GetVietnamTimeZone()).TimeOfDay;
                var service = await _context.Services.FirstOrDefaultAsync(s => s.Id == serviceId);
                if (service == null || !service.IsActive)
                    throw new InvalidOperationException("Dịch vụ không khả dụng.");

                var kiosk = await _context.Devices.FirstOrDefaultAsync(d =>
                    d.DeviceId == kioskDeviceId &&
                    d.UnitId == service.UnitId &&
                    d.DeviceType.ToUpper() == "KIOSK" &&
                    d.StatusActive == "AVAILABLE" &&
                    d.Services.Any(s => s.Id == serviceId));
                if (kiosk == null)
                    throw new KeyNotFoundException("Thiết bị kiosk không được phép cấp số cho dịch vụ này.");

                var hasWorkingSchedule = await _context.Shedules.AnyAsync(sh =>
                    sh.ServiceId == serviceId &&
                    sh.StartTime <= nay &&
                    sh.EndTime > nay
                );

                if (!hasWorkingSchedule)
                    throw new InvalidOperationException("Dịch vụ hiện đang ngoài giờ hoạt động.");

                var openCounters = await _context.Counters
                    .Where(c =>
                        c.UnitId == service.UnitId &&
                        c.IsActive &&
                        c.Status == CounterStatus.Idle &&
                        c.Services.Any(s => s.Id == serviceId && s.UnitId == service.UnitId))
                    .OrderBy(c => c.Id)
                    .ToListAsync();
                if (openCounters.Count == 0)
                    throw new InvalidOperationException("Hiện không có quầy tiếp nhận dịch vụ.");

                var assignedStaff = await _context.Users
                    .Where(u => u.UnitId == service.UnitId &&
                                u.CounterId.HasValue &&
                                openCounters.Select(c => c.Id).Contains(u.CounterId.Value) &&
                                u.IsActive)
                    .OrderBy(u => u.CounterId)
                    .ThenBy(u => u.UserId)
                    .Select(u => new { u.UserId, u.CounterId })
                    .FirstOrDefaultAsync();
                if (assignedStaff == null)
                    throw new InvalidOperationException("Quầy đang mở nhưng chưa có nhân viên hoạt động.");
                var counter = openCounters.First(c => c.Id == assignedStaff.CounterId);

                // 1. Lấy cấu hình dãy số
                var rule = await _context.NumberFomulars.FirstOrDefaultAsync(r => r.ServiceId == serviceId);
                if (rule == null) throw new InvalidOperationException("Dịch vụ chưa thiết lập quy tắc cấp số."); // TKT-06

                // 2. Lấy số thứ tự (STT) gần nhất trong ngày
                // Tuỳ thuộc rule là dãy Chung hay Riêng mà điều kiện truy vấn tickets sẽ khác nhau. 
                // Giả sử lấy số cao nhất hiện tại của dịch vụ:
                var todayTicketNumbers = await _context.Tickets
                    .Where(st => st.ServiceId == serviceId &&
                                 st.UnitId == service.UnitId &&
                                 st.IssuanceTime >= startOfDay &&
                                 st.IssuanceTime < startOfNextDay)
                    .Select(st => st.TicketNumber)
                    .ToListAsync();

                var lastNumber = todayTicketNumbers
                    .Select(ExtractNumber)
                    .DefaultIfEmpty(rule.StartNumber - 1)
                    .Max();

                int nextNumber = lastNumber + 1;

                // Kiểm tra hết số (TKT-05)
                var endNumber = rule.IsDailyLimitEnabled
                    ? rule.DailyEndNumber ?? rule.EndNumber
                    : rule.EndNumber;
                if (nextNumber > endNumber)
                {
                    throw new InvalidOperationException($"Dịch vụ {service.ServiceName} đã cấp hết số thứ tự, vui lòng chọn dịch vụ khác hoặc quay lại sau.");
                }

                // Định dạng STT: Tiền tố (firstName) + Số + Hậu tố (lastName)
                string formattedNumber = nextNumber.ToString("D4");
                string fullTicketNumber = $"{rule.FirstName}{formattedNumber}{rule.LastName}".Trim();

                // 3. KSK-03: Tính thời gian chờ dự kiến
                int? estimatedWait = null;
                if (service.AverageTime > 0) // Kiểm tra nếu có cài thời gian xử lý
                {
                    var waitingCount = await _context.Tickets
                        .CountAsync(st =>
                            st.ServiceId == serviceId &&
                            st.UnitId == service.UnitId &&
                            st.Status == "WAITING" &&
                            st.IssuanceTime >= startOfDay &&
                            st.IssuanceTime < startOfNextDay);

                    estimatedWait = service.AverageTime * waitingCount;
                }

                // 4. Lưu dữ liệu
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
                    Status = "WAITING", // Giai đoạn khởi tạo
                    Stage = "WAITING_ASSIGN" // Hoặc Đã chỉ định quầy tùy chế độ chia
                };

                _context.Tickets.Add(newSticker);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                await _hubContext.Clients.All.SendAsync("TicketChanged", new
                {
                    unitId = service.UnitId,
                    ticketNumber = fullTicketNumber
                });

                return new TicketReceiptDto
                {
                    ticketNumber = fullTicketNumber,
                    serviceName = service.ServiceName,
                    issuanceTime = newSticker.IssuanceTime,
                    expiryTime = newSticker.UseTime,
                    waitMinute = estimatedWait,
                    // Link giả định truyền STT để làm màn hình đánh giá quét QR
                    QrCodeData = $"https://yourdomain.com/evaluate?stt={fullTicketNumber}&unit={service.UnitId}"
                };
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<List<KioskCounterOptionDto>> GetCounterOptionsAsync(string kioskDeviceId)
        {
            var device = await _context.Devices.FirstOrDefaultAsync(d =>
                d.DeviceId == kioskDeviceId &&
                d.DeviceType.ToUpper() == "KIOSK" &&
                d.StatusActive == "AVAILABLE");
            if (device == null)
                throw new KeyNotFoundException("Không tìm thấy thiết bị kiosk khả dụng.");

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
                throw new ArgumentException("Điểm đánh giá phải nằm trong khoảng 1 đến 4.");

            var device = await _context.Devices.FirstOrDefaultAsync(d =>
                d.DeviceId == request.DeviceId &&
                d.DeviceType.ToUpper() == "KIOSK" &&
                d.StatusActive == "AVAILABLE");
            if (device == null)
                throw new KeyNotFoundException("Không tìm thấy thiết bị kiosk khả dụng.");

            var (startOfDay, startOfNextDay) = GetVietnamDayRange();
            var matchingTickets = await _context.Tickets
                .Include(t => t.Evaluations)
                .Where(t => t.UnitId == device.UnitId &&
                            t.TicketNumber == request.TicketNumber.Trim() &&
                            t.IssuanceTime >= startOfDay &&
                            t.IssuanceTime < startOfNextDay)
                .ToListAsync();

            if (matchingTickets.Count == 0)
                throw new KeyNotFoundException("Không tìm thấy số thứ tự trong ngày hôm nay.");
            if (matchingTickets.Count > 1)
                throw new InvalidOperationException("Số thứ tự bị trùng; vui lòng liên hệ nhân viên.");

            var ticket = matchingTickets[0];
            if (ticket.CounterId != request.CounterId)
                throw new InvalidOperationException("Quầy được chọn không khớp với số thứ tự.");
            if (ticket.Evaluations.Any())
                throw new InvalidOperationException("Số thứ tự này đã được đánh giá.");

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
