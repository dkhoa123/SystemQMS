namespace SystemQMS.Models;

public class ReviewTemplateOption
{
    public int Id { get; set; }

    public int QuestionId { get; set; }

    public string Value { get; set; } = null!;

    public int DisplayOrder { get; set; }

    public ReviewTemplateQuestion Question { get; set; } = null!;
}