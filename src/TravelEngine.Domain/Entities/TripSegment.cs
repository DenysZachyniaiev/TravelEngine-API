using TravelEngine.Domain.Enums;

namespace TravelEngine.Domain.Entities;

public sealed class TripSegment
{
    public Guid Id { get; private set; }
    public Guid TripId { get; private set; }
    public Guid StartPointId { get; private set; }
    public Guid EndPointId { get; private set; }
    public TransportType TransportType { get; private set; }
    public double? DistanceMeters { get; private set; }
    public string? RouteGeometry { get; private set; }

    public TripPoint StartPoint { get; private set; } = null!;
    public TripPoint EndPoint { get; private set; } = null!;

    private TripSegment() { }

    internal TripSegment(
        Guid tripId,
        TripPoint startPoint,
        TripPoint endPoint,
        TransportType transportType)
    {
        ArgumentNullException.ThrowIfNull(startPoint);
        ArgumentNullException.ThrowIfNull(endPoint);

        if (tripId == Guid.Empty)
        {
            throw new ArgumentException("Trip ID cannot be empty.", nameof(tripId));
        }

        if (startPoint.TripId != tripId || endPoint.TripId != tripId)
        {
            throw new ArgumentException("Both points must belong to the same trip.");
        }

        if (endPoint.Order != startPoint.Order + 1)
        {
            throw new ArgumentException("Segment must connect consecutive trip points.");
        }

        Id = Guid.NewGuid();
        TripId = tripId;

        StartPoint = startPoint;
        StartPointId = startPoint.Id;

        EndPoint = endPoint;
        EndPointId = endPoint.Id;

        ChangeTransportType(transportType);
    }

    internal void ChangeTransportType(TransportType transportType)
    {
        if (!Enum.IsDefined(transportType))
        {
            throw new ArgumentOutOfRangeException(nameof(transportType));
        }

        if (TransportType == transportType)
        {
            return;
        }

        TransportType = transportType;

        InvalidateRouteData();
    }

    internal void SetRouteData(
        double distanceMeters,
        string? routeGeometry = null)
    {
        if (!double.IsFinite(distanceMeters) || distanceMeters < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(distanceMeters));
        }

        if (routeGeometry is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(routeGeometry);
        }

        DistanceMeters = distanceMeters;
        RouteGeometry = routeGeometry;
    }

    internal void InvalidateRouteData()
    {
        DistanceMeters = null;
        RouteGeometry = null;
    }
}
