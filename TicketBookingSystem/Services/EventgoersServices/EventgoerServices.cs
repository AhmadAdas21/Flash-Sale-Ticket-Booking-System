using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TicketBookingSystem.Dtos.Eventgoer;
using TicketBookingSystem.Interfaces;
using TicketBookingSystem.Models;
using BookingDbContext = TicketBookingSystem.DataBase.DataBase;

namespace TicketBookingSystem.Services.EventgoersServices
{
    public class EventgoerServices : IEventgoerServices, IEventgoerCommands
    {
        private readonly BookingDbContext _context;

        private static readonly Expression<Func<Eventgoer, GetEventgoers>> Projection = g => new GetEventgoers
        {
            EventgoerId = g.EventgoerId,
            FirstName = g.FirstName,
            LastName = g.LastName,
            Email = g.Email,
            PhoneNumber = g.PhoneNumber
        };

        private static readonly Func<Eventgoer, GetEventgoers> ToDto = Projection.Compile();

        public EventgoerServices(BookingDbContext context)
        {
            _context = context;
        }

        public Task<List<GetEventgoers>> GetAllEventgoers(CancellationToken cancellationToken)
        {
            return QueryEventgoers().ToListAsync(cancellationToken);
        }

        public Task<GetEventgoers?> GetEventgoerById(int id, CancellationToken cancellationToken)
        {
            return QueryEventgoers()
                .SingleOrDefaultAsync(g => g.EventgoerId == id, cancellationToken);
        }

        public Task<List<GetEventgoers>> GetEventgoersByName(string name, CancellationToken cancellationToken)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            var searchTerm = name.Trim();

            return QueryEventgoers()
                .Where(g => (g.FirstName + " " + g.LastName).Contains(searchTerm))
                .ToListAsync(cancellationToken);
        }

        public async Task<GetEventgoers> CreateEventgoer(CreateEventgoer request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var eventgoer = new Eventgoer();
            ApplyRequest(request, eventgoer);
            _context.EventgoersDb.Add(eventgoer);
            await _context.SaveChangesAsync(cancellationToken);
            return ToDto(eventgoer);
        }

        public async Task<GetEventgoers?> UpdateEventgoer(
            int id, UpdateEventgoer request, CancellationToken cancellationToken)
        {
            var eventgoer = await _context.EventgoersDb
                .SingleOrDefaultAsync(g => g.EventgoerId == id, cancellationToken);
            if (eventgoer is null)
                return null;

            ApplyRequest(request, eventgoer);
            await _context.SaveChangesAsync(cancellationToken);
            return ToDto(eventgoer);
        }

        public async Task<DeleteEventgoerResult> DeleteEventgoerById(int id, CancellationToken cancellationToken)
        {
            var target = await _context.EventgoersDb
                .Where(g => g.EventgoerId == id)
                .Select(g => new { Eventgoer = g, HasTickets = g.Tickets.Any() })
                .SingleOrDefaultAsync(cancellationToken);

            if (target is null)
                return DeleteEventgoerResult.NotFound;

            if (target.HasTickets)
                return DeleteEventgoerResult.HasTickets;

            _context.EventgoersDb.Remove(target.Eventgoer);
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
                return DeleteEventgoerResult.Deleted;
            }
            catch (DbUpdateException ex) when (ex.Entries.Any(entry => entry.Entity == target.Eventgoer))
            {
                // A booking or another deletion may have completed since the initial query.
                _context.Entry(target.Eventgoer).State = EntityState.Detached;
                if (await _context.TicketsDb.AnyAsync(t => t.EventgoerId == id, cancellationToken))
                    return DeleteEventgoerResult.HasTickets;

                if (ex is DbUpdateConcurrencyException &&
                    !await _context.EventgoersDb.AnyAsync(g => g.EventgoerId == id, cancellationToken))
                    return DeleteEventgoerResult.NotFound;

                throw;
            }
        }

        private IQueryable<GetEventgoers> QueryEventgoers()
        {
            return _context.EventgoersDb
                .AsNoTracking()
                .OrderBy(g => g.EventgoerId)
                .Select(Projection);
        }

        private static void ApplyRequest(EventgoerRequest request, Eventgoer eventgoer)
        {
            ArgumentNullException.ThrowIfNull(request);
            Validator.ValidateObject(request, new ValidationContext(request), validateAllProperties: true);

            eventgoer.FirstName = request.FirstName.Trim();
            eventgoer.LastName = request.LastName.Trim();
            eventgoer.Email = request.Email.Trim();
            eventgoer.PhoneNumber = request.PhoneNumber?.Trim();
        }
    }
}
