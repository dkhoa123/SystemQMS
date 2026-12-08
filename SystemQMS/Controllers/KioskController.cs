using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Text.RegularExpressions;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.DevicesDto;
using SystemQMS.ViewModels.KioskDto;

namespace SystemQMS.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class KioskController : ControllerBase
    {
        private readonly IKioskSvc _kioskSvc;
        private readonly IDevSvc _devService;
        public KioskController(IKioskSvc kioskSvc, IDevSvc devService)
        {
            _kioskSvc = kioskSvc;
            _devService = devService;
        }

        [HttpPost("login-code")]
        public async Task<IActionResult> GenerateLoginCode([FromBody] KioskLoginCodeRequest request)
        {
            try
            {
                var code = await _devService.GenerateKioskLoginCode(request.DeviceId);
                return Ok(new
                {
                    code,
                    expiresIn = 60,
                    qrValue = $"qms-kiosk://login?deviceId={Uri.EscapeDataString(request.DeviceId)}&code={code}"
                });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("login-status")]
        public async Task<IActionResult> GetLoginStatus([FromQuery] DeviceLoginDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.deviceId) || !Regex.IsMatch(dto.code ?? "", @"^\d{6}$"))
                return BadRequest(new { message = "Mã thiết bị hoặc mã đăng nhập không hợp lệ." });

            try
            {
                var device = await _devService.LoginCode(dto);
                var status = await _devService.GetKioskLoginStatus(dto.deviceId, dto.code);
                return Ok(new { confirmed = status.Confirmed, expired = status.Expired });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("{kioskDeviceId}")]
        public IActionResult GetServiceKiosks(string kioskDeviceId)
        {
            try
            {
                var serviceKiosks = _kioskSvc.GetServiceKiosks(kioskDeviceId);
                return Ok(serviceKiosks);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpGet("display-config/{kioskDeviceId}")]
        public async Task<IActionResult> GetDisplayConfig(string kioskDeviceId)
        {
            try
            {
                return Ok(await _kioskSvc.GetDisplayConfigAsync(kioskDeviceId));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpPost("ticket/{serviceId}")]
        public async Task<IActionResult> GetTicket(int serviceId, [FromQuery] string kioskDeviceId)
        {
            try
            {

                var ticket = await _kioskSvc.CreateTicketAsync(serviceId, kioskDeviceId);
                return Ok(ticket);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("counters/{kioskDeviceId}")]
        public async Task<IActionResult> GetKioskCounters(string kioskDeviceId)
        {
            try
            {
                return Ok(await _kioskSvc.GetCounterOptionsAsync(kioskDeviceId));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpPost("rating")]
        public async Task<IActionResult> SubmitRating([FromBody] KioskRatingRequest request)
        {
            try
            {
                await _kioskSvc.SubmitRatingAsync(request);
                return Ok(new { message = "Gửi đánh giá thành công." });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("report-device-status")]
        public IActionResult ReportDeviceStatus(string kioskDeviceId, string status)
        {
            var result = _kioskSvc.ReportDeviceStatus(kioskDeviceId, status);
            return Ok(result);
        }
    }
}
