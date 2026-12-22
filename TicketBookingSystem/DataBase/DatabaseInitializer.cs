using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace TicketBookingSystem.DataBase
{
    public static class DatabaseInitializer
    {
        public static async Task InitializeDatabaseAsync(this DataBase db)
        {
            await db.Database.EnsureCreatedAsync();

            // EnsureCreated does not add columns to an existing SQLite database.
            await using var transaction = await db.Database.BeginTransactionAsync();
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.Transaction = transaction.GetDbTransaction();
            command.CommandText = "PRAGMA table_info(\"EventsDb\");";

            var hasBasePrice = false;
            await using (var reader = await command.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    if (reader.GetString(1).Equals("BasePrice", StringComparison.OrdinalIgnoreCase))
                        hasBasePrice = true;
                }
            }

            if (!hasBasePrice)
            {
                // Preserve the previous global base price for existing events.
                await db.Database.ExecuteSqlRawAsync(
                    "ALTER TABLE \"EventsDb\" ADD COLUMN \"BasePrice\" TEXT NOT NULL DEFAULT '10.0';");
            }

            await transaction.CommitAsync();
        }
    }
}
