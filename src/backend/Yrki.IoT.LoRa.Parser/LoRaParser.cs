namespace Yrki.IoT.LoRa.Parser;

/// <summary>
/// Entry point for LoRa frame parsing.
/// Currently supports frame header parsing only.
/// Payload decryption and device-specific parsing will be added
/// as device types are identified.
/// </summary>
public class LoRaParser
{
    /// <summary>
    /// Parses a raw LoRa PHYPayload into a frame header.
    /// </summary>
    public LoRaFrame ParseFrame(byte[] data) => LoRaFrameReader.Parse(data);

    /// <summary>
    /// Parses a hex-encoded LoRa PHYPayload into a frame header.
    /// </summary>
    public LoRaFrame ParseFrame(string hex) => LoRaFrameReader.Parse(LoRaFrameReader.HexToBytes(hex));
}
