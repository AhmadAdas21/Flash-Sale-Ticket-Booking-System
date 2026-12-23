using TicketBookingSystem.Models;

namespace TicketBookingSystem.Dtos.Reservation
{
    public record GetReservation
    {
        public int ReservationId { get; set; }
        public int EventId { get; set; }
        public int EventgoerId { get; set; }
        public TicketCategory Category { get; set; }
        public decimal TicketPrice { get; set; }
        public ReservationStatus Status { get; set; }
        public DateTimeOffset ExpiresAtUtc { get; set; }
        public int? TicketId { get; set; }
    }
}
