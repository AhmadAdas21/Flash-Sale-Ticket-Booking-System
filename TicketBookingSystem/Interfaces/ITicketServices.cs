using TicketBookingSystem.Dtos.Ticket;

namespace TicketBookingSystem.Interfaces
{
    public interface ITicketServices
    {
        Task<List<GetTickets>> GetAllTickets(CancellationToken cancellationToken);
        Task<GetTickets?> GetTicketById(int id, CancellationToken cancellationToken);
        Task<List<GetTickets>> GetTicketsByEventId(int eventId, CancellationToken cancellationToken);
        Task<List<GetTickets>> GetTicketsByEventgoerId(int eventgoerId, CancellationToken cancellationToken);
    }
}
