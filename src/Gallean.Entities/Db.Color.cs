using System.Text.Json;
using System.Text.Json.Serialization;

namespace Gallean.Entities;

public static partial class Db
{
    [JsonConverter(typeof(ColorJsonConverter))]
    public readonly record struct Color(byte Red, byte Green, byte Blue)
    {
        public string Value => $"#{Red:x2}{Green:x2}{Blue:x2}";

        public static Color Parse(string value)
        {
            if (value is not ['#', _, _, _, _, _, _])
            {
                throw new FormatException($"Color '{value}' is not in the #RRGGBB format.");
            }

            byte[] rgb = Convert.FromHexString(value.AsSpan(1));

            return new Color(rgb[0], rgb[1], rgb[2]);
        }

        public override string ToString()
        {
            return Value;
        }
    }

    internal class ColorJsonConverter : JsonConverter<Color>
    {
        public override Color Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            string? value = reader.GetString();

            return Color.Parse(value ?? string.Empty);
        }

        public override void Write(Utf8JsonWriter writer, Color value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.Value);
        }
    }
}
