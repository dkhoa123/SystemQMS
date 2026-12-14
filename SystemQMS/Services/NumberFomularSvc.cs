using Microsoft.EntityFrameworkCore;
using SystemQMS.Models;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.TicketRuleDto;

namespace SystemQMS.Services
{
    public class NumberFomularSvc : INumberFomularSvc
    {
        private MyDbContext _context;
        public NumberFomularSvc (MyDbContext context)
        {
            _context = context;
        }
        private static readonly string[] ValidPrefixModes =
        { "none", "prefix", "suffix", "custom" };

        private static readonly string[] ValidRangeModes =
            { "independent", "system" };

        public async Task<TicketRulesResponseDto> GetRulesAsync(int unitId)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var settings = await _context.TicketNumberSettings
                .FirstOrDefaultAsync(x => x.UnitId == unitId);

            if (settings == null)
            {
                settings = new TicketNumberSetting
                {
                    UnitId = unitId,
                    PrefixMode = "prefix",
                    CustomPrefix = "",
                    UseServiceCode = false,
                    RangeMode = "independent",
                    SystemStartNumber = 1,
                    SystemEndNumber = 1000,
                    SystemCurrentNumber = 0,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                };

                _context.TicketNumberSettings.Add(settings);
            }

            // Lấy toàn bộ dịch vụ thuộc đơn vị đăng nhập.
            var services = await _context.Services
                .Where(x => x.UnitId == unitId)
                .OrderBy(x => x.Id)
                .ToListAsync();

            var serviceIds = services.Select(x => x.Id).ToList();

            // NumberFomulars không có UnitId nên phải lọc qua Services.
            var formulas = await _context.NumberFomulars
                .Where(x => serviceIds.Contains(x.ServiceId))
                .ToListAsync();

            var formulaByService = formulas.ToDictionary(x => x.ServiceId);

            // Tạo cấu hình cho các dịch vụ chưa có NumberFomular.
            var nextStart = formulas.Count > 0
                ? formulas.Max(x => x.EndNumber) + 1
                : 1;

            foreach (var service in services)
            {
                if (formulaByService.ContainsKey(service.Id))
                    continue;

                var formula = new NumberFomular
                {
                    ServiceId = service.Id,
                    NumberType = "Thuong",
                    FirstName = "",
                    LastName = "",
                    Prefix = "",
                    StartNumber = nextStart,
                    EndNumber = nextStart + 999,
                    CurrentNumber = 0,
                    IsDailyLimitEnabled = false,
                    DailyEndNumber = null,
                    LimitDay = DateTimeOffset.UtcNow,
                    SequenceMode = "DailyReset"
                };

                _context.NumberFomulars.Add(formula);
                formulaByService.Add(service.Id, formula);

                nextStart += 1000;
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            var result = new TicketRulesResponseDto
            {
                prefixMode = settings.PrefixMode,
                customPrefix = settings.CustomPrefix,
                useServiceCode = settings.UseServiceCode,
                rangeMode = settings.RangeMode,

                systemStartNumber = settings.SystemStartNumber,
                systemEndNumber = settings.SystemEndNumber,
                systemCurrentNumber = settings.SystemCurrentNumber,

                rules = services.Select(service =>
                {
                    var formula = formulaByService[service.Id];

                    return new TicketRuleDto
                    {
                        id = formula.Id,
                        serviceId = service.Id,
                        name = service.ServiceName,
                        code = service.ServiceId,
                        prefix = formula.Prefix,

                        start = settings.RangeMode == "system"
                            ? settings.SystemStartNumber
                            : formula.StartNumber,

                        end = settings.RangeMode == "system"
                            ? settings.SystemEndNumber
                            : formula.EndNumber,

                        currentNumber = settings.RangeMode == "system"
                            ? settings.SystemCurrentNumber
                            : formula.CurrentNumber
                    };
                }).ToList()
            };

            return result;
        }

        public async Task<TicketRulesResponseDto> UpdateRulesAsync(
            int unitId,
            UpdateTicketRulesRequestDto request)
        {
            if (!ValidPrefixModes.Contains(request.prefixMode))
                throw new ArgumentException("Invalid prefix type.");

            if (!ValidRangeModes.Contains(request.rangeMode))
                throw new ArgumentException("Invalid range mode.");

            if (request.customPrefix?.Length > 20)
                throw new ArgumentException("Custom prefix can be at most 20 characters.");

            if (request.prefixMode == "custom" &&
                string.IsNullOrWhiteSpace(request.customPrefix))
            {
                throw new ArgumentException(
                    "Please enter a custom prefix."
                );
            }

            if (request.rules == null || request.rules.Count == 0)
                throw new ArgumentException("The configuration list cannot be left empty.");

            if (request.rules.Any(x =>
                x.startNumber < 0 ||
                x.endNumber < 0 ||
                x.startNumber > x.endNumber ||
                x.endNumber > 999999))
            {
                throw new ArgumentException("The configuration range is invalid.");
            }

            if (request.rules.Any(x => x.prefix?.Length > 20))
                throw new ArgumentException("Custom prefix can be at most 20 characters.");

            if (request.rules.Select(x => x.serviceId).Distinct().Count()
                != request.rules.Count)
            {
                throw new ArgumentException("A service cannot be configured multiple times.");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var services = await _context.Services
                .Where(x => x.UnitId == unitId)
                .OrderBy(x => x.Id)
                .ToListAsync();

            var serviceIds = services.Select(x => x.Id).ToHashSet();
            var requestIds = request.rules.Select(x => x.serviceId).ToHashSet();

            if (!serviceIds.SetEquals(requestIds))
            {
                throw new ArgumentException(
                    "The configuration list does not match the list of services of the unit."
                );
            }

            // Chế độ độc lập: các khoảng số không được giao nhau.
            if (request.rangeMode == "independent")
            {
                var sortedRules = request.rules
                    .OrderBy(x => x.startNumber)
                    .ToList();

                for (var i = 1; i < sortedRules.Count; i++)
                {
                    if (sortedRules[i].startNumber <= sortedRules[i - 1].endNumber)
                    {
                        throw new ArgumentException(
                            "The service tier sequences must not overlap.."
                        );
                    }
                }
            }

            var settings = await _context.TicketNumberSettings
                .FirstOrDefaultAsync(x => x.UnitId == unitId);

            if (settings == null)
            {
                settings = new TicketNumberSetting
                {
                    UnitId = unitId,
                    CreatedAt = DateTimeOffset.UtcNow
                };

                _context.TicketNumberSettings.Add(settings);
            }

            var formulas = await _context.NumberFomulars
                .Where(x => serviceIds.Contains(x.ServiceId))
                .ToListAsync();

            var formulaByService = formulas.ToDictionary(x => x.ServiceId);

            // Kiểm tra để không bỏ sót dịch vụ chưa có công thức.
            if (formulaByService.Count != services.Count)
            {
                throw new InvalidOperationException(
                    "Some services do not yet have a numerical configuration. Please reload the page."
                );
            }

            settings.PrefixMode = request.prefixMode;
            settings.CustomPrefix = request.customPrefix?.Trim() ?? "";
            settings.UseServiceCode = request.useServiceCode;
            settings.RangeMode = request.rangeMode;
            settings.UpdatedAt = DateTimeOffset.UtcNow;

            if (request.rangeMode == "system")
            {
                // Chế độ chung: sử dụng khoảng số của cấu hình đầu tiên.
                var first = request.rules[0];

                settings.SystemStartNumber = first.startNumber;
                settings.SystemEndNumber = first.endNumber;

                // Nếu khoảng số thay đổi thì reset bộ đếm chung.
                if (settings.SystemCurrentNumber < first.startNumber ||
                    settings.SystemCurrentNumber > first.endNumber)
                {
                    settings.SystemCurrentNumber = first.startNumber - 1;
                }
            }

            foreach (var item in request.rules)
            {
                var formula = formulaByService[item.serviceId];

                formula.Prefix = item.prefix?.Trim() ?? "";

                // Đồng bộ cột cũ để những phần code cũ vẫn đọc được tiền tố.
                formula.FirstName = formula.Prefix;

                if (request.rangeMode == "independent")
                {
                    var rangeChanged =
                        formula.StartNumber != item.startNumber ||
                        formula.EndNumber != item.endNumber;

                    formula.StartNumber = item.startNumber;
                    formula.EndNumber = item.endNumber;

                    if (rangeChanged &&
                        (formula.CurrentNumber < item.startNumber ||
                         formula.CurrentNumber > item.endNumber))
                    {
                        formula.CurrentNumber = item.startNumber - 1;
                    }
                }
                else
                {
                    formula.StartNumber = settings.SystemStartNumber;
                    formula.EndNumber = settings.SystemEndNumber;
                }
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return await GetRulesAsync(unitId);
        }

    }
}
