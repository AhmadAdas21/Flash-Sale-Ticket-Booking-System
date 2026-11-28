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
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<Events>().HasIndex(e => e.EventId);
        }
    }
}
