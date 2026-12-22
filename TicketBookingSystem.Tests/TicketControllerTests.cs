using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using TicketBookingSystem.Dtos.Ticket;
using TicketBookingSystem.Models;
using Xunit;
using BookingDbContext = TicketBookingSystem.DataBase.DataBase;

namespace TicketBookingSystem.Tests;

public sealed class TicketControllerTests : IDisposable
{
    private const string Route = "/feature/ticket";
    private readonly BookingApi _api = new();
    private readonly HttpClient _client;

    public TicketControllerTests()
    {
        _client = _api.CreateHttpsClient();
        using var scope = _api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        db.EventsDb.AddRange(
            new Events { EventId = 10, EventName = "Concert" },
            new Events { EventId = 20, EventName = "Film" });
        db.EventgoersDb.AddRange(new Eventgoer { EventgoerId = 30 }, new Eventgoer { EventgoerId = 40 });
        db.SaveChanges();
    }

    public void Dispose() => _api.Dispose();

    private async Task<GetTickets> CreateAsync(int eventId = 10, int eventgoerId = 30)
    {
        var request = new { eventId, eventgoerId, category = "VIP", ticketPrice = 12.50m };
        using var response = await _client.PostAsJsonAsync(Route, request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var ticket = await response.Content.ReadFromJsonAsync<GetTickets>();
        Assert.NotNull(ticket);
        Assert.True(ticket.TicketId > 0);
        Assert.Equal(new Uri(_client.BaseAddress!, $"{Route}/{ticket.TicketId}"), response.Headers.Location);
        return ticket;
    }

    [Fact]
    public async Task SwaggerDocumentsTicketOperationsAndRequestExamples()
    {
        using var document = await _client.GetFromJsonAsync<JsonDocument>("/swagger/v1/swagger.json");
        Assert.NotNull(document);
        var paths = document.RootElement.GetProperty("paths");
        var operations = paths.EnumerateObject()
            .Where(path => path.Name.StartsWith(Route, StringComparison.Ordinal))
            .SelectMany(path => path.Value.EnumerateObject())
            .ToList();
        Assert.Equal(7, operations.Count);
        Assert.All(operations, operation =>
        {
            Assert.Equal("Tickets", operation.Value.GetProperty("tags")[0].GetString());
            Assert.False(string.IsNullOrWhiteSpace(operation.Value.GetProperty("summary").GetString()));
            if (operation.Name is "post" or "put")
                Assert.True(operation.Value.GetProperty("requestBody").GetProperty("required").GetBoolean());
        });

        var schemas = document.RootElement.GetProperty("components").GetProperty("schemas");
        var categories = schemas.GetProperty("TicketCategory").GetProperty("enum");
        Assert.Equal(new[] { "Regular", "VIP", "VVIP" }, categories.Deserialize<string[]>());
        foreach (var name in new[] { "CreateTicket", "UpdateTicket" })
        {
            var schema = schemas.GetProperty(name);
            var required = schema.GetProperty("required").Deserialize<string[]>()!;
            Assert.Equivalent(new[] { "eventId", "eventgoerId", "category", "ticketPrice" }, required, strict: true);
            Assert.Equal(0, schema.GetProperty("properties").GetProperty("ticketPrice").GetProperty("minimum").GetDecimal());
            Assert.Equal("VIP", schema.GetProperty("example").GetProperty("category").GetString());
        }
    }

    [Fact]
    public async Task TicketCanBeCreatedReadUpdatedAndDeleted()
    {
        var ticket = await CreateAsync();
        var url = $"{Route}/{ticket.TicketId}";
        Assert.Equal("Concert", ticket.EventName);
        Assert.Equal(TicketCategory.VIP, ticket.Category);
        Assert.Equal(ticket, await _client.GetFromJsonAsync<GetTickets>(url));
        Assert.Equal(new[] { ticket }, await _client.GetFromJsonAsync<GetTickets[]>(Route));

        var request = new { eventId = 20, eventgoerId = 40, category = "VVIP", ticketPrice = 25m };
        using var update = await _client.PutAsJsonAsync(url, request);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var expected = ticket with
        {
            EventId = 20, EventName = "Film", EventgoerId = 40,
            Category = TicketCategory.VVIP, TicketPrice = 25m
        };
        Assert.Equal(expected, await update.Content.ReadFromJsonAsync<GetTickets>());
        Assert.Equal(expected, await _client.GetFromJsonAsync<GetTickets>(url));

        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PutAsJsonAsync(url, request)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync(url)).StatusCode);
    }

    [Fact]
    public async Task FiltersOnlyReturnTicketsForTheRequestedEventOrEventgoer()
    {
        var first = await CreateAsync();
        var otherEvent = await CreateAsync(eventId: 20);
        var otherGuest = await CreateAsync(eventgoerId: 40);

        Assert.Equal(new[] { first, otherGuest }, await _client.GetFromJsonAsync<GetTickets[]>($"{Route}/event/10"));
        Assert.Equal(new[] { first, otherEvent }, await _client.GetFromJsonAsync<GetTickets[]>($"{Route}/eventgoer/30"));
        Assert.Empty((await _client.GetFromJsonAsync<GetTickets[]>($"{Route}/event/99"))!);
    }

    [Theory]
    [InlineData(99, 30, 10, "EventId")]
    [InlineData(10, 99, 10, "EventgoerId")]
    [InlineData(10, 30, -1, "TicketPrice")]
    public async Task InvalidWritesReturnFieldErrorsAndKeepOriginalTicket(int eventId, int eventgoerId, int ticketPrice, string field)
    {
        var original = await CreateAsync();
        var invalid = new { eventId, eventgoerId, ticketPrice, category = "Regular" };
        using var post = await _client.PostAsJsonAsync(Route, invalid);
        using var put = await _client.PutAsJsonAsync($"{Route}/{original.TicketId}", invalid);

        foreach (var response in new[] { post, put })
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
            Assert.NotNull(problem);
            Assert.Contains(problem.Errors.Keys, key => key.Equals(field, StringComparison.OrdinalIgnoreCase));
        }
        Assert.Equal(new[] { original }, await _client.GetFromJsonAsync<GetTickets[]>(Route));
    }

    [Theory]
    [InlineData("/0")]
    [InlineData("/event/-1")]
    [InlineData("/eventgoer/0")]
    public async Task NonPositiveIdsReturnBadRequest(string path)
    {
        using var response = await _client.GetAsync(Route + path);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
