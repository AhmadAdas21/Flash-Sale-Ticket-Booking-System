using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using TicketBookingSystem.Dtos.Ticket;
using TicketBookingSystem.Interfaces;
using TicketBookingSystem.Models;
using TicketBookingSystem.TicketPricingEngine;
using TicketBookingSystem.TicketPricingEngine.Categories;
using BookingDbContext = TicketBookingSystem.DataBase.DataBase;
using TicketBookingSystem.TicketPricingEngine.interfaces;

namespace TicketBookingSystem.Services.TicketsServices
{
    public class TicketServices : ITicketServices, ITicketCommands
    {
        private readonly BookingDbContext _context;
        private readonly ITicketPricingEngine _pricingEngine;

        private static readonly Expression<Func<Tickets, GetTickets>> Projection = t => new GetTickets
        {
            TicketId = t.TicketId,
            EventId = t.EventId,
            EventName = t.Event.EventName,
            EventgoerId = t.EventgoerId,
            Category = t.Category,
            TicketPrice = t.TicketPrice
        };

        private static readonly Func<Tickets, GetTickets> ToDto = Projection.Compile();

        public TicketServices(BookingDbContext context, ITicketPricingEngine pricingEngine)
        {
            _context = context;
            _pricingEngine = pricingEngine;
        }

        // Preserve direct callers that construct the service with the default pricing configuration.
        public TicketServices(BookingDbContext context)
            : this(context, CreateDefaultPricingEngine())
        {
        }

        private static ITicketPricingEngine CreateDefaultPricingEngine()
        {
            var options = Options.Create(new TicketPricingOptions());
            return new TicketPriceCalculator(
                [new RegularPricingStrategy(), new VipPricingStrategy(options), new VvipPricingStrategy(options)]);
        }

        public Task<List<GetTickets>> GetAllTickets(CancellationToken cancellationToken)
        {
            return QueryTickets().ToListAsync(cancellationToken);
        }

        public Task<GetTickets?> GetTicketById(int id, CancellationToken cancellationToken)
        {
            return QueryTickets().SingleOrDefaultAsync(t => t.TicketId == id, cancellationToken);
        }

        public Task<List<GetTickets>> GetTicketsByEventId(int eventId, CancellationToken cancellationToken)
        {
            return QueryTickets()
                .Where(t => t.EventId == eventId)
                .ToListAsync(cancellationToken);
        }

        public Task<List<GetTickets>> GetTicketsByEventgoerId(int eventgoerId, CancellationToken cancellationToken)
        {
            return QueryTickets()
                .Where(t => t.EventgoerId == eventgoerId)
                .ToListAsync(cancellationToken);
        }

        public async Task<GetTickets> CreateTicket(CreateTicket request, CancellationToken cancellationToken)
        {
            var ticket = new Tickets();
            await ApplyRequestAsync(request, ticket, cancellationToken);
            _context.TicketsDb.Add(ticket);
            await _context.SaveChangesAsync(cancellationToken);
            return ToDto(ticket);
        }

        public async Task<GetTickets?> UpdateTicket(int id, UpdateTicket request, CancellationToken cancellationToken)
        {
            var ticket = await _context.TicketsDb.SingleOrDefaultAsync(t => t.TicketId == id, cancellationToken);
            if (ticket is null)
                return null;

            await ApplyRequestAsync(request, ticket, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            return ToDto(ticket);
        }

        public async Task<DeleteTicketResult> DeleteTicketById(int id, CancellationToken cancellationToken)
        {
            var ticket = await _context.TicketsDb.SingleOrDefaultAsync(t => t.TicketId == id, cancellationToken);
            if (ticket is null)
                return DeleteTicketResult.NotFound;

            _context.TicketsDb.Remove(ticket);
            await _context.SaveChangesAsync(cancellationToken);
            return DeleteTicketResult.Deleted;
        }

        private IQueryable<GetTickets> QueryTickets()
        {
            return _context.TicketsDb
                .AsNoTracking()
                .OrderBy(t => t.TicketId)
                .Select(Projection);
        }

        private async Task ApplyRequestAsync(TicketRequest request, Tickets ticket, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ArgumentNullException.ThrowIfNull(request);
            Validator.ValidateObject(request, new ValidationContext(request), validateAllProperties: true);

            var references = await _context.EventsDb
                .Where(e => e.EventId == request.EventId)
                .Select(e => new
                {
                    Event = e,
                    HasEventgoer = _context.EventgoersDb.Any(g => g.EventgoerId == request.EventgoerId)
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (references is null)
                throw new ValidationException(
                    new ValidationResult("Event not found.", [nameof(request.EventId)]), null, request.EventId);

            if (!references.HasEventgoer)
                throw new ValidationException(
                    new ValidationResult("Eventgoer not found.", [nameof(request.EventgoerId)]), null, request.EventgoerId);

            var category = request.Category!.Value;
            var price = _pricingEngine.CalculatePrice(category, references.Event.BasePrice);

            ticket.Event = references.Event;
            ticket.EventId = request.EventId;
            ticket.EventName = references.Event.EventName;
            ticket.EventgoerId = request.EventgoerId;
            ticket.Category = category;
            ticket.TicketPrice = price;
        }
    }
}
