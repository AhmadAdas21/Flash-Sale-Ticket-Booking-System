namespace TicketBookingSystem.Dtos.Event
{
    public record GetEvents
    {
        public string EventTitle { get; set; }
        public string EventDescription { get; set; }
        public string EventCategory { get; set; }
        public string EventType { get; set; }
        public DateTime EventDate { get; set; } 
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }

    }
}
