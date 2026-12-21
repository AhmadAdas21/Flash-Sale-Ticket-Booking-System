using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TicketBookingSystem.Dtos.Event;
using TicketBookingSystem.Models;
using Xunit;
using BookingDbContext = TicketBookingSystem.DataBase.DataBase;

namespace TicketBookingSystem.Tests;

public sealed class EventControllerTests : IDisposable
{
    private const string Route = "/feature/event";
    private readonly EventApi _api = new();
    private readonly HttpClient _client;

    public EventControllerTests()
    {
        _client = _api.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
    }

    public void Dispose() => _api.Dispose();

    private sealed class EventApi : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<BookingDbContext>>();
                services.AddSingleton(_ =>
                {
                    var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
                    connection.Open();
                    return connection;
                });
                services.AddDbContext<BookingDbContext>((sp, options) =>
                    options.UseSqlite(sp.GetRequiredService<SqliteConnection>()));
            });
        }
    }

    private static T Request<T>(string title) where T : EventRequest, new() => new()
    {
        EventName = title,
        EventDescription = "Live performance",
        EventCategory = "Music",
        EventType = "Outdoor",
        EventDate = new DateTime(2030, 4, 1),
        StartTime = new DateTime(2030, 4, 1, 18, 0, 0),
        EndTime = new DateTime(2030, 4, 1, 20, 0, 0)
    };

    private async Task<GetEvents> CreateAsync(string title)
    {
        using var response = await _client.PostAsJsonAsync(Route, Request<CreateEvent>(title));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<GetEvents>();
        Assert.NotNull(created);
        Assert.Equal(title, created.EventTitle);
        Assert.Equal(new Uri(_client.BaseAddress!, $"{Route}/{created.EventId}"), response.Headers.Location);
        return created;
    }

    [Fact]
    public async Task EventCanBeCreatedReadUpdatedAndDeleted()
    {
        var created = await CreateAsync("Spring concert");
        var url = $"{Route}/{created.EventId}";
        Assert.Equal(created, await _client.GetFromJsonAsync<GetEvents>(url));
        Assert.Equal(created, Assert.Single((await _client.GetFromJsonAsync<GetEvents[]>(Route))!));

        var request = Request<UpdateEvent>("Summer concert");
        using var update = await _client.PutAsJsonAsync(url, request);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var expected = created with { EventTitle = request.EventName };
        Assert.Equal(expected, await update.Content.ReadFromJsonAsync<GetEvents>());
        Assert.Equal(expected, await _client.GetFromJsonAsync<GetEvents>(url));

        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PutAsJsonAsync(url, request)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync(url)).StatusCode);
    }

    [Fact]
    public async Task SearchReturnsOnlyTitlesContainingTheQuery()
    {
        var first = await CreateAsync("Spring concert");
        await CreateAsync("Film premiere");
        var second = await CreateAsync("Summer concert");

        var matches = await _client.GetFromJsonAsync<GetEvents[]>($"{Route}/search?title=concert");
        Assert.Equal(new[] { first, second }, matches);
    }

    [Theory]
    [InlineData("/search")]
    [InlineData("/search?title=%20")]
    public async Task SearchRequiresNonBlankTitle(string path)
    {
        using var response = await _client.GetAsync(Route + path);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task InvalidTimesAndMissingRequiredFieldsReturnBadRequest()
    {
        var invalid = Request<CreateEvent>("Concert");
        invalid.EndTime = invalid.StartTime;
        using var post = await _client.PostAsJsonAsync(Route, invalid);
        Assert.Equal(HttpStatusCode.BadRequest, post.StatusCode);

        var created = await CreateAsync("Concert");
        using var put = await _client.PutAsJsonAsync($"{Route}/{created.EventId}", Request<UpdateEvent>(" "));
        Assert.Equal(HttpStatusCode.BadRequest, put.StatusCode);
        Assert.Equal(created, Assert.Single((await _client.GetFromJsonAsync<GetEvents[]>(Route))!));
    }

    [Fact]
    public async Task DeletingBookedEventReturnsConflictAndKeepsEvent()
    {
        var created = await CreateAsync("Booked concert");
        using (var scope = _api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
            db.TicketsDb.Add(new Tickets { EventId = created.EventId, Eventgoer = new Eventgoer() });
            await db.SaveChangesAsync();
        }

        var url = $"{Route}/{created.EventId}";
        using var response = await _client.DeleteAsync(url);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(409, problem?.Status);
        Assert.Equal(created, await _client.GetFromJsonAsync<GetEvents>(url));
    }
}
