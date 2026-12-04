namespace SystemQMS.Models
{
    public class TicketNumberSetting
    {
        public int Id { get; set; }

        public int UnitId { get; set; }

        // none | prefix | suffix | custom
        public string PrefixMode { get; set; } = "prefix";

        public string CustomPrefix { get; set; } = "";

        // true: lấy mã dịch vụ làm tiền tố
        // false: sử dụng Prefix riêng của từng dịch vụ
        public bool UseServiceCode { get; set; }

        // independent | system
        public string RangeMode { get; set; } = "independent";

        public int SystemStartNumber { get; set; } = 1;
        public int SystemEndNumber { get; set; } = 1000;
        public int SystemCurrentNumber { get; set; }

        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }
    }
}
