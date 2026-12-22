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

            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await using (var reader = await command.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    columns.Add(reader.GetString(1));
                }
            }

            if (!columns.Contains("BasePrice"))
            {
                // Preserve the previous global base price for existing events.
                await db.Database.ExecuteSqlRawAsync(
                    "ALTER TABLE \"EventsDb\" ADD COLUMN \"BasePrice\" TEXT NOT NULL DEFAULT '10.0';");
            }

            var capacityUpgrades = new[]
            {
                (Column: "RegularCapacity", Sql: """
                    ALTER TABLE "EventsDb" ADD COLUMN "RegularCapacity" INTEGER NOT NULL DEFAULT 0;
                    UPDATE "EventsDb" SET "RegularCapacity" =
                        (SELECT COUNT(*) FROM "TicketsDb" WHERE "EventId" = "EventsDb"."EventId" AND "Categories" = 0);
                    """),
                (Column: "VipCapacity", Sql: """
                    ALTER TABLE "EventsDb" ADD COLUMN "VipCapacity" INTEGER NOT NULL DEFAULT 0;
                    UPDATE "EventsDb" SET "VipCapacity" =
                        (SELECT COUNT(*) FROM "TicketsDb" WHERE "EventId" = "EventsDb"."EventId" AND "Categories" = 1);
                    """),
                (Column: "VvipCapacity", Sql: """
                    ALTER TABLE "EventsDb" ADD COLUMN "VvipCapacity" INTEGER NOT NULL DEFAULT 0;
                    UPDATE "EventsDb" SET "VvipCapacity" =
                        (SELECT COUNT(*) FROM "TicketsDb" WHERE "EventId" = "EventsDb"."EventId" AND "Categories" = 2);
                    """)
            };
            foreach (var upgrade in capacityUpgrades)
            {
                if (!columns.Contains(upgrade.Column))
                    await db.Database.ExecuteSqlRawAsync(upgrade.Sql);
            }

            await db.Database.ExecuteSqlRawAsync(CapacityConstraints);
            await transaction.CommitAsync();
        }

        // SQLite serializes writes. Checking capacity inside the writing statement prevents
        // concurrent requests and separate application instances from overselling.
        private const string CapacityConstraints = """
            CREATE INDEX IF NOT EXISTS "IX_TicketsDb_EventId_Category" ON "TicketsDb" ("EventId", "Categories");

            CREATE TRIGGER IF NOT EXISTS "Tickets_Capacity_Insert"
            BEFORE INSERT ON "TicketsDb"
            WHEN (
                SELECT CASE NEW."Categories"
                    WHEN 0 THEN "RegularCapacity"
                    WHEN 1 THEN "VipCapacity"
                    WHEN 2 THEN "VvipCapacity"
                    ELSE 0 END
                FROM "EventsDb" WHERE "EventId" = NEW."EventId"
            ) <= (
                SELECT COUNT(*) FROM "TicketsDb"
                WHERE "EventId" = NEW."EventId" AND "Categories" = NEW."Categories"
            )
            BEGIN
                SELECT RAISE(ABORT, 'ticket_capacity_exceeded');
            END;

            CREATE TRIGGER IF NOT EXISTS "Tickets_Capacity_Update"
            BEFORE UPDATE OF "EventId", "Categories" ON "TicketsDb"
            WHEN (NEW."EventId" <> OLD."EventId" OR NEW."Categories" <> OLD."Categories")
            AND (
                SELECT CASE NEW."Categories"
                    WHEN 0 THEN "RegularCapacity"
                    WHEN 1 THEN "VipCapacity"
                    WHEN 2 THEN "VvipCapacity"
                    ELSE 0 END
                FROM "EventsDb" WHERE "EventId" = NEW."EventId"
            ) <= (
                SELECT COUNT(*) FROM "TicketsDb"
                WHERE "EventId" = NEW."EventId" AND "Categories" = NEW."Categories"
                    AND "TicketId" <> OLD."TicketId"
            )
            BEGIN
                SELECT RAISE(ABORT, 'ticket_capacity_exceeded');
            END;

            CREATE TRIGGER IF NOT EXISTS "Events_Capacity_Insert"
            BEFORE INSERT ON "EventsDb"
            WHEN NEW."RegularCapacity" < 0 OR NEW."VipCapacity" < 0 OR NEW."VvipCapacity" < 0
            BEGIN
                SELECT RAISE(ABORT, 'event_capacity_below_sales');
            END;

            CREATE TRIGGER IF NOT EXISTS "Events_Capacity_Update"
            BEFORE UPDATE OF "RegularCapacity", "VipCapacity", "VvipCapacity" ON "EventsDb"
            WHEN NEW."RegularCapacity" < (
                SELECT COUNT(*) FROM "TicketsDb" WHERE "EventId" = OLD."EventId" AND "Categories" = 0
            ) OR NEW."VipCapacity" < (
                SELECT COUNT(*) FROM "TicketsDb" WHERE "EventId" = OLD."EventId" AND "Categories" = 1
            ) OR NEW."VvipCapacity" < (
                SELECT COUNT(*) FROM "TicketsDb" WHERE "EventId" = OLD."EventId" AND "Categories" = 2
            )
            BEGIN
                SELECT RAISE(ABORT, 'event_capacity_below_sales');
            END;
            """;
    }
}
