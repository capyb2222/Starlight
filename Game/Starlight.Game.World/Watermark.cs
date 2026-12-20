using System.Globalization;
using System.Text;

namespace Starlight.Game.World;

public static class Watermark
{
    private const int MaxTextBytes = byte.MaxValue - 1;

    private static readonly byte[] Prefix = LoadTemplate("watermark.prefix.luac");
    private static readonly byte[] Suffix = LoadTemplate("watermark.suffix.luac");

    public static bool Fits(string text) => Encoding.UTF8.GetByteCount(text) <= MaxTextBytes;

    public static string Render(string text, string? color, string? gradientTo)
    {
        if (!TryParseColor(color, out var from))
            return text;

        return TryParseColor(gradientTo, out var to) ? Gradient(text, from, to) : Colorize(text, from);
    }

    public static byte[] Compile(string text)
    {
        var body = Encoding.UTF8.GetBytes(text);

        if (body.Length > MaxTextBytes)
            throw new ArgumentOutOfRangeException(
                nameof(text),
                $"Watermark text is {body.Length} bytes; the Lua template holds at most {MaxTextBytes}.");

        var payload = new byte[Prefix.Length + 1 + body.Length + Suffix.Length];

        Prefix.CopyTo(payload, 0);
        payload[Prefix.Length] = (byte)(body.Length + 1);
        body.CopyTo(payload, Prefix.Length + 1);
        Suffix.CopyTo(payload, Prefix.Length + 1 + body.Length);

        return payload;
    }

    public static bool TryParseColor(string? raw, out int color)
    {
        color = 0;

        if (string.IsNullOrWhiteSpace(raw))
            return false;

        var hex = raw.AsSpan().Trim();

        if (hex.StartsWith("#"))
            hex = hex[1..];

        if (hex.Length == 3)
        {
            Span<char> expanded = stackalloc char[6];

            for (var i = 0; i < 3; i++)
                expanded[i * 2] = expanded[i * 2 + 1] = hex[i];

            return int.TryParse(expanded, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out color);
        }

        return hex.Length == 6 &&
               int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out color);
    }

    private static string Gradient(string text, int from, int to)
    {
        var builder = new StringBuilder();
        var last = text.Length - 1;

        for (var i = 0; i <= last; i++)
        {
            if (char.IsWhiteSpace(text[i]))
            {
                builder.Append(text[i]);
                continue;
            }

            builder.Append(Colorize(text[i].ToString(), Lerp(from, to, last == 0 ? 0f : (float)i / last)));
        }

        return builder.ToString();
    }

    private static int Lerp(int from, int to, float position) =>
        Channel(from, to, 16, position) << 16 |
        Channel(from, to, 8, position) << 8 |
        Channel(from, to, 0, position);

    private static int Channel(int from, int to, int shift, float position)
    {
        var start = from >> shift & 0xFF;
        var end = to >> shift & 0xFF;

        return (int)MathF.Round(start + (end - start) * position, MidpointRounding.AwayFromZero);
    }

    private static string Colorize(string text, int color) => $"<color=#{color:X6}>{text}</color>";

    private static byte[] LoadTemplate(string name)
    {
        var resource = $"{typeof(Watermark).Namespace}.Resources.{name}";

        using var stream = typeof(Watermark).Assembly.GetManifestResourceStream(resource)
                           ?? throw new InvalidOperationException($"Embedded resource '{resource}' is missing.");

        var buffer = new byte[stream.Length];
        stream.ReadExactly(buffer);

        return buffer;
    }
}
