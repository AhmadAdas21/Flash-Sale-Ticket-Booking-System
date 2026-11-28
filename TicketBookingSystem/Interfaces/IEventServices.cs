using TicketBookingSystem.Dtos.Event;

namespace TicketBookingSystem.Interfaces
{
    public interface IEventServices
    {
        public Task<List<GetEvents>> GetAllEvents(CancellationToken cancellationToken);
        public Task<GetEvents>GetEventById(int id,CancellationToken cancellationToken);
        public Task<GetEvents> GetEventsByTitle(string title,CancellationToken cancellationToken);
        public Task<CreateEvent>CreateEvent(CreateEvent even,CancellationToken cancellationToken);
        public Task<UpdateEvent> UpdateEvent(UpdateEvent even,CancellationToken cancellationToken);
        public Task<DeleteEvent> DeleteEventById(int id,CancellationToken cancellationToken);

    }
}
