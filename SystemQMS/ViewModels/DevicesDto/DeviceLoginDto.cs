using System.ComponentModel.DataAnnotations;

namespace SystemQMS.ViewModels.DevicesDto
{
    public class DeviceLoginDto
    {
        [Required]
        public string deviceId { get; set; } = string.Empty;

        [Required]
        [RegularExpression(@"^\d{6}$",
            ErrorMessage = "Login code must be 6 digits.")]
        public string code { get; set; } = string.Empty;
    }
}
