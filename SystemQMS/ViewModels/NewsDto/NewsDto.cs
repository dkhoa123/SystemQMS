
using System.ComponentModel.DataAnnotations;

namespace SystemQMS.ViewModels.NewsDto
{
    public class NewsDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Content { get; set; }
        public string AttachmentUrl { get; set; }
        public DateTimeOffset PublishDate { get; set; }
        public string Status { get; set; }
        public string CreatedByName { get; set; }
    }

    public class NewsCreateDto
    {
        [Required(ErrorMessage = "Title is required.")]
        [MaxLength(255)]
        public string Title { get; set; }

        [Required(ErrorMessage = "Content is required.")]
        public string Content { get; set; }

        public string AttachmentUrl { get; set; }

        public string Status { get; set; } = "Bản nháp";
    }

    public class NewsUpdateDto
    {
        [Required(ErrorMessage = "Title is required.")]
        [MaxLength(255)]
        public string Title { get; set; }

        [Required(ErrorMessage = "Content is required.")]
        public string Content { get; set; }

        public string AttachmentUrl { get; set; }

        public string Status { get; set; }
    }
}