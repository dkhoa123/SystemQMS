using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SystemQMS.Models
{
    public class Ticket
    {
        [Key]
        public int Id { get; set; }

        [MaxLength(50)]
        public string TicketNumber { get; set; } = string.Empty;

        [MaxLength(50)]
        public string Status { get; set; } = string.Empty;

        public int ServiceId { get; set; }

        public int? CounterId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UsedAt { get; set; }

        [MaxLength(100)]
        public string? HandledBy { get; set; }

        [ForeignKey("CounterId")]
        public virtual Counter? Counter { get; set; }
        [ForeignKey("ServiceId")]
        public virtual Service? Service { get; set; }
    }
}
