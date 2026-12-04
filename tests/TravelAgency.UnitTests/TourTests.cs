using FluentAssertions;
using TravelAgency.Domain.Entities;

namespace TravelAgency.UnitTests;

public class TourTests
{
    private static Tour CreateTour(int seats) =>
        new("Dubai Safari", "UAE", 500m, seats, DateTime.UtcNow.AddDays(5), DateTime.UtcNow.AddDays(10));

    [Fact]
    public void ReserveSeats_WhenRequestedSeatsExceedAvailable_ShouldReturnFailure()
    {
        var tour = CreateTour(3);

        tour.ReserveSeats(5).IsSuccess.Should().BeFalse();
        tour.AvailableSeats.Should().Be(3);
    }

    [Fact]
    public void ReserveSeats_WhenValidSeatsProvided_ShouldDecreaseAvailableSeatsAndReturnSuccess()
    {
        var tour = CreateTour(5);

        tour.ReserveSeats(2).IsSuccess.Should().BeTrue();
        tour.AvailableSeats.Should().Be(3);
    }
}
