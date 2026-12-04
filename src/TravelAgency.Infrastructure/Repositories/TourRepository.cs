using Microsoft.EntityFrameworkCore;
using TravelAgency.Application.Interfaces;
using TravelAgency.Domain.Entities;
using TravelAgency.Infrastructure.Persistence;

namespace TravelAgency.Infrastructure.Repositories;

public sealed class TourRepository(TravelAgencyDbContext context) : ITourRepository
{
    public async Task<IEnumerable<Tour>> GetAllAsync(CancellationToken ct = default) =>
        await context.Tours.AsNoTracking().ToListAsync(ct);

    public Task<Tour?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        context.Tours.FirstOrDefaultAsync(t => t.Id == id, ct);

    public async Task AddAsync(Tour tour, CancellationToken ct = default)
    {
        await context.Tours.AddAsync(tour, ct);
        await context.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Tour tour, CancellationToken ct = default)
    {
        context.Tours.Update(tour);
        await context.SaveChangesAsync(ct);
    }
}
