using System.Globalization;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using TicketBookingSystem.Dtos.Event;
using TicketBookingSystem.Dtos.Eventgoer;
using TicketBookingSystem.Dtos.Ticket;
using TicketBookingSystem.Dtos.Reservation;
using TicketBookingSystem.Models;
using TicketBookingSystem.TicketPricingEngine;

namespace TicketBookingSystem.Swagger
{
    public class PricingExamplesOperationFilter : IOperationFilter
    {
        private readonly ITicketPricingEngine _pricingEngine;

        public PricingExamplesOperationFilter(ITicketPricingEngine pricingEngine)
        {
            _pricingEngine = pricingEngine;
        }

        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            if (operation.RequestBody is null ||
                !operation.RequestBody.Content.TryGetValue("application/json", out var content))
                return;

            var requestType = context.MethodInfo.GetParameters()
                .Select(parameter => parameter.ParameterType)
                .FirstOrDefault(type => typeof(EventRequest).IsAssignableFrom(type) ||
                    typeof(EventgoerRequest).IsAssignableFrom(type) ||
                    typeof(TicketRequest).IsAssignableFrom(type));

            if (requestType is null)
                return;

            operation.RequestBody.Required = true;

            if (typeof(EventRequest).IsAssignableFrom(requestType))
            {
                content.Example = new OpenApiObject
                {
                    ["eventName"] = new OpenApiString("Amman Concert"),
                    ["eventDescription"] = new OpenApiString("An evening of live music"),
                    ["eventCategory"] = new OpenApiString("Music"),
                    ["eventType"] = new OpenApiString("Indoor"),
                    ["basePrice"] = new OpenApiInteger(20),
                    ["regularCapacity"] = new OpenApiInteger(500),
                    ["vipCapacity"] = new OpenApiInteger(100),
                    ["vvipCapacity"] = new OpenApiInteger(20),
                    ["eventDate"] = new OpenApiString("2030-04-01T00:00:00"),
                    ["startTime"] = new OpenApiString("2030-04-01T18:00:00"),
                    ["endTime"] = new OpenApiString("2030-04-01T20:00:00")
                };
                operation.Description = "أدخل السعر الأساسي في basePrice. بعد الإنشاء انسخ eventId من الرد لاستخدامه عند حجز التذكرة. " +
                    "تعديل السعر الأساسي يؤثر على التذاكر التي تنشئها أو تعدّلها لاحقًا. " +
                    "حدّد سعة كل فئة، ويمكن ضبطها على صفر لإغلاق البيع. تخفيض السعة تحت العدد المباع يعيد 409.";
                return;
            }

            if (typeof(EventgoerRequest).IsAssignableFrom(requestType))
            {
                content.Example = new OpenApiObject
                {
                    ["firstName"] = new OpenApiString("Ahmad"),
                    ["lastName"] = new OpenApiString("Adas"),
                    ["email"] = new OpenApiString("ahmad@example.com"),
                    ["phoneNumber"] = new OpenApiString("+962790000000")
                };
                operation.Description = "بعد الإنشاء انسخ eventgoerId من الرد لاستخدامه عند حجز التذكرة. رقم الهاتف اختياري.";
                return;
            }

            operation.Description = "اختر الفئة من قائمة Examples ثم اضغط Try it out. " +
                "استبدل eventId وeventgoerId بالمعرّفات التي رجعت من إنشاء الفعالية والحاضر. " +
                "السعر المحسوب يظهر في ticketPrice ضمن الرد. أمثلة الأسعار أدناه تفترض أن basePrice للفعالية يساوي 20. " +
                "عند تعديل التذكرة يُعاد حساب السعر وفق السعر الأساسي والمضاعفات الحالية. " +
                "إذا نفدت سعة الفئة يرجع الرد 409. نقل تذكرة لفئة أخرى يحتاج مكانًا متاحًا فيها، وحذف التذكرة يحرّر مكانها.";
            if (requestType == typeof(CreateReservation))
            {
                operation.Description = "يحجز مكانًا واحدًا لمدة خمس دقائق ويثبّت السعر المحسوب. " +
                    "انسخ reservationId من الرد ثم استخدم /confirm لإصدار التذكرة أو /cancel لتحرير المكان. " +
                    "وقت الانتهاء expiresAtUtc بتوقيت UTC. انتهاء المهلة يحرّر السعة تلقائيًا حتى قبل تشغيل مهمة التنظيف. " +
                    "استبدل eventId وeventgoerId بالمعرّفات الموجودة. أمثلة الأسعار تفترض basePrice يساوي 20.";
            }

            foreach (var category in Enum.GetValues<TicketCategory>())
            {
                var price = _pricingEngine.CalculatePrice(category, 20m);
                content.Examples.Add(category.ToString(), new OpenApiExample
                {
                    Summary = $"{category} — {price.ToString("0.00", CultureInfo.InvariantCulture)}",
                    Description = "السعر المتوقع عندما يكون السعر الأساسي للفعالية 20.",
                    Value = new OpenApiObject
                    {
                        ["eventId"] = new OpenApiInteger(1),
                        ["eventgoerId"] = new OpenApiInteger(1),
                        ["category"] = new OpenApiString(category.ToString())
                    }
                });
            }
        }
    }
}
