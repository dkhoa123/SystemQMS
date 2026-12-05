using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using SystemQMS.Extensions;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.AudioDto;

[ApiController]
[Route("alta-api/api/configs/display")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class DisplayConfigController : ControllerBase
{
    private readonly IConfigSvc _configService;

    public DisplayConfigController(IConfigSvc configService)
    {
        _configService = configService;
    }

    [HttpGet]
    public async Task<IActionResult> GetDisplayConfig()
    {
        if (!User.TryGetUnitId(out var unitId))
            return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

        var config = await _configService.GetDisplayConfigAsync(unitId);
        if (config == null) return NotFound("Chưa có cấu hình cho đơn vị này.");
        return Ok(config);
    }

    [HttpPut]
    public async Task<IActionResult> UpdateDisplayConfig([FromForm] DisplayConfigUpdateDto dto)
    {
        if (!User.TryGetUnitId(out var unitId))
            return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

        var updatedConfig = await _configService.UpdateDisplayConfigAsync(unitId, dto);
        return Ok(new { message = "Cập nhật thành công", data = updatedConfig });
    }

    [HttpDelete("{fieldName}")]
    public async Task<IActionResult> ResetDisplayField(string fieldName)
    {
        if (!User.TryGetUnitId(out var unitId))
            return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

        await _configService.ResetDisplayFieldAsync(unitId, fieldName);
        return Ok(new { message = $"Đã reset trường {fieldName} về mặc định." });
    }



    [ApiController]
    [Route("api/v1/configs/audio")]
    [Microsoft.AspNetCore.Authorization.Authorize]
    public class AudioConfigController : ControllerBase
    {
        private readonly IConfigSvc _configService;
        private readonly IAudioMappingSvc _audioService;

        public AudioConfigController(IConfigSvc configService, IAudioMappingSvc audioService)
        {
            _configService = configService;
            _audioService = audioService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAudioConfig()
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            var config = await _configService.GetAudioConfigAsync(unitId);
            return Ok(config);
        }

        [HttpPut]
        public async Task<IActionResult> UpdateAudioConfig([FromBody] AudioConfigUpdateDto dto)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            try
            {
                await _configService.UpdateAudioConfigAsync(unitId, dto);
                return Ok(new { message = "Cập nhật cấu hình audio thành công" });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("preview")]
        public IActionResult PreviewAudio([FromBody] AudioPreviewDto request)
        {
            var audioUrls = _audioService.BuildAudioSequence(
                request.SampleTicketNumber,
                request.SampleCounterName,
                request.TemplateId);

            return Ok(new
            {
                playSequence = audioUrls,
                readingSpeed = request.ReadingSpeed
            });
        }

        [HttpGet("AudioTemplates")]
        public IActionResult GetAudioTemplates()
        {
            var templates = new List<AudioTemplateDto>
        {
            new AudioTemplateDto
            {
                Id = 1,
                Name = "Đọc đầy đủ",
                Description = "Xin mời số thứ tự [...] đến quầy [...]"
            },
            new AudioTemplateDto
            {
                Id = 2,
                Name = "Đọc ngắn gọn",
                Description = "[...] đến quầy [...]"
            },
            new AudioTemplateDto
            {
                Id = 3,
                Name = "Chỉ đọc số thứ tự",
                Description = "Xin mời số thứ tự [...]"
            }
        };

            return Ok(templates);
        }
    }
}
