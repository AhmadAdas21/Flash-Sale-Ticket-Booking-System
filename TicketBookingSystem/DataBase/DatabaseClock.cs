namespace TicketBookingSystem.DataBase
{
    public static class DatabaseClock
    {
        // EF Core translates this method to the SQLite server clock.
        public static long UnixSeconds() => throw new NotSupportedException("Use this method in database queries.");
    }
}
