using Microsoft.Extensions.Options;
using TicketBookingSystem.Models;
using TicketBookingSystem.TicketPricingEngine.interfaces;

namespace TicketBookingSystem.TicketPricingEngine.Categories
{
    public class VvipPricingStrategy : ITicketPricingStrategy
    {
        private readonly TicketPricingOptions _options;

        public VvipPricingStrategy(IOptions<TicketPricingOptions> options)
        {
            _options = options.Value;
        }

        public TicketCategory Category => TicketCategory.VVIP;

        public decimal CalculatePrice(decimal basePrice) => basePrice * _options.VvipMultiplier;
    }
}
