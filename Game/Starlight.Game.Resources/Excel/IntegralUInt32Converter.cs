using System.Text.Json;
using System.Text.Json.Serialization;

namespace Starlight.Game.Resources.Excel;

public sealed class IntegralUInt32Converter : JsonConverter<uint>
{
    public override uint Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TryGetUInt32(out var exact))
            return exact;

        var value = reader.GetDouble();

        if (!double.IsInteger(value) || value is < uint.MinValue or > uint.MaxValue)
            throw new JsonException($"Cannot read {value} as an unsigned 32-bit integer.");

        return (uint) value;
    }

    public override void Write(Utf8JsonWriter writer, uint value, JsonSerializerOptions options) =>
        writer.WriteNumberValue(value);
}
