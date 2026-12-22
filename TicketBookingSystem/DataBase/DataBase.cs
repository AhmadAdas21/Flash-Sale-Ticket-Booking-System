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
                throw new CapacityConflictException("Capacity must be non-negative and cannot be lower than the number of tickets already sold.", ex);
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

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

            ticket.HasOne(t => t.Eventgoer)
                .WithMany(g => g.Tickets)
                .HasForeignKey(t => t.EventgoerId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
