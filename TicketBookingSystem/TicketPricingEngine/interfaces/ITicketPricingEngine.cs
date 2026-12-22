using TicketBookingSystem.Models;

namespace TicketBookingSystem.TicketPricingEngine
{
    public interface ITicketPricingEngine
    {
        decimal CalculatePrice(TicketCategory category, decimal basePrice);
    }
}
