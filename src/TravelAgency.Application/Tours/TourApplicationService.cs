using TravelAgency.Application.Interfaces;
using TravelAgency.Application.Tours.DTOs;
using TravelAgency.Domain.Common;
using TravelAgency.Domain.Entities;

namespace TravelAgency.Application.Tours;

public interface ITourApplicationService
{
    Task<IReadOnlyList<TourResponse>> GetAllAsync(CancellationToken ct = default);
    Task<Result<TourResponse>> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Result<Guid>> CreateAsync(CreateTourRequest request, CancellationToken ct = default);
    Task<Result<TourResponse>> ReserveSeatsAsync(Guid tourId, int seatsCount, CancellationToken ct = default);
}

public sealed class TourApplicationService(ITourRepository tourRepository) : ITourApplicationService
{
    public async Task<IReadOnlyList<TourResponse>> GetAllAsync(CancellationToken ct = default) =>
        (await tourRepository.GetAllAsync(ct)).Select(ToResponse).ToList();

    public async Task<Result<TourResponse>> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await tourRepository.GetByIdAsync(id, ct) is { } tour
            ? Result.Success(ToResponse(tour))
            : Result.Failure<TourResponse>(NotFound(id));

    public async Task<Result<Guid>> CreateAsync(CreateTourRequest r, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(r.Title) || string.IsNullOrWhiteSpace(r.Destination))
            return Result.Failure<Guid>(Error.Validation("Tour.EmptyFields", "Название и направление тура обязательны для заполнения."));

        if (r.Price <= 0)
            return Result.Failure<Guid>(Error.Validation("Tour.InvalidPrice", "Цена тура должна быть строго больше нуля."));

        if (r.StartDate >= r.EndDate)
            return Result.Failure<Guid>(Error.Validation("Tour.InvalidDates", "Дата начала тура должна быть раньше даты окончания."));

        var tour = new Tour(r.Title, r.Destination, r.Price, r.AvailableSeats, r.StartDate, r.EndDate);
        await tourRepository.AddAsync(tour, ct);
        return Result.Success(tour.Id);
    }

    public async Task<Result<TourResponse>> ReserveSeatsAsync(Guid tourId, int seatsCount, CancellationToken ct = default)
    {
        var tour = await tourRepository.GetByIdAsync(tourId, ct);
        if (tour is null)
            return Result.Failure<TourResponse>(NotFound(tourId));

        var reserved = tour.ReserveSeats(seatsCount);
        if (reserved.IsFailure)
            return Result.Failure<TourResponse>(reserved.Error);

        await tourRepository.UpdateAsync(tour, ct);
        return Result.Success(ToResponse(tour));
    }

    private static Error NotFound(Guid id) => Error.NotFound("Tour.NotFound", $"Тур с ID '{id}' не найден.");

    private static TourResponse ToResponse(Tour t) =>
        new(t.Id, t.Title, t.Destination, t.Price, t.AvailableSeats, t.StartDate, t.EndDate, t.IsActive);
}
