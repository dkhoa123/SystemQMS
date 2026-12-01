using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
<<<<<<< HEAD
using SystemQMS.Models;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.Review;
using SystemQMS.ViewModels.ReviewDto;
=======
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.Review;
>>>>>>> 535b2316e27fc7c1349ca3908843b73a6d89b07f

namespace SystemQMS.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReviewController : ControllerBase
    {
        private IReviewSvc _reviewSvc;
        public ReviewController(IReviewSvc reviewSvc)
        {
            _reviewSvc = reviewSvc;
        }

        [HttpGet("GetReviews")]
        public IActionResult GetReviews([FromQuery] FilterReviewDto filter)
        {
            var result = _reviewSvc.GetReviews(filter);
            return Ok(result);
        }
<<<<<<< HEAD

        [HttpGet]
        public async Task<ActionResult<ReviewTemplatePagedResult>> GetAll(
        [FromQuery] string? keyword,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
        {
            //if (!TryGetUnitId(out var unitId))
            //    return BadRequest(new { message = "Không xác định được UnitId." });

            var result = await _reviewSvc.GetAllAsync(
                //unitId,
                keyword,
                page,
                pageSize);

            return Ok(result);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ReviewTemplateDetailDto>> GetById(int id)
        {
            //if (!TryGetUnitId(out var unitId))
            //    return BadRequest(new { message = "Không xác định được UnitId." });

            var result = await _reviewSvc.GetByIdAsync(id
                //unitId
                );

            if (result == null)
                return NotFound(new { message = "Không tìm thấy mẫu đánh giá." });

            return Ok(result);
        }


        [HttpGet("active")]
        public async Task<ActionResult<ReviewTemplateDetailDto>> GetActive()
        {
            //if (!TryGetUnitId(out var unitId))
            //    return BadRequest(new { message = "Không xác định được UnitId." });

            var result = await _reviewSvc.GetActiveAsync(
                //unitId
                );

            if (result == null)
                return NotFound(new { message = "Đơn vị chưa kích hoạt mẫu đánh giá." });

            return Ok(result);
        }

        [HttpPost]
        public async Task<ActionResult<ReviewTemplateDetailDto>> Create(
            [FromBody] SaveReviewTemplateRequest request)
        {
            //if (!TryGetUnitId(out var unitId))
            //    return BadRequest(new { message = "Không xác định được UnitId." });

            try
            {
                var result = await _reviewSvc.CreateAsync(request
                    //unitId
                    );

                return CreatedAtAction(
                    nameof(GetById),
                    new { id = result.Id },
                    result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<ReviewTemplateDetailDto>> Update(
            int id,
            [FromBody] SaveReviewTemplateRequest request)
        {
            //if (!TryGetUnitId(out var unitId))
            //    return BadRequest(new { message = "Không xác định được UnitId." });

            try
            {
                var result = await _reviewSvc.UpdateAsync(id, request
                    //unitId
                    );

                return Ok(result);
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

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            //if (!TryGetUnitId(out var unitId))
            //    return BadRequest(new { message = "Không xác định được UnitId." });

            try
            {
                await _reviewSvc.DeleteAsync(id
                    //unitId
                    );

                return Ok(new { message = "Xóa mẫu đánh giá thành công." });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpPost("delete-many")]
        public async Task<IActionResult> DeleteMany(
            [FromBody] DeleteManyReviewTemplatesRequest request)
        {
            //if (!TryGetUnitId(out var unitId))
            //    return BadRequest(new { message = "Không xác định được UnitId." });

            try
            {
                await _reviewSvc.DeleteManyAsync(request.Ids
                    //unitId
                    );

                return Ok(new { message = "Xóa các mẫu đánh giá thành công." });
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

        [HttpPut("{id:int}/activate")]
        public async Task<IActionResult> Activate(int id)
        {
            //if (!TryGetUnitId(out var unitId))
            //    return BadRequest(new { message = "Không xác định được UnitId." });

            try
            {
                await _reviewSvc.ActivateAsync(id
                    //,unitId
                    );

                return Ok(new { message = "Kích hoạt mẫu đánh giá thành công." });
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

        private bool TryGetUnitId(out int unitId)
        {
            var unitIdClaim =
                User.FindFirst("unitId")?.Value ??
                User.FindFirst("UnitId")?.Value;

            return int.TryParse(unitIdClaim, out unitId);
        }
=======
>>>>>>> 535b2316e27fc7c1349ca3908843b73a6d89b07f
    }
}
