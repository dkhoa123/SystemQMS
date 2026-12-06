using System.ComponentModel.DataAnnotations;

namespace SystemQMS.ViewModels.KioskDto
{
    public class KioskRatingRequest
    {
        [Required, MaxLength(100)]
        public string DeviceId { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string TicketNumber { get; set; } = string.Empty;

        [Range(1, int.MaxValue)]
        public int CounterId { get; set; }

        [Range(1, 4)]
        public int Time { get; set; }

        [Range(1, 4)]
        public int Attitude { get; set; }

        [Range(1, 4)]
        public int Facility { get; set; }

        [Range(1, 4)]
        public int Satisfaction { get; set; }

        [MaxLength(100)]
        public string Comment { get; set; } = string.Empty;
    }
}
