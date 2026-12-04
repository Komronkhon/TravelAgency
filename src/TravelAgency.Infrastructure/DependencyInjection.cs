using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TravelAgency.Application.Interfaces;
using TravelAgency.Infrastructure.Authentication;
using TravelAgency.Infrastructure.Documents;
using TravelAgency.Infrastructure.Messaging;
using TravelAgency.Infrastructure.Persistence;
using TravelAgency.Infrastructure.Repositories;
using TravelAgency.Infrastructure.Storage;

namespace TravelAgency.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<TravelAgencyDbContext>(o => o.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

        services.AddStackExchangeRedisCache(o =>
        {
            o.Configuration = configuration.GetConnectionString("Redis") ?? "localhost:6379";
            o.InstanceName = "TravelAgency:";
        });

        services
            .AddScoped<TourRepository>()
            .AddScoped<ITourRepository, CachedTourRepository>()
            .AddScoped<IUserRepository, UserRepository>()
            .AddScoped<IBookingRepository, BookingRepository>()
            .AddScoped<IDocumentRepository, DocumentRepository>()
            .AddScoped<IEventBus, MassTransitEventBus>()
            .AddSingleton<IJwtProvider, JwtProvider>()
            .AddSingleton<IFileStorageService, LocalObjectStorageService>()
            .AddSingleton<IVoucherPdfGenerator, QuestPdfVoucherGenerator>();

        services.AddMassTransit(bus =>
        {
            bus.SetKebabCaseEndpointNameFormatter();
            bus.AddConsumer<GenerateVoucherOnBookingCreatedConsumer>();
            bus.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(configuration["RabbitMq:Host"] ?? "localhost", "/", h =>
                {
                    h.Username(configuration["RabbitMq:Username"] ?? "admin");
                    h.Password(configuration["RabbitMq:Password"] ?? "admin");
                });
                cfg.UseMessageRetry(r => r.Interval(3, TimeSpan.FromSeconds(2)));
                cfg.ConfigureEndpoints(context);
            });
        });

        return services;
    }
}
