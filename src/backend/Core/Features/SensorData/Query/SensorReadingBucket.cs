namespace Core.Features.SensorData.Query;

public record SensorReadingBucket(
    DateTimeOffset Bucket,
    string SensorId,
    string SensorType,
    decimal AvgValue,
    decimal MinValue,
    decimal MaxValue,
    long SampleCount);
