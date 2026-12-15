namespace Gallean.Engine;

public sealed partial record ScenarioPopupText
{
    private sealed class Lexer(string text)
    {
        private int position;

        public IReadOnlyList<Token> ReadTokens()
        {
            List<Token> tokens = [];
            Token token;

            do
            {
                token = ReadToken();
                tokens.Add(token);
            } while (token.Type != TokenType.End);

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
                   GetSymbolType(ch) is TokenType.Word or TokenType.Dash;
        }

        private static TokenType GetSymbolType(char ch)
        {
            return ch switch
            {
                '"' => TokenType.Quote,
                ':' => TokenType.Colon,
                '-' or '–' or '—' => TokenType.Dash,
                '*' => TokenType.Asterisk,
                '.' or '!' or '?' or '…' => TokenType.SentenceEnd,
                _ => TokenType.Word
            };
        }

        private Token ReadToken()
        {
            SkipWhile(IsSpace);

            int start = position;

            if (position == text.Length)
            {
                return CreateToken(TokenType.End, start);
            }
            else if (IsLineBreak(text[position]))
            {
                SkipWhile(char.IsWhiteSpace);

                return CreateToken(TokenType.LineBreak, start);
            }
            else if (IsWordStart())
            {
                position++;
                SkipWhile(IsWordPart);

                return CreateToken(TokenType.Word, start);
            }
            else
            {
                position++;

                return CreateToken(GetSymbolType(text[start]), start);
            }
        }

        private bool IsWordStart()
        {
            return GetSymbolType(text[position]) == TokenType.Word || IsMinusSign();
        }

        private bool IsMinusSign()
        {
            return GetSymbolType(text[position]) == TokenType.Dash &&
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

        private Token CreateToken(TokenType type, int start)
        {
            return new Token(type, start, position);
        }
    }
}
