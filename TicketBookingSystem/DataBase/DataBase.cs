using Microsoft.EntityFrameworkCore;
using TicketBookingSystem.Models;
using Microsoft.Data.Sqlite;
using TicketBookingSystem.Exceptions;

namespace TicketBookingSystem.DataBase
{
    public class DataBase : DbContext
    {
        public DataBase(DbContextOptions<DataBase> options) : base(options)
        {
        }

        public DbSet<Events> EventsDb { get; set; }
        public DbSet<Tickets> TicketsDb { get; set; }
        public DbSet<Eventgoer> EventgoersDb { get; set; }
        public DbSet<TicketReservation> ReservationsDb { get; set; }

        public override async Task<int> SaveChangesAsync(
            bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            try
            {
                return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 1811 } sqlite &&
                sqlite.Message.Contains("ticket_capacity_exceeded", StringComparison.Ordinal))
            {
                throw new CapacityConflictException("The selected ticket category is sold out for this event.", ex);
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 1811 } sqlite &&
                sqlite.Message.Contains("event_capacity_below_sales", StringComparison.Ordinal))
            {
                throw new CapacityConflictException("Capacity cannot be lower than confirmed tickets plus active reservations.", ex);
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 1811 } sqlite &&
                sqlite.Message.Contains("active_reservation_conflict", StringComparison.Ordinal))
            {
                throw new ReservationConflictException("An active reservation prevents this operation.");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.HasDbFunction(typeof(DatabaseClock).GetMethod(nameof(DatabaseClock.UnixSeconds))!)
                .HasName("unixepoch").IsBuiltIn();

            modelBuilder.Entity<Events>().HasKey(e => e.EventId);
            modelBuilder.Entity<Events>().Property(e => e.BasePrice).HasDefaultValue(10m);
            modelBuilder.Entity<Eventgoer>().HasKey(g => g.EventgoerId);

            var ticket = modelBuilder.Entity<Tickets>();
            ticket.HasKey(t => t.TicketId);
            ticket.HasIndex(t => new { t.EventId, t.Category }).HasDatabaseName("IX_TicketsDb_EventId_Category");
            ticket.Property(t => t.Category).HasColumnName("Categories").HasConversion<int>();

            ticket.HasOne(t => t.Event)
                .WithMany(e => e.Tickets)
                .HasForeignKey(t => t.EventId)
                .OnDelete(DeleteBehavior.Restrict);

            var reservation = modelBuilder.Entity<TicketReservation>();
            reservation.HasKey(r => r.ReservationId);
            reservation.HasIndex(r => new { r.EventId, r.Category, r.Status, r.ExpiresAtUnixSeconds });
            reservation.HasIndex(r => new { r.Status, r.ExpiresAtUnixSeconds });
            reservation.HasIndex(r => r.EventgoerId);
            reservation.HasIndex(r => r.TicketId).IsUnique();
            reservation.HasOne(r => r.Event).WithMany(e => e.Reservations)
                .HasForeignKey(r => r.EventId).OnDelete(DeleteBehavior.Cascade);
            reservation.HasOne(r => r.Eventgoer).WithMany()
                .HasForeignKey(r => r.EventgoerId).OnDelete(DeleteBehavior.Cascade);
            reservation.HasOne(r => r.Ticket).WithMany()
                .HasForeignKey(r => r.TicketId).OnDelete(DeleteBehavior.SetNull);

            ticket.HasOne(t => t.Eventgoer)
                .WithMany(g => g.Tickets)
                .HasForeignKey(t => t.EventgoerId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
