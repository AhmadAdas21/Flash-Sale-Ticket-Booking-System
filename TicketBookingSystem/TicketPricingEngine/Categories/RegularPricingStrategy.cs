using TicketBookingSystem.Models;
using TicketBookingSystem.TicketPricingEngine.interfaces;

namespace TicketBookingSystem.TicketPricingEngine.Categories
{
    public class RegularPricingStrategy : ITicketPricingStrategy
    {
        public TicketCategory Category => TicketCategory.Regular;

        public decimal CalculatePrice(decimal basePrice) => basePrice;
    }
}
