using TravelAgency.Domain.Common;
using TravelAgency.Domain.Enums;

namespace TravelAgency.Domain.Entities;

public sealed class Booking : BaseEntity
{
    public Guid TourId { get; private set; }
    public string CustomerName { get; private set; } = string.Empty;
    public string CustomerEmail { get; private set; } = string.Empty;
    public int SeatsCount { get; private set; }
    public decimal TotalPrice { get; private set; }
    public BookingStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public Tour? Tour { get; private set; }

    private Booking() { }

    public static Result<Booking> Create(Tour tour, string customerName, string customerEmail, int seatsCount)
    {
        if (string.IsNullOrWhiteSpace(customerName))
            return Result.Failure<Booking>(Error.Validation("Booking.InvalidCustomer", "Имя туриста обязательно."));

        if (string.IsNullOrWhiteSpace(customerEmail) || !customerEmail.Contains('@'))
            return Result.Failure<Booking>(Error.Validation("Booking.InvalidEmail", "Указан некорректный Email туриста."));

        var reserved = tour.ReserveSeats(seatsCount);
        if (reserved.IsFailure)
            return Result.Failure<Booking>(reserved.Error);

        return Result.Success(new Booking
        {
            TourId = tour.Id,
            CustomerName = customerName,
            CustomerEmail = customerEmail,
            SeatsCount = seatsCount,
            TotalPrice = tour.Price * seatsCount,
            Status = BookingStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        });
    }
}
