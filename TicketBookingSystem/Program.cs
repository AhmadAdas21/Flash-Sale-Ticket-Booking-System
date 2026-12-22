using Microsoft.EntityFrameworkCore;
using TicketBookingSystem.Interfaces;
using TicketBookingSystem.Services.EventsServices;
using TicketBookingSystem.Services.TicketsServices;
using BookingDbContext = TicketBookingSystem.DataBase.DataBase;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Missing connection string 'DefaultConnection'.");
builder.Services.AddDbContext<BookingDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddScoped<EventServices>();
builder.Services.AddScoped<IEventServices>(services => services.GetRequiredService<EventServices>());
builder.Services.AddScoped<IEventCommands>(services => services.GetRequiredService<EventServices>());
builder.Services.AddScoped<TicketServices>();
builder.Services.AddScoped<ITicketServices>(services => services.GetRequiredService<TicketServices>());
builder.Services.AddScoped<ITicketCommands>(services => services.GetRequiredService<TicketServices>());

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
    await db.Database.EnsureCreatedAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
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
