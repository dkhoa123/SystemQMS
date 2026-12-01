

using SystemQMS.ViewModels.PageResultDto;
using SystemQMS.ViewModels.Review;
using SystemQMS.ViewModels.ReviewDto;

namespace SystemQMS.Services.Interface
{
    public interface IReviewSvc
    {

        public PageResultDto<ReviewDto> GetReviews(FilterReviewDto filter);
        Task<ReviewTemplatePagedResult> GetAllAsync(
        //int unitId,
        string? keyword,
        int page,
        int pageSize);

        Task<ReviewTemplateDetailDto?> GetByIdAsync(
            int id
            //,int unitId
            );

        Task<ReviewTemplateDetailDto?> GetActiveAsync(
            //int unitId
            );

        Task<ReviewTemplateDetailDto> CreateAsync(
            SaveReviewTemplateRequest request
            //int unitId
            );

        Task<ReviewTemplateDetailDto> UpdateAsync(
            int id,
            SaveReviewTemplateRequest request
            //int unitId
            );

        Task DeleteAsync(int id 
            //int unitId
            );

        Task DeleteManyAsync(List<int> ids
            //, int unitId
            );

        Task ActivateAsync(int id
            //, int unitId
            );
    }
}
