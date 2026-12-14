using System.ComponentModel.DataAnnotations;

namespace SystemQMS.ViewModels.WebConfigDto
{
    public class WebConfigDto
    {
        // --- WEB-01: Thông tin đơn vị---
        [Required(ErrorMessage = "Unit name is required.")]
        public string UnitName { get; set; }

        [Required(ErrorMessage = "Display name is required.")]
        public string ShowName { get; set; }

        [Required(ErrorMessage = "Address is required.")]
        public string Address { get; set; }

        [Required(ErrorMessage = "Support phone number is required.")]
        [Phone(ErrorMessage = "Invalid phone number format.")]
        public string PhoneHelp { get; set; }

        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string EmailHelp { get; set; }

        // --- WEB-02: Giao diện Web App---
        public string Favicon { get; set; }

        [MaxLength(255)]
        public string Slogan { get; set; }

        [Url(ErrorMessage = "Website must be a valid URL.")]
        public string Website { get; set; }

        [Required(ErrorMessage = "Homepage title is required.")]
        public string TitleHome { get; set; }

        public string DescriptionHome { get; set; }
        public string BackgroundImage { get; set; }
        public string BannerText { get; set; }

        [RegularExpression("^#([A-Fa-f0-9]{6}|[A-Fa-f0-9]{3})$", ErrorMessage = "Primary color must be a valid HEX code.")]
        public string ToneColorHex { get; set; }

        // --- WEB-05, WEB-06, WEB-08: Phương thức bốc số online ---
        public string BookingMethod { get; set; } // "Theo khung giờ" / "Không theo khung giờ"
        public int? SlotDuration { get; set; }
        public int? MaxGuestsPerSlot { get; set; }
        public int? AdvanceBookingDays { get; set; }
        public bool AllowImmediateBooking { get; set; }
        public int? MaxBookingsPerUserDaily { get; set; }
        public string AppliedScope { get; set; } // "Tất cả" / "Tùy chọn"
    }
}