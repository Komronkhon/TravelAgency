using Microsoft.Extensions.DependencyInjection;
using TravelAgency.Application.Auth;
using TravelAgency.Application.Bookings;
using TravelAgency.Application.Common.Diagnostics;
using TravelAgency.Application.Documents;
using TravelAgency.Application.Tours;

namespace TravelAgency.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) => services
        .AddSingleton<TravelAgencyMetrics>()
        .AddScoped<ITourApplicationService, TourApplicationService>()
        .AddScoped<IAuthApplicationService, AuthApplicationService>()
        .AddScoped<IBookingApplicationService, BookingApplicationService>()
        .AddScoped<IDocubinetApplicationService, DocubinetApplicationService>();
}
