

using SystemQMS.ViewModels.PageResultDto;
using SystemQMS.ViewModels.Review;

namespace SystemQMS.Services.Interface
{
    public interface IReviewSvc
    {
        public PageResultDto<ReviewDto> GetReviews(FilterReviewDto filter);
    }
}
