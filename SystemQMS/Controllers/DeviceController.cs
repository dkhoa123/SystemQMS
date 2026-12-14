using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SystemQMS.Extensions;
using SystemQMS.Models;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.DevicesDto;

namespace SystemQMS.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class DeviceController : ControllerBase
    {
        private IDevSvc _devService;
        public DeviceController(IDevSvc devService)
        {
            _devService = devService;
        }

        [HttpPost("create")]
        public IActionResult CreateDevice([FromBody] CreateDeviceDto device)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            try
            {
                _devService.createDevice(device, unitId);
                return Ok(device);
            }
            catch (Exception ex)
            {
                var innerMessage = ex.InnerException != null ? ex.InnerException.Message : "";
                throw new Exception($"Error creating device: {ex.Message}. Chi tiết lỗi (Inner): {innerMessage}");
            }
        }
        [HttpPut("updateStatus/{deviceId}")]
        public IActionResult UpdateDeviceStatus(string deviceId)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            try
            {
                _devService.updateDeviceStatus(deviceId, unitId);
                return Ok();
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
        [HttpPut("update/{deviceId}")]
        public IActionResult UpdateDevice(int deviceId, [FromBody] UpdateDeviceDto device)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            try
            {
                _devService.updateDevice(deviceId, device, unitId);
                return Ok(device);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("get/{deviceId}")]
        public IActionResult GetDevice(int deviceId)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            try
            {
                var device = _devService.GetDevices(deviceId, unitId);
                return Ok(device);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("getAll")]
        public IActionResult GetAllDevices([FromQuery] FilterDeviceDto filterDevice)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            try
            {
                var devices = _devService.GetAllDevices(filterDevice, unitId);
                return Ok(devices);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // Bước 1: Nhân viên mở Kiosk, đăng nhập tài khoản + mã thiết bị -> gửi OTP qua Email
        [HttpPost("request-login")]
        [AllowAnonymous]
        public async Task<IActionResult> RequestLogin([FromBody] DeviceRequestLoginDto dto)
        {
            try
            {
                var result = await _devService.RequestDeviceLoginAsync(dto);
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

     

        [HttpPost("generate-code/{deviceId}")]
        public async Task<IActionResult> GenerateCode(string deviceId)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            if (!User.TryGetUserId(out var userId))
                return Unauthorized(new { message = "Không tìm thấy UserId trong token." });

            try
            {
                var result = await _devService.GenerateLoginCode(deviceId, unitId, userId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // CMS nhập mã để đăng nhập thiết bị
        [HttpPost("login")]
        [Microsoft.AspNetCore.Authorization.AllowAnonymous]
        public async Task<IActionResult> Login(DeviceLoginDto dto)
        {
            try
            {
                var result = await _devService.LoginCode(dto);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }


        [HttpDelete("delete")]
        public IActionResult DeleteDevice([FromBody] DeleteDeviceDto devices)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            try
            {
                var result = _devService.DeleteDevice(devices, unitId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("update-volume")]
        public IActionResult UpdateVolumeDevices([FromBody] UpdateVolumnDeviceDto updateVolumnDeviceDto)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            try
            {
                var result = _devService.UpdateVolumeDevices(updateVolumnDeviceDto, unitId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("logout/{deviceId}")]
        [AllowAnonymous]
        public IActionResult LogoutDevice(string deviceId)
        {
            try
            {
                _devService.Logout(deviceId);
                return Ok(new { message = "Logout successful." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
