using AcudeMonitor.Application.Common.Pagination;

namespace AcudeMonitor.Application.Tests.Common.Pagination;

public class MeasurementCursorCodecTests
{
    [Fact]
    public void EncodeAndDecode_ShouldPreserveCursorData()
    {
        var measuredAt = new DateTimeOffset(
            2026, 12, 12, 10, 30, 0,
            TimeSpan.FromHours(-3)).AddTicks(1234);

        var id = Guid.NewGuid();

        var encoded = MeasurementCursorCodec.Encode(measuredAt, id);
        var decoded = MeasurementCursorCodec.Decode(encoded);

        Assert.Equal(measuredAt, decoded.MeasuredAt);
        Assert.Equal(id, decoded.Id);
    }

    [Fact]
    public void Encode_ShouldReturnUrlSafeBase64()
    {
        var encoded = MeasurementCursorCodec.Encode(
            DateTimeOffset.UtcNow,
            Guid.NewGuid());

        Assert.DoesNotContain("+", encoded);
        Assert.DoesNotContain("/", encoded);
        Assert.DoesNotContain("=", encoded);
    }

    [Fact]
    public void Encode_WhenIdIsEmpty_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            MeasurementCursorCodec.Encode(
                DateTimeOffset.UtcNow,
                Guid.Empty));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("!!!")]
    [InlineData("abcde")]
    public void Decode_WhenCursorIsMalformed_ShouldThrowFormatException(
        string cursor)
    {
        Assert.Throws<FormatException>(() =>
            MeasurementCursorCodec.Decode(cursor));
    }

    [Fact]
    public void Decode_WhenVersionIsUnknown_ShouldThrowFormatException()
    {
        var cursor = EncodePayload(
            $"v2|2026-12-12T10:30:00.0000000-03:00|{Guid.NewGuid():D}");

        Assert.Throws<FormatException>(() =>
            MeasurementCursorCodec.Decode(cursor));
    }

    [Fact]
    public void Decode_WhenDateIsInvalid_ShouldThrowFormatException()
    {
        var cursor = EncodePayload(
            $"v1|data-invalida|{Guid.NewGuid():D}");

        Assert.Throws<FormatException>(() =>
            MeasurementCursorCodec.Decode(cursor));
    }

    [Fact]
    public void Decode_WhenIdIsInvalid_ShouldThrowFormatException()
    {
        var cursor = EncodePayload(
            "v1|2026-12-12T10:30:00.0000000-03:00|id-invalido");

        Assert.Throws<FormatException>(() =>
            MeasurementCursorCodec.Decode(cursor));
    }

    [Fact]
    public void Decode_WhenIdIsEmpty_ShouldThrowFormatException()
    {
        var cursor = EncodePayload(
            $"v1|2026-12-12T10:30:00.0000000-03:00|{Guid.Empty:D}");

        Assert.Throws<FormatException>(() =>
            MeasurementCursorCodec.Decode(cursor));
    }

    [Fact]
    public void Decode_WhenPayloadIsIncomplete_ShouldThrowFormatException()
    {
        var cursor = EncodePayload(
            "v1|2026-12-12T10:30:00.0000000-03:00");

        Assert.Throws<FormatException>(() =>
            MeasurementCursorCodec.Decode(cursor));
    }

    [Fact]
    public void Decode_WhenCursorExceedsMaximumLength_ShouldThrowFormatException()
    {
        var cursor = new string('a', 201);

        Assert.Throws<FormatException>(() =>
            MeasurementCursorCodec.Decode(cursor));
    }

    private static string EncodePayload(string payload)
    {
        return Convert.ToBase64String(
                System.Text.Encoding.UTF8.GetBytes(payload))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }
}