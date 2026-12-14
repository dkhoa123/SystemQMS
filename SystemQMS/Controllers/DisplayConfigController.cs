using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SystemQMS.Extensions;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.AudioDto;

namespace SystemQMS.Controllers
{
    [ApiController]
    [Route("api/configs/display")]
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
                return Unauthorized(new { message = "UnitId not found in token." });

            var config = await _configService.GetDisplayConfigAsync(unitId);
            if (config == null) return NotFound("Configuration not found for this unit.");
            return Ok(config);
        }

        [HttpPut]
        public async Task<IActionResult> UpdateDisplayConfig([FromForm] DisplayConfigUpdateDto dto)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "UnitId not found in token." });

            var updatedConfig = await _configService.UpdateDisplayConfigAsync(unitId, dto);
            return Ok(new { message = "Updated successfully.", data = updatedConfig });
        }

        [HttpDelete("{fieldName}")]
        public async Task<IActionResult> ResetDisplayField(string fieldName)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "UnitId not found in token." });

            await _configService.ResetDisplayFieldAsync(unitId, fieldName);
            return Ok(new { message = $"Field {fieldName} has been reset to default." });
        }
    }
}
