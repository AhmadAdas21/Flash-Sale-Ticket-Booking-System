using TicketBookingSystem.Models;

namespace TicketBookingSystem.Dtos.Ticket
{
    public record GetTickets
    {
        public int TicketId { get; set; }
        public int EventId { get; set; }
        public string EventName { get; set; } = string.Empty;
        public int EventgoerId { get; set; }
        public TicketCategory Category { get; set; }
        public decimal TicketPrice { get; set; }
    }
}
