using System.Globalization;

namespace Core.Features.SensorData;

public static class MeasurementConversion
{
    // Since .NET 11, casting double to decimal keeps the exact binary value (23.92 becomes
    // 23.920000000000001705...). Measurements are decimal by nature, so round to the 15
    // significant digits a double can represent faithfully.
    public static decimal ToMeasurementDecimal(this double value) =>
        decimal.Parse(
            value.ToString("G15", CultureInfo.InvariantCulture),
            NumberStyles.Float,
            CultureInfo.InvariantCulture);
}
