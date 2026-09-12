namespace Contracts.Mqtt;

/// <summary>
/// MQTT payload for raw LoRa frames.
///
/// Topic: lora/raw
///
/// Example:
/// {
///   "payloadHex": "7BF7BAC1...",
///   "gatewayId": "Thomass-MacBook-Pro.local",
///   "receiver": "rc1180",
///   "rssi": -108,
///   "timestamp": "2026-04-23T13:04:37.5360000+00:00"
/// }
/// </summary>
public record LoRaMqttMessage(
    string PayloadHex,
    string? GatewayId = null,
    string? Receiver = null,
    int? Rssi = null,
    DateTimeOffset? Timestamp = null);
