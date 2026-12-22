using System.ComponentModel.DataAnnotations;
using TicketBookingSystem.Models;

namespace TicketBookingSystem.Dtos.Ticket
{
    public abstract record TicketRequest : IValidatableObject
    {
        [Range(1, int.MaxValue)]
        public int EventId { get; set; }

        [Range(1, int.MaxValue)]
        public int EventgoerId { get; set; }

        [Required, EnumDataType(typeof(TicketCategory))]
        public TicketCategory? Category { get; set; }

        // Retained for existing callers. The server calculates the persisted price from the category.
        public decimal? TicketPrice { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (TicketPrice < 0)
                yield return new ValidationResult("Ticket price cannot be negative.", [nameof(TicketPrice)]);
        }
    }
}
