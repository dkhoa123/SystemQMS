namespace SystemQMS.ViewModels.TicketRuleDto
{
    public class TicketRulesResponseDto
    {
        public string prefixMode { get; set; } = "prefix";
        public string customPrefix { get; set; } = "";
        public bool useServiceCode { get; set; }

        public string rangeMode { get; set; } = "independent";

        public int systemStartNumber { get; set; }
        public int systemEndNumber { get; set; }
        public int systemCurrentNumber { get; set; }

        public List<TicketRuleDto> rules { get; set; } = new();
    }
    public class UpdateTicketRulesRequestDto
    {
        public string prefixMode { get; set; } = "prefix";
        public string customPrefix { get; set; } = "";
        public bool useServiceCode { get; set; }

        public string rangeMode { get; set; } = "independent";

        public List<UpdateTicketRuleItemDto> rules { get; set; } = new();
    }

    public class UpdateTicketRuleItemDto
    {
        public int serviceId { get; set; }

        public string prefix { get; set; } = "";

        public int startNumber { get; set; }
        public int endNumber { get; set; }
    }
}
