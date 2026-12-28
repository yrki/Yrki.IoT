using Core.Features.SensorData.Query;

namespace tests;

[TestClass]
public class ReadingTierResolverTests
{
    [TestMethod]
    public void Shall_return_raw_for_span_under_seven_days()
    {
        // Arrange
        var to = DateTimeOffset.UtcNow;
        var from = to.AddDays(-6);

        // Act
        var tier = ReadingTierResolver.Resolve(from, to);

        // Assert
        Assert.AreEqual(ReadingTier.Raw, tier);
    }

    [TestMethod]
    public void Shall_return_raw_for_span_exactly_seven_days()
    {
        // Arrange
        var to = DateTimeOffset.UtcNow;
        var from = to.AddDays(-7);

        // Act
        var tier = ReadingTierResolver.Resolve(from, to);

        // Assert
        Assert.AreEqual(ReadingTier.Raw, tier);
    }

    [TestMethod]
    public void Shall_return_five_minute_for_span_over_seven_days()
    {
        // Arrange
        var to = DateTimeOffset.UtcNow;
        var from = to.AddDays(-8);

        // Act
        var tier = ReadingTierResolver.Resolve(from, to);

        // Assert
        Assert.AreEqual(ReadingTier.FiveMinute, tier);
    }

    [TestMethod]
    public void Shall_return_five_minute_for_span_at_six_months()
    {
        // Arrange
        var to = DateTimeOffset.UtcNow;
        var from = to.AddDays(-180);

        // Act
        var tier = ReadingTierResolver.Resolve(from, to);

        // Assert
        Assert.AreEqual(ReadingTier.FiveMinute, tier);
    }

    [TestMethod]
    public void Shall_return_one_hour_for_span_over_six_months()
    {
        // Arrange
        var to = DateTimeOffset.UtcNow;
        var from = to.AddDays(-181);

        // Act
        var tier = ReadingTierResolver.Resolve(from, to);

        // Assert
        Assert.AreEqual(ReadingTier.OneHour, tier);
    }

    [TestMethod]
    public void Shall_return_raw_for_short_three_hour_span()
    {
        // Arrange
        var to = DateTimeOffset.UtcNow;
        var from = to.AddHours(-3);

        // Act
        var tier = ReadingTierResolver.Resolve(from, to);

        // Assert
        Assert.AreEqual(ReadingTier.Raw, tier);
    }

    [TestMethod]
    public void Shall_return_correct_view_name_for_raw()
    {
        // Act & Assert
        Assert.AreEqual("sensor_readings", ReadingTierResolver.ViewName(ReadingTier.Raw));
    }

    [TestMethod]
    public void Shall_return_correct_view_name_for_five_minute()
    {
        // Act & Assert
        Assert.AreEqual("sensor_readings_5min", ReadingTierResolver.ViewName(ReadingTier.FiveMinute));
    }

    [TestMethod]
    public void Shall_return_correct_view_name_for_one_hour()
    {
        // Act & Assert
        Assert.AreEqual("sensor_readings_1h", ReadingTierResolver.ViewName(ReadingTier.OneHour));
    }

    [TestMethod]
    public void Shall_return_one_hour_for_year_long_span()
    {
        // Arrange
        var to = DateTimeOffset.UtcNow;
        var from = to.AddDays(-365);

        // Act
        var tier = ReadingTierResolver.Resolve(from, to);

        // Assert
        Assert.AreEqual(ReadingTier.OneHour, tier);
    }
}
