namespace SystemQMS.Models;

public class ReviewTemplateQuestion
{
    public int Id { get; set; }

    public int ReviewTemplateId { get; set; }

    public string Title { get; set; } = null!;

    // "choice" hoặc "text"
    public string Type { get; set; } = "choice";

    public bool Required { get; set; }

    public bool AllowOther { get; set; }

    public int DisplayOrder { get; set; }

    public ReviewTemplate ReviewTemplate { get; set; } = null!;

    public ICollection<ReviewTemplateOption> Options { get; set; }
        = new List<ReviewTemplateOption>();
}