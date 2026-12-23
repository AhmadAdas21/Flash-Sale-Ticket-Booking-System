using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TicketBookingSystem.Dtos.Event;
using TicketBookingSystem.Interfaces;
using TicketBookingSystem.Models;
using TicketBookingSystem.DataBase;
using BookingDbContext = TicketBookingSystem.DataBase.DataBase;

namespace TicketBookingSystem.Services.EventsServices
{
    public class EventServices : IEventServices, IEventCommands
    {
        private readonly BookingDbContext _context;

        private static readonly Expression<Func<Events, GetEvents>> Projection = e => new GetEvents
        {
            EventId = e.EventId,
            EventTitle = e.EventName,
            EventDescription = e.EventDescription,
            EventCategory = e.EventCategory,
            EventType = e.EventType,
            BasePrice = e.BasePrice,
            RegularCapacity = e.RegularCapacity,
            VipCapacity = e.VipCapacity,
            VvipCapacity = e.VvipCapacity,
            RegularAvailable = e.RegularCapacity - e.Tickets.Count(t => t.Category == TicketCategory.Regular) -
                e.Reservations.Count(r => r.Category == TicketCategory.Regular && r.Status == ReservationStatus.Pending &&
                    r.ExpiresAtUnixSeconds > DatabaseClock.UnixSeconds()),
            VipAvailable = e.VipCapacity - e.Tickets.Count(t => t.Category == TicketCategory.VIP) -
                e.Reservations.Count(r => r.Category == TicketCategory.VIP && r.Status == ReservationStatus.Pending &&
                    r.ExpiresAtUnixSeconds > DatabaseClock.UnixSeconds()),
            VvipAvailable = e.VvipCapacity - e.Tickets.Count(t => t.Category == TicketCategory.VVIP) -
                e.Reservations.Count(r => r.Category == TicketCategory.VVIP && r.Status == ReservationStatus.Pending &&
                    r.ExpiresAtUnixSeconds > DatabaseClock.UnixSeconds()),
            EventDate = e.EventDate,
            StartTime = e.StartTime,
            EndTime = e.EndTime
        };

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

        public async Task<GetEvents> CreateEvent(CreateEvent request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var entity = new Events();
            ApplyRequest(request, entity);
            _context.EventsDb.Add(entity);
            await _context.SaveChangesAsync(cancellationToken);
            return await QueryEvents().SingleAsync(e => e.EventId == entity.EventId, cancellationToken);
        }

        public async Task<GetEvents?> UpdateEvent(int id, UpdateEvent request, CancellationToken cancellationToken)
        {
            var entity = await _context.EventsDb.SingleOrDefaultAsync(e => e.EventId == id, cancellationToken);
            if (entity is null)
                return null;

            ApplyRequest(request, entity);
            await _context.SaveChangesAsync(cancellationToken);
            return await QueryEvents().SingleAsync(e => e.EventId == entity.EventId, cancellationToken);
        }

        public async Task<DeleteEventResult> DeleteEventById(int id, CancellationToken cancellationToken)
        {
            var target = await _context.EventsDb
                .Where(e => e.EventId == id)
                .Select(e => new { Event = e, HasTickets = e.Tickets.Any() })
                .SingleOrDefaultAsync(cancellationToken);

            if (target is null)
                return DeleteEventResult.NotFound;

            if (target.HasTickets)
                return DeleteEventResult.HasTickets;

            _context.EventsDb.Remove(target.Event);
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
                return DeleteEventResult.Deleted;
            }
            catch (DbUpdateException ex) when (ex.Entries.Any(entry => entry.Entity == target.Event))
            {
                // A ticket may have been booked or the event deleted since the initial query.
                _context.Entry(target.Event).State = EntityState.Detached;
                if (await _context.TicketsDb.AnyAsync(t => t.EventId == id, cancellationToken))
                    return DeleteEventResult.HasTickets;

                if (ex is DbUpdateConcurrencyException &&
                    !await _context.EventsDb.AnyAsync(e => e.EventId == id, cancellationToken))
                    return DeleteEventResult.NotFound;

                throw;
            }
        }

        private static void ApplyRequest(EventRequest request, Events entity)
        {
            ArgumentNullException.ThrowIfNull(request);
            Validator.ValidateObject(request, new ValidationContext(request), validateAllProperties: true);

            entity.EventName = request.EventName.Trim();
            entity.EventDescription = request.EventDescription.Trim();
            entity.EventCategory = request.EventCategory.Trim();
            entity.EventType = request.EventType.Trim();
            entity.BasePrice = request.BasePrice!.Value;
            entity.RegularCapacity = request.RegularCapacity!.Value;
            entity.VipCapacity = request.VipCapacity!.Value;
            entity.VvipCapacity = request.VvipCapacity!.Value;
            entity.EventDate = request.EventDate;
            entity.StartTime = request.StartTime;
            entity.EndTime = request.EndTime;
        }

        private IQueryable<GetEvents> QueryEvents()
        {
            return _context.EventsDb
                .AsNoTracking()
                .OrderBy(e => e.EventDate)
                .ThenBy(e => e.EventId)
                .Select(Projection);
        }
    }
}
