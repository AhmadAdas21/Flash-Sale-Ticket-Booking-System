using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TicketBookingSystem.Dtos.Ticket;
using TicketBookingSystem.Interfaces;

namespace TicketBookingSystem.Controllers
{
    [ApiController]
    [Route("feature/ticket")]
    [Tags("Tickets")]
    public class TicketController : ControllerBase
    {
        private readonly ITicketServices _queries;
        private readonly ITicketCommands _commands;

        public TicketController(ITicketServices queries, ITicketCommands commands)
        {
            _queries = queries;
            _commands = commands;
        }

        [HttpGet]
        [EndpointSummary("List all tickets")]
        [ProducesResponseType<List<GetTickets>>(StatusCodes.Status200OK, "application/json")]
        public Task<List<GetTickets>> GetAllTickets(CancellationToken cancellationToken)
        {
            return _queries.GetAllTickets(cancellationToken);
        }

        [HttpGet("{id:int}")]
        [EndpointSummary("Get a ticket by ID")]
        [ProducesResponseType<GetTickets>(StatusCodes.Status200OK, "application/json")]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        public async Task<ActionResult<GetTickets>> GetTicketById(
            [Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
        {
            var ticket = await _queries.GetTicketById(id, cancellationToken);
            return ticket is null ? NotFound() : Ok(ticket);
        }

        [HttpGet("event/{eventId:int}")]
        [EndpointSummary("List tickets for an event")]
        [ProducesResponseType<List<GetTickets>>(StatusCodes.Status200OK, "application/json")]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        public Task<List<GetTickets>> GetTicketsByEventId(
            [Range(1, int.MaxValue)] int eventId, CancellationToken cancellationToken)
        {
            return _queries.GetTicketsByEventId(eventId, cancellationToken);
        }

        [HttpGet("eventgoer/{eventgoerId:int}")]
        [EndpointSummary("List tickets for an eventgoer")]
        [ProducesResponseType<List<GetTickets>>(StatusCodes.Status200OK, "application/json")]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        public Task<List<GetTickets>> GetTicketsByEventgoerId(
            [Range(1, int.MaxValue)] int eventgoerId, CancellationToken cancellationToken)
        {
            return _queries.GetTicketsByEventgoerId(eventgoerId, cancellationToken);
        }

        [HttpPost]
        [EndpointSummary("Create a confirmed ticket directly")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
        [EndpointDescription("Use an existing event ID and eventgoer ID. The price is the event base price multiplied by the category multiplier. The Location header links to the new ticket.")]
        [Consumes("application/json")]
        [ProducesResponseType<GetTickets>(StatusCodes.Status201Created, "application/json")]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        public async Task<ActionResult<GetTickets>> CreateTicket(
            [FromBody, Required] CreateTicket request, CancellationToken cancellationToken)
        {
            try
            {
                var ticket = await _commands.CreateTicket(request, cancellationToken);
                return CreatedAtAction(nameof(GetTicketById), new { id = ticket.TicketId }, ticket);
            }
            catch (ValidationException ex)
            {
                return InvalidTicket(ex);
            }
        }

        [HttpPut("{id:int}")]
        [EndpointSummary("Update a ticket")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
        [EndpointDescription("Provide eventId, eventgoerId and category. The price is recalculated using the event base price and the current category multiplier.")]
        [Consumes("application/json")]
        [ProducesResponseType<GetTickets>(StatusCodes.Status200OK, "application/json")]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        public async Task<ActionResult<GetTickets>> UpdateTicket(
            [Range(1, int.MaxValue)] int id, [FromBody, Required] UpdateTicket request, CancellationToken cancellationToken)
        {
            try
            {
                var ticket = await _commands.UpdateTicket(id, request, cancellationToken);
                return ticket is null ? NotFound() : Ok(ticket);
            }
            catch (ValidationException ex)
            {
                return InvalidTicket(ex);
            }
        }

        [HttpDelete("{id:int}")]
        [EndpointSummary("Delete a ticket")]
        [EndpointDescription("The event and eventgoer are preserved.")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        public async Task<IActionResult> DeleteTicketById(
            [Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
        {
            var result = await _commands.DeleteTicketById(id, cancellationToken);
            return result switch
            {
                DeleteTicketResult.Deleted => NoContent(),
                DeleteTicketResult.NotFound => NotFound(),
                _ => throw new InvalidOperationException($"Unexpected deletion result: {result}")
            };
        }

        private ActionResult InvalidTicket(ValidationException exception)
        {
            foreach (var field in exception.ValidationResult.MemberNames.DefaultIfEmpty(string.Empty))
                ModelState.AddModelError(field, exception.Message);

            return ValidationProblem(ModelState);
        }
    }
}
