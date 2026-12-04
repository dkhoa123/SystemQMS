using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net.WebSockets;
using SystemQMS.Models;
using ClosedXML;
using System.IO;
using ClosedXML.Excel;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.TicketDto;
namespace SystemQMS.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Microsoft.AspNetCore.Authorization.Authorize]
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
            var statistics = _sticker.GetStatistics();
            return Ok(statistics);
        }

        [HttpGet("tickets")]
        public IActionResult GetTickets([FromQuery] FilterTicketDto filter)
        {
            var tickets = _sticker.GetTickets(filter);

            return Ok(tickets);
        }

        [HttpGet("rules")]
        public async Task<IActionResult> GetRules()
        {
            var unitId = 1;

            if (unitId == null)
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
            var unitId = 1;

            if (unitId == null)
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
                        message = "Đơn vị chưa có quy tắc cấp số."
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "Cập nhật dải số thành công."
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
    [FromBody] IssueTicketRequest request)
        {
            var unitId = 1;
            var userId = 1;

            if (unitId == null || userId == null)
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
                    message = "Cấp số thành công.",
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
