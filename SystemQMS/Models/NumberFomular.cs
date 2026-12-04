using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SystemQMS.Models
{
    public class NumberFomular
    {
        public int Id { get; set; }
        public int ServiceId { get; set; }
        public string NumberType { get; set; } = "Thuong";
        [MaxLength(30)]
        public string FirstName { get; set; } = "";
        [MaxLength(30)]
        public string LastName { get; set; } = "";

        public int StartNumber { get; set; }
        public int EndNumber { get; set; }

        public bool IsDailyLimitEnabled { get; set; }
        public int? DailyEndNumber { get; set; }
        public DateTimeOffset LimitDay { get; set; }
        public string SequenceMode { get; set; } = "DailyReset";

        public string Prefix { get; set; } = "";
        public int CurrentNumber { get; set; }

        [ForeignKey("ServiceId")]
        public virtual Service? Service { get; set; }

    }
}
