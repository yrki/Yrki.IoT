namespace Yrki.IoT.LoRa.Parser;

/// <summary>
/// Reads LoRaWAN MAC frame headers (PHYPayload).
///
/// LoRaWAN frame structure (uplink data):
///   MHDR (1 byte) | DevAddr (4 bytes) | FCtrl (1 byte) | FCnt (2 bytes) | FOpts (0..15) | FPort (1 byte) | FRMPayload | MIC (4 bytes)
/// </summary>
public static class LoRaFrameReader
{
    private const int MinDataFrameLength = 12; // MHDR + DevAddr + FCtrl + FCnt + MIC

    public static LoRaFrame Parse(byte[] data)
    {
        if (data.Length < MinDataFrameLength)
            throw new ArgumentException($"LoRa frame too short: {data.Length} bytes, minimum is {MinDataFrameLength}.");

        var mhdr = data[0];
        var frameType = ParseFrameType(mhdr);

        if (frameType is LoRaFrameType.JoinRequest or LoRaFrameType.JoinAccept)
            return new LoRaFrame(string.Empty, frameType, data[1..], 0);

        // Data frame: DevAddr is bytes 1-4 (little-endian)
        var devAddr = BitConverter.ToUInt32(data, 1);
        var deviceAddress = devAddr.ToString("X8");

        var fCtrl = data[5];
        var fOptsLen = fCtrl & 0x0F;
        var fCnt = BitConverter.ToUInt16(data, 6);

        var frmPayloadStart = 8 + fOptsLen + 1; // +1 for FPort
        var frmPayloadEnd = data.Length - 4;     // exclude MIC

        var payload = frmPayloadEnd > frmPayloadStart
            ? data[frmPayloadStart..frmPayloadEnd]
            : [];

        return new LoRaFrame(deviceAddress, frameType, payload, fCnt);
    }

    public static LoRaFrameType ParseFrameType(byte mhdr)
    {
        var mType = (mhdr >> 5) & 0x07;
        return mType switch
        {
            0x00 => LoRaFrameType.JoinRequest,
            0x01 => LoRaFrameType.JoinAccept,
            0x02 => LoRaFrameType.UnconfirmedDataUp,
            0x03 => LoRaFrameType.UnconfirmedDataDown,
            0x04 => LoRaFrameType.ConfirmedDataUp,
            0x05 => LoRaFrameType.ConfirmedDataDown,
            _ => LoRaFrameType.Unknown
        };
    }

    public static byte[] HexToBytes(string hex)
    {
        if (hex.Length % 2 != 0)
            throw new ArgumentException("Hex string must have an even number of characters.");

        var bytes = new byte[hex.Length / 2];
        for (var i = 0; i < bytes.Length; i++)
        {
            bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        }
        return bytes;
    }
}
