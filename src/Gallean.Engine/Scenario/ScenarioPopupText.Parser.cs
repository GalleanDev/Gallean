namespace Gallean.Engine;

public sealed partial record ScenarioPopupText
{
    private sealed class Parser(string text, IReadOnlyList<Token> tokens)
    {
        private const int MaxNameWords = 5;

        private int position;

        private Token Current => tokens[position];

        public ScenarioPopupText Parse()
        {
            if (Current.Type == TokenType.Quote)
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
                string speaker = ParseSpeaker(TokenType.LineBreak);

                position++;

                string? direction = ParseDirection();

                return new ScenarioPopupText(speaker, direction, ParseSpeech());
            }
            else if (IsSpeakerBeforeQuote())
            {
                string speaker = ParseSpeaker(TokenType.Quote);

                return new ScenarioPopupText(speaker, Direction: null, ParseQuotedSpeech());
            }
            else
            {
                return new ScenarioPopupText(Speaker: null, Direction: null, text);
            }
        }

        private bool IsDirection()
        {
            if (Current.Type == TokenType.Asterisk)
            {
                int closingAsterisk = FindClosingAsterisk();

                return closingAsterisk > position + 1 && tokens[closingAsterisk + 1].Type != TokenType.End;
            }
            else
            {
                return false;
            }
        }

        private bool IsSpeakerLine()
        {
            int lineBreak = Find(TokenType.LineBreak, position);

            return tokens[lineBreak].Type == TokenType.LineBreak &&
                   (tokens[lineBreak - 1].Type == TokenType.Colon ||
                    tokens[lineBreak + 1].Type == TokenType.Quote ||
                    IsName(lineBreak));
        }

        private bool IsSpeakerBeforeQuote()
        {
            int quote = Find(TokenType.Quote, position);
            int end = quote;

            while (end > position && tokens[end - 1].Type is TokenType.Colon or TokenType.SentenceEnd)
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
                if (tokens[index].Type == TokenType.Word)
                {
                    words++;
                }
                else if (tokens[index].Type != TokenType.Dash)
                {
                    return false;
                }
            }

            return Current.Type == TokenType.Word && words <= MaxNameWords;
        }

        private string ParseSpeaker(TokenType terminator)
        {
            int start = Current.Start;
            int end = start;

            while (Current.Type != terminator)
            {
                if (Current.Type != TokenType.Colon)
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
                Token openingAsterisk = Current;

                position = FindClosingAsterisk();

                Token closingAsterisk = Current;

                position++;

                if (Current.Type == TokenType.LineBreak)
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
                case TokenType.Quote:
                    return ParseQuotedSpeech();
                case TokenType.Dash:
                    position++;
                    return text[Current.Start..];
                case TokenType.Word:
                case TokenType.Colon:
                case TokenType.Asterisk:
                case TokenType.SentenceEnd:
                case TokenType.LineBreak:
                case TokenType.End:
                default:
                    return text[Current.Start..];
            }
        }

        private string ParseQuotedSpeech()
        {
            Token openingQuote = Current;
            string result;

            int index = FindClosingQuote();

            if (index > position)
            {
                Token closingQuote = tokens[index];

                result = text[openingQuote.End..closingQuote.Start] + text[closingQuote.End..];
            }
            else
            {
                result = text[openingQuote.End..];
            }

            return result.Trim();
        }

        private int Find(TokenType type, int start)
        {
            int index = start;

            while (tokens[index].Type != type && tokens[index].Type != TokenType.End)
            {
                index++;
            }

            return index;
        }

        private int FindClosingAsterisk()
        {
            int asterisk = Find(TokenType.Asterisk, position + 1);
            int lineBreak = Find(TokenType.LineBreak, position + 1);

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

            while (index > 0 && tokens[index].Type == TokenType.SentenceEnd)
            {
                index--;
            }

            if (index >= 0 && tokens[index].Type == TokenType.Quote)
            {
                return index;
            }
            else
            {
                return -1;
            }
        }
    }
}
