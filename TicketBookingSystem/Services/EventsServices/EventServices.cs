using Microsoft.EntityFrameworkCore;
using TicketBookingSystem.Dtos.Event;
using TicketBookingSystem.Interfaces;
using BookingDbContext = TicketBookingSystem.DataBase.DataBase;

namespace TicketBookingSystem.Services.EventsServices
{
    public class EventServices : IEventServices
    {
        private readonly BookingDbContext _context;

        public EventServices(BookingDbContext context)
        {
            _context = context;
        }

        public Task<List<GetEvents>> GetAllEvents(CancellationToken cancellationToken)
        {
            return QueryEvents().ToListAsync(cancellationToken);
        }

        public Task<GetEvents?> GetEventById(int id, CancellationToken cancellationToken)
        {
            return QueryEvents().SingleOrDefaultAsync(e => e.EventId == id, cancellationToken);
        }

        public Task<List<GetEvents>> GetEventsByTitle(string title, CancellationToken cancellationToken)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(title);
            var searchTerm = title.Trim();

            return QueryEvents()
                .Where(e => e.EventTitle.Contains(searchTerm))
                .ToListAsync(cancellationToken);
        }

        private IQueryable<GetEvents> QueryEvents()
        {
            return _context.EventsDb
                .AsNoTracking()
                .OrderBy(e => e.EventDate)
                .ThenBy(e => e.EventId)
                .Select(e => new GetEvents
                {
                    EventId = e.EventId,
                    EventTitle = e.EventName,
                    EventDescription = e.EventDescription,
                    EventCategory = e.EventCategory,
                    EventType = e.EventType,
                    EventDate = e.EventDate,
                    StartTime = e.StartTime,
                    EndTime = e.EndTime
                });
        }
    }
}
