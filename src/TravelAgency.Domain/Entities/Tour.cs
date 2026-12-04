using TravelAgency.Domain.Common;

namespace TravelAgency.Domain.Entities;

public sealed class Tour : BaseEntity
{
    public string Title { get; private set; } = string.Empty;
    public string Destination { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public int AvailableSeats { get; private set; }
    public byte[] RowVersion { get; private set; } = [];
    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public bool IsActive { get; private set; }

    private Tour() { }

    public Tour(string title, string destination, decimal price, int availableSeats, DateTime startDate, DateTime endDate)
    {
        Title = title;
        Destination = destination;
        Price = price;
        AvailableSeats = availableSeats;
        StartDate = startDate;
        EndDate = endDate;
        IsActive = true;
    }

    public Result ReserveSeats(int count)
    {
        if (!IsActive)
            return Result.Failure(Error.Conflict("Tour.Inactive", "Этот тур закрыт для бронирования."));

        if (count <= 0)
            return Result.Failure(Error.Validation("Tour.InvalidSeatCount", "Количество бронируемых мест должно быть больше нуля."));

        if (AvailableSeats < count)
            return Result.Failure(Error.Conflict("Tour.NotEnoughSeats", $"Недостаточно свободных мест. Запрошено: {count}, доступно: {AvailableSeats}."));

        AvailableSeats -= count;
        return Result.Success();
    }
}
