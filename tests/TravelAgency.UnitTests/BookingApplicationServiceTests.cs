using FluentAssertions;
using NSubstitute; // Или Moq, в зависимости от того, что подключено в проекте
using TravelAgency.Application.Bookings;
using TravelAgency.Application.Interfaces;
using TravelAgency.Domain.Entities;
using TravelAgency.Domain.Errors;
using Xunit;

namespace TravelAgency.UnitTests;

public class BookingApplicationServiceTests

{
    [Fact]
    public async Task ReserveSeatsAsync_WhenTourNotFound_ShouldReturnNotFoundError()
    {
        // 1. Arrange (Подготовка заглушек)
        // Создаем фальшивые (mock) репозитории, так как к реальной БД мы не подключаемся
        var tourRepositoryMock = Substitute.For<ITourRepository>();
        var bookingRepositoryMock = Substitute.For<IBookingRepository>();
        var unitOfWorkMock = Substitute.For<IUnitOfWork>();

        var nonExistentTourId = Guid.NewGuid();

        // Программируем заглушку: если спросят тур по этому ID, верни null (тур не найден)
        tourRepositoryMock
            .GetByIdAsync(nonExistentTourId, Arg.Any<CancellationToken>())
            .Returns((Tour?)null);

        // Создаем тестируемый сервис, передавая ему наши фальшивые репозитории через конструктор
        var service = new BookingApplicationService(
            tourRepositoryMock,
            bookingRepositoryMock,
            unitOfWorkMock
        );

        var request = new ReserveSeatsRequest(
            TourId: nonExistentTourId,
            CustomerName: "Komronkhon",
            CustomerEmail: "komron@example.com",
            SeatsCount: 2
        );

        // 2. Act (Действие)
        var result = await service.ReserveSeatsAsync(request);

        // 3. Assert (Проверка)
        // Проверяем, что результат неуспешный
        result.IsSuccess.Should().BeFalse();

        // Проверяем, что ошибка имеет именно тип NotFound
        result.Error.Code.Should().Be("Tour.NotFound");

        // Проверяем, что репозиторий бронирования НИКОГДА не вызывался на сохранение, так как тура не существует
        await bookingRepositoryMock
            .DidNotReceive()
            .AddAsync(Arg.Any<Booking>(), Arg.Any<CancellationToken>());
    }
}