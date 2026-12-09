namespace TravelEngine.Domain.Entities;

public sealed class TripPoint
{
    public Guid Id { get; private set; }
    public Guid TripId { get; private set; }
    public Guid PlaceId { get; private set; }
    public int Order { get; private set; }

    public Place Place { get; private set; } = null!;

    private TripPoint() { }

    internal TripPoint(Guid tripId, Place place, int order)
    {
        if (tripId == Guid.Empty)
        {
            throw new ArgumentException("Trip ID cannot be empty.", nameof(tripId));
        }

        Id = Guid.NewGuid();
        TripId = tripId;

        ChangePlace(place);
        SetOrder(order);
    }

    internal void SetOrder(int order)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(order);

        Order = order;
    }

    internal void ChangePlace(Place place)
    {
        ArgumentNullException.ThrowIfNull(place);

        Place = place;
        PlaceId = place.Id;
    }
}
