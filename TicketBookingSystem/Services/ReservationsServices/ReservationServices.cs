using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using TicketBookingSystem.DataBase;
using TicketBookingSystem.Dtos.Reservation;
using TicketBookingSystem.Dtos.Ticket;
using TicketBookingSystem.Exceptions;
using TicketBookingSystem.Interfaces;
using TicketBookingSystem.Models;
using TicketBookingSystem.TicketPricingEngine;
using BookingDbContext = TicketBookingSystem.DataBase.DataBase;

namespace TicketBookingSystem.Services.ReservationsServices
{
    public class ReservationServices : IReservationServices
    {
        private readonly BookingDbContext _context;
        private readonly ITicketPricingEngine _pricingEngine;
        private readonly ITicketServices _tickets;

        public ReservationServices(BookingDbContext context, ITicketPricingEngine pricingEngine, ITicketServices tickets)
        {
            _context = context;
            _pricingEngine = pricingEngine;
            _tickets = tickets;
        }

        public async Task<GetReservation> CreateReservation(CreateReservation request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            Validator.ValidateObject(request, new ValidationContext(request), validateAllProperties: true);

            var eventPrice = await _context.EventsDb.Where(e => e.EventId == request.EventId)
                .Select(e => (decimal?)e.BasePrice).SingleOrDefaultAsync(cancellationToken);
            if (eventPrice is null)
                throw new ValidationException(new ValidationResult("Event not found.", [nameof(request.EventId)]), null, request.EventId);
            if (!await _context.EventgoersDb.AnyAsync(g => g.EventgoerId == request.EventgoerId, cancellationToken))
                throw new ValidationException(new ValidationResult("Eventgoer not found.", [nameof(request.EventgoerId)]), null, request.EventgoerId);

            var reservation = new TicketReservation
            {
                EventId = request.EventId,
                EventgoerId = request.EventgoerId,
                Category = request.Category!.Value,
                TicketPrice = _pricingEngine.CalculatePrice(request.Category.Value, eventPrice.Value),
                ExpiresAtUnixSeconds = await _context.Database
                    .SqlQueryRaw<long>("SELECT unixepoch() + 300 AS Value").SingleAsync(cancellationToken)
            };
            _context.ReservationsDb.Add(reservation);
            await _context.SaveChangesAsync(cancellationToken);
            return ToDto(reservation);
        }

        public async Task<GetReservation?> GetReservationById(int id, CancellationToken cancellationToken)
        {
            var reservation = await _context.ReservationsDb.AsNoTracking()
                .SingleOrDefaultAsync(r => r.ReservationId == id, cancellationToken);
            return reservation is null ? null : ToDto(reservation);
        }

        public async Task<GetTickets?> ConfirmReservation(int id, CancellationToken cancellationToken)
        {
            // SQLite takes the write lock before reading so concurrent confirmations serialize.
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            var reservation = await _context.ReservationsDb.AsNoTracking().Include(r => r.Event)
                .SingleOrDefaultAsync(r => r.ReservationId == id, cancellationToken);
            if (reservation is null)
                return null;

            if (reservation.Status == ReservationStatus.Confirmed)
            {
                if (reservation.TicketId is not int ticketId)
                    throw new ReservationConflictException("The confirmed ticket has been deleted.");

                var existingTicket = await _tickets.GetTicketById(ticketId, cancellationToken);
                return existingTicket ?? throw new ReservationConflictException("The confirmed ticket has been deleted.");
            }

            var confirmed = await _context.ReservationsDb
                .Where(r => r.ReservationId == id && r.Status == ReservationStatus.Pending &&
                    r.ExpiresAtUnixSeconds > DatabaseClock.UnixSeconds())
                .ExecuteUpdateAsync(update => update.SetProperty(r => r.Status, ReservationStatus.Confirmed), cancellationToken);
            if (confirmed == 0)
                throw new ReservationConflictException("Only an active reservation can be confirmed. It may have expired or been cancelled.");

            // Releasing the hold and creating the ticket commit together. The stored price is preserved.
            var ticket = new Tickets
            {
                EventId = reservation.EventId,
                EventgoerId = reservation.EventgoerId,
                Category = reservation.Category,
                TicketPrice = reservation.TicketPrice,
                EventName = reservation.Event.EventName
            };
            _context.TicketsDb.Add(ticket);
            await _context.SaveChangesAsync(cancellationToken);
            await _context.ReservationsDb.Where(r => r.ReservationId == id)
                .ExecuteUpdateAsync(update => update.SetProperty(r => r.TicketId, (int?)ticket.TicketId), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return await _tickets.GetTicketById(ticket.TicketId, cancellationToken);
        }

        public async Task<GetReservation?> CancelReservation(int id, CancellationToken cancellationToken)
        {
            await _context.ReservationsDb
                .Where(r => r.ReservationId == id && r.Status == ReservationStatus.Pending &&
                    r.ExpiresAtUnixSeconds > DatabaseClock.UnixSeconds())
                .ExecuteUpdateAsync(update => update.SetProperty(r => r.Status, ReservationStatus.Cancelled), cancellationToken);
            var reservation = await GetReservationById(id, cancellationToken);
            if (reservation is not null && reservation.Status != ReservationStatus.Cancelled)
                throw new ReservationConflictException("Only an active reservation can be cancelled.");
            return reservation;
        }

        private static GetReservation ToDto(TicketReservation reservation)
        {
            var status = reservation.Status;
            if (status == ReservationStatus.Pending && reservation.ExpiresAtUnixSeconds <= DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                status = ReservationStatus.Expired;

            return new GetReservation
            {
                ReservationId = reservation.ReservationId,
                EventId = reservation.EventId,
                EventgoerId = reservation.EventgoerId,
                Category = reservation.Category,
                TicketPrice = reservation.TicketPrice,
                Status = status,
                ExpiresAtUtc = DateTimeOffset.FromUnixTimeSeconds(reservation.ExpiresAtUnixSeconds),
                TicketId = reservation.TicketId
            };
        }
    }
}
