using TicketBookingSystem.Dtos.Eventgoer;

namespace TicketBookingSystem.Interfaces
{
    public interface IEventgoerCommands
    {
        Task<GetEventgoers> CreateEventgoer(CreateEventgoer request, CancellationToken cancellationToken);
        Task<GetEventgoers?> UpdateEventgoer(int id, UpdateEventgoer request, CancellationToken cancellationToken);
        Task<DeleteEventgoerResult> DeleteEventgoerById(int id, CancellationToken cancellationToken);
    }
}
