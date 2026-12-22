using TicketBookingSystem.Dtos.Ticket;

namespace TicketBookingSystem.Interfaces
{
    public interface ITicketCommands
    {
        Task<GetTickets> CreateTicket(CreateTicket request, CancellationToken cancellationToken);
        Task<GetTickets?> UpdateTicket(int id, UpdateTicket request, CancellationToken cancellationToken);
        Task<DeleteTicketResult> DeleteTicketById(int id, CancellationToken cancellationToken);
    }
}
