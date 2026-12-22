using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using TicketBookingSystem.Dtos.Ticket;
using TicketBookingSystem.Interfaces;
using TicketBookingSystem.Models;
using TicketBookingSystem.Services.TicketsServices;
using Xunit;
using BookingDbContext = TicketBookingSystem.DataBase.DataBase;

namespace TicketBookingSystem.Tests;

public sealed class TicketServicesTests : IDisposable
{
    private readonly BookingDbContext _db;
    private readonly ITicketServices _queries;
    private readonly ITicketCommands _commands;

    public TicketServicesTests()
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseSqlite("Data Source=:memory:;Foreign Keys=True")
            .Options;
        _db = new BookingDbContext(options);
        _db.Database.OpenConnection();
        _db.Database.EnsureCreated();
        _db.EventsDb.AddRange(
            new Events { EventId = 10, EventName = "Concert" },
            new Events { EventId = 20, EventName = "Film" });
        _db.EventgoersDb.AddRange(
            new Eventgoer { EventgoerId = 30 },
            new Eventgoer { EventgoerId = 40 });
        _db.SaveChanges();
        _db.ChangeTracker.Clear();

        var service = new TicketServices(_db);
        _queries = service;
        _commands = service;
    }

    public void Dispose() => _db.Dispose();

    private static CreateTicket NewTicket(int eventId = 10, int guestId = 30) => new()
    {
        EventId = eventId,
        EventgoerId = guestId,
        TicketPrice = 12.50m,
        Category = TicketCategory.VIP
    };

    private static UpdateTicket RevisedTicket() => new()
    {
        EventId = 20,
        EventgoerId = 40,
        TicketPrice = 0m,
        Category = TicketCategory.Regular
    };

    [Fact]
    public async Task CreateAndUpdatePersistFieldsAndKeepTicketId()
    {
        var created = await _commands.CreateTicket(NewTicket(), default);
        Assert.True(created.TicketId > 0);
        Assert.Equal("Concert", created.EventName);
        Assert.Equal(TicketCategory.VIP, created.Category);
        Assert.Equal(12.50m, created.TicketPrice);
        _db.ChangeTracker.Clear();
        Assert.Equal(created, await _queries.GetTicketById(created.TicketId, default));

        var updated = await _commands.UpdateTicket(created.TicketId, RevisedTicket(), default);
        Assert.NotNull(updated);
        Assert.Equal(created.TicketId, updated.TicketId);
        Assert.Equal(20, updated.EventId);
        Assert.Equal("Film", updated.EventName);
        Assert.Equal(40, updated.EventgoerId);
        Assert.Equal(TicketCategory.Regular, updated.Category);
        Assert.Equal(0m, updated.TicketPrice);
        _db.ChangeTracker.Clear();
        Assert.Equal(updated, Assert.Single(await _queries.GetAllTickets(default)));
    }

    [Fact]
    public async Task FiltersKeepMultipleTicketsForTheSameGuestAndEvent()
    {
        var first = await _commands.CreateTicket(NewTicket(), default);
        var second = await _commands.CreateTicket(NewTicket(), default);
        var otherGuest = await _commands.CreateTicket(NewTicket(guestId: 40), default);
        var otherEvent = await _commands.CreateTicket(NewTicket(eventId: 20), default);
        _db.ChangeTracker.Clear();

        Assert.NotEqual(first.TicketId, second.TicketId);
        var all = await _queries.GetAllTickets(default);
        var byEvent = await _queries.GetTicketsByEventId(10, default);
        var byGuest = await _queries.GetTicketsByEventgoerId(30, default);
        Assert.Equal(new[] { first, second, otherGuest, otherEvent }, all);
        Assert.Equal(new[] { first, second, otherGuest }, byEvent);
        Assert.Equal(new[] { first, second, otherEvent }, byGuest);
        Assert.Empty(await _queries.GetTicketsByEventId(99, default));
        Assert.Empty(await _queries.GetTicketsByEventgoerId(99, default));
        Assert.Empty(_db.ChangeTracker.Entries());
    }

    [Fact]
    public async Task ReadReflectsCurrentEventNameAfterRename()
    {
        var created = await _commands.CreateTicket(NewTicket(), default);
        var concert = await _db.EventsDb.SingleAsync(e => e.EventId == created.EventId);
        concert.EventName = "Summer concert";
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        var result = await _queries.GetTicketById(created.TicketId, default);
        Assert.Equal("Summer concert", result?.EventName);
    }

    [Fact]
    public async Task DeleteRemovesOnlyTheTicketAndMissingTicketIsReported()
    {
        var created = await _commands.CreateTicket(NewTicket() with { TicketPrice = 0m }, default);
        Assert.Equal(0m, created.TicketPrice);
        Assert.Equal(DeleteTicketResult.Deleted, await _commands.DeleteTicketById(created.TicketId, default));
        Assert.True(await _db.EventsDb.AnyAsync(e => e.EventId == created.EventId));
        Assert.True(await _db.EventgoersDb.AnyAsync(g => g.EventgoerId == created.EventgoerId));
        Assert.Null(await _queries.GetTicketById(created.TicketId, default));
        Assert.Null(await _commands.UpdateTicket(created.TicketId, RevisedTicket(), default));
        Assert.Equal(DeleteTicketResult.NotFound, await _commands.DeleteTicketById(created.TicketId, default));
        Assert.False(await _db.TicketsDb.AnyAsync());
    }

    [Theory]
    [InlineData(99, 30, 10)]
    [InlineData(10, 99, 10)]
    [InlineData(10, 30, -1)]
    public async Task InvalidWritesLeaveExistingTicketUnchanged(int eventId, int guestId, int price)
    {
        var created = await _commands.CreateTicket(NewTicket(), default);
        var create = NewTicket(eventId, guestId) with { TicketPrice = price };
        var update = RevisedTicket() with { EventId = eventId, EventgoerId = guestId, TicketPrice = price };

        await Assert.ThrowsAsync<ValidationException>(() => _commands.CreateTicket(create, default));
        await Assert.ThrowsAsync<ValidationException>(() => _commands.UpdateTicket(created.TicketId, update, default));
        Assert.False(_db.ChangeTracker.HasChanges());
        Assert.Equal(created, Assert.Single(await _queries.GetAllTickets(default)));
    }

    [Fact]
    public async Task ReadQueriesRespectCancellation()
    {
        var cancelled = new CancellationToken(canceled: true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _queries.GetAllTickets(cancelled));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _queries.GetTicketById(1, cancelled));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _queries.GetTicketsByEventId(10, cancelled));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _queries.GetTicketsByEventgoerId(30, cancelled));
    }

    [Fact]
    public async Task CancelledCommandsLeaveDatabaseUnchanged()
    {
        var created = await _commands.CreateTicket(NewTicket(), default);
        var cancelled = new CancellationToken(canceled: true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _commands.CreateTicket(NewTicket(), cancelled));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _commands.UpdateTicket(created.TicketId, RevisedTicket(), cancelled));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _commands.DeleteTicketById(created.TicketId, cancelled));
        Assert.False(_db.ChangeTracker.HasChanges());
        Assert.Equal(created, Assert.Single(await _queries.GetAllTickets(default)));
    }
}
