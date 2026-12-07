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
        
    }
}
