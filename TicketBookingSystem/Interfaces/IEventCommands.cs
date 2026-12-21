using TicketBookingSystem.Dtos.Event;

namespace TicketBookingSystem.Interfaces
{
    public interface IEventCommands
    {
        Task<CreateEvent> CreateEvent(CreateEvent request, CancellationToken cancellationToken);
        Task<UpdateEvent> UpdateEvent(UpdateEvent request, CancellationToken cancellationToken);
        Task<DeleteEvent> DeleteEventById(int id, CancellationToken cancellationToken);
    }
}
