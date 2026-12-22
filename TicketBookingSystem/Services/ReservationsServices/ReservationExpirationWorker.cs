using Microsoft.EntityFrameworkCore;
using TicketBookingSystem.DataBase;
using TicketBookingSystem.Models;
using BookingDbContext = TicketBookingSystem.DataBase.DataBase;

namespace TicketBookingSystem.Services.ReservationsServices
{
    public class ReservationExpirationWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ReservationExpirationWorker> _logger;

        public ReservationExpirationWorker(IServiceScopeFactory scopeFactory, ILogger<ReservationExpirationWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
            do
            {
                try
                {
                    await using var scope = _scopeFactory.CreateAsyncScope();
                    var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
                    await db.ReservationsDb
                        .Where(r => r.Status == ReservationStatus.Pending && r.ExpiresAtUnixSeconds <= DatabaseClock.UnixSeconds())
                        .ExecuteUpdateAsync(update => update.SetProperty(r => r.Status, ReservationStatus.Expired), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Could not mark expired reservations. Capacity still excludes expired holds.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
