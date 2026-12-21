using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TicketBookingSystem.Dtos.Ticket;
using TicketBookingSystem.Models;
using Xunit;
using BookingDbContext = TicketBookingSystem.DataBase.DataBase;

namespace TicketBookingSystem.Tests;

public class TicketContractTests
{
    [Theory]
    [InlineData(0, 2, nameof(TicketRequest.EventId))]
    [InlineData(1, -1, nameof(TicketRequest.EventgoerId))]
    public void CreateAndUpdateRequirePositiveIds(int eventId, int eventgoerId, string invalidField)
    {
        foreach (var request in new TicketRequest[] { new CreateTicket(), new UpdateTicket() })
        {
            request.EventId = eventId;
            request.EventgoerId = eventgoerId;
            request.Category = TicketCategory.Regular;
            request.TicketPrice = 12.50m;

            Assert.Contains(invalidField, Assert.Single(Validate(request)).MemberNames);
        }
    }

    [Theory]
    [InlineData("Regular", TicketCategory.Regular)]
    [InlineData("VIP", TicketCategory.VIP)]
    [InlineData("VVIP", TicketCategory.VVIP)]
    public void TicketDtosUseCategoryNamesInJson(string name, TicketCategory category)
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var json = $$"""
            { "eventId": 1, "eventgoerId": 2, "category": "{{name}}", "ticketPrice": 12.50 }
            """;
        var create = JsonSerializer.Deserialize<CreateTicket>(json, options)!;
        var update = JsonSerializer.Deserialize<UpdateTicket>(json, options)!;
        Assert.Empty(Validate(create));
        Assert.Empty(Validate(update));
        Assert.Equal(category, create.Category);
        Assert.Equal(category, update.Category);

        var response = JsonSerializer.SerializeToElement(new GetTickets { Category = category }, options);
        Assert.Equal(name, response.GetProperty("category").GetString());
    }

    [Fact]
    public void CategoryIsRequiredAndMustBeDefined()
    {
        var request = new UpdateTicket { EventId = 1, EventgoerId = 2, TicketPrice = 10m };
        Assert.Contains(nameof(request.Category), Assert.Single(Validate(request)).MemberNames);
        request.Category = (TicketCategory)99;
        Assert.Contains(nameof(request.Category), Assert.Single(Validate(request)).MemberNames);
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<CreateTicket>("""{"Category":"Unknown"}"""));
    }

    [Fact]
    public void ExplicitZeroIsFreeButMissingOrNegativePriceIsInvalid()
    {
        var request = new CreateTicket { EventId = 1, EventgoerId = 2, Category = TicketCategory.Regular };

        Assert.Contains(nameof(request.TicketPrice), Assert.Single(Validate(request)).MemberNames);
        request.TicketPrice = -0.01m;
        Assert.Contains(nameof(request.TicketPrice), Assert.Single(Validate(request)).MemberNames);
        request.TicketPrice = 0m;
        Assert.Empty(Validate(request));
    }

    [Theory]
    [InlineData(TicketCategory.Regular, 0)]
    [InlineData(TicketCategory.VIP, 1)]
    [InlineData(TicketCategory.VVIP, 2)]
    public async Task TicketKeepsCategoryPriceAndBothRelationshipsWhenReloaded(TicketCategory category, int storedValue)
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseSqlite("Data Source=:memory:;Foreign Keys=True")
            .Options;
        await using var db = new BookingDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        var ticket = new Tickets
        {
            Event = new Events { EventName = "Concert" },
            Eventgoer = new Eventgoer { FirstName = "Ahmad" },
            Category = category,
            TicketPrice = 12.50m
        };
        db.TicketsDb.Add(ticket);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var storedCategory = await db.Database
            .SqlQueryRaw<int>("SELECT Categories AS Value FROM TicketsDb")
            .SingleAsync();
        Assert.Equal(storedValue, storedCategory);

        var saved = await db.TicketsDb.Include(t => t.Event).Include(t => t.Eventgoer).SingleAsync();
        Assert.Equal(ticket.TicketId, saved.TicketId);
        Assert.Equal(ticket.EventId, saved.Event.EventId);
        Assert.Equal(ticket.EventgoerId, saved.Eventgoer.EventgoerId);
        Assert.Equal(category, saved.Category);
        Assert.Equal(12.50m, saved.TicketPrice);
    }

    private static List<ValidationResult> Validate(TicketRequest request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);
        return results;
    }
}
