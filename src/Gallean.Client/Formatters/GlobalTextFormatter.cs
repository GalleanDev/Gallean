using System.Collections.Immutable;
using Avalonia.Media;
using Gallean.Engine;

namespace Gallean.Client;

internal static class GlobalTextFormatter
{
    public static TextSpans Format(GlobalText text)
    {
        ImmutableArray<TextSpan>.Builder spans = ImmutableArray.CreateBuilder<TextSpan>(text.Runs.Length);

        foreach (GameTextRun run in text.Runs)
        {
            spans.Add(new TextSpan(run.Text, GetFontStyle(run.Font) | GetColorStyle(run.Color)));
        }

        return new TextSpans(spans.MoveToImmutable());
    }

    private static TextStyle GetFontStyle(GameTextFont font)
    {
        return font switch
        {
            GameTextFont.Small => TextStyle.None,
            GameTextFont.Normal => TextStyle.None,
            GameTextFont.Medium => TextStyle.None,
            GameTextFont.Large => TextStyle.None,
            GameTextFont.VeryLarge => TextStyle.None,
            GameTextFont.MediumBold => TextStyle.Bold,
            GameTextFont.Menu => TextStyle.None
        };
    }

    private static TextStyle GetColorStyle(GameTextColor color)
    {
        Color rgb = Color.FromRgb(color.Red, color.Green, color.Blue);
        HsvColor hsv = rgb.ToHsv();

        if (hsv.S * hsv.V >= 0.2)
        {
            return hsv.H switch
            {
                < 5 => TextStyle.Red,
                < 45 => TextStyle.Orange,
                < 70 => TextStyle.Yellow,
                < 165 => TextStyle.Green,
                < 195 => TextStyle.Teal,
                < 265 => TextStyle.Blue,
                < 330 => TextStyle.Purple,
                _ => TextStyle.Red
            };
        }
        else
        {
            return TextStyle.None;
        }
    }
}
