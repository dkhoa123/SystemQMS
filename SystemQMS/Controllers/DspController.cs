using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SystemQMS.Extensions;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.AudioDto;
using SystemQMS.ViewModels.DspDto;

namespace SystemQMS.System.Controllers
{
    [ApiController]
    [Route("api/v1/dsp")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class DspController : ControllerBase
    {
        private readonly IDspSvc _dspService;

        public DspController(IDspSvc dspService)
        {
            _dspService = dspService;
        }

        [HttpGet("counters/{counterId:int}/multi-call")]
        public async Task<ActionResult<CounterMultiCallDisplayResponseDto>> GetCounterMultiCallDisplay(
            int counterId,
            [FromQuery] int waitingLimit = 9)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            var result = await _dspService.GetCounterMultiCallDisplayAsync(unitId, counterId, waitingLimit);
            if (result == null) return NotFound();
            return Ok(result);
        }
        [HttpPost("counters/{counterId:int}/play-audio")]
        public async Task<ActionResult<AudioCallEventDto>> PlayCallAudio(
    int counterId,
    [FromQuery] string? sttId,
    [FromQuery] string? ticketNumber,
    [FromQuery] int? repeatCount,
    [FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] PlayAudioRequestDto? body)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            var resolvedIdentifier = sttId
                ?? body?.SttId
                ?? ticketNumber
                ?? body?.TicketNumber;

            if (string.IsNullOrWhiteSpace(resolvedIdentifier))
            {
                return BadRequest(new { message = "Thiếu tham số sttId hoặc ticketNumber." });
            }

            int finalRepeat = repeatCount ?? body?.RepeatCount ?? 1;
            finalRepeat = Math.Clamp(finalRepeat, 1, 3);

            var result = await _dspService.TriggerCallAudioAsync(
                unitId,
                counterId,
                resolvedIdentifier,
                finalRepeat);

            if (result == null)
            {
                return NotFound(new { message = "Không tìm thấy quầy hoặc thông tin vé tương ứng với sttId." });
            }

            return Ok(result);
        }
    }

}