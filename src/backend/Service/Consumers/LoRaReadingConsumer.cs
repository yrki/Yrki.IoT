using Contracts.Readings;
using Core.Contexts;
using Core.Models;
using Yrki.IoT.LoRa.Parser;
using Microsoft.EntityFrameworkCore;

namespace service.Consumers;

public class LoRaReadingConsumer(
    DatabaseContext db,
    ILogger<LoRaReadingConsumer> logger)
{
    private readonly LoRaParser _parser = new();

    public async Task HandleAsync(LoRaPayload msg, CancellationToken cancellationToken)
    {
        LoRaFrame? frame = null;
        string? error = null;

        try
        {
            var raw = LoRaFrameReader.HexToBytes(msg.PayloadHex);
            frame = _parser.ParseFrame(raw);

            logger.LogInformation(
                "Parsed LoRa frame: DevAddr={DevAddr}, Type={Type}, FCnt={FCnt}, PayloadLength={Length}",
                frame.DeviceAddress,
                frame.FrameType,
                frame.FrameCounter,
                frame.Payload.Length);
        }
        catch (Exception ex)
        {
            error = ex.Message;
            logger.LogWarning(ex, "Failed to parse LoRa frame. Raw payload: {PayloadHex}", msg.PayloadHex);
        }

        var deviceId = frame?.DeviceAddress;

        await StoreRawPayloadAsync(msg, deviceId, error);
        await UpsertGatewayContactAsync(msg.GatewayId, deviceId, msg.Receiver, msg.Rssi, msg.Timestamp, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task StoreRawPayloadAsync(LoRaPayload msg, string? deviceId, string? error)
    {
        db.RawPayloads.Add(new RawPayload
        {
            Id = Guid.NewGuid(),
            ReceivedAt = msg.Timestamp,
            PayloadHex = msg.PayloadHex,
            Source = msg.Source,
            DeviceId = deviceId,
            Manufacturer = null,
            GatewayId = msg.GatewayId,
            Receiver = msg.Receiver,
            Rssi = msg.Rssi,
            Error = error,
        });
    }

    private async Task UpsertGatewayContactAsync(
        string? gatewayId,
        string? sensorId,
        string? receiver,
        int? rssi,
        DateTimeOffset timestamp,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(gatewayId))
            return;

        var normalizedGatewayId = gatewayId.Trim();
        var gateway = await db.Devices.FirstOrDefaultAsync(d => d.UniqueId == normalizedGatewayId, cancellationToken);
        if (gateway is null)
        {
            db.Devices.Add(new Device
            {
                Id = Guid.NewGuid(),
                UniqueId = normalizedGatewayId,
                Name = normalizedGatewayId,
                Type = "Gateway",
                Description = string.Empty,
                Kind = DeviceKind.Gateway,
                IsNew = false,
                IsDeleted = false,
                LastContact = timestamp,
                InstallationDate = timestamp,
            });
        }
        else
        {
            gateway.Kind = DeviceKind.Gateway;
            gateway.Type = "Gateway";
            gateway.LastContact = timestamp;
            if (string.IsNullOrWhiteSpace(gateway.Name))
                gateway.Name = normalizedGatewayId;
        }

        if (!string.IsNullOrWhiteSpace(sensorId))
        {
            db.GatewayReadings.Add(new GatewayReading
            {
                Id = Guid.NewGuid(),
                GatewayUniqueId = normalizedGatewayId,
                SensorUniqueId = sensorId,
                Receiver = receiver,
                Rssi = rssi,
                ReceivedAt = timestamp,
            });
        }
    }
}
