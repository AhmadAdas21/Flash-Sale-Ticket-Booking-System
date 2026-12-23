namespace TicketBookingSystem.Models
{
    public class TicketReservation
    {
        public int ReservationId { get; set; }
        public int EventId { get; set; }
        public int EventgoerId { get; set; }
        public TicketCategory Category { get; set; }
        public decimal TicketPrice { get; set; }
        public long ExpiresAtUnixSeconds { get; set; }
        public ReservationStatus Status { get; set; } = ReservationStatus.Pending;
        public int? TicketId { get; set; }

        public Events Event { get; set; } = null!;
        public Eventgoer Eventgoer { get; set; } = null!;
        public Tickets? Ticket { get; set; }
    }
}
