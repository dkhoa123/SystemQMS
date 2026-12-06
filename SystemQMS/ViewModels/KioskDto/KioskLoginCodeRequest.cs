using System.ComponentModel.DataAnnotations;

namespace SystemQMS.ViewModels.KioskDto
{
    public class KioskLoginCodeRequest
    {
        [Required, MaxLength(100)]
        public string DeviceId { get; set; } = string.Empty;
    }
}
