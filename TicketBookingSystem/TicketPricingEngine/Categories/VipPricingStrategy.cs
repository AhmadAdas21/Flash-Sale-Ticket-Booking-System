using Microsoft.Extensions.Options;
using TicketBookingSystem.Models;
using TicketBookingSystem.TicketPricingEngine.interfaces;

namespace TicketBookingSystem.TicketPricingEngine.Categories
{
    public class VipPricingStrategy : ITicketPricingStrategy
    {
        private readonly TicketPricingOptions _options;

        public VipPricingStrategy(IOptions<TicketPricingOptions> options)
        {
            _options = options.Value;
        }

        public TicketCategory Category => TicketCategory.VIP;

        public decimal CalculatePrice(decimal basePrice) => basePrice * _options.VipMultiplier;
    }
}
