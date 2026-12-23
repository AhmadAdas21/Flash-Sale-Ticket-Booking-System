using TicketBookingSystem.Dtos.Reservation;
using TicketBookingSystem.Dtos.Ticket;

namespace TicketBookingSystem.Interfaces
{
    public interface IReservationServices
    {
        Task<GetReservation> CreateReservation(CreateReservation request, CancellationToken cancellationToken);
        Task<GetReservation?> GetReservationById(int id, CancellationToken cancellationToken);
        Task<GetTickets?> ConfirmReservation(int id, CancellationToken cancellationToken);
        Task<GetReservation?> CancelReservation(int id, CancellationToken cancellationToken);
    }
}
