namespace SystemQMS.ViewModels.KioskDto
{
    public class TicketReceiptDto
    {
        public string ticketNumber { get; set; }
        public string serviceName { get; set; }
        public DateTimeOffset issuedAt { get; set; }
        public DateTimeOffset expiresAt { get; set; }
        public int? waitMinutes { get; set; }

        public string qrValue { get; set; }

    }
}
