namespace Yrki.IoT.LoRa.Parser;

/// <summary>
/// Represents a parsed LoRa frame header with basic metadata
/// extracted before decryption/payload parsing.
/// </summary>
public record LoRaFrame(
    string DeviceAddress,
    LoRaFrameType FrameType,
    byte[] Payload,
    int FrameCounter);
