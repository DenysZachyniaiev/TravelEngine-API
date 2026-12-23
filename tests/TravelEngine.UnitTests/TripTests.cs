using TravelEngine.Domain.Entities;
using TravelEngine.Domain.Enums;

namespace TravelEngine.UnitTests;

public sealed class TripTests
{
    private static readonly DateTime CreatedAt =
        new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime UpdatedAt = CreatedAt.AddHours(1);

    [Fact]
    public void AddPointMaintainsSequentialOrder()
    {
        var trip = CreateTrip();
        var place = CreatePlace(trip.UserId);

        var first = trip.AddPoint(place, UpdatedAt);
        var second = trip.AddPoint(place, UpdatedAt);
        var third = trip.AddPoint(place, UpdatedAt);

        Assert.Equal(0, first.Order);
        Assert.Equal(1, second.Order);
        Assert.Equal(2, third.Order);

        Assert.Equal(3, trip.Points.Count);
    }

    [Fact]
    public void InsertPointReindexesPointsAndRemovesInvalidSegment()
    {
        var trip = CreateTrip();
        var place = CreatePlace(trip.UserId);

        var first = trip.AddPoint(place, UpdatedAt);
        var second = trip.AddPoint(place, UpdatedAt);
        var third = trip.AddPoint(place, UpdatedAt);

        trip.AddSegment(first.Id, second.Id, TransportType.Car, UpdatedAt);

        var validSegment = trip.AddSegment(second.Id, third.Id, TransportType.Train, UpdatedAt);

        var inserted = trip.InsertPoint(place, 1, UpdatedAt);

        Assert.Equal([first.Id, inserted.Id, second.Id, third.Id], trip.Points.Select(point => point.Id));

        Assert.Equal(Enumerable.Range(0, 4), trip.Points.Select(point => point.Order));

        Assert.Same(validSegment, Assert.Single(trip.Segments));
    }

    [Fact]
    public void RemovePointReindexesPointsAndRemovesRelatedSegments()
    {
        var trip = CreateTrip();
        var place = CreatePlace(trip.UserId);

        var first = trip.AddPoint(place, UpdatedAt);
        var second = trip.AddPoint(place, UpdatedAt);
        var third = trip.AddPoint(place, UpdatedAt);
        var fourth = trip.AddPoint(place, UpdatedAt);

        trip.AddSegment(first.Id, second.Id, TransportType.Car, UpdatedAt);

        trip.AddSegment(second.Id, third.Id, TransportType.Train, UpdatedAt);

        var validSegment = trip.AddSegment(third.Id, fourth.Id, TransportType.Plane, UpdatedAt);

        trip.RemovePoint(second.Id, UpdatedAt);

        Assert.Equal([first.Id, third.Id, fourth.Id], trip.Points.Select(point => point.Id));

        Assert.Equal(Enumerable.Range(0, 3), trip.Points.Select(point => point.Order));

        Assert.Same(validSegment, Assert.Single(trip.Segments));
    }

    [Fact]
    public void MovePointReindexesPointsAndPreservesValidSegments()
    {
        var trip = CreateTrip();
        var place = CreatePlace(trip.UserId);

        var first = trip.AddPoint(place, UpdatedAt);
        var second = trip.AddPoint(place, UpdatedAt);
        var third = trip.AddPoint(place, UpdatedAt);
        var fourth = trip.AddPoint(place, UpdatedAt);

        trip.AddSegment(first.Id, second.Id, TransportType.Car, UpdatedAt);

        trip.AddSegment(second.Id, third.Id, TransportType.Train, UpdatedAt);

        var validSegment = trip.AddSegment(third.Id, fourth.Id, TransportType.Plane, UpdatedAt);

        trip.MovePoint(second.Id, 0, UpdatedAt);

        Assert.Equal([second.Id, first.Id, third.Id, fourth.Id], trip.Points.Select(point => point.Id));

        Assert.Equal(Enumerable.Range(0, 4), trip.Points.Select(point => point.Order));

        Assert.Same(validSegment, Assert.Single(trip.Segments));
    }

    [Fact]
    public void AddPointWithForeignPlaceThrowsException()
    {
        var trip = CreateTrip();
        var foreignPlace = CreatePlace(Guid.NewGuid());

        Assert.Throws<ArgumentException>(() => trip.AddPoint(foreignPlace, UpdatedAt));

        Assert.Empty(trip.Points);
    }

    [Fact]
    public void ChangePointPlaceWithForeignPlaceThrowsException()
    {
        var trip = CreateTrip();
        var originalPlace = CreatePlace(trip.UserId);
        var foreignPlace = CreatePlace(Guid.NewGuid());

        var point = trip.AddPoint(originalPlace, UpdatedAt);

        Assert.Throws<ArgumentException>(() => trip.ChangePointPlace(point.Id, foreignPlace, UpdatedAt));

        Assert.Equal(originalPlace.Id, point.PlaceId);
    }

    [Fact]
    public void AddSegmentBetweenNonConsecutivePointsThrowsException()
    {
        var trip = CreateTrip();
        var place = CreatePlace(trip.UserId);

        var first = trip.AddPoint(place, UpdatedAt);

        trip.AddPoint(place, UpdatedAt);

        var third = trip.AddPoint(place, UpdatedAt);

        Assert.Throws<ArgumentException>(
            () => trip.AddSegment(first.Id, third.Id, TransportType.Car, UpdatedAt));

        Assert.Empty(trip.Segments);
    }

    [Fact]
    public void AddDuplicateSegmentThrowsException()
    {
        var trip = CreateTrip();
        var place = CreatePlace(trip.UserId);

        var first = trip.AddPoint(place, UpdatedAt);
        var second = trip.AddPoint(place, UpdatedAt);

        var segment = trip.AddSegment(first.Id, second.Id, TransportType.Car, UpdatedAt);

        Assert.Throws<InvalidOperationException>(
            () => trip.AddSegment(first.Id, second.Id, TransportType.Train, UpdatedAt));

        Assert.Same(segment, Assert.Single(trip.Segments));
    }

    [Fact]
    public void ChangePointPlaceInvalidatesConnectedSegments()
    {
        var trip = CreateTrip();
        var place = CreatePlace(trip.UserId);

        var first = trip.AddPoint(place, UpdatedAt);
        var second = trip.AddPoint(place, UpdatedAt);
        var third = trip.AddPoint(place, UpdatedAt);
        var fourth = trip.AddPoint(place, UpdatedAt);

        var incoming = trip.AddSegment(first.Id, second.Id, TransportType.Car, UpdatedAt);

        var outgoing = trip.AddSegment(second.Id, third.Id, TransportType.Train, UpdatedAt);

        var unaffected = trip.AddSegment(third.Id, fourth.Id, TransportType.Plane, UpdatedAt);

        const string geometry = """{"type":"LineString","coordinates":[[16,51],[17,52]]}""";

        trip.SetSegmentRouteData(incoming.Id, 1000, geometry, UpdatedAt);

        trip.SetSegmentRouteData(outgoing.Id, 2000, null, UpdatedAt);

        trip.SetSegmentRouteData(unaffected.Id, 3000, null, UpdatedAt);

        var newPlace = new Place(trip.UserId, "New place", 52, 17, "PL");

        trip.ChangePointPlace(second.Id, newPlace, UpdatedAt);

        Assert.Equal(newPlace.Id, second.PlaceId);

        Assert.Null(incoming.DistanceMeters);
        Assert.Null(incoming.RouteGeometry);
        Assert.Null(outgoing.DistanceMeters);
        Assert.Equal(3000d, unaffected.DistanceMeters);

        Assert.Equal(3, trip.Segments.Count);
    }

    [Fact]
    public void ChangeTransportTypeInvalidatesRouteData()
    {
        var trip = CreateTrip();
        var place = CreatePlace(trip.UserId);

        var first = trip.AddPoint(place, UpdatedAt);
        var second = trip.AddPoint(place, UpdatedAt);

        var segment = trip.AddSegment(first.Id, second.Id, TransportType.Car, UpdatedAt);

        const string geometry = """{"type":"LineString","coordinates":[[16,51],[17,52]]}""";

        trip.SetSegmentRouteData(segment.Id, 1000, geometry, UpdatedAt);

        trip.ChangeSegmentTransportType(segment.Id, TransportType.Train, UpdatedAt);

        Assert.Equal(TransportType.Train, segment.TransportType);
        Assert.Null(segment.DistanceMeters);
        Assert.Null(segment.RouteGeometry);
    }

    [Fact]
    public void AddPointUpdatesConcurrencyStampAndTimestamp()
    {
        var trip = CreateTrip();
        var originalStamp = trip.ConcurrencyStamp;

        trip.AddPoint(CreatePlace(trip.UserId), UpdatedAt);

        Assert.NotEqual(originalStamp, trip.ConcurrencyStamp);
        Assert.Equal(UpdatedAt, trip.UpdatedAtUtc);
    }

    [Fact]
    public void MovePointToSamePositionPreservesConcurrencyStamp()
    {
        var trip = CreateTrip();

        var point = trip.AddPoint(CreatePlace(trip.UserId), UpdatedAt);

        var originalStamp = trip.ConcurrencyStamp;

        trip.MovePoint(point.Id, point.Order, UpdatedAt.AddHours(1));

        Assert.Equal(originalStamp, trip.ConcurrencyStamp);
        Assert.Equal(UpdatedAt, trip.UpdatedAtUtc);
    }

    [Fact]
    public void UpdateDetailsWithInvalidDateRangePreservesOriginalState()
    {
        var trip = CreateTrip();
        var originalStamp = trip.ConcurrencyStamp;

        Assert.Throws<ArgumentException>(() => trip.UpdateDetails(
            "Modified trip",
            "Modified description",
            new DateOnly(2026, 12, 10),
            new DateOnly(2026, 12, 5),
            UpdatedAt));

        Assert.Equal("Test trip", trip.Name);
        Assert.Null(trip.Description);
        Assert.Equal(new DateOnly(2026, 12, 1), trip.StartDate);
        Assert.Equal(new DateOnly(2026, 12, 5), trip.EndDate);
        Assert.Equal(originalStamp, trip.ConcurrencyStamp);
        Assert.Null(trip.UpdatedAtUtc);
    }

    [Theory]
    [InlineData("Trip\0name", null, "name")]
    [InlineData("Trip name", "Line\0two", "description")]
    public void ConstructorRejectsNulInDetails(string name, string? description, string expectedParameter)
    {
        var startDate = new DateOnly(2026, 12, 1);
        var endDate = new DateOnly(2026, 12, 5);

        var exception = Assert.Throws<ArgumentException>(
            () => new Trip(Guid.NewGuid(), name, description, startDate, endDate, CreatedAt));

        Assert.Equal(expectedParameter, exception.ParamName);
    }

    [Theory]
    [InlineData("Trip\0name", null, "name")]
    [InlineData("New name", "Line\0two", "description")]
    public void UpdateDetailsRejectsNulAndPreservesOriginalState(
        string name,
        string? description,
        string expectedParameter)
    {
        var trip = CreateTrip();
        var originalStamp = trip.ConcurrencyStamp;

        var exception = Assert.Throws<ArgumentException>(
            () => trip.UpdateDetails(name, description, trip.StartDate, trip.EndDate, UpdatedAt));

        Assert.Equal(expectedParameter, exception.ParamName);
        Assert.Equal("Test trip", trip.Name);
        Assert.Null(trip.Description);
        Assert.Null(trip.UpdatedAtUtc);
        Assert.Equal(originalStamp, trip.ConcurrencyStamp);
    }

    [Fact]
    public void ConstructorAndUpdateDetailsPreserveDescriptionLineBreaks()
    {
        var startDate = new DateOnly(2026, 12, 1);
        var endDate = new DateOnly(2026, 12, 5);
        var trip = new Trip(Guid.NewGuid(), "Trip",
            "First\nSecond", startDate, endDate, CreatedAt);

        Assert.Equal("First\nSecond", trip.Description);

        trip.UpdateDetails(trip.Name, "Third\r\nFourth", startDate, endDate, UpdatedAt);

        Assert.Equal("Third\r\nFourth", trip.Description);
    }

    private static Trip CreateTrip()
    {
        return new Trip(
            Guid.NewGuid(),
            "Test trip",
            null,
            new DateOnly(2026, 12, 1),
            new DateOnly(2026, 12, 5),
            CreatedAt);
    }

    private static Place CreatePlace(Guid userId)
    {
        return new Place(userId, "Test place", 51, 16, "PL");
    }
}
