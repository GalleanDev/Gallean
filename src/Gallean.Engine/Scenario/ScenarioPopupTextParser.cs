namespace Gallean.Engine;

internal sealed class ScenarioPopupTextParser(string text, IReadOnlyList<ScenarioPopupTextToken> tokens)
{
    private const int MaxNameWords = 5;

    private int position;

    private ScenarioPopupTextToken Current => tokens[position];

    public ScenarioPopupText Parse()
    {
        if (Current.Type == ScenarioPopupTextTokenType.Quote)
        {
            return new ScenarioPopupText(Speaker: null, Direction: null, ParseQuotedSpeech());
        }
        else if (IsDirection())
        {
            string? direction = ParseDirection();

            return new ScenarioPopupText(Speaker: null, direction, ParseSpeech());
        }
        else if (IsSpeakerLine())
        {
            string speaker = ParseSpeaker(ScenarioPopupTextTokenType.LineBreak);

            position++;

            string? direction = ParseDirection();

            return new ScenarioPopupText(speaker, direction, ParseSpeech());
        }
        else if (IsSpeakerBeforeQuote())
        {
            string speaker = ParseSpeaker(ScenarioPopupTextTokenType.Quote);

            return new ScenarioPopupText(speaker, Direction: null, ParseQuotedSpeech());
        }
        else
        {
            return new ScenarioPopupText(Speaker: null, Direction: null, text);
        }
    }

    private bool IsDirection()
    {
        if (Current.Type == ScenarioPopupTextTokenType.Asterisk)
        {
            int closingAsterisk = FindClosingAsterisk();

            return closingAsterisk > position + 1 && tokens[closingAsterisk + 1].Type != ScenarioPopupTextTokenType.End;
        }
        else
        {
            return false;
        }
    }

    private bool IsSpeakerLine()
    {
        int lineBreak = Find(ScenarioPopupTextTokenType.LineBreak, position);

        return tokens[lineBreak].Type == ScenarioPopupTextTokenType.LineBreak &&
               (tokens[lineBreak - 1].Type == ScenarioPopupTextTokenType.Colon ||
                tokens[lineBreak + 1].Type == ScenarioPopupTextTokenType.Quote ||
                IsName(lineBreak));
    }

    private bool IsSpeakerBeforeQuote()
    {
        int quote = Find(ScenarioPopupTextTokenType.Quote, position);
        int end = quote;

        while (end > position && tokens[end - 1].Type is ScenarioPopupTextTokenType.Colon or ScenarioPopupTextTokenType.SentenceEnd)
        {
            end--;
        }

        return IsName(end) && FindClosingQuote() > quote;
    }

    private bool IsName(int end)
    {
        int words = 0;

        for (int index = position; index < end; index++)
        {
            if (tokens[index].Type == ScenarioPopupTextTokenType.Word)
            {
                words++;
            }
            else if (tokens[index].Type != ScenarioPopupTextTokenType.Dash)
            {
                return false;
            }
        }

        return Current.Type == ScenarioPopupTextTokenType.Word && words <= MaxNameWords;
    }

    private string ParseSpeaker(ScenarioPopupTextTokenType terminator)
    {
        int start = Current.Start;
        int end = start;

        while (Current.Type != terminator)
        {
            if (Current.Type != ScenarioPopupTextTokenType.Colon)
            {
                end = Current.End;
            }

            position++;
        }

        return text[start..end];
    }

    private string? ParseDirection()
    {
        if (IsDirection())
        {
            ScenarioPopupTextToken openingAsterisk = Current;

            position = FindClosingAsterisk();

            ScenarioPopupTextToken closingAsterisk = Current;

            position++;

            if (Current.Type == ScenarioPopupTextTokenType.LineBreak)
            {
                position++;
            }

            return text[openingAsterisk.End..closingAsterisk.Start].Trim();
        }
        else
        {
            return null;
        }
    }

    private string ParseSpeech()
    {
        switch (Current.Type)
        {
            case ScenarioPopupTextTokenType.Quote:
                return ParseQuotedSpeech();
            case ScenarioPopupTextTokenType.Dash:
                position++;
                return text[Current.Start..];
            case ScenarioPopupTextTokenType.Word:
            case ScenarioPopupTextTokenType.Colon:
            case ScenarioPopupTextTokenType.Asterisk:
            case ScenarioPopupTextTokenType.SentenceEnd:
            case ScenarioPopupTextTokenType.LineBreak:
            case ScenarioPopupTextTokenType.End:
            default:
                return text[Current.Start..];
        }
    }

    private string ParseQuotedSpeech()
    {
        ScenarioPopupTextToken openingQuote = Current;
        string result;

        int index = FindClosingQuote();

        if (index > position)
        {
            ScenarioPopupTextToken closingQuote = tokens[index];

            result = text[openingQuote.End..closingQuote.Start] + text[closingQuote.End..];
        }
        else
        {
            result = text[openingQuote.End..];
        }

        return result.Trim();
    }

    private int Find(ScenarioPopupTextTokenType type, int start)
    {
        int index = start;

        while (tokens[index].Type != type && tokens[index].Type != ScenarioPopupTextTokenType.End)
        {
            index++;
        }

        return index;
    }

    private int FindClosingAsterisk()
    {
        int asterisk = Find(ScenarioPopupTextTokenType.Asterisk, position + 1);
        int lineBreak = Find(ScenarioPopupTextTokenType.LineBreak, position + 1);

        if (asterisk < lineBreak)
        {
            return asterisk;
        }
        else
        {
            return -1;
        }
    }

    private int FindClosingQuote()
    {
        int index = tokens.Count - 2;

        while (index > 0 && tokens[index].Type == ScenarioPopupTextTokenType.SentenceEnd)
        {
            index--;
        }

        if (index >= 0 && tokens[index].Type == ScenarioPopupTextTokenType.Quote)
        {
            return index;
        }
        else
        {
            return -1;
        }
    }
}
