using System.ComponentModel.DataAnnotations;

namespace SystemQMS.ViewModels.ReviewDto
{
    public class SubmitReviewRequest
    {
        [Required, MaxLength(100)]
        public string TicketNumber { get; set; } = string.Empty;

        [Required]
        public DateOnly ServiceDate { get; set; }

        public List<int> CounterIds { get; set; } = new();

        [Required]
        public ReviewRatingsRequest Ratings { get; set; } = new();
    }

    public class ReviewRatingsRequest
    {
        [Required] public string ProcessingTime { get; set; } = string.Empty;
        [Required] public string StaffAttitude { get; set; } = string.Empty;
        [Required] public string Facilities { get; set; } = string.Empty;
        [Required] public string Satisfaction { get; set; } = string.Empty;
    }
}
