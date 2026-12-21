using TicketBookingSystem.Dtos.Event;

namespace TicketBookingSystem.Interfaces
{
    public interface IEventCommands
    {
        Task<GetEvents> CreateEvent(CreateEvent request, CancellationToken cancellationToken);
        Task<GetEvents?> UpdateEvent(int id, UpdateEvent request, CancellationToken cancellationToken);
        Task<DeleteEventResult> DeleteEventById(int id, CancellationToken cancellationToken);
    }
}
