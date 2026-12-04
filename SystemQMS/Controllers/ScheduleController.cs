using Microsoft.AspNetCore.Mvc;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.ScheduleDto;
using SystemQMS.Extensions;

namespace SystemQMS.Controllers
{
    [Route("api/schedules")]
    [ApiController]
    [Microsoft.AspNetCore.Authorization.Authorize]
    public class SchedulesController : ControllerBase
    {
        private readonly IScheduleSvc _scheduleSvc;

        public SchedulesController(IScheduleSvc scheduleSvc)
        {
            _scheduleSvc = scheduleSvc;
        }

        // HRS-01: dịch vụ có đang trong giờ + còn quầy mở phục vụ không
        [HttpGet("check-active")]
        public async Task<ActionResult<ServiceAvailabilityResponse>> CheckActive(
            int serviceId, CancellationToken ct)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            try
            {
                return Ok(await _scheduleSvc.CheckServiceAvailabilityAsync(serviceId, unitId, ct));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }
    }
}