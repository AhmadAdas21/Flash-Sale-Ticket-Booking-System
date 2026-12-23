using TicketBookingSystem.Models;

namespace TicketBookingSystem.TicketPricingEngine.interfaces
{
    public interface ITicketPricingStrategy
    {
        TicketCategory Category { get; }
        decimal CalculatePrice(decimal basePrice);
    }
}
