namespace Core.Models;

public class GatewayPosition
{
    public DateTimeOffset Timestamp { get; set; }
    public required string GatewayUniqueId { get; set; }
    public double? Longitude { get; set; }
    public double? Latitude { get; set; }
    public double? Heading { get; set; }
    public bool DriveBy { get; set; }
}
