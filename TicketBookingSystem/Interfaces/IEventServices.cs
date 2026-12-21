using TicketBookingSystem.Dtos.Event;

namespace TicketBookingSystem.Interfaces
{
    public interface IEventServices
    {
        Task<List<GetEvents>> GetAllEvents(CancellationToken cancellationToken);
        Task<GetEvents?> GetEventById(int id, CancellationToken cancellationToken);
        Task<List<GetEvents>> GetEventsByTitle(string title, CancellationToken cancellationToken);
    }
}
