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
    [Route("api/dsp")]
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
    [FromBody] PlayAudioRequestDto request)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            if (request == null || string.IsNullOrWhiteSpace(request.TicketNumber))
            {
                return BadRequest(new { message = "Thiếu tham số ticketNumber." });
            }

            int finalRepeat = Math.Clamp(request.RepeatCount ?? 1, 1, 3);

            var result = await _dspService.TriggerCallAudioAsync(
                unitId,
                counterId,
                request.TicketNumber.Trim(),
                finalRepeat);

            if (result == null)
            {
                return NotFound(new { message = "Không tìm thấy quầy tương ứng." });
            }

            return Ok(result);
        }
    }

}