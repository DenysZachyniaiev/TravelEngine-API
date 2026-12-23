namespace TravelEngine.Domain.Entities;

public sealed class Place
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Name { get; private set; } = null!;
    public double Latitude { get; private set; }
    public double Longitude { get; private set; }
    public string? CountryCode { get; private set; }

    private Place() { }

    public Place(
        Guid userId,
        string name,
        double latitude,
        double longitude,
        string? countryCode = null)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User ID cannot be empty.", nameof(userId));
        }

        if (!double.IsFinite(latitude) || latitude is < -90 or > 90)
        {
            throw new ArgumentOutOfRangeException(nameof(latitude));
        }

        if (!double.IsFinite(longitude) || longitude is < -180 or > 180)
        {
            throw new ArgumentOutOfRangeException(nameof(longitude));
        }

        Id = Guid.NewGuid();
        UserId = userId;
        Latitude = latitude;
        Longitude = longitude;

        Rename(name);
        SetCountryCode(countryCode);
    }

    public void Rename(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (name.Contains('\0'))
        {
            throw new ArgumentException("Place name cannot contain a NUL character.", nameof(name));
        }

        name = name.Trim();

        if (name.Length > 200)
        {
            throw new ArgumentException("Place name cannot exceed 200 characters.", nameof(name));
        }

        Name = name;
    }

    public void SetCountryCode(string? countryCode)
    {
        if (countryCode is null)
        {
            CountryCode = null;

            return;
        }

        countryCode = countryCode.Trim().ToUpperInvariant();

        if (countryCode.Length != 2 || countryCode.Any(c => c is < 'A' or > 'Z'))
        {
            throw new ArgumentException("Country code must contain two ASCII letters.", nameof(countryCode));
        }

        CountryCode = countryCode;
    }
}
