namespace SystemQMS.ViewModels.TicketRuleDto
{
    public class TicketRuleDto
    {
        public int id { get; set; }
        public int serviceId { get; set; }

        public string name { get; set; } = "";
        public string code { get; set; } = "";

        public string prefix { get; set; } = "";

        public int start { get; set; }
        public int end { get; set; }

        public int currentNumber { get; set; }
    }
}
