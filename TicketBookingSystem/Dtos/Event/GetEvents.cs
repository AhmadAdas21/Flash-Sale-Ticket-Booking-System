namespace TicketBookingSystem.Dtos.Event
{
    public record GetEvents
    {
        public int EventId { get; set; }
        public string EventTitle { get; set; } = string.Empty;
        public string EventDescription { get; set; } = string.Empty;
        public string EventCategory { get; set; } = string.Empty;
        public string EventType { get; set; } = string.Empty;
        public decimal BasePrice { get; set; }
        public int RegularCapacity { get; set; }
        public int VipCapacity { get; set; }
        public int VvipCapacity { get; set; }
        public int RegularAvailable { get; set; }
        public int VipAvailable { get; set; }
        public int VvipAvailable { get; set; }
        public DateTime EventDate { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
    }
}
