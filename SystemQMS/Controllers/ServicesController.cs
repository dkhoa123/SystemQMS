using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SystemQMS.Extensions;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.ServiceDto;

namespace SystemQMS.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class ServicesController : ControllerBase
    {
        private readonly IServiceSvc _serviceSvc;

        public ServicesController(IServiceSvc serviceSvc)
        {
            _serviceSvc = serviceSvc;
        }


        // SVC-01: Danh sách dịch vụ (Lọc theo quầy xử lý, trạng thái, tìm mã/tên)

        [HttpGet("getAllServices")]
        public async Task<IActionResult> GetServices([FromQuery] FilterServiceDto filter)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            var result = await _serviceSvc.GetAllServicesAsync(filter, unitId);
            return Ok(result);
        }


        // SVC-05: Xem chi tiết dịch vụ (Bao gồm quầy xử lý và danh sách STT đã cấp)

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetServiceById(int id){
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            var result = await _serviceSvc.GetServiceByIdAsync(id, unitId);
            if (result == null)
            {
                return NotFound(new { message = $"Không tìm thấy dịch vụ có ID = {id}" });
            }
            return Ok(result);
        }

        [HttpGet("{id:int}/history")]
        public async Task<IActionResult> GetServiceHistory(int id, [FromQuery] FilterServiceDto filter)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            var result = await _serviceSvc.GetServiceByIdAsync(id, filter, unitId);
            return Ok(result);
        }


        // SVC-02 & SVC-03: Thêm mới dịch vụ, thiết lập chế độ chia quầy & thời gian xử lý

        [HttpPost("create")]
        public async Task<IActionResult> CreateService([FromBody] CreateServiceDto dto)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            var result = await _serviceSvc.CreateServiceAsync(unitId, dto);

            return Ok(result);
        }


        // SVC-04: Cập nhật dịch vụ (Sửa toàn bộ trừ mã dịch vụ serviceId)

        [HttpPut("{id:int}/edit")]
        public async Task<IActionResult> UpdateService(int id,[FromBody] UpdateServiceDto dto)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            var result = await _serviceSvc.UpdateServiceAsync(id, dto, unitId);
            return Ok(result);
        }


        // SVC-06: Xóa dịch vụ (Kiểm tra ràng buộc STT trước khi xóa)
        [HttpDelete("delete")]
        public async Task<IActionResult> DeleteService([FromBody] DeleteServiceDto dto)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            var result = await _serviceSvc.DeleteServiceAsync(dto, unitId);
            if (!result.Success)
            {
                return BadRequest(new { message = result.Message });
            }

            return Ok(new { message = result.Message });
        }
    }
}
