using System.ComponentModel.DataAnnotations;

namespace TicketBookingSystem.Dtos.Eventgoer
{
    public abstract record EventgoerRequest
    {
        [Required]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        public string LastName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Phone]
        public string? PhoneNumber { get; set; }
    }
}
