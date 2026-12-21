using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using TicketBookingSystem.Dtos.Event;
using TicketBookingSystem.Interfaces;
using TicketBookingSystem.Models;
using TicketBookingSystem.Services.EventsServices;
using Xunit;
using BookingDbContext = TicketBookingSystem.DataBase.DataBase;

namespace TicketBookingSystem.Tests;

public sealed class EventCommandsTests : IDisposable
{
    private readonly BookingDbContext _db;
    private readonly IEventCommands _commands;

    public EventCommandsTests()
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseSqlite("Data Source=:memory:;Foreign Keys=True")
            .Options;
        _db = new BookingDbContext(options);
        _db.Database.OpenConnection();
        _db.Database.EnsureCreated();
        _commands = new EventServices(_db);
    }

    public void Dispose() => _db.Dispose();

    private static CreateEvent NewEvent() => new()
    {
        EventName = "Spring concert",
        EventDescription = "Live performance",
        EventCategory = "Music",
        EventType = "Outdoor",
        EventDate = new DateTime(2030, 4, 1),
        StartTime = new DateTime(2030, 4, 1, 18, 0, 0),
        EndTime = new DateTime(2030, 4, 1, 20, 0, 0)
    };

    private static UpdateEvent RevisedEvent() => new()
    {
        EventName = "Film premiere",
        EventDescription = "First screening",
        EventCategory = "Cinema",
        EventType = "Indoor",
        EventDate = new DateTime(2030, 5, 2),
        StartTime = new DateTime(2030, 5, 2, 19, 0, 0),
        EndTime = new DateTime(2030, 5, 2, 21, 0, 0)
    };

    [Fact]
    public async Task CreateEvent_ReturnsGeneratedIdAndPersistsFields()
    {
        var request = NewEvent();
        var created = await _commands.CreateEvent(request, default);

        Assert.True(created.EventId > 0);
        await AssertSaved(request, created);
    }

    [Fact]
    public async Task UpdateEvent_ReplacesFieldsAndKeepsId()
    {
        var created = await _commands.CreateEvent(NewEvent(), default);
        _db.ChangeTracker.Clear();
        var request = RevisedEvent();
        var updated = await _commands.UpdateEvent(created.EventId, request, default);

        Assert.NotNull(updated);
        Assert.Equal(created.EventId, updated.EventId);
        await AssertSaved(request, updated);
    }

    private async Task AssertSaved(EventRequest request, GetEvents result)
    {
        var saved = await _db.EventsDb.AsNoTracking().SingleAsync();
        Assert.Equal(request.EventName, saved.EventName);
        Assert.Equal(request.EventDescription, saved.EventDescription);
        Assert.Equal(request.EventCategory, saved.EventCategory);
        Assert.Equal(request.EventType, saved.EventType);
        Assert.Equal(request.EventDate, saved.EventDate);
        Assert.Equal(request.StartTime, saved.StartTime);
        Assert.Equal(request.EndTime, saved.EndTime);
        Assert.Equal(saved.EventId, result.EventId);
        Assert.Equal(result, await new EventServices(_db).GetEventById(saved.EventId, default));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task CreateEvent_RejectsEndAtOrBeforeStart(int minutes)
    {
        var request = NewEvent();
        request.EndTime = request.StartTime.AddMinutes(minutes);

        await Assert.ThrowsAsync<ValidationException>(() => _commands.CreateEvent(request, default));
        Assert.False(await _db.EventsDb.AnyAsync());
    }

    [Fact]
    public async Task UpdateEvent_RejectsBlankCategoryWithoutChangingEvent()
    {
        var original = NewEvent();
        var created = await _commands.CreateEvent(original, default);
        var invalid = RevisedEvent() with { EventCategory = " " };

        await Assert.ThrowsAsync<ValidationException>(() => _commands.UpdateEvent(created.EventId, invalid, default));
        Assert.False(_db.ChangeTracker.HasChanges());
        await AssertSaved(original, created);
    }

    [Fact]
    public async Task MissingEvent_CannotBeUpdatedOrDeleted()
    {
        Assert.Null(await _commands.UpdateEvent(99, RevisedEvent(), default));
        Assert.Equal(DeleteEventResult.NotFound, await _commands.DeleteEventById(99, default));
        Assert.False(await _db.EventsDb.AnyAsync());
    }

    [Fact]
    public async Task DeleteEventById_RemovesUnbookedEvent()
    {
        var created = await _commands.CreateEvent(NewEvent(), default);
        var result = await _commands.DeleteEventById(created.EventId, default);

        Assert.Equal(DeleteEventResult.Deleted, result);
        Assert.False(await _db.EventsDb.AnyAsync());
    }

    [Fact]
    public async Task DeleteEventById_PreservesEventAndTicketWhenBooked()
    {
        var created = await _commands.CreateEvent(NewEvent(), default);
        _db.TicketsDb.Add(new Tickets { EventId = created.EventId, Eventgoer = new Eventgoer() });
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        var result = await _commands.DeleteEventById(created.EventId, default);

        Assert.Equal(DeleteEventResult.HasTickets, result);
        Assert.True(await _db.EventsDb.AnyAsync(e => e.EventId == created.EventId));
        Assert.True(await _db.TicketsDb.AnyAsync(t => t.EventId == created.EventId));
    }

    [Fact]
    public async Task DeleteEventById_HandlesTicketBookedBetweenCheckAndSave()
    {
        var created = await _commands.CreateEvent(NewEvent(), default);
        BeforeSave(other => other.TicketsDb.Add(new Tickets
        {
            EventId = created.EventId,
            Eventgoer = new Eventgoer()
        }));

        var result = await _commands.DeleteEventById(created.EventId, default);

        Assert.Equal(DeleteEventResult.HasTickets, result);
        Assert.False(_db.ChangeTracker.HasChanges());
        Assert.True(await _db.EventsDb.AnyAsync(e => e.EventId == created.EventId));
        Assert.True(await _db.TicketsDb.AnyAsync(t => t.EventId == created.EventId));
    }

    [Fact]
    public async Task DeleteEventById_HandlesEventDeletedBetweenCheckAndSave()
    {
        var created = await _commands.CreateEvent(NewEvent(), default);
        BeforeSave(other => other.EventsDb.Remove(new Events { EventId = created.EventId }));

        var result = await _commands.DeleteEventById(created.EventId, default);

        Assert.Equal(DeleteEventResult.NotFound, result);
        Assert.False(_db.ChangeTracker.HasChanges());
        Assert.False(await _db.EventsDb.AnyAsync());
    }

    private void BeforeSave(Action<BookingDbContext> concurrentChange)
    {
        _db.SavingChanges += (_, _) =>
        {
            var options = new DbContextOptionsBuilder<BookingDbContext>()
                .UseSqlite(_db.Database.GetDbConnection())
                .Options;
            using var other = new BookingDbContext(options);
            concurrentChange(other);
            other.SaveChanges();
        };
    }

    [Fact]
    public async Task CancelledCommands_LeaveDatabaseUnchanged()
    {
        var original = NewEvent();
        var created = await _commands.CreateEvent(original, default);
        var cancelled = new CancellationToken(canceled: true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _commands.CreateEvent(NewEvent(), cancelled));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _commands.UpdateEvent(created.EventId, RevisedEvent(), cancelled));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _commands.DeleteEventById(created.EventId, cancelled));
        await AssertSaved(original, created);
    }
}
