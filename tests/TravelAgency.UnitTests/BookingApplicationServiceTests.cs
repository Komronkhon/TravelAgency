using System.Diagnostics.Metrics;
using FluentAssertions;
using NSubstitute;
using TravelAgency.Application.Bookings;
using TravelAgency.Application.Common.Diagnostics;
using TravelAgency.Application.Interfaces;
using TravelAgency.Domain.Entities;

namespace TravelAgency.UnitTests;

public class BookingApplicationServiceTests
{
    private readonly ITourRepository _tours = Substitute.For<ITourRepository>();
    private readonly IBookingRepository _bookings = Substitute.For<IBookingRepository>();
    private readonly IEventBus _eventBus = Substitute.For<IEventBus>();
    private readonly BookingApplicationService _service;

    public BookingApplicationServiceTests()
    {
        var meterFactory = Substitute.For<IMeterFactory>();
        meterFactory.Create(Arg.Any<MeterOptions>()).Returns(new Meter("TravelAgency.Tests"));
        _service = new BookingApplicationService(_tours, _bookings, new TravelAgencyMetrics(meterFactory), _eventBus);
    }

    [Fact]
    public async Task CreateBookingAsync_WhenTourNotFound_ShouldReturnNotFoundError()
    {
        var tourId = Guid.NewGuid();
        _tours.GetByIdAsync(tourId, Arg.Any<CancellationToken>()).Returns((Tour?)null);

        var result = await _service.CreateBookingAsync(new CreateBookingRequest(tourId, "Komronkhon", "koma@example.com", 2));

        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Tour.NotFound");
        await _bookings.DidNotReceive().AddAsync(Arg.Any<Booking>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateBookingAsync_WhenTourHasAvailableSeats_ShouldDecreaseSeatsAndSaveBooking()
    {
        var tour = new Tour("Imperial Dubai", "UAE", 1000m, 10, DateTime.UtcNow.AddDays(10), DateTime.UtcNow.AddDays(17));
        _tours.GetByIdAsync(tour.Id, Arg.Any<CancellationToken>()).Returns(tour);

        var result = await _service.CreateBookingAsync(new CreateBookingRequest(tour.Id, "Komronkhon", "koma@example.com", 2));

        result.IsSuccess.Should().BeTrue();
        tour.AvailableSeats.Should().Be(8);
        await _bookings.Received(1).AddAsync(
            Arg.Is<Booking>(b => b.TourId == tour.Id && b.SeatsCount == 2 && b.TotalPrice == 2000m),
            Arg.Any<CancellationToken>());
        await _bookings.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _eventBus.Received(1).PublishAsync(
            Arg.Is<BookingCreatedEvent>(e => e.TourId == tour.Id),
            Arg.Any<CancellationToken>());
    }
}
