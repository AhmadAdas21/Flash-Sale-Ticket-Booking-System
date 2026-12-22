using Microsoft.EntityFrameworkCore;
using TicketBookingSystem.Models;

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

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Events>().HasKey(e => e.EventId);
            modelBuilder.Entity<Events>().Property(e => e.BasePrice).HasDefaultValue(10m);
            modelBuilder.Entity<Eventgoer>().HasKey(g => g.EventgoerId);

            var ticket = modelBuilder.Entity<Tickets>();
            ticket.HasKey(t => t.TicketId);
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
