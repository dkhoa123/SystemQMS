using Microsoft.AspNetCore.Mvc;
using SystemQMS.Services;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.CountersDto;
using SystemQMS.ViewModels.DspDto;
using SystemQMS.Extensions;

namespace SystemQMS.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Microsoft.AspNetCore.Authorization.Authorize]
    public class CountersController : ControllerBase
    {
        private readonly ICounterSvc _counterSvc;
        public CountersController(ICounterSvc counterSvc)
        {
            _counterSvc = counterSvc;
        }

        // CNT-01
        [HttpGet]
        public IActionResult GetCounters([FromQuery] FilterCounterDto filter)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            return Ok(_counterSvc.GetCountersAsync(filter, unitId));
        }

        [HttpGet("{id:int}")]
        public IActionResult GetCounterById(int id)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            var counter = _counterSvc.GetCounterById(id, unitId);
            return counter == null
                ? NotFound(new { message = "Quầy không tồn tại trong đơn vị của tài khoản." })
                : Ok(counter);
        }

        // CNT-05
        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteCounter(int id, CancellationToken ct)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            try
            {
                await _counterSvc.DeleteCounterAsync(id, unitId, ct);
                return NoContent(); // 204
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
