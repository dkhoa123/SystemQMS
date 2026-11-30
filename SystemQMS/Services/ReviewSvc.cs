using Microsoft.EntityFrameworkCore;
using SystemQMS.Models;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.PageResultDto;
using SystemQMS.ViewModels.Review;

namespace SystemQMS.Services
{
    public class ReviewSvc : IReviewSvc
    {
        private MyDbContext _context;
        public ReviewSvc(MyDbContext context)
        {
            _context = context;
        }

        public PageResultDto<ReviewDto> GetReviews(FilterReviewDto filter)
        {
            var query = _context.Evaluations
                .Include(e => e.Counter)
                .AsQueryable();

            if (!string.IsNullOrEmpty(filter.code))
            {
                query = query.Where(e => e.TemplateId == filter.code);
            }

            if (!string.IsNullOrEmpty(filter.counter))
            {
                query = query.Where(e => e.Counter.CounterName == filter.counter);
            }

            if (!string.IsNullOrEmpty(filter.startDate))
            {
                query = query.Where(e => e.EvaluationTime >= DateTime.Parse(filter.startDate));
            }

            if (!string.IsNullOrEmpty(filter.endDate))
            {
                query = query.Where(e => e.EvaluationTime <= DateTime.Parse(filter.endDate));
            }

            // Đếm tổng số bản ghi sau khi lọc
            int totalRecords = query.Count();

            int page = Math.Max(1, filter.page); // Đảm bảo trang tối thiểu là 1
            int pageSize = Math.Max(1, filter.pageSize); // Đảm bảo kích thước trang tối thiểu là 1

            // Tính tổng số trang
            int totalPages = (int)Math.Ceiling(
                (double)totalRecords / filter.pageSize
            );

            var data = query
                .OrderByDescending(e => e.EvaluationTime)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();
            var reviewDtos = data.Select(e => new ReviewDto
            {
                Id = e.Id,
                code = e.TemplateId,
                counter = e.Counter.CounterName,
                reviewTime = e.EvaluationTime.ToString("yyyy-MM-dd HH:mm:ss"),
                content = e.Orther,
                status = "Đã đánh giá",
                rating = 5.ToString()
            }).ToList();

            return new PageResultDto<ReviewDto>
            {
                items = reviewDtos,
                page = filter.page,
                pageSize = filter.pageSize,
                total = totalPages
            };
        }
    }
}
