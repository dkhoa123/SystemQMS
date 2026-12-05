using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SystemQMS.Extensions;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.CountersDto;

namespace SystemQMS.Controllers
{
    [ApiController]
    [Route("api/counters/{id:int}/tickets")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class CounterTicketController : ControllerBase
    {
        private readonly ICounterTicketSvc _ticketSvc;

        public CounterTicketController(ICounterTicketSvc ticketSvc)
        {
            _ticketSvc = ticketSvc;
        }

        [HttpPost("{sttId}/complete")]
        public async Task<IActionResult> Complete(int id, string sttId, [FromQuery] int userId)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            var result = await _ticketSvc.CompleteTicketAsync(id, sttId, userId, unitId);
            if (!result.Success) return BadRequest(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpPost("{sttId}/skip")]
        public async Task<IActionResult> Skip(int id, string sttId, [FromQuery] int userId, [FromBody] SkipTicketRequestDto? dto)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            var result = await _ticketSvc.SkipTicketAsync(id, sttId, userId, dto, unitId);
            if (!result.Success) return BadRequest(new { message = result.Message });
            return Ok(result.Data);
        }
    }
}
