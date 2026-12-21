using System.Text.Json.Serialization;

namespace TicketBookingSystem.Models
{
    [JsonConverter(typeof(JsonStringEnumConverter<TicketCategory>))]
    public enum TicketCategory
    {
        Regular = 0,
        VIP = 1,
        VVIP = 2
    }
}
