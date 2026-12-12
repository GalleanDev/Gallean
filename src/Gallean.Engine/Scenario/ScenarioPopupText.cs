namespace Gallean.Engine;

public sealed record ScenarioPopupText(string? Speaker, string? Direction, string Speech)
{
    public static ScenarioPopupText Parse(string text)
    {
        text = text.Trim();

        ScenarioPopupTextLexer lexer = new(text);
        IReadOnlyList<ScenarioPopupTextToken> tokens = lexer.ReadTokens();
        ScenarioPopupTextParser parser = new(text, tokens);

        return parser.Parse();
    }
}
