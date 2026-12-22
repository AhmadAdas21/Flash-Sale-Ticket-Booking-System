using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using TicketBookingSystem.Dtos.Ticket;
using TicketBookingSystem.Models;

namespace TicketBookingSystem.Swagger
{
    public class TicketRequestSchemaFilter : ISchemaFilter
    {
        public void Apply(OpenApiSchema schema, SchemaFilterContext context)
        {
            if (!typeof(TicketRequest).IsAssignableFrom(context.Type))
                return;

            schema.Required.Add("eventId");
            schema.Required.Add("eventgoerId");
            schema.Properties["ticketPrice"].Minimum = 0;
            schema.Properties["ticketPrice"].Description = "Use 0 for a free ticket.";
            schema.Example = new OpenApiObject
            {
                ["eventId"] = new OpenApiInteger(1),
                ["eventgoerId"] = new OpenApiInteger(1),
                ["category"] = new OpenApiString(nameof(TicketCategory.VIP)),
                ["ticketPrice"] = new OpenApiDouble(12.50)
            };
        }
    }
}
