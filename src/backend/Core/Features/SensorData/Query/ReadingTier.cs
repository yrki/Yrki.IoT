namespace Core.Features.SensorData.Query;

public enum ReadingTier
{
    Raw,
    FiveMinute,
    OneHour,
}

public static class ReadingTierResolver
{
    private static readonly TimeSpan RawThreshold = TimeSpan.FromDays(7);
    private static readonly TimeSpan FiveMinuteThreshold = TimeSpan.FromDays(180);

    public static ReadingTier Resolve(DateTimeOffset from, DateTimeOffset to)
    {
        var span = to - from;

        if (span <= RawThreshold)
            return ReadingTier.Raw;

        if (span <= FiveMinuteThreshold)
            return ReadingTier.FiveMinute;

        return ReadingTier.OneHour;
    }

    public static string ViewName(ReadingTier tier) => tier switch
    {
        ReadingTier.FiveMinute => "sensor_readings_5min",
        ReadingTier.OneHour => "sensor_readings_1h",
        _ => "sensor_readings",
    };
}
