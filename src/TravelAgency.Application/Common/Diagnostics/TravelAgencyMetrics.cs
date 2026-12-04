using System.Diagnostics.Metrics;

namespace TravelAgency.Application.Common.Diagnostics;

public sealed class TravelAgencyMetrics
{
    public const string MeterName = "TravelAgency.BusinessMetrics";

    private readonly Counter<long> _bookingsCreated;
    private readonly Counter<long> _seatsReserved;
    private readonly Histogram<double> _revenue;

    public TravelAgencyMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);
        _bookingsCreated = meter.CreateCounter<long>("travelagency.bookings.created", "{booking}", "Общее количество успешно созданных броней");
        _seatsReserved = meter.CreateCounter<long>("travelagency.seats.reserved", "{seat}", "Общее количество забронированных мест в турах");
        _revenue = meter.CreateHistogram<double>("travelagency.bookings.revenue_usd", "USD", "Распределение выручки по созданным броням в USD");
    }

    public void RecordBookingCreated(string tourTitle, int seatsCount, decimal totalPrice)
    {
        var tag = new KeyValuePair<string, object?>("tour.title", tourTitle);
        _bookingsCreated.Add(1, tag);
        _seatsReserved.Add(seatsCount, tag);
        _revenue.Record((double)totalPrice, tag);
    }
}
