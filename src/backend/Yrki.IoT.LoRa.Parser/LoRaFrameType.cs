namespace Yrki.IoT.LoRa.Parser;

public enum LoRaFrameType
{
    JoinRequest = 0x00,
    JoinAccept = 0x01,
    UnconfirmedDataUp = 0x02,
    UnconfirmedDataDown = 0x03,
    ConfirmedDataUp = 0x04,
    ConfirmedDataDown = 0x05,
    Unknown = 0xFF
}
