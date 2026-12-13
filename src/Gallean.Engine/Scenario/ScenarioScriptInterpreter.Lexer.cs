using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Text;

namespace Gallean.Engine;

internal static partial class ScenarioScriptInterpreter
{
    private sealed class Lexer(string code)
    {
        private static readonly FrozenSet<string> Keywords = FrozenSet.ToFrozenSet(
        [
            "and", "break", "do", "else", "elseif", "end", "false", "for", "function", "goto", "if", "in",
            "local", "nil", "not", "or", "repeat", "return", "then", "true", "until", "while"
        ]);

        private static readonly ImmutableArray<string> Symbols =
        [
            "==", "~=", "<=", ">=", "<", ">", "=", "+", "-", "*", "/", "#", "(", ")", "{", "}", "[", "]", ",", ".", ":"
        ];

        private int position;

        public ImmutableArray<Token> ReadTokens()
        {
            ImmutableArray<Token>.Builder tokens = ImmutableArray.CreateBuilder<Token>();

            SkipBlanks();

            while (position < code.Length)
            {
                tokens.Add(ReadToken());
                SkipBlanks();
            }

            tokens.Add(new Token(TokenType.End, string.Empty));

            return tokens.ToImmutable();
        }

        private bool StartsWith(string text)
        {
            return string.CompareOrdinal(code, position, text, 0, text.Length) == 0;
        }

        private void SkipBlanks()
        {
            bool skipped = true;

            while (skipped && position < code.Length)
            {
                if (char.IsWhiteSpace(code[position]))
                {
                    position++;
                }
                else if (StartsWith("--[["))
                {
                    int end = code.IndexOf("]]", position, StringComparison.Ordinal);
                    position = end < 0 ? code.Length : end + 2;
                }
                else if (StartsWith("--"))
                {
                    int end = code.AsSpan(position).IndexOfAny('\r', '\n');
                    position = end < 0 ? code.Length : position + end;
                }
                else
                {
                    skipped = false;
                }
            }
        }

        private Token ReadToken()
        {
            char current = code[position];

            if (char.IsAsciiLetter(current) || current == '_')
            {
                return ReadName();
            }
            else if (char.IsAsciiDigit(current))
            {
                return ReadNumber();
            }
            else if (current is '\'' or '"')
            {
                return ReadText(current);
            }
            else
            {
                return ReadSymbol();
            }
        }

        private Token ReadName()
        {
            int start = position;

            while (position < code.Length && (char.IsAsciiLetterOrDigit(code[position]) || code[position] == '_'))
            {
                position++;
            }

            string name = code[start..position];

            if (Keywords.Contains(name))
            {
                return new Token(TokenType.Keyword, name);
            }
            else
            {
                return new Token(TokenType.Name, name);
            }
        }

        private Token ReadNumber()
        {
            int start = position;

            SkipDigits();

            if (position + 1 < code.Length && code[position] == '.' && char.IsAsciiDigit(code[position + 1]))
            {
                position++;
                SkipDigits();
            }

            return new Token(TokenType.Number, code[start..position]);
        }

        private void SkipDigits()
        {
            while (position < code.Length && char.IsAsciiDigit(code[position]))
            {
                position++;
            }
        }

        private Token ReadText(char quote)
        {
            StringBuilder sb = new();

            position++;

            while (position < code.Length && code[position] != quote)
            {
                if (code[position] is '\r' or '\n')
                {
                    throw new ScriptException("Unclosed string.");
                }

                if (code[position] == '\\' && position + 1 < code.Length)
                {
                    position++;
                    sb.Append(Unescape(code[position]));
                }
                else
                {
                    sb.Append(code[position]);
                }

                position++;
            }

            if (position == code.Length)
            {
                throw new ScriptException("Unclosed string.");
            }

            position++;

            return new Token(TokenType.Text, sb.ToString());
        }

        private static char Unescape(char escaped)
        {
            return escaped switch
            {
                'n' => '\n',
                'r' => '\r',
                't' => '\t',
                _ => escaped
            };
        }

        private Token ReadSymbol()
        {
            foreach (string symbol in Symbols)
            {
                if (StartsWith(symbol))
                {
                    position += symbol.Length;

                    return new Token(TokenType.Symbol, symbol);
                }
            }

            throw new ScriptException($"Unexpected character '{code[position]}'.");
        }
    }
}
