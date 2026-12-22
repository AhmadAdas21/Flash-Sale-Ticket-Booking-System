using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TicketBookingSystem.Dtos.Event;
using TicketBookingSystem.Interfaces;

namespace TicketBookingSystem.Controllers
{
    [ApiController]
    [Route("feature/event")]
    [Tags("Events")]
    public class EventController : ControllerBase
    {
        private readonly IEventServices _queries;
        private readonly IEventCommands _commands;

        public EventController(IEventServices queries, IEventCommands commands)
        {
            _queries = queries;
            _commands = commands;
        }

        [HttpGet]
        public Task<List<GetEvents>> GetAllEvents(CancellationToken cancellationToken)
        {
            return _queries.GetAllEvents(cancellationToken);
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<GetEvents>> GetEventById(int id, CancellationToken cancellationToken)
        {
            var result = await _queries.GetEventById(id, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }

        [HttpGet("search")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public Task<List<GetEvents>> GetEventsByTitle([FromQuery, Required] string title, CancellationToken cancellationToken)
        {
            return _queries.GetEventsByTitle(title, cancellationToken);
        }

        [HttpPost]
        [EndpointSummary("Create an event with a base ticket price")]
        [ProducesResponseType(typeof(GetEvents), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<GetEvents>> CreateEvent([FromBody] CreateEvent request, CancellationToken cancellationToken)
        {
            var created = await _commands.CreateEvent(request, cancellationToken);
            return CreatedAtAction(nameof(GetEventById), new { id = created.EventId }, created);
        }

        [HttpPut("{id:int}")]
        [EndpointSummary("Update an event and its base ticket price")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<GetEvents>> UpdateEvent(int id, [FromBody] UpdateEvent request, CancellationToken cancellationToken)
        {
            var updated = await _commands.UpdateEvent(id, request, cancellationToken);
            return updated is null ? NotFound() : Ok(updated);
        }

        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> DeleteEventById(int id, CancellationToken cancellationToken)
        {
            var result = await _commands.DeleteEventById(id, cancellationToken);
            return result switch
            {
                DeleteEventResult.Deleted => NoContent(),
                DeleteEventResult.NotFound => NotFound(),
                DeleteEventResult.HasTickets => Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Cannot delete an event with booked tickets."),
                _ => throw new InvalidOperationException($"Unexpected deletion result: {result}")
            };
        }
    }
}
