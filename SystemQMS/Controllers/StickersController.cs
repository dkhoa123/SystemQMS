using ClosedXML;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IO;
using System.Net.WebSockets;
using SystemQMS.Extensions;
using SystemQMS.Models;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.TicketDto;
namespace SystemQMS.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class StickersController : ControllerBase
    {
        private IStickerSvc _sticker;
        public StickersController(IStickerSvc sticker)
        {
            _sticker = sticker;
        }

        [HttpGet("statistics")]
        public IActionResult GetStatistics()
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "UnitId not found in token." });
            var statistics = _sticker.GetStatistics(unitId);
            return Ok(statistics);
        }

        [HttpGet("tickets")]
        public IActionResult GetTickets([FromQuery] FilterTicketDto filter)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized(new { message = "UnitId not found in token." });
            var tickets = _sticker.GetTickets(filter, unitId);

            return Ok(tickets);
        }

        [HttpGet("rules")]
        public async Task<IActionResult> GetRules()
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized();

            try
            {
                var result = await _sticker
                    .GetRulesAsync(unitId);

                return Ok(new
                {
                    success = true,
                    data = result
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        [HttpPut("rules/range")]
        public async Task<IActionResult> UpdateRange(
    [FromBody] UpdateTicketRangeDto dto)
        {
            if (!User.TryGetUnitId(out var unitId))
                return Unauthorized();

            try
            {
                var result = await _sticker
                    .UpdateRangeAsync(unitId, dto);

                if (!result)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "This unit has no ticket numbering rules configured."
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "Ticket number range updated successfully."
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        [HttpPost("create/tickets")]
        public async Task<IActionResult> IssueTicket(
        [FromBody] IssueTicketRequest request
        //,[FromQuery] int unitId,
        //[FromQuery] int userId
        )
        {
            if (!User.TryGetUnitId(out var unitId) || !User.TryGetUserId(out var userId))
                return Unauthorized();

            try
            {
                var result = await _sticker
                    .IssueTicketAsync(
                        unitId,
                        userId,
                        request
                    );

                return Ok(new
                {
                    success = true,
                    message = "Ticket issued successfully.",
                    data = result
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }
    }
}
