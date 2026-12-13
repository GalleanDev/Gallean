namespace Gallean.Engine;

internal sealed class ScenarioPopupTextLexer(string text)
{
    private int position;

    public IReadOnlyList<ScenarioPopupTextToken> ReadTokens()
    {
        List<ScenarioPopupTextToken> tokens = [];
        ScenarioPopupTextToken token;

        do
        {
            token = ReadToken();
            tokens.Add(token);
        } while (token.Type != ScenarioPopupTextTokenType.End);

        return tokens;
    }

    private static bool IsLineBreak(char ch)
    {
        return ch is '\r' or '\n';
    }

    private static bool IsSpace(char ch)
    {
        return char.IsWhiteSpace(ch) && !IsLineBreak(ch);
    }

    private static bool IsWordPart(char ch)
    {
        return !char.IsWhiteSpace(ch) &&
               GetSymbolType(ch) is ScenarioPopupTextTokenType.Word or ScenarioPopupTextTokenType.Dash;
    }

    private static ScenarioPopupTextTokenType GetSymbolType(char ch)
    {
        return ch switch
        {
            '"' => ScenarioPopupTextTokenType.Quote,
            ':' => ScenarioPopupTextTokenType.Colon,
            '-' or '–' or '—' => ScenarioPopupTextTokenType.Dash,
            '*' => ScenarioPopupTextTokenType.Asterisk,
            '.' or '!' or '?' or '…' => ScenarioPopupTextTokenType.SentenceEnd,
            _ => ScenarioPopupTextTokenType.Word
        };
    }

    private ScenarioPopupTextToken ReadToken()
    {
        SkipWhile(IsSpace);

        int start = position;

        if (position == text.Length)
        {
            return CreateToken(ScenarioPopupTextTokenType.End, start);
        }
        else if (IsLineBreak(text[position]))
        {
            SkipWhile(char.IsWhiteSpace);

            return CreateToken(ScenarioPopupTextTokenType.LineBreak, start);
        }
        else if (IsWordStart())
        {
            position++;
            SkipWhile(IsWordPart);

            return CreateToken(ScenarioPopupTextTokenType.Word, start);
        }
        else
        {
            position++;

            return CreateToken(GetSymbolType(text[start]), start);
        }
    }

    private bool IsWordStart()
    {
        return GetSymbolType(text[position]) == ScenarioPopupTextTokenType.Word || IsMinusSign();
    }

    private bool IsMinusSign()
    {
        return GetSymbolType(text[position]) == ScenarioPopupTextTokenType.Dash &&
               position + 1 < text.Length &&
               char.IsDigit(text[position + 1]);
    }

    private void SkipWhile(Func<char, bool> predicate)
    {
        while (position < text.Length && predicate(text[position]))
        {
            position++;
        }
    }

    private ScenarioPopupTextToken CreateToken(ScenarioPopupTextTokenType type, int start)
    {
        return new ScenarioPopupTextToken(type, start, position);
    }
}
