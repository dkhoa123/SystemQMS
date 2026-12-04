using Microsoft.AspNetCore.Mvc;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.QueueDto;

namespace SystemQMS.Controllers
{
    [Route("api/Counters/{counterId}/queue")]
    [ApiController]
    [Microsoft.AspNetCore.Authorization.Authorize]
    public class QueueController : ControllerBase
    {
        private readonly IQueueSvc _queueSvc;

        public QueueController(IQueueSvc queueSvc)
        {
            _queueSvc = queueSvc;
        }

        [HttpGet("tickets")]
        public IActionResult GetTickets(int counterId, int unitId)
        {
            try
            {
                return Ok(_queueSvc.GetStatesCounter(counterId, unitId));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpGet("tickets/filter")]
        public IActionResult GetFilteredTickets(int counterId, int unitId, [FromQuery] FilterQueueDto filter)
        {
            try
            {
                return Ok(_queueSvc.GetCounterTickets(filter, unitId, counterId));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpGet("history")]
        public IActionResult GetHistory(int counterId)
        {
            try
            {
                return Ok(_queueSvc.GetCounterHistory(counterId));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpPost("call")]
        public IActionResult Call(int counterId, int unitId, [FromBody] CallRequest req)
        {
            try
            {
                // Frontend gửi sttId thì gọi đúng số đó
                if (!string.IsNullOrWhiteSpace(req.SttId))
                    return Ok(_queueSvc.CallTicket(counterId, req.SttId, unitId));

                // Không có sttId thì gọi N số kế tiếp (tối đa 6)
                var count = Math.Clamp(req.Count, 1, 6);
                return Ok(_queueSvc.CallNext(counterId, count, unitId));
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
