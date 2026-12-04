using Microsoft.AspNetCore.Mvc;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.IntergrationsDto;
using SystemQMS.Extensions;

namespace SystemQMS.Controllers
{
    [ApiController]
    [Route("api/slots")]
    [Microsoft.AspNetCore.Authorization.Authorize]
    public class SlotController : ControllerBase
    {
        private readonly ISlotSvc _slotSvc;

        public SlotController(ISlotSvc slotSvc)
        {
            _slotSvc = slotSvc;
        }

        [HttpPost("reserve")]
        public async Task<IActionResult> ReserveSlot([FromBody] ReserveSlotRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            if (!User.TryGetUnitId(out var currentUnitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            var result = await _slotSvc.ReserveSlotAsync(currentUnitId, request);

            if (result.IsSuccess)
            {
                return Ok(new { success = true, message = result.Message, bookingId = result.BookingId });
            }

            return BadRequest(new { success = false, message = result.Message });
        }
    }
}