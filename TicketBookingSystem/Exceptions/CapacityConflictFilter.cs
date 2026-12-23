using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace TicketBookingSystem.Exceptions
{
    public class CapacityConflictFilter : IExceptionFilter
    {
        public void OnException(ExceptionContext context)
        {
            if (context.Exception is not (CapacityConflictException or ReservationConflictException))
                return;

            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Booking conflict",
                Detail = context.Exception.Message,
                Instance = context.HttpContext.Request.Path
            };
            problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
            context.Result = new ObjectResult(problem)
            {
                StatusCode = StatusCodes.Status409Conflict,
                ContentTypes = { "application/problem+json" }
            };
            context.ExceptionHandled = true;
        }
    }
}
