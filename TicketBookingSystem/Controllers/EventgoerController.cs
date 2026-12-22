using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TicketBookingSystem.Dtos.Eventgoer;
using TicketBookingSystem.Interfaces;

namespace TicketBookingSystem.Controllers
{
    [ApiController]
    [Route("feature/eventgoer")]
    [Tags("Eventgoers")]
    public class EventgoerController : ControllerBase
    {
        private readonly IEventgoerServices _queries;
        private readonly IEventgoerCommands _commands;

        public EventgoerController(IEventgoerServices queries, IEventgoerCommands commands)
        {
            _queries = queries;
            _commands = commands;
        }

        [HttpGet]
        [EndpointSummary("List all eventgoers")]
        [ProducesResponseType<List<GetEventgoers>>(StatusCodes.Status200OK, "application/json")]
        public Task<List<GetEventgoers>> GetAllEventgoers(CancellationToken cancellationToken)
        {
            return _queries.GetAllEventgoers(cancellationToken);
        }

        [HttpGet("{id:int}")]
        [EndpointSummary("Get an eventgoer by ID")]
        [ProducesResponseType<GetEventgoers>(StatusCodes.Status200OK, "application/json")]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        public async Task<ActionResult<GetEventgoers>> GetEventgoerById(
            [Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
        {
            var eventgoer = await _queries.GetEventgoerById(id, cancellationToken);
            return eventgoer is null ? NotFound() : Ok(eventgoer);
        }

        [HttpGet("search")]
        [EndpointSummary("Search eventgoers by name")]
        [EndpointDescription("Matches part of the first name, last name or full name.")]
        [ProducesResponseType<List<GetEventgoers>>(StatusCodes.Status200OK, "application/json")]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        public Task<List<GetEventgoers>> GetEventgoersByName(
            [FromQuery, Required] string name, CancellationToken cancellationToken)
        {
            return _queries.GetEventgoersByName(name, cancellationToken);
        }

        [HttpPost]
        [EndpointSummary("Create an eventgoer")]
        [Consumes("application/json")]
        [ProducesResponseType<GetEventgoers>(StatusCodes.Status201Created, "application/json")]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        public async Task<ActionResult<GetEventgoers>> CreateEventgoer(
            [FromBody, Required] CreateEventgoer request, CancellationToken cancellationToken)
        {
            try
            {
                var eventgoer = await _commands.CreateEventgoer(request, cancellationToken);
                return CreatedAtAction(nameof(GetEventgoerById), new { id = eventgoer.EventgoerId }, eventgoer);
            }
            catch (ValidationException ex)
            {
                return InvalidEventgoer(ex);
            }
        }

        [HttpPut("{id:int}")]
        [EndpointSummary("Update an eventgoer")]
        [EndpointDescription("Provide the first name, last name and email. Omitting the phone number clears it.")]
        [Consumes("application/json")]
        [ProducesResponseType<GetEventgoers>(StatusCodes.Status200OK, "application/json")]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        public async Task<ActionResult<GetEventgoers>> UpdateEventgoer(
            [Range(1, int.MaxValue)] int id, [FromBody, Required] UpdateEventgoer request,
            CancellationToken cancellationToken)
        {
            try
            {
                var eventgoer = await _commands.UpdateEventgoer(id, request, cancellationToken);
                return eventgoer is null ? NotFound() : Ok(eventgoer);
            }
            catch (ValidationException ex)
            {
                return InvalidEventgoer(ex);
            }
        }

        [HttpDelete("{id:int}")]
        [EndpointSummary("Delete an eventgoer")]
        [EndpointDescription("Eventgoers with booked tickets cannot be deleted.")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
        public async Task<IActionResult> DeleteEventgoerById(
            [Range(1, int.MaxValue)] int id, CancellationToken cancellationToken)
        {
            var result = await _commands.DeleteEventgoerById(id, cancellationToken);
            return result switch
            {
                DeleteEventgoerResult.Deleted => NoContent(),
                DeleteEventgoerResult.NotFound => NotFound(),
                DeleteEventgoerResult.HasTickets => Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Cannot delete an eventgoer with booked tickets."),
                _ => throw new InvalidOperationException($"Unexpected deletion result: {result}")
            };
        }

        private ActionResult InvalidEventgoer(ValidationException exception)
        {
            foreach (var field in exception.ValidationResult.MemberNames.DefaultIfEmpty(string.Empty))
                ModelState.AddModelError(field, exception.Message);

            return ValidationProblem(ModelState);
        }
    }
}
