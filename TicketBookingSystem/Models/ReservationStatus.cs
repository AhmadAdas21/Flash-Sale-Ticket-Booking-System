using System.Text.Json.Serialization;

namespace TicketBookingSystem.Models
{
    [JsonConverter(typeof(JsonStringEnumConverter<ReservationStatus>))]
    public enum ReservationStatus
    {
        Pending = 0,
        Confirmed = 1,
        Expired = 2,
        Cancelled = 3
    }
}
