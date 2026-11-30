using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.Review;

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
    }
}
