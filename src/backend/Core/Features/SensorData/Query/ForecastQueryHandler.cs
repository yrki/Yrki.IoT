using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Contracts.Responses;
using Core.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Core.Features.SensorData.Query;

public class ForecastQueryHandler(
    DatabaseContext db,
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<ForecastQueryHandler> logger)
{
    private static readonly HashSet<string> MonotonicSensorTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Volume", "TotalVolume", "PositiveVolume", "NegativeVolume",
        "OnTimeInDays", "OperatingTimeInDays", "OnTime",
        "ErrorFreeTimeSeconds",
    };

    private static readonly HashSet<string> BoundedSensorTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "CO2", "CO2AverageLastHour", "CO2AverageLast24Hours",
        "Temperature", "TemperatureAverageLastHour", "TemperatureAverageLast24Hours",
        "Humidity", "HumidityAverageLastHour", "HumidityAverageLast24Hours",
        "Sound", "SoundAverageLastHour",
        "RemainingBattery",
        "Flow",
        "RSSI",
    };

    private static readonly HashSet<string> NoForecastSensorTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "OnDate", "ProductVersion", "AlarmCode", "HasAlarm",
        "CO2LastUsedCalibrationValue", "CO2MinutesToNextCalibration",
    };

    public async Task<IReadOnlyList<ForecastPointResponse>> HandleAsync(
        string sensorId,
        string sensorType,
        int forecastHours,
        CancellationToken cancellationToken = default)
    {
        if (NoForecastSensorTypes.Contains(sensorType))
            return [];

        var historyHours = Math.Max(forecastHours * 3, 336);
        var since = DateTimeOffset.UtcNow.AddHours(-historyHours);
        var now = DateTimeOffset.UtcNow;
        var tier = ReadingTierResolver.Resolve(since, now);

        List<(DateTimeOffset Timestamp, decimal Value)> readings = await db.SensorReadings
            .AsNoTracking()
            .Where(r => r.SensorId == sensorId && r.SensorType == sensorType && r.Timestamp >= since)
            .OrderBy(r => r.Timestamp)
            .Select(r => new ValueTuple<DateTimeOffset, decimal>(r.Timestamp, r.Value))
            .ToListAsync(cancellationToken);

        if (readings.Count < 10 && tier != ReadingTier.Raw && db.Database.IsRelational())
        {
            var view = ReadingTierResolver.ViewName(tier);
            #pragma warning disable EF1002 // View name is from ReadingTierResolver.ViewName — not user input
            var buckets = await db.Database
                .SqlQueryRaw<SensorReadingBucket>(
                    $$"""
                    SELECT bucket AS "Bucket", sensor_id AS "SensorId", sensor_type AS "SensorType",
                           avg_value AS "AvgValue", min_value AS "MinValue", max_value AS "MaxValue",
                           sample_count AS "SampleCount"
                    FROM {{view}}
                    WHERE sensor_id = {0} AND sensor_type = {1} AND bucket >= {2}
                    ORDER BY bucket
                    """,
                    sensorId, sensorType, since)
                .ToListAsync(cancellationToken);
            #pragma warning restore EF1002

            readings = buckets.Select(b => (b.Bucket, b.AvgValue)).ToList();
        }

        if (readings.Count < 10)
        {
            logger.LogWarning("Not enough data points ({Count}) for forecast of {SensorId}/{SensorType}",
                readings.Count, sensorId, sensorType);
            return [];
        }

        var history = readings.Select(r => new ProphetDataPoint(
            r.Timestamp.ToString("o"),
            (double)r.Value)).ToList();

        var mode = GetForecastMode(sensorType);
        var prophetUrl = configuration["Prophet:BaseUrl"] ?? "http://prophet:8000";
        var request = new ProphetForecastRequest(history, forecastHours, "h", mode);

        try
        {
            var client = httpClientFactory.CreateClient();
            var response = await client.PostAsJsonAsync($"{prophetUrl}/forecast", request, cancellationToken);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<ProphetForecastResponse>(cancellationToken);

            if (result?.Forecast is null)
                return [];

            return result.Forecast.Select(p => new ForecastPointResponse(
                DateTimeOffset.Parse(p.Ds),
                p.Yhat.ToMeasurementDecimal(),
                p.YhatLower.ToMeasurementDecimal(),
                p.YhatUpper.ToMeasurementDecimal())).ToList();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get forecast from Prophet service");
            return [];
        }
    }

    private static string GetForecastMode(string sensorType)
    {
        if (MonotonicSensorTypes.Contains(sensorType))
            return "monotonic";
        if (BoundedSensorTypes.Contains(sensorType))
            return "bounded";
        return "default";
    }

    private record ProphetDataPoint(
        [property: JsonPropertyName("ds")] string Ds,
        [property: JsonPropertyName("y")] double Y);

    private record ProphetForecastRequest(
        [property: JsonPropertyName("history")] List<ProphetDataPoint> History,
        [property: JsonPropertyName("periods")] int Periods,
        [property: JsonPropertyName("freq")] string Freq,
        [property: JsonPropertyName("mode")] string Mode);

    private record ProphetForecastPoint(
        [property: JsonPropertyName("ds")] string Ds,
        [property: JsonPropertyName("yhat")] double Yhat,
        [property: JsonPropertyName("yhat_lower")] double YhatLower,
        [property: JsonPropertyName("yhat_upper")] double YhatUpper);

    private record ProphetForecastResponse(
        [property: JsonPropertyName("forecast")] List<ProphetForecastPoint> Forecast);
}
