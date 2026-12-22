using System.ComponentModel.DataAnnotations;

namespace TicketBookingSystem.Dtos.Event
{
    public abstract record EventRequest : IValidatableObject
    {
        [Required, StringLength(50)]
        public string EventName { get; set; } = string.Empty;

        [Required, StringLength(500)]
        public string EventDescription { get; set; } = string.Empty;

        [Required, StringLength(50)]
        public string EventCategory { get; set; } = string.Empty;

        [Required, StringLength(50)]
        public string EventType { get; set; } = string.Empty;

        [Required, Range(typeof(decimal), "0", "79228162514264337593543950335")]
        public decimal? BasePrice { get; set; }

        [Required, Range(0, int.MaxValue)]
        public int? RegularCapacity { get; set; }

        [Required, Range(0, int.MaxValue)]
        public int? VipCapacity { get; set; }

        [Required, Range(0, int.MaxValue)]
        public int? VvipCapacity { get; set; }

        public DateTime EventDate { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (EventDate == default)
                yield return new ValidationResult("Event date is required.", [nameof(EventDate)]);

            if (StartTime == default)
                yield return new ValidationResult("Start time is required.", [nameof(StartTime)]);

            if (EndTime <= StartTime)
                yield return new ValidationResult("End time must be after start time.", [nameof(EndTime)]);
        }
    }
}
