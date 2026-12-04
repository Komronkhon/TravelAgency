using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using TravelAgency.Application.Interfaces;
using TravelAgency.Domain.Entities;

namespace TravelAgency.Infrastructure.Repositories;

public sealed class CachedTourRepository(
    TourRepository inner,
    IDistributedCache cache,
    ILogger<CachedTourRepository> logger) : ITourRepository
{
    private const string AllToursKey = "tours:all";

    private static readonly DistributedCacheEntryOptions CacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5),
        SlidingExpiration = TimeSpan.FromMinutes(2)
    };

    public Task<Tour?> GetByIdAsync(Guid id, CancellationToken ct = default) => inner.GetByIdAsync(id, ct);

    public async Task<IEnumerable<Tour>> GetAllAsync(CancellationToken ct = default)
    {
        try
        {
            var json = await cache.GetStringAsync(AllToursKey, ct);
            if (!string.IsNullOrEmpty(json) && JsonSerializer.Deserialize<List<TourCacheModel>>(json) is { } cached)
            {
                logger.LogInformation("CACHE HIT (Redis): Список туров успешно прочитан из кеша.");
                return cached.Select(m => m.ToDomain()).ToList();
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis недоступен. Переключаемся на чтение напрямую из MS SQL Server.");
        }

        logger.LogInformation("CACHE MISS: Читаем список туров из MS SQL Server и сохраняем в Redis.");
        var tours = (await inner.GetAllAsync(ct)).ToList();

        try
        {
            await cache.SetStringAsync(AllToursKey, JsonSerializer.Serialize(tours.Select(TourCacheModel.FromDomain)), CacheOptions, ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Не удалось записать список туров в Redis.");
        }

        return tours;
    }

    public async Task AddAsync(Tour tour, CancellationToken ct = default)
    {
        await inner.AddAsync(tour, ct);
        await InvalidateAsync(tour.Id, ct);
    }

    public async Task UpdateAsync(Tour tour, CancellationToken ct = default)
    {
        await inner.UpdateAsync(tour, ct);
        await InvalidateAsync(tour.Id, ct);
    }

    private async Task InvalidateAsync(Guid tourId, CancellationToken ct)
    {
        try
        {
            await cache.RemoveAsync(AllToursKey, ct);
            logger.LogInformation("CACHE INVALIDATED: Сброшен кеш Redis после изменения тура {TourId}.", tourId);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Не удалось сбросить кеш Redis для тура {TourId}.", tourId);
        }
    }

    private sealed record TourCacheModel(
        Guid Id, string Title, string Destination, decimal Price, int AvailableSeats, DateTime StartDate, DateTime EndDate)
    {
        public static TourCacheModel FromDomain(Tour t) =>
            new(t.Id, t.Title, t.Destination, t.Price, t.AvailableSeats, t.StartDate, t.EndDate);

        // Id имеет protected setter, поэтому восстанавливаем его через reflection.
        public Tour ToDomain()
        {
            var tour = new Tour(Title, Destination, Price, AvailableSeats, StartDate, EndDate);
            typeof(Tour).GetProperty(nameof(Tour.Id))!.SetValue(tour, Id);
            return tour;
        }
    }
}
