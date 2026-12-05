using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SystemQMS.Extensions;
using SystemQMS.Models;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.UserDto;

namespace SystemQMS.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class UserController : ControllerBase
    {
        private readonly IUserSvc _userSvc;
        public UserController(IUserSvc userSvc)
        {
            _userSvc = userSvc;
        }
        // Thêm endpoint cho quản lý tài khoản 

        [HttpGet("/api/v1/users")]
        public async Task<IActionResult> GetPagedUsers([FromQuery] UserQueryDto query)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            var result = await _userSvc.GetPagedUsersAsync(query, unitId);
            return Ok(result);
        }

        [HttpGet("/api/v1/users/{id:int}")]
        public async Task<IActionResult> GetUserDetail(int id)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            try
            {
                var result = await _userSvc.GetUserDetailAsync(id, unitId);
                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpPost("/api/v1/users")]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserDto dto)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            try
            {
                var created = await _userSvc.CreateUserAsync(dto, unitId);
                return Ok(created);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("/api/v1/users/{id:int}")]
        public async Task<IActionResult> UpdateUserAccount(int id, [FromBody] UpdateUserDto dto)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            try
            {
                var updated = await _userSvc.UpdateUserAccountAsync(id, dto, unitId);
                return Ok(updated);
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

        [HttpPut("/api/v1/users/{id:int}/password")]
        public async Task<IActionResult> ChangePassword(int id, [FromBody] ChangeUserPasswordDto dto)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            try
            {
                await _userSvc.ChangePasswordAsync(id, dto, unitId);
                return Ok(new { message = "Đổi mật khẩu thành công." });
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

        [HttpDelete("/api/v1/users")]
        public async Task<IActionResult> DeleteUsers([FromBody] List<int> ids)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            try
            {
                await _userSvc.DeleteUsersAsync(ids, unitId);
                return Ok(new { message = "Xóa tài khoản thành công." });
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

    }
}
