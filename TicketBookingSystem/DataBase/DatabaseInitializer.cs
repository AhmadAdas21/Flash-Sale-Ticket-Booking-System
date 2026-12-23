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

            await db.Database.ExecuteSqlRawAsync(ReservationSchema);
            await db.Database.ExecuteSqlRawAsync(CapacityConstraints);
            await transaction.CommitAsync();
        }

        private const string ReservationSchema = """
            CREATE TABLE IF NOT EXISTS "ReservationsDb" (
                "ReservationId" INTEGER NOT NULL CONSTRAINT "PK_ReservationsDb" PRIMARY KEY AUTOINCREMENT,
                "EventId" INTEGER NOT NULL,
                "EventgoerId" INTEGER NOT NULL,
                "Category" INTEGER NOT NULL,
                "TicketPrice" TEXT NOT NULL,
                "ExpiresAtUnixSeconds" INTEGER NOT NULL,
                "Status" INTEGER NOT NULL,
                "TicketId" INTEGER NULL,
                FOREIGN KEY ("EventId") REFERENCES "EventsDb" ("EventId") ON DELETE CASCADE,
                FOREIGN KEY ("EventgoerId") REFERENCES "EventgoersDb" ("EventgoerId") ON DELETE CASCADE,
                FOREIGN KEY ("TicketId") REFERENCES "TicketsDb" ("TicketId") ON DELETE SET NULL
            );
            CREATE INDEX IF NOT EXISTS "IX_ReservationsDb_EventId_Category_Status_ExpiresAtUnixSeconds"
                ON "ReservationsDb" ("EventId", "Category", "Status", "ExpiresAtUnixSeconds");
            CREATE INDEX IF NOT EXISTS "IX_ReservationsDb_Status_ExpiresAtUnixSeconds"
                ON "ReservationsDb" ("Status", "ExpiresAtUnixSeconds");
            CREATE INDEX IF NOT EXISTS "IX_ReservationsDb_EventgoerId" ON "ReservationsDb" ("EventgoerId");
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_ReservationsDb_TicketId" ON "ReservationsDb" ("TicketId");
            """;

        // SQLite serializes writes. Checking capacity inside the writing statement prevents
        // concurrent requests and separate application instances from overselling.
        private const string CapacityConstraints = """
            CREATE INDEX IF NOT EXISTS "IX_TicketsDb_EventId_Category" ON "TicketsDb" ("EventId", "Categories");
            DROP TRIGGER IF EXISTS "Tickets_Capacity_Insert";
            DROP TRIGGER IF EXISTS "Tickets_Capacity_Update";
            DROP TRIGGER IF EXISTS "Events_Capacity_Update";
            DROP TRIGGER IF EXISTS "Reservations_Capacity_Insert";
            DROP TRIGGER IF EXISTS "Reservations_Capacity_Update";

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
            ) + (
                SELECT COUNT(*) FROM "ReservationsDb"
                WHERE "EventId" = NEW."EventId" AND "Category" = NEW."Categories"
                    AND "Status" = 0 AND "ExpiresAtUnixSeconds" > unixepoch()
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
            ) + (
                SELECT COUNT(*) FROM "ReservationsDb"
                WHERE "EventId" = NEW."EventId" AND "Category" = NEW."Categories"
                    AND "Status" = 0 AND "ExpiresAtUnixSeconds" > unixepoch()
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
            ) + (
                SELECT COUNT(*) FROM "ReservationsDb" WHERE "EventId" = OLD."EventId" AND "Category" = 0
                    AND "Status" = 0 AND "ExpiresAtUnixSeconds" > unixepoch()
            ) OR NEW."VipCapacity" < (
                SELECT COUNT(*) FROM "TicketsDb" WHERE "EventId" = OLD."EventId" AND "Categories" = 1
            ) + (
                SELECT COUNT(*) FROM "ReservationsDb" WHERE "EventId" = OLD."EventId" AND "Category" = 1
                    AND "Status" = 0 AND "ExpiresAtUnixSeconds" > unixepoch()
            ) OR NEW."VvipCapacity" < (
                SELECT COUNT(*) FROM "TicketsDb" WHERE "EventId" = OLD."EventId" AND "Categories" = 2
            ) + (
                SELECT COUNT(*) FROM "ReservationsDb" WHERE "EventId" = OLD."EventId" AND "Category" = 2
                    AND "Status" = 0 AND "ExpiresAtUnixSeconds" > unixepoch()
            )
            BEGIN
                SELECT RAISE(ABORT, 'event_capacity_below_sales');
            END;

            CREATE TRIGGER IF NOT EXISTS "Reservations_Active_Insert"
            BEFORE INSERT ON "ReservationsDb"
            WHEN NEW."Status" <> 0 OR NEW."ExpiresAtUnixSeconds" <= unixepoch()
            BEGIN
                SELECT RAISE(ABORT, 'active_reservation_conflict');
            END;

            CREATE TRIGGER "Reservations_Capacity_Insert"
            BEFORE INSERT ON "ReservationsDb"
            WHEN (
                SELECT CASE NEW."Category"
                    WHEN 0 THEN "RegularCapacity" WHEN 1 THEN "VipCapacity" WHEN 2 THEN "VvipCapacity" ELSE 0 END
                FROM "EventsDb" WHERE "EventId" = NEW."EventId"
            ) <= (
                SELECT COUNT(*) FROM "TicketsDb"
                WHERE "EventId" = NEW."EventId" AND "Categories" = NEW."Category"
            ) + (
                SELECT COUNT(*) FROM "ReservationsDb"
                WHERE "EventId" = NEW."EventId" AND "Category" = NEW."Category"
                    AND "Status" = 0 AND "ExpiresAtUnixSeconds" > unixepoch()
            )
            BEGIN
                SELECT RAISE(ABORT, 'ticket_capacity_exceeded');
            END;

            CREATE TRIGGER "Reservations_Capacity_Update"
            BEFORE UPDATE OF "Status", "ExpiresAtUnixSeconds", "EventId", "Category" ON "ReservationsDb"
            WHEN NEW."Status" = 0 AND NEW."ExpiresAtUnixSeconds" > unixepoch()
            AND (
                SELECT CASE NEW."Category"
                    WHEN 0 THEN "RegularCapacity" WHEN 1 THEN "VipCapacity" WHEN 2 THEN "VvipCapacity" ELSE 0 END
                FROM "EventsDb" WHERE "EventId" = NEW."EventId"
            ) <= (
                SELECT COUNT(*) FROM "TicketsDb"
                WHERE "EventId" = NEW."EventId" AND "Categories" = NEW."Category"
            ) + (
                SELECT COUNT(*) FROM "ReservationsDb"
                WHERE "EventId" = NEW."EventId" AND "Category" = NEW."Category"
                    AND "Status" = 0 AND "ExpiresAtUnixSeconds" > unixepoch()
                    AND "ReservationId" <> OLD."ReservationId"
            )
            BEGIN
                SELECT RAISE(ABORT, 'ticket_capacity_exceeded');
            END;

            CREATE TRIGGER IF NOT EXISTS "Events_ActiveReservations_Delete"
            BEFORE DELETE ON "EventsDb"
            WHEN EXISTS (
                SELECT 1 FROM "ReservationsDb" WHERE "EventId" = OLD."EventId"
                    AND "Status" = 0 AND "ExpiresAtUnixSeconds" > unixepoch()
            )
            BEGIN
                SELECT RAISE(ABORT, 'active_reservation_conflict');
            END;

            CREATE TRIGGER IF NOT EXISTS "Eventgoers_ActiveReservations_Delete"
            BEFORE DELETE ON "EventgoersDb"
            WHEN EXISTS (
                SELECT 1 FROM "ReservationsDb" WHERE "EventgoerId" = OLD."EventgoerId"
                    AND "Status" = 0 AND "ExpiresAtUnixSeconds" > unixepoch()
            )
            BEGIN
                SELECT RAISE(ABORT, 'active_reservation_conflict');
            END;
            """;
    }
}
