using TravelEngine.Domain.Enums;

namespace TravelEngine.Domain.Entities;

public sealed class Trip
{
    private readonly List<TripPoint> _points = [];
    private readonly List<TripSegment> _segments = [];

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
    public Guid ConcurrencyStamp { get; private set; }

    public IReadOnlyList<TripPoint> Points => _points.OrderBy(point => point.Order).ToList().AsReadOnly();

    public IReadOnlyCollection<TripSegment> Segments => _segments.AsReadOnly();

    private Trip() { }

    public Trip(Guid userId, string name, string? description, DateOnly startDate, DateOnly endDate, DateTime utcNow)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User ID cannot be empty.", nameof(userId));
        }

        EnsureUtc(utcNow);

        Id = Guid.NewGuid();
        UserId = userId;
        CreatedAtUtc = utcNow;
        ConcurrencyStamp = Guid.NewGuid();

        SetDetails(name, description, startDate, endDate);
    }

    public void UpdateDetails(string name, string? description, DateOnly startDate, DateOnly endDate, DateTime utcNow)
    {
        EnsureUtc(utcNow);

        if (SetDetails(name, description, startDate, endDate))
        {
            Touch(utcNow);
        }
    }

    public TripPoint AddPoint(Place place, DateTime utcNow)
    {
        return InsertPoint(place, _points.Count, utcNow);
    }

    public TripPoint InsertPoint(Place place, int order, DateTime utcNow)
    {
        EnsureUtc(utcNow);
        EnsurePlaceOwnership(place);

        ArgumentOutOfRangeException.ThrowIfNegative(order);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(order, _points.Count);

        var point = new TripPoint(Id, place, order);

        SortPoints();

        _points.Insert(order, point);

        ReindexPoints();
        RemoveInvalidSegments();
        Touch(utcNow);

        return point;
    }

    public void RemovePoint(Guid pointId, DateTime utcNow)
    {
        EnsureUtc(utcNow);

        var point = GetPoint(pointId);

        SortPoints();

        _points.Remove(point);

        ReindexPoints();
        RemoveInvalidSegments();
        Touch(utcNow);
    }

    public void MovePoint(Guid pointId, int newOrder, DateTime utcNow)
    {
        EnsureUtc(utcNow);

        ArgumentOutOfRangeException.ThrowIfNegative(newOrder);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(newOrder, _points.Count);

        var point = GetPoint(pointId);

        if (point.Order == newOrder)
        {
            return;
        }

        SortPoints();

        _points.Remove(point);
        _points.Insert(newOrder, point);

        ReindexPoints();
        RemoveInvalidSegments();
        Touch(utcNow);
    }

    public void ChangePointPlace(Guid pointId, Place place, DateTime utcNow)
    {
        EnsureUtc(utcNow);
        EnsurePlaceOwnership(place);

        var point = GetPoint(pointId);

        if (point.PlaceId == place.Id)
        {
            return;
        }

        point.ChangePlace(place);

        InvalidatePointSegments(pointId);
        Touch(utcNow);
    }

    public TripSegment AddSegment(Guid startPointId, Guid endPointId, TransportType transportType, DateTime utcNow)
    {
        EnsureUtc(utcNow);

        var startPoint = GetPoint(startPointId);
        var endPoint = GetPoint(endPointId);

        if (_segments.Any(segment => segment.StartPointId == startPointId || segment.EndPointId == endPointId))
        {
            throw new InvalidOperationException("A segment already exists for one of these endpoints.");
        }

        var segment = new TripSegment(Id, startPoint, endPoint, transportType);

        _segments.Add(segment);

        Touch(utcNow);

        return segment;
    }

    public void RemoveSegment(Guid segmentId, DateTime utcNow)
    {
        EnsureUtc(utcNow);

        var segment = GetSegment(segmentId);

        _segments.Remove(segment);

        Touch(utcNow);
    }

    public void ChangeSegmentTransportType(Guid segmentId, TransportType transportType, DateTime utcNow)
    {
        EnsureUtc(utcNow);

        var segment = GetSegment(segmentId);

        if (segment.TransportType == transportType)
        {
            return;
        }

        segment.ChangeTransportType(transportType);

        Touch(utcNow);
    }

    public void SetSegmentRouteData(Guid segmentId, double distanceMeters, string? routeGeometry, DateTime utcNow)
    {
        EnsureUtc(utcNow);

        var segment = GetSegment(segmentId);

        if (segment.DistanceMeters is { } currentDistance && currentDistance.Equals(distanceMeters)
            && segment.RouteGeometry == routeGeometry)
        {
            return;
        }

        segment.SetRouteData(distanceMeters, routeGeometry);

        Touch(utcNow);
    }

    private bool SetDetails(string name, string? description, DateOnly startDate, DateOnly endDate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (name.Contains('\0'))
        {
            throw new ArgumentException("Trip name cannot contain a NUL character.", nameof(name));
        }

        if (description?.Contains('\0') == true)
        {
            throw new ArgumentException("Trip description cannot contain a NUL character.", nameof(description));
        }

        name = name.Trim();
        description = string.IsNullOrWhiteSpace(description)
            ? null
            : description.Trim();

        if (name.Length > 150)
        {
            throw new ArgumentException("Trip name cannot exceed 150 characters.", nameof(name));
        }

        if (description?.Length > 2000)
        {
            throw new ArgumentException("Trip description cannot exceed 2000 characters.", nameof(description));
        }

        if (endDate < startDate)
        {
            throw new ArgumentException("End date cannot precede start date.", nameof(endDate));
        }

        if (Name == name && Description == description && StartDate == startDate && EndDate == endDate)
        {
            return false;
        }

        Name = name;
        Description = description;
        StartDate = startDate;
        EndDate = endDate;

        return true;
    }

    private TripPoint GetPoint(Guid pointId)
    {
        return _points.Find(point => point.Id == pointId)
            ?? throw new ArgumentException("Point does not belong to this trip.", nameof(pointId));
    }

    private TripSegment GetSegment(Guid segmentId)
    {
        return _segments.Find(segment => segment.Id == segmentId)
            ?? throw new ArgumentException("Segment does not belong to this trip.", nameof(segmentId));
    }

    private void EnsurePlaceOwnership(Place place)
    {
        ArgumentNullException.ThrowIfNull(place);

        if (place.UserId != UserId)
        {
            throw new ArgumentException("Place must belong to the trip owner.", nameof(place));
        }
    }

    private void SortPoints()
    {
        _points.Sort((first, second) => first.Order.CompareTo(second.Order));
    }

    private void ReindexPoints()
    {
        for (var index = 0; index < _points.Count; index++)
        {
            _points[index].SetOrder(index);
        }
    }

    private void RemoveInvalidSegments()
    {
        var pointOrders = _points.ToDictionary(point => point.Id, point => point.Order);

        _segments.RemoveAll(segment => !pointOrders.TryGetValue(segment.StartPointId, out var startOrder)
            || !pointOrders.TryGetValue(segment.EndPointId, out var endOrder)
            || endOrder != startOrder + 1);
    }

    private void InvalidatePointSegments(Guid pointId)
    {
        foreach (var segment in _segments)
        {
            if (segment.StartPointId == pointId || segment.EndPointId == pointId)
            {
                segment.InvalidateRouteData();
            }
        }
    }

    private void Touch(DateTime utcNow)
    {
        UpdatedAtUtc = utcNow;
        ConcurrencyStamp = Guid.NewGuid();
    }

    private static void EnsureUtc(DateTime utcNow)
    {
        if (utcNow.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Timestamp must be in UTC.", nameof(utcNow));
        }
    }
}
