using System.ComponentModel.DataAnnotations;

namespace SystemQMS.ViewModels.ReviewDto
{
    public class SaveReviewTemplateRequest
    {
        [Required]
        [MaxLength(100)]
        public string Code { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string Content { get; set; } = string.Empty;

        [Required]
        [MinLength(1)]
        public List<SaveReviewQuestionRequest> Questions { get; set; } = new();
    }

    public class SaveReviewQuestionRequest
    {
        [Required]
        [MaxLength(500)]
        public string Title { get; set; } = string.Empty;

        // choice hoặc text
        [Required]
        public string Type { get; set; } = "choice";

        public bool Required { get; set; }

        public bool AllowOther { get; set; }

        public List<SaveReviewOptionRequest> Options { get; set; } = new();
    }

    public class SaveReviewOptionRequest
    {
        [Required]
        [MaxLength(255)]
        public string Value { get; set; } = string.Empty;
    }

    public class ReviewTemplateOptionDto
    {
        public int Id { get; set; }

        public string Value { get; set; } = string.Empty;

        public int DisplayOrder { get; set; }
    }

    public class ReviewQuestionDto
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Type { get; set; } = string.Empty;

        public bool Required { get; set; }

        public bool AllowOther { get; set; }

        public int DisplayOrder { get; set; }

        public List<ReviewTemplateOptionDto> Options { get; set; } = new();
    }

    public class ReviewTemplateListDto
    {
        public int Id { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Content { get; set; } = string.Empty;

        public int QuestionCount { get; set; }

        public string Status { get; set; } = "Ngừng sử dụng";

        public bool IsActive { get; set; }

        public DateTimeOffset CreatedAt { get; set; }
    }

    public class ReviewTemplateDetailDto : ReviewTemplateListDto
    {
        public List<ReviewQuestionDto> Questions { get; set; } = new();
    }

    public class ReviewTemplatePagedResult
    {
        public int Page { get; set; }

        public int PageSize { get; set; }

        public int Total { get; set; }

        public List<ReviewTemplateListDto> Items { get; set; } = new();
    }

    public class DeleteManyReviewTemplatesRequest
    {
        [Required]
        [MinLength(1)]
        public List<int> Ids { get; set; } = new();
    }
}
