using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using TicketBookingSystem.Interfaces;
using TicketBookingSystem.Exceptions;
using TicketBookingSystem.DataBase;
using TicketBookingSystem.Services.EventsServices;
using TicketBookingSystem.Services.EventgoersServices;
using TicketBookingSystem.Services.TicketsServices;
using TicketBookingSystem.Services.ReservationsServices;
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
builder.Services.AddScoped<IReservationServices, ReservationServices>();
builder.Services.AddHostedService<ReservationExpirationWorker>();

builder.Services.AddControllers(options => options.Filters.Add<CapacityConflictFilter>());
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Ticket Booking API",
        Version = "v1",
        Description = """
            لتجربة تسعير التذاكر من Swagger اتبع الخطوات التالية.

            1. أنشئ فعالية عبر POST /feature/event وحدّد basePrice وسعات Regular وVIP وVVIP ثم انسخ eventId من الرد.
            2. أنشئ حاضرًا عبر POST /feature/eventgoer ثم انسخ eventgoerId من الرد.
            3. افتح POST /feature/ticket واختر Regular أو VIP أو VVIP من قائمة Examples.
            4. اضغط Try it out واستبدل المعرّفات بالقيم التي نسختها، ثم اضغط Execute.
            5. اقرأ ticketPrice في الرد. جرّب الفئات الأخرى بنفس معرّف الفعالية لمقارنة أسعارها.

            يحتفظ GET بالسعر المحفوظ للتذكرة. يُعاد حساب السعر عند إنشاء التذكرة أو تعديلها عبر PUT.
            يعرض GET /feature/event/{id} السعة والمتبقي لكل فئة. السعة صفر تغلق الفئة للبيع.
            يرجع الحجز 409 عند نفاد الفئة، ويرجع تعديل الفعالية 409 إذا خفّضت السعة تحت العدد المباع.

            للحجز المؤقت استخدم POST /feature/reservation بنفس eventId وeventgoerId وcategory.
            يستمر الحجز خمس دقائق ويعرض expiresAtUtc وstatus. يحجز المكان ويثبّت السعر طوال المهلة.
            استخدم POST /feature/reservation/{id}/confirm لتأكيده وإصدار تذكرة، أو /cancel لإلغائه.
            عند انتهاء المهلة تعود السعة تلقائيًا ويصبح التأكيد غير متاح.
            """
    });
    options.SchemaFilter<TicketRequestSchemaFilter>();
    options.OperationFilter<PricingExamplesOperationFilter>();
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
