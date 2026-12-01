namespace SystemQMS.Models;

public class ReviewTemplate
{
    public int Id { get; set; }

    // Mã mẫu đánh giá
    public string Code { get; set; } = null!;

    // Tên mẫu đánh giá
    public string Name { get; set; } = null!;

    // Nội dung mô tả mẫu
    public string Content { get; set; } = null!;

    public int UnitId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    // Xóa mềm để không làm mất mẫu đã dùng trong lịch sử đánh giá
    public bool IsDeleted { get; set; }

    public Unit Unit { get; set; } = null!;

    public ICollection<ReviewTemplateQuestion> Questions { get; set; }
        = new List<ReviewTemplateQuestion>();
}