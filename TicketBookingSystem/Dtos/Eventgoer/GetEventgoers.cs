namespace TicketBookingSystem.Dtos.Eventgoer
{
    public record GetEventgoers
    {
        public int EventgoerId { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
    }
}
