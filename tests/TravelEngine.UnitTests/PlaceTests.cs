using TravelEngine.Domain.Entities;

namespace TravelEngine.UnitTests;

public sealed class PlaceTests
{
    [Theory]
    [InlineData(90.1, 0, "latitude")]
    [InlineData(-90.1, 0, "latitude")]
    [InlineData(0, 180.1, "longitude")]
    [InlineData(0, -180.1, "longitude")]
    [InlineData(double.NaN, 0, "latitude")]
    [InlineData(0, double.NaN, "longitude")]
    [InlineData(double.PositiveInfinity, 0, "latitude")]
    [InlineData(0, double.NegativeInfinity, "longitude")]
    public void ConstructorWithInvalidCoordinatesThrowsException(
        double latitude,
        double longitude,
        string expectedParameter)
    {
        var userId = Guid.NewGuid();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => new Place(userId, "Test place", latitude, longitude));

        Assert.Equal(expectedParameter, exception.ParamName);
    }

    [Fact]
    public void ConstructorRejectsNulInName()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => new Place(Guid.NewGuid(), "First\0place", 51, 16));

        Assert.Equal("name", exception.ParamName);
    }

    [Fact]
    public void RenameRejectsNulAndPreservesOriginalName()
    {
        var place = new Place(Guid.NewGuid(), "Original", 51, 16);

        var exception = Assert.Throws<ArgumentException>(() => place.Rename("New\0name"));

        Assert.Equal("name", exception.ParamName);
        Assert.Equal("Original", place.Name);
    }
}
