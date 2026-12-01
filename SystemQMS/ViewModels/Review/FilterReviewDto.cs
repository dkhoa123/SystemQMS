namespace SystemQMS.ViewModels.Review
{
    public class FilterReviewDto
    {
        public int page { get; set; } = 1;
        public int pageSize { get; set; } = 10;
        public string? code { get; set; }
        public string? counter { get; set; }
        public string? startDate { get; set; }
        public string? endDate { get; set; }
    }
}
