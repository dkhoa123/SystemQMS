using Microsoft.EntityFrameworkCore;
using SystemQMS.Models;
using SystemQMS.Services.Interface;
using SystemQMS.ViewModels.PageResultDto;
using SystemQMS.ViewModels.Review;
using SystemQMS.ViewModels.ReviewDto;

namespace SystemQMS.Services
{
    public class ReviewSvc : IReviewSvc
    {
        private MyDbContext _context;
        public ReviewSvc(MyDbContext context)
        {
            _context = context;
        }

        public PageResultDto<ReviewDto> GetReviews(FilterReviewDto filter, int unitId)
        {
            var query = _context.Evaluations
                .Include(e => e.Counter)
                .Where(e => e.UnitId == unitId)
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
                rating = Math.Round(
                    (e.TimeMark + e.AttitudeMark + e.MaterialMark + e.SatisfedMark) / 4m,
                    2).ToString("0.##")
            }).ToList();

            return new PageResultDto<ReviewDto>
            {
                items = reviewDtos,
                page = filter.page,
                pageSize = filter.pageSize,
                total = totalPages
            };
        }

        public async Task SubmitReviewAsync(SubmitReviewRequest request, int unitId)
        {
            var ticketNumber = request.TicketNumber.Trim();
            var serviceDate = request.ServiceDate;
            var matchingTickets = await _context.Tickets
                .Include(t => t.Evaluations)
                .Where(t => t.UnitId == unitId
                    && t.TicketNumber == ticketNumber
                    && t.IssuanceTime.Date == serviceDate.ToDateTime(TimeOnly.MinValue).Date)
                .ToListAsync();

            if (matchingTickets.Count > 1)
                throw new InvalidOperationException("Multiple matching ticket numbers found; please provide the ticket ID to identify it accurately.");

            var ticket = matchingTickets.SingleOrDefault();

            if (ticket == null)
                throw new KeyNotFoundException("Ticket number not found for the selected service date.");

            if (ticket.Evaluations.Any())
                throw new InvalidOperationException("This ticket number has already been reviewed.");

            var counterIds = request.CounterIds.Distinct().ToList();
            if (counterIds.Count > 0 && !counterIds.Contains(ticket.CounterId))
                throw new InvalidOperationException("Selected counter does not match the ticket number.");

            var templateCode = await _context.UnitConfigs
                .Where(c => c.UnitId == unitId && c.ActiveReviewTemplateId != null)
                .Select(c => c.ActiveReviewTemplate!.Code)
                .FirstOrDefaultAsync() ?? string.Empty;

            var evaluation = new Evaluation
            {
                UnitId = unitId,
                SttId = ticket.SttId,
                ServiceId = ticket.ServiceId,
                CounterId = ticket.CounterId,
                TemplateId = templateCode,
                TimeMark = ToMark(request.Ratings.ProcessingTime),
                AttitudeMark = ToMark(request.Ratings.StaffAttitude),
                MaterialMark = ToMark(request.Ratings.Facilities),
                SatisfedMark = ToMark(request.Ratings.Satisfaction),
                Orther = string.Empty,
                GuestPhone = string.Empty,
                GuestName = string.Empty,
                EvaluationTime = DateTimeOffset.UtcNow
            };

            _context.Evaluations.Add(evaluation);
            await _context.SaveChangesAsync();
        }

        private static int ToMark(string value) => value.Trim().ToLowerInvariant() switch
        {
            "bad" => 1,
            "normal" => 2,
            "good" => 3,
            "verygood" => 4,
            _ => throw new InvalidOperationException("Invalid rating value.")
        };

        public async Task<ReviewTemplatePagedResult> GetAllAsync(
        int unitId,
        string? keyword,
        int page,
        int pageSize)
        {
            page = Math.Max(page, 1);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = _context.ReviewTemplates
                .AsNoTracking()
                .Where(x => x.UnitId == unitId && !x.IsDeleted);

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var search = keyword.Trim().ToLower();

                query = query.Where(x =>
                    x.Code.ToLower().Contains(search) ||
                    x.Name.ToLower().Contains(search) ||
                    x.Content.ToLower().Contains(search) ||
                    x.Questions.Any(q => q.Title.ToLower().Contains(search)));
            }

            var total = await query.CountAsync();

            var activeId = await _context.UnitConfigs
                .AsNoTracking()
                .Where(x => x.UnitId == unitId)
                .Select(x => x.ActiveReviewTemplateId)
                .FirstOrDefaultAsync();

            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new ReviewTemplateListDto
                {
                    Id = x.Id,
                    Code = x.Code,
                    Name = x.Name,
                    Content = x.Content,
                    QuestionCount = x.Questions.Count(),
                    CreatedAt = x.CreatedAt,
                    IsActive = activeId.HasValue && x.Id == activeId.Value,
                    Status = activeId.HasValue && x.Id == activeId.Value
                        ? "Đang sử dụng"
                        : "Ngừng sử dụng"
                })
                .ToListAsync();

            return new ReviewTemplatePagedResult
            {
                Page = page,
                PageSize = pageSize,
                Total = total,
                Items = items
            };
        }

        public async Task<ReviewTemplateDetailDto?> GetByIdAsync(
            int id,
            int unitId
            )
        {
            var template = await _context.ReviewTemplates
                .AsNoTracking()
                .Include(x => x.Questions)
                    .ThenInclude(q => q.Options)
                .FirstOrDefaultAsync(x =>
                    x.Id == id &&
                    x.UnitId == unitId &&
                    !x.IsDeleted);

            if (template == null)
                return null;

            var activeId = await GetActiveTemplateIdAsync(unitId);

            return MapDetail(template, activeId);
        }

        // =========================================================
        // GET ACTIVE TEMPLATE
        // =========================================================
        public async Task<ReviewTemplateDetailDto?> GetActiveAsync(
            int unitId
            )
        {
            var activeId = await GetActiveTemplateIdAsync(unitId);

            if (!activeId.HasValue)
                return null;

            return await GetByIdAsync(activeId.Value, unitId);
        }

        // =========================================================
        // CREATE
        // =========================================================
        public async Task<ReviewTemplateDetailDto> CreateAsync(
            SaveReviewTemplateRequest request,
            int unitId
            )
        {
            ValidateTemplateRequest(request);

            var code = request.Code.Trim();

            var codeExists = await _context.ReviewTemplates
                .AnyAsync(x =>
                    x.UnitId == unitId &&
                    x.Code == code);

            if (codeExists)
            {
                throw new InvalidOperationException(
                    $"Review template code '{code}' already exists.");
            }

            var template = new ReviewTemplate
            {
                Code = code,
                Name = request.Name.Trim(),
                Content = request.Content.Trim(),
                UnitId = unitId,
                CreatedAt = DateTimeOffset.UtcNow,
                IsDeleted = false,
                Questions = BuildQuestions(request.Questions)
            };

            _context.ReviewTemplates.Add(template);

            await _context.SaveChangesAsync();

            return MapDetail(template, await GetActiveTemplateIdAsync(unitId));
        }

        // =========================================================
        // UPDATE
        // =========================================================
        public async Task<ReviewTemplateDetailDto> UpdateAsync(
            int id,
            SaveReviewTemplateRequest request,
            int unitId
            )
        {
            ValidateTemplateRequest(request);

            var template = await _context.ReviewTemplates
                .Include(x => x.Questions)
                    .ThenInclude(q => q.Options)
                .FirstOrDefaultAsync(x =>
                    x.Id == id &&
                    x.UnitId == unitId &&
                    !x.IsDeleted);

            if (template == null)
                throw new KeyNotFoundException("Review template not found.");

            var newCode = request.Code.Trim();

            var codeExists = await _context.ReviewTemplates
                .AnyAsync(x =>
                    x.UnitId == unitId &&
                    x.Code == newCode &&
                    x.Id != id);

            if (codeExists)
            {
                throw new InvalidOperationException(
                    $"Review template code '{newCode}' already exists.");
            }

            template.Code = newCode;
            template.Name = request.Name.Trim();
            template.Content = request.Content.Trim();

            // Thay thế danh sách câu hỏi cũ bằng danh sách mới.
            // Các lựa chọn cũ sẽ bị xóa theo quan hệ cascade.
            _context.ReviewTemplateQuestions.RemoveRange(
                template.Questions);

            template.Questions = BuildQuestions(request.Questions);

            await _context.SaveChangesAsync();

            return MapDetail(template, await GetActiveTemplateIdAsync(unitId));
        }

        // =========================================================
        // DELETE ONE - SOFT DELETE
        // =========================================================
        public async Task DeleteAsync(int id, int unitId)
        {
            var template = await _context.ReviewTemplates
                .FirstOrDefaultAsync(x =>
                    x.Id == id &&
                    x.UnitId == unitId &&
                    !x.IsDeleted);

            if (template == null)
                throw new KeyNotFoundException("Review template not found.");

            template.IsDeleted = true;

            var unitConfig = await _context.UnitConfigs
                .FirstOrDefaultAsync(x => x.UnitId == unitId);
            if (unitConfig?.ActiveReviewTemplateId == id)
                unitConfig.ActiveReviewTemplateId = null;

            await _context.SaveChangesAsync();
        }

        public async Task DeleteManyAsync(List<int> ids, int unitId)
        {
            var uniqueIds = ids.Distinct().ToList();

            if (uniqueIds.Count == 0)
                throw new InvalidOperationException(
                    "Please select at least one review template.");

            var templates = await _context.ReviewTemplates
                .Where(x =>
                    uniqueIds.Contains(x.Id) &&
                    x.UnitId == unitId &&
                    !x.IsDeleted)
                .ToListAsync();

            if (templates.Count != uniqueIds.Count)
            {
                throw new KeyNotFoundException(
                    "One or more review templates do not exist.");
            }

            foreach (var template in templates)
            {
                template.IsDeleted = true;
            }

            var unitConfig = await _context.UnitConfigs
                .FirstOrDefaultAsync(x => x.UnitId == unitId);
            if (unitConfig?.ActiveReviewTemplateId is int activeId &&
                uniqueIds.Contains(activeId))
                unitConfig.ActiveReviewTemplateId = null;

            await _context.SaveChangesAsync();
        }

        // =========================================================
        // ACTIVATE TEMPLATE
        // =========================================================
        public async Task ActivateAsync(int id, int unitId)
        {
            var template = await _context.ReviewTemplates
                .FirstOrDefaultAsync(x =>
                    x.Id == id &&
                    x.UnitId == unitId &&
                    !x.IsDeleted);

            if (template == null)
                throw new KeyNotFoundException("Review template not found.");

            var unitConfig = await _context.UnitConfigs
                .FirstOrDefaultAsync(x => x.UnitId == unitId);
            if (unitConfig == null)
                throw new InvalidOperationException("Unit does not have a UnitConfig configured.");

            unitConfig.ActiveReviewTemplateId = id;

            await _context.SaveChangesAsync();
        }

        // =========================================================
        // HELPERS
        // =========================================================

        private async Task<int?> GetActiveTemplateIdAsync(int unitId)
        {
            return await _context.UnitConfigs
                .AsNoTracking()
                .Where(x => x.UnitId == unitId)
                .Select(x => x.ActiveReviewTemplateId)
                .FirstOrDefaultAsync();
        }

        private static ReviewTemplateDetailDto MapDetail(
            ReviewTemplate template,
            int? activeId)
        {
            var isActive = activeId.HasValue &&
                           activeId.Value == template.Id;

            return new ReviewTemplateDetailDto
            {
                Id = template.Id,
                Code = template.Code,
                Name = template.Name,
                Content = template.Content,
                QuestionCount = template.Questions.Count,
                CreatedAt = template.CreatedAt,
                IsActive = isActive,
                Status = isActive
                    ? "Đang sử dụng"
                    : "Ngừng sử dụng",

                Questions = template.Questions
                    .OrderBy(q => q.DisplayOrder)
                    .Select(q => new ReviewQuestionDto
                    {
                        Id = q.Id,
                        Title = q.Title,
                        Type = q.Type,
                        Required = q.Required,
                        AllowOther = q.AllowOther,
                        DisplayOrder = q.DisplayOrder,

                        Options = q.Options
                            .OrderBy(o => o.DisplayOrder)
                            .Select(o => new ReviewTemplateOptionDto
                            {
                                Id = o.Id,
                                Value = o.Value,
                                DisplayOrder = o.DisplayOrder
                            })
                            .ToList()
                    })
                    .ToList()
            };
        }

        private static List<ReviewTemplateQuestion> BuildQuestions(
            List<SaveReviewQuestionRequest> questions)
        {
            var result = new List<ReviewTemplateQuestion>();

            for (var i = 0; i < questions.Count; i++)
            {
                var request = questions[i];

                var type = request.Type.Trim().ToLowerInvariant();

                var question = new ReviewTemplateQuestion
                {
                    Title = request.Title.Trim(),
                    Type = type,
                    Required = request.Required,
                    AllowOther = type == "choice" && request.AllowOther,
                    DisplayOrder = i + 1
                };

                if (type == "choice")
                {
                    var values = request.Options
                        .Where(x => !string.IsNullOrWhiteSpace(x.Value))
                        .Select(x => x.Value.Trim())
                        .ToList();

                    question.Options = values
                        .Select((value, index) => new ReviewTemplateOption
                        {
                            Value = value,
                            DisplayOrder = index + 1
                        })
                        .ToList();
                }

                result.Add(question);
            }

            return result;
        }

        private static void ValidateTemplateRequest(
            SaveReviewTemplateRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Code))
                throw new InvalidOperationException("Please enter the review template code.");

            if (string.IsNullOrWhiteSpace(request.Name))
                throw new InvalidOperationException("Please enter the review template name.");

            if (string.IsNullOrWhiteSpace(request.Content))
                throw new InvalidOperationException("Please enter the review template content.");

            if (request.Questions == null || request.Questions.Count == 0)
                throw new InvalidOperationException("Template must contain at least one question.");

            foreach (var question in request.Questions)
            {
                if (string.IsNullOrWhiteSpace(question.Title))
                {
                    throw new InvalidOperationException(
                        "Please enter a title for all questions.");
                }

                var type = question.Type.Trim().ToLowerInvariant();

                if (type != "choice" && type != "text")
                {
                    throw new InvalidOperationException(
                        "Question type must be either choice or text.");
                }

                if (type == "choice")
                {
                    var optionCount = question.Options
                        .Count(x => !string.IsNullOrWhiteSpace(x.Value));

                    if (optionCount < 2)
                    {
                        throw new InvalidOperationException(
                            $"Question '{question.Title}' must have at least 2 options.");
                    }
                }
            }
        }
    }
}
