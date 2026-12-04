using TravelAgency.Domain.Entities;

namespace TravelAgency.Application.Interfaces;

public interface ITourRepository
{
    Task<Tour?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IEnumerable<Tour>> GetAllAsync(CancellationToken ct = default);
    Task AddAsync(Tour tour, CancellationToken ct = default);
    Task UpdateAsync(Tour tour, CancellationToken ct = default);
}
