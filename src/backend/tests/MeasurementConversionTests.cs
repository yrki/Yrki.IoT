using Core.Features.SensorData;

namespace tests;

[TestClass]
public class MeasurementConversionTests
{
    [TestMethod]
    [DataRow(23.92, "23.92")]
    [DataRow(-0.12, "-0.12")]
    [DataRow(120.0, "120")]
    [DataRow(1774499580.0, "1774499580")]
    [DataRow(0.00000123, "0.00000123")]
    [DataRow(1.5e20, "150000000000000000000")]
    [DataRow(0.1 + 0.2, "0.3")]
    public void Shall_convert_double_without_binary_noise(double value, string expected)
    {
        // Arrange
        var expectedValue = decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture);

        // Act
        var result = value.ToMeasurementDecimal();

        // Assert
        Assert.AreEqual(expectedValue, result);
    }
}
