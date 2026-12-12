using System.Collections.Immutable;
using System.Text;

namespace Gallean.Engine;

internal static partial class GameTextMarkupDecoder
{
    public static ImmutableArray<GameTextRun> Decode(string text)
    {
        ImmutableArray<GameTextRun>.Builder runs = ImmutableArray.CreateBuilder<GameTextRun>();
        StringBuilder sb = new();
        GameTextFont font = GameTextFont.Normal;
        GameTextColor color = new(0, 0, 0);
        bool isLineStart = true;
        int pos = 0;

        while (pos < text.Length)
        {
            Token token = ReadToken(text, pos);
            GameTextFont nextFont = GetFont(token, font);
            GameTextColor nextColor = GetColor(token, color);
            string data = GetText(token, isLineStart);

            if (sb.Length > 0 && (nextFont != font || nextColor != color))
            {
                runs.Add(new GameTextRun(sb.ToString(), font, color));
                sb.Clear();
            }

            if (data.Length > 0)
            {
                sb.Append(data);
                isLineStart = data.EndsWith('\n');
            }

            font = nextFont;
            color = nextColor;
            pos += token.Text.Length;
        }

        if (sb.Length > 0)
        {
            runs.Add(new GameTextRun(sb.ToString(), font, color));
        }

        return runs.ToImmutable();
    }

    private static Token ReadToken(string text, int pos)
    {
        Token? code = FindCode(text, pos);

        if (code is not null)
        {
            return code;
        }
        else
        {
            int end = pos + 1;

            while (end < text.Length && FindCode(text, end) is null)
            {
                end++;
            }

            return new Token(TokenType.Text, text[pos..end]);
        }
    }

    private static Token? FindCode(string text, int pos)
    {
        if (text[pos] == '\\' && pos + 1 < text.Length)
        {
            return text[pos + 1] switch
            {
                'c' => FindFixedCode(TokenType.Color, text, pos, 14),
                'b' => FindFixedCode(TokenType.BackgroundColor, text, pos, 14),
                'h' => FindFixedCode(TokenType.HorizontalAlignment, text, pos, 4),
                'v' => FindFixedCode(TokenType.VerticalAlignment, text, pos, 4),
                'n' => FindFixedCode(TokenType.LineBreak, text, pos, 2),
                'f' => FindTerminatedCode(TokenType.Font, text, pos),
                's' => FindTerminatedCode(TokenType.TabStop, text, pos),
                't' => FindFixedCode(TokenType.Tab, text, pos, 2),
                'm' => FindTerminatedCode(TokenType.Margin, text, pos),
                'p' => FindTerminatedCode(TokenType.WrapIndent, text, pos),
                '-' => FindLiteralCode(text, pos),
                'o' => FindFixedCode(TokenType.OutlineColor, text, pos, 14),
                _ => null
            };
        }
        else
        {
            return null;
        }
    }

    private static Token? FindFixedCode(TokenType type, string text, int pos, int length)
    {
        if (pos + length <= text.Length)
        {
            return new Token(type, text.Substring(pos, length));
        }
        else
        {
            return null;
        }
    }

    private static Token? FindTerminatedCode(TokenType type, string text, int pos)
    {
        int end = text.IndexOf(';', pos);

        if (end >= 0)
        {
            return new Token(type, text[pos..(end + 1)]);
        }
        else
        {
            return null;
        }
    }

    private static Token? FindLiteralCode(string text, int pos)
    {
        if (pos + 3 <= text.Length)
        {
            return new Token(TokenType.Literal, text[pos..]);
        }
        else
        {
            return null;
        }
    }

    private static GameTextFont GetFont(Token token, GameTextFont font)
    {
        if (token.Type == TokenType.Font)
        {
            string name = token.Text[2..^1];
            string lowerName = name.ToLowerInvariant();

            return lowerName switch
            {
                "small" => GameTextFont.Small,
                "normal" => GameTextFont.Normal,
                "medium" => GameTextFont.Medium,
                "large" => GameTextFont.Large,
                "vlarge" => GameTextFont.VeryLarge,
                "medbold" => GameTextFont.MediumBold,
                "menu" => GameTextFont.Menu,
                _ => GameTextFont.Normal
            };
        }
        else
        {
            return font;
        }
    }

    private static GameTextColor GetColor(Token token, GameTextColor color)
    {
        if (token.Type == TokenType.Color)
        {
            byte red = ParseColorComponent(token.Text, 2);
            byte green = ParseColorComponent(token.Text, 6);
            byte blue = ParseColorComponent(token.Text, 10);

            return new GameTextColor(red, green, blue);
        }
        else
        {
            return color;
        }
    }

    private static string GetText(Token token, bool isLineStart)
    {
        return token.Type switch
        {
            TokenType.Text => token.Text,
            TokenType.Color => string.Empty,
            TokenType.BackgroundColor => string.Empty,
            TokenType.HorizontalAlignment => string.Empty,
            TokenType.VerticalAlignment => string.Empty,
            TokenType.LineBreak => "\n",
            TokenType.Font => string.Empty,
            TokenType.TabStop => string.Empty,
            TokenType.Tab => "\t",
            TokenType.Margin => GetMarginText(isLineStart),
            TokenType.WrapIndent => string.Empty,
            TokenType.Literal => token.Text[3..],
            TokenType.OutlineColor => string.Empty
        };
    }

    private static string GetMarginText(bool isLineStart)
    {
        if (isLineStart)
        {
            return string.Empty;
        }
        else
        {
            return "\n";
        }
    }

    private static byte ParseColorComponent(string code, int pos)
    {
        int index = pos;
        int value = 0;

        while (index < code.Length && char.IsWhiteSpace(code[index]))
        {
            index++;
        }

        while (index < code.Length && char.IsAsciiDigit(code[index]))
        {
            value = (value * 10) + (code[index] - '0');
            index++;
        }

        return (byte)value;
    }
}
