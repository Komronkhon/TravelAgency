using TravelAgency.Application.Common.Diagnostics;
using TravelAgency.Application.Interfaces;
using TravelAgency.Domain.Common;
using TravelAgency.Domain.Entities;

namespace TravelAgency.Application.Bookings;

public sealed record CreateBookingRequest(Guid TourId, string CustomerName, string CustomerEmail, int SeatsCount);

public sealed record BookingResponse(
    Guid Id, Guid TourId, string TourTitle, string CustomerName, string CustomerEmail,
    int SeatsCount, decimal TotalPrice, string Status, DateTime CreatedAtUtc);

public interface IBookingApplicationService
{
    Task<Result<BookingResponse>> CreateBookingAsync(CreateBookingRequest request, CancellationToken ct = default);
    Task<Result<BookingResponse>> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<BookingResponse>> GetByEmailAsync(string email, CancellationToken ct = default);
}

public sealed class BookingApplicationService(
    ITourRepository tourRepository,
    IBookingRepository bookingRepository,
    TravelAgencyMetrics metrics,
    IEventBus eventBus) : IBookingApplicationService
{
    public async Task<Result<BookingResponse>> CreateBookingAsync(CreateBookingRequest request, CancellationToken ct = default)
    {
        var tour = await tourRepository.GetByIdAsync(request.TourId, ct);
        if (tour is null)
            return Result.Failure<BookingResponse>(Error.NotFound("Tour.NotFound", $"Тур с ID '{request.TourId}' не найден."));

        var bookingResult = Booking.Create(tour, request.CustomerName, request.CustomerEmail, request.SeatsCount);
        if (bookingResult.IsFailure)
            return Result.Failure<BookingResponse>(bookingResult.Error);

        var booking = bookingResult.Value;
        try
        {
            await bookingRepository.AddAsync(booking, ct);
            await bookingRepository.SaveChangesAsync(ct);
            await eventBus.PublishAsync(new BookingCreatedEvent(booking.Id, booking.TourId, booking.CustomerEmail, booking.CreatedAtUtc), ct);
            metrics.RecordBookingCreated(tour.Title, booking.SeatsCount, booking.TotalPrice);
        }
        // Application не зависит от EF Core, поэтому исключение распознаётся по имени типа.
        catch (Exception ex) when (ex.GetType().Name == "DbUpdateConcurrencyException")
        {
            return Result.Failure<BookingResponse>(Error.Conflict(
                "Booking.ConcurrencyConflict",
                "Кто-то другой только что выкупил места в этом туре параллельно с вами. Пожалуйста, повторите попытку."));
        }

        return Result.Success(ToResponse(booking, tour.Title));
    }

    public async Task<Result<BookingResponse>> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await bookingRepository.GetByIdAsync(id, ct) is { } booking
            ? Result.Success(ToResponse(booking))
            : Result.Failure<BookingResponse>(Error.NotFound("Booking.NotFound", $"Бронь с ID '{id}' не найдена."));

    public async Task<IReadOnlyList<BookingResponse>> GetByEmailAsync(string email, CancellationToken ct = default) =>
        (await bookingRepository.GetByCustomerEmailAsync(email, ct)).Select(b => ToResponse(b)).ToList();

    private static BookingResponse ToResponse(Booking b, string? tourTitle = null) =>
        new(b.Id, b.TourId, tourTitle ?? b.Tour?.Title ?? string.Empty, b.CustomerName, b.CustomerEmail,
            b.SeatsCount, b.TotalPrice, b.Status.ToString(), b.CreatedAtUtc);
}
