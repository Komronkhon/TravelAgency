using MassTransit;
using TravelAgency.Notifications.Worker;

var builder = Host.CreateApplicationBuilder(args);
var config = builder.Configuration;

builder.Services.AddMassTransit(bus =>
{
    bus.SetKebabCaseEndpointNameFormatter();
    bus.AddConsumer<SendNotificationOnBookingCreatedConsumer>();
    bus.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(config["RabbitMq:Host"] ?? "localhost", "/", h =>
        {
            h.Username(config["RabbitMq:Username"] ?? "admin");
            h.Password(config["RabbitMq:Password"] ?? "admin");
        });
        cfg.UseMessageRetry(r => r.Interval(3, TimeSpan.FromSeconds(2)));
        cfg.ConfigureEndpoints(context);
    });
});

builder.Build().Run();
