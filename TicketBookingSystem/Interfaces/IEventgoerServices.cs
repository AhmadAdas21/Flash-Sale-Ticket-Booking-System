using TicketBookingSystem.Dtos.Eventgoer;

namespace TicketBookingSystem.Interfaces
{
    public interface IEventgoerServices
    {
        Task<List<GetEventgoers>> GetAllEventgoers(CancellationToken cancellationToken);
        Task<GetEventgoers?> GetEventgoerById(int id, CancellationToken cancellationToken);
        Task<List<GetEventgoers>> GetEventgoersByName(string name, CancellationToken cancellationToken);
    }
}
