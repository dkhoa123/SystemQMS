using System.ComponentModel.DataAnnotations;

namespace SystemQMS.ViewModels.CountersDto
{
    public class SkipTicketRequestDto
    {
        [MaxLength(255, ErrorMessage = "Absence note must not exceed 255 characters.")]
        public string? note { get; set; }
    }
}