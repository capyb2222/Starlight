using System.Text;
using Starlight.Game.World;
using Starlight.Protocol;
using Starlight.Protocol.V73;
using Xunit;

namespace Starlight.Tests;

public sealed class WatermarkTests
{
    private const int WindSeedType1NotifyCmdId = 20249;
    private const int PayloadFieldNumber = 4;

    [Theory]
    [InlineData("#CDB4FF", 0xCDB4FF)]
    [InlineData("CDB4FF", 0xCDB4FF)]
    [InlineData("#abc", 0xAABBCC)]
    [InlineData("  #fcabe2  ", 0xFCABE2)]
    public void TryParseColor_AcceptsTheFormsAConfigMayHold(string raw, int expected)
    {
        Assert.True(Watermark.TryParseColor(raw, out var color));
        Assert.Equal(expected, color);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("#ggg")]
    [InlineData("#12345")]
    [InlineData("not a colour")]
    public void TryParseColor_RejectsAnythingElse(string? raw) =>
        Assert.False(Watermark.TryParseColor(raw, out _));

    [Fact]
    public void Render_WithoutAColour_LeavesTheTextAlone() =>
        Assert.Equal("Starlight", Watermark.Render("Starlight", null, "#FCABE2"));

    [Fact]
    public void Render_WithOneColour_WrapsTheWholeString() =>
        Assert.Equal(
            "<color=#CDB4FF>Starlight</color>",
            Watermark.Render("Starlight", "#CDB4FF", null));

    [Fact]
    public void Render_WithTwoColours_WalksFromOneEndToTheOther()
    {
        var rendered = Watermark.Render("ab", "#000000", "#FFFFFF");

        Assert.Equal("<color=#000000>a</color><color=#FFFFFF>b</color>", rendered);
    }

    [Fact]
    public void Render_KeepsWhitespaceUncoloured()
    {
        var rendered = Watermark.Render("a b", "#000000", "#000000");

        Assert.Equal("<color=#000000>a</color> <color=#000000>b</color>", rendered);
    }

    [Fact]
    public void Compile_PlacesTheTextBehindItsLengthByte()
    {
        var payload = Watermark.Compile("probe-text");
        var body = Encoding.UTF8.GetBytes("probe-text");
        var at = IndexOf(payload, body);

        Assert.True(at > 0);
        Assert.Equal(body.Length + 1, payload[at - 1]);
    }

    [Fact]
    public void Compile_KeepsTheCanvasPathTheClientLooksUp()
    {
        var payload = Watermark.Compile("Starlight");
        var path = Encoding.UTF8.GetBytes("/BetaWatermarkCanvas(Clone)/Panel/TxtUID");

        Assert.True(IndexOf(payload, path) > 0);
    }

    [Fact]
    public void Compile_GrowsByExactlyTheTextItCarries()
    {
        var shorter = Watermark.Compile("ab");
        var longer = Watermark.Compile("abcd");

        Assert.Equal(2, longer.Length - shorter.Length);
    }

    [Fact]
    public void Fits_StopsAtTheOneByteLengthTheFormatAllows()
    {
        Assert.True(Watermark.Fits(new string('a', 254)));
        Assert.False(Watermark.Fits(new string('a', 255)));
        Assert.Throws<ArgumentOutOfRangeException>(() => Watermark.Compile(new string('a', 255)));
    }

    [Fact]
    public void Fits_CountsBytesRatherThanCharacters()
    {
        Assert.False(Watermark.Fits(new string('\u3042', 100)));
    }

    [Fact]
    public void DefaultWatermark_FitsOnceItIsColoured()
    {
        var config = new Starlight.Game.WatermarkConfig();
        var rendered = Watermark.Render(config.Text, config.Color, config.GradientTo);

        Assert.True(Watermark.Fits(rendered));
    }

    [Fact]
    public void Notify_CarriesThePayloadOnTheFieldTheClientReads()
    {
        var protocol = new V73ProtocolRegistry();
        var payload = Watermark.Compile("Starlight");

        var notify = new WindSeedType1Notify { Payload = Google.Protobuf.ByteString.CopyFrom(payload) };

        Assert.Equal(WindSeedType1NotifyCmdId, protocol.GetCmdId(notify));

        var wire = protocol.Serialize(notify);

        Assert.Equal((PayloadFieldNumber << 3) | 2, wire[0]);

        var decoded = (WindSeedType1Notify)protocol.Deserialize(
            WindSeedType1NotifyCmdId, new Google.Protobuf.CodedInputStream(wire));

        Assert.Equal(payload, decoded.Payload.ToByteArray());
    }

    private static int IndexOf(byte[] haystack, byte[] needle)
    {
        for (var i = 0; i + needle.Length <= haystack.Length; i++)
        {
            var found = true;

            for (var j = 0; j < needle.Length && found; j++)
                found = haystack[i + j] == needle[j];

            if (found)
                return i;
        }

        return -1;
    }
}
