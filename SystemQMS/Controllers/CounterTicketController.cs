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

        [HttpPost("call-next")]
        public async Task<IActionResult> CallNext(int id, [FromQuery] int? userId)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            if (!TryResolveUserId(userId, out var resolvedUserId))
                return Unauthorized(new { message = "Không tìm thấy UserId." });

            var result = await _ticketSvc.CallNextTicketAsync(id, resolvedUserId, unitId);
            if (!result.Success) return BadRequest(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpPost("call-multiple")]
        public async Task<IActionResult> CallMultiple(int id, [FromQuery] int? userId)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            if (!TryResolveUserId(userId, out var resolvedUserId))
                return Unauthorized(new { message = "Không tìm thấy UserId." });

            var result = await _ticketSvc.CallMultipleTicketsAsync(id, resolvedUserId, unitId);
            if (!result.Success) return BadRequest(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpPost("{sttId}/recall")]
        public async Task<IActionResult> Recall(int id, string sttId, [FromQuery] int? userId)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            if (!TryResolveUserId(userId, out var resolvedUserId))
                return Unauthorized(new { message = "Không tìm thấy UserId." });

            var result = await _ticketSvc.RecallTicketAsync(id, sttId, resolvedUserId, unitId);
            if (!result.Success) return BadRequest(new { message = result.Message });
            return Ok(result.Data);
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

        private bool TryResolveUserId(int? queryUserId, out int userId)
        {
            if (queryUserId.HasValue && queryUserId.Value > 0)
            {
                userId = queryUserId.Value;
                return true;
            }

            return User.TryGetUserId(out userId);
        }
    }
}
