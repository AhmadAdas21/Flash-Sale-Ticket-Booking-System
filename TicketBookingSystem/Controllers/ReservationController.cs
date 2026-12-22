using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TicketBookingSystem.Dtos.Reservation;
using TicketBookingSystem.Dtos.Ticket;
using TicketBookingSystem.Interfaces;

namespace TicketBookingSystem.Controllers
{
    [ApiController]
    [Route("feature/reservation")]
    [Tags("Reservations")]
    public class ReservationController : ControllerBase
    {
        private readonly IReservationServices _reservations;

        public ReservationController(IReservationServices reservations)
        {
            _reservations = reservations;
        }

        [HttpPost]
        [EndpointSummary("Reserve one ticket for five minutes")]
        [EndpointDescription("يحجز مكانًا واحدًا ويثبّت السعر لمدة خمس دقائق. انسخ reservationId من الرد للتأكيد أو الإلغاء.")]
        [Consumes("application/json")]
        [ProducesResponseType<GetReservation>(StatusCodes.Status201Created, "application/json")]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
        public async Task<ActionResult<GetReservation>> CreateReservation(
            [FromBody, Required] CreateReservation request, CancellationToken cancellationToken)
        {
            try
            {
                var reservation = await _reservations.CreateReservation(request, cancellationToken);
                return CreatedAtAction(nameof(GetReservationById), new { id = reservation.ReservationId }, reservation);
            }
            catch (ValidationException exception)
            {
                foreach (var field in exception.ValidationResult.MemberNames.DefaultIfEmpty(string.Empty))
                    ModelState.AddModelError(field, exception.Message);
                return ValidationProblem(ModelState);
            }
        }

        [HttpGet("{id:int}")]
        [EndpointSummary("Get reservation status and expiry in UTC")]
        [ProducesResponseType<GetReservation>(StatusCodes.Status200OK, "application/json")]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        public async Task<ActionResult<GetReservation>> GetReservationById(
            [Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
        {
            var reservation = await _reservations.GetReservationById(id, cancellationToken);
            return reservation is null ? NotFound() : Ok(reservation);
        }

        [HttpPost("{id:int}/confirm")]
        [EndpointSummary("Confirm a reservation and issue its ticket")]
        [EndpointDescription("يؤكد الحجز الساري بالسعر المحفوظ. تكرار التأكيد يعيد التذكرة نفسها. انتهاء المهلة أو إلغاء الحجز يعيد 409.")]
        [ProducesResponseType<GetTickets>(StatusCodes.Status200OK, "application/json")]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
        public async Task<ActionResult<GetTickets>> ConfirmReservation(
            [Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
        {
            var ticket = await _reservations.ConfirmReservation(id, cancellationToken);
            return ticket is null ? NotFound() : Ok(ticket);
        }

        [HttpPost("{id:int}/cancel")]
        [EndpointSummary("Cancel an active reservation and release its place")]
        [ProducesResponseType<GetReservation>(StatusCodes.Status200OK, "application/json")]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
        public async Task<ActionResult<GetReservation>> CancelReservation(
            [Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
        {
            var reservation = await _reservations.CancelReservation(id, cancellationToken);
            return reservation is null ? NotFound() : Ok(reservation);
        }
    }
}
