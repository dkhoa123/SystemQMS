using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SystemQMS.Extensions;
using SystemQMS.Services;
using SystemQMS.Services.Interface;
using static SystemQMS.ViewModels.DashboardDto.DashboardDto;

namespace SystemQMS.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class DashboardController : ControllerBase
    {
        private IDashboardSvc dashboardSvc;
        public DashboardController(IDashboardSvc dashboardSvc)
        {
            this.dashboardSvc = dashboardSvc;
        }

        // ---------------- DSH-01 ----------------
        [HttpGet("tickets/issued")]
        public async Task<ActionResult<TicketSummaryDto>> TicketSummary(
            [FromQuery] string filter,
            [FromQuery] DateOnly? fromDate,
            [FromQuery] DateOnly? toDate
            )
        {
            try
            {
                // Lấy unitId từ tài khoản đang đăng nhập
                if (!User.TryGetUnitId(out var unitId))
                {
                    return Unauthorized(
                        "Unable to determine the account's unit."
                    );
                }

                // Chuyển string thành enum
                if (!Enum.TryParse<StatisticsFilter>(
                    filter,
                    true,
                    out var parsedFilter))
                {
                    return BadRequest(
                        "Filter must be Gio, Ngay, Tuan, or Thang."
                    );
                }

                var result =
                    await dashboardSvc.GetTicketIssuedAsync(
                        unitId,
                        parsedFilter,
                        fromDate,
                        toDate
                    );

                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    "Statistics error: " + ex.Message
                );
            }
        }

        // ---------------- DSH-02 ----------------
        [HttpGet("tickets/status")]
        public async Task<ActionResult<TicketStatusDonutDto>> TicketStatus()
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized("Unit not found in token.");
            return Ok(await dashboardSvc.GetTicketStatusAsync(unitId));
        }

        // ---------------- DSH-04 ----------------
        [HttpGet("counters-services/summary")]
        public async Task<ActionResult<CounterServiceSummaryDto>> CounterServiceSummary()
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized("Unit not found in token.");
            return Ok(await dashboardSvc.GetCounterServiceSummaryAsync(unitId));
        }

        // ---------------- DSH-06 ----------------
        [HttpGet("tickets/by-service")]
        public async Task<IActionResult> GetTicketsByService(
                [FromQuery] string filter,
                [FromQuery] DateTime? fromDate)
        {
            try
            {
                if (!User.TryGetUnitId(out var unitId))
                    return Unauthorized("Unit not found in token.");

                // Chuyển string thành enum
                if (!Enum.TryParse<StatisticsFilter>(
                    filter,
                    true,
                    out var parsedFilter))
                {
                    return BadRequest(
                        "Filter must be Gio, Ngay, Tuan, or Thang."
                    );
                }
                var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
                        OperatingSystem.IsWindows()
                        ? "SE Asia Standard Time"
                        : "Asia/Ho_Chi_Minh"
);

                var currentTime = TimeZoneInfo.ConvertTimeFromUtc(
                    DateTime.UtcNow,
                    timeZone
                );
                var date = fromDate ?? currentTime;

                var result = await dashboardSvc.GetTicketsByServiceAsync(
                    unitId,
                    parsedFilter,
                    date
                );

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // ---------------- DSH-03 ----------------
        [HttpGet("tickets/trend")]
        public async Task<ActionResult> TicketTrend()
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized("Unit not found in token.");
            return Ok(await dashboardSvc.GetTicketTrendAsync(unitId));
        }

        [HttpGet("services/statistics")]
        public async Task<IActionResult> GetServiceStatistics()
        {
            try
            {
                if (!User.TryGetUnitId(out var unitId))
                    return Unauthorized("Unit not found in token.");

                var result = await dashboardSvc.GetServiceStatisticsAsync(
                    unitId
                );

                return Ok(new
                {
                    success = true,
                    data = result
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }
    }
}
