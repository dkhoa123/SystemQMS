using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using SystemQMS.Models;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.TicketRuleDto;
using SystemQMS.Extensions;

namespace SystemQMS.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Microsoft.AspNetCore.Authorization.Authorize]
    public class NumberFomularController : ControllerBase
    {
        private INumberFomularSvc _number;
        public NumberFomularController(INumberFomularSvc number)
        {
            _number = number;
        }

        [HttpGet("ticket-rules/get")]
        public async Task<IActionResult> GetRules()
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            var result = await _number.GetRulesAsync(unitId);

            return Ok( result);
        }

        [HttpPut("ticket-rules/update")]
        public async Task<IActionResult> UpdateRules(
            [FromBody] UpdateTicketRulesRequestDto request)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "Không tìm thấy UnitId trong token." });

            try
            {
                var result = await _number.UpdateRulesAsync(
                    unitId,
                    request
                );

                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }
    }
}
