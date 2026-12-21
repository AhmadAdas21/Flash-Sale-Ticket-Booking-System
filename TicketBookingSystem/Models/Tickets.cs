namespace TicketBookingSystem.Models
{
    public class Tickets
    {
        public int TicketId { get; set; }
        public int EventgoerId { get; set; }
        public int EventId { get; set; }
        public decimal TicketPrice { get; set; }
        public string EventName { get; set; }=string.Empty;
        public int Categories {  get; set; }

        public Events Event { get; set; } = null!;
        public Eventgoer Eventgoer { get; set; } = null!;
    }
}
