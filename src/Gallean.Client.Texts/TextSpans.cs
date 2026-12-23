using System.Collections.Immutable;

namespace Gallean.Client.Texts;

public sealed record TextSpans(ImmutableArray<TextSpan> Spans)
{
    public static TextSpans Empty { get; } = new([]);

    public string Text => string.Concat(Spans.Select(span => span.Text));

    public static TextSpans FromText(string text)
    {
        return new TextSpans([new TextSpan(text, TextStyle.None)]);
    }

    public ImmutableArray<TextSpans> Split(string separator)
    {
        ImmutableArray<TextSpans>.Builder parts = ImmutableArray.CreateBuilder<TextSpans>();
        ImmutableArray<TextSpan>.Builder spans = ImmutableArray.CreateBuilder<TextSpan>();

        foreach (TextSpan span in Spans)
        {
            string[] texts = span.Text.Split(separator);

            for (int i = 0; i < texts.Length; i++)
            {
                if (i > 0)
                {
                    parts.Add(new TextSpans(spans.DrainToImmutable()));
                }

                if (texts[i].Length > 0)
                {
                    spans.Add(span with { Text = texts[i] });
                }
            }
        }

        parts.Add(new TextSpans(spans.DrainToImmutable()));

        return parts.DrainToImmutable();
    }

    public bool Equals(TextSpans? other)
    {
        if (other is null)
        {
            return false;
        }

        return Spans.SequenceEqual(other.Spans);
    }

    public override int GetHashCode()
    {
        HashCode hash = new();

        foreach (TextSpan span in Spans)
        {
            hash.Add(span);
        }

        return hash.ToHashCode();
    }
}
