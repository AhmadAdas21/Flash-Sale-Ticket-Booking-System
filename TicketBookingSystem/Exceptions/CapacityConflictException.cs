namespace TicketBookingSystem.Exceptions
{
    public class CapacityConflictException : Exception
    {
        public CapacityConflictException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
