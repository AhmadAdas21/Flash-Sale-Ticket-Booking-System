using System.ComponentModel.DataAnnotations;
using TicketBookingSystem.Models;
using TicketBookingSystem.TicketPricingEngine.interfaces;

namespace TicketBookingSystem.TicketPricingEngine
{
    public class TicketPriceCalculator : ITicketPricingEngine
    {
        private readonly IReadOnlyDictionary<TicketCategory, ITicketPricingStrategy> _strategies;

        public TicketPriceCalculator(IEnumerable<ITicketPricingStrategy> strategies)
        {
            _strategies = strategies.ToDictionary(strategy => strategy.Category);
        }

        public decimal CalculatePrice(TicketCategory category, decimal basePrice)
        {
            if (basePrice < 0)
                throw new ValidationException("Base price cannot be negative.");

            if (!_strategies.TryGetValue(category, out var strategy))
                throw new ArgumentOutOfRangeException(nameof(category), category, "Unsupported ticket category.");

            try
            {
                return decimal.Round(strategy.CalculatePrice(basePrice), 2, MidpointRounding.AwayFromZero);
            }
            catch (OverflowException)
            {
                throw new ValidationException("The calculated ticket price exceeds the supported decimal range.");
            }
        }
    }
}
