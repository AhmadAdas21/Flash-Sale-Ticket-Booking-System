using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using TicketBookingSystem.Interfaces;
using TicketBookingSystem.DataBase;
using TicketBookingSystem.Services.EventsServices;
using TicketBookingSystem.Services.EventgoersServices;
using TicketBookingSystem.Services.TicketsServices;
using TicketBookingSystem.Swagger;
using TicketBookingSystem.TicketPricingEngine;
using BookingDbContext = TicketBookingSystem.DataBase.DataBase;
using TicketBookingSystem.TicketPricingEngine.interfaces;
using TicketBookingSystem.TicketPricingEngine.Categories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOptions<TicketPricingOptions>()
    .Bind(builder.Configuration.GetSection("TicketPricing"))
    .Validate(options => options.VipMultiplier >= 0 && options.VvipMultiplier >= 0,
        "Ticket price multipliers must be non-negative.")
    .ValidateOnStart();
builder.Services.AddSingleton<ITicketPricingStrategy, RegularPricingStrategy>();
builder.Services.AddSingleton<ITicketPricingStrategy, VipPricingStrategy>();
builder.Services.AddSingleton<ITicketPricingStrategy, VvipPricingStrategy>();
builder.Services.AddSingleton<ITicketPricingEngine, TicketPriceCalculator>();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Missing connection string 'DefaultConnection'.");
builder.Services.AddDbContext<BookingDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddScoped<EventServices>();
builder.Services.AddScoped<IEventServices>(services => services.GetRequiredService<EventServices>());
builder.Services.AddScoped<IEventCommands>(services => services.GetRequiredService<EventServices>());
builder.Services.AddScoped<TicketServices>();
builder.Services.AddScoped<ITicketServices>(services => services.GetRequiredService<TicketServices>());
builder.Services.AddScoped<ITicketCommands>(services => services.GetRequiredService<TicketServices>());
builder.Services.AddScoped<EventgoerServices>();
builder.Services.AddScoped<IEventgoerServices>(services => services.GetRequiredService<EventgoerServices>());
builder.Services.AddScoped<IEventgoerCommands>(services => services.GetRequiredService<EventgoerServices>());

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Ticket Booking API",
        Version = "v1",
        Description = "Manage events, eventgoers and tickets. Create an event and eventgoer before booking a ticket."
    });
    options.SchemaFilter<TicketRequestSchemaFilter>();
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
    await db.InitializeDatabaseAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.DocumentTitle = "Ticket Booking API";
        options.SwaggerEndpoint("./v1/swagger.json", "Ticket Booking API v1");
        options.EnableFilter();
        options.DisplayRequestDuration();
    });
}
else
{
    app.UseExceptionHandler();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program { }
