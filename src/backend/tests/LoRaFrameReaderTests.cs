using Yrki.IoT.LoRa.Parser;

namespace tests;

[TestClass]
public class LoRaFrameReaderTests
{
    [TestMethod]
    public void Shall_parse_unconfirmed_data_up_frame_type()
    {
        // Arrange — MHDR 0x40 = MType 010 = UnconfirmedDataUp
        var data = new byte[]
        {
            0x40,                   // MHDR: UnconfirmedDataUp
            0x01, 0x02, 0x03, 0x04, // DevAddr (little-endian): 0x04030201
            0x00,                   // FCtrl: no FOpts
            0x05, 0x00,             // FCnt: 5
            0x01,                   // FPort: 1
            0xAA, 0xBB,             // FRMPayload
            0x00, 0x00, 0x00, 0x00  // MIC
        };

        // Act
        var frame = LoRaFrameReader.Parse(data);

        // Assert
        Assert.AreEqual(LoRaFrameType.UnconfirmedDataUp, frame.FrameType);
        Assert.AreEqual("04030201", frame.DeviceAddress);
        Assert.AreEqual(5, frame.FrameCounter);
        Assert.AreEqual(2, frame.Payload.Length);
        Assert.AreEqual(0xAA, frame.Payload[0]);
        Assert.AreEqual(0xBB, frame.Payload[1]);
    }

    [TestMethod]
    public void Shall_parse_confirmed_data_up_frame_type()
    {
        // Arrange — MHDR 0x80 = MType 100 = ConfirmedDataUp
        var data = new byte[]
        {
            0x80,                   // MHDR: ConfirmedDataUp
            0xFF, 0x00, 0x00, 0x01, // DevAddr: 0x010000FF
            0x00,                   // FCtrl
            0x0A, 0x00,             // FCnt: 10
            0x02,                   // FPort: 2
            0xCC,                   // FRMPayload
            0x00, 0x00, 0x00, 0x00  // MIC
        };

        // Act
        var frame = LoRaFrameReader.Parse(data);

        // Assert
        Assert.AreEqual(LoRaFrameType.ConfirmedDataUp, frame.FrameType);
        Assert.AreEqual("010000FF", frame.DeviceAddress);
        Assert.AreEqual(10, frame.FrameCounter);
        Assert.AreEqual(1, frame.Payload.Length);
    }

    [TestMethod]
    public void Shall_parse_join_request_frame_type()
    {
        // Arrange — MHDR 0x00 = MType 000 = JoinRequest
        var data = CreateMinFrame(0x00);

        // Act
        var frame = LoRaFrameReader.Parse(data);

        // Assert
        Assert.AreEqual(LoRaFrameType.JoinRequest, frame.FrameType);
        Assert.AreEqual(string.Empty, frame.DeviceAddress);
    }

    [TestMethod]
    public void Shall_handle_fopts_length_correctly()
    {
        // Arrange — FCtrl with FOpts length = 3
        var data = new byte[]
        {
            0x40,                         // MHDR: UnconfirmedDataUp
            0x01, 0x00, 0x00, 0x00,       // DevAddr
            0x03,                         // FCtrl: FOptsLen = 3
            0x01, 0x00,                   // FCnt: 1
            0xAA, 0xBB, 0xCC,            // FOpts (3 bytes)
            0x01,                         // FPort
            0xDD, 0xEE,                  // FRMPayload
            0x00, 0x00, 0x00, 0x00       // MIC
        };

        // Act
        var frame = LoRaFrameReader.Parse(data);

        // Assert
        Assert.AreEqual(2, frame.Payload.Length);
        Assert.AreEqual(0xDD, frame.Payload[0]);
        Assert.AreEqual(0xEE, frame.Payload[1]);
    }

    [TestMethod]
    public void Shall_return_empty_payload_when_no_frm_payload()
    {
        // Arrange — minimal data frame: MHDR + DevAddr + FCtrl + FCnt + FPort + MIC
        var data = new byte[]
        {
            0x40,                         // MHDR
            0x01, 0x00, 0x00, 0x00,       // DevAddr
            0x00,                         // FCtrl
            0x01, 0x00,                   // FCnt
            0x00,                         // FPort
            0x00, 0x00, 0x00, 0x00        // MIC
        };

        // Act
        var frame = LoRaFrameReader.Parse(data);

        // Assert
        Assert.AreEqual(0, frame.Payload.Length);
    }

    [TestMethod]
    public void Shall_throw_when_frame_too_short()
    {
        // Arrange
        var data = new byte[] { 0x40, 0x01, 0x02 };

        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(() => LoRaFrameReader.Parse(data));
    }

    [TestMethod]
    public void Shall_convert_hex_string_to_bytes()
    {
        // Arrange
        var hex = "40010203040005000102AABB00000000";

        // Act
        var bytes = LoRaFrameReader.HexToBytes(hex);

        // Assert
        Assert.AreEqual(0x40, bytes[0]);
        Assert.AreEqual(16, bytes.Length);
    }

    [TestMethod]
    public void Shall_throw_on_odd_length_hex_string()
    {
        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(() => LoRaFrameReader.HexToBytes("ABC"));
    }

    [TestMethod]
    public void Shall_parse_all_frame_types_correctly()
    {
        // Assert
        Assert.AreEqual(LoRaFrameType.JoinRequest, LoRaFrameReader.ParseFrameType(0x00));
        Assert.AreEqual(LoRaFrameType.JoinAccept, LoRaFrameReader.ParseFrameType(0x20));
        Assert.AreEqual(LoRaFrameType.UnconfirmedDataUp, LoRaFrameReader.ParseFrameType(0x40));
        Assert.AreEqual(LoRaFrameType.UnconfirmedDataDown, LoRaFrameReader.ParseFrameType(0x60));
        Assert.AreEqual(LoRaFrameType.ConfirmedDataUp, LoRaFrameReader.ParseFrameType(0x80));
        Assert.AreEqual(LoRaFrameType.ConfirmedDataDown, LoRaFrameReader.ParseFrameType(0xA0));
        Assert.AreEqual(LoRaFrameType.Unknown, LoRaFrameReader.ParseFrameType(0xE0));
    }

    private static byte[] CreateMinFrame(byte mhdr)
    {
        var data = new byte[12];
        data[0] = mhdr;
        return data;
    }
}
