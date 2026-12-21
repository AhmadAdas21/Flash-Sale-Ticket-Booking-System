namespace TicketBookingSystem.Models
{
    public class Eventgoer
    {
        public int EventgoerId { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }

        public ICollection<Tickets> Tickets { get; set; } = new List<Tickets>();
    }
}
