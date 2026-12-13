namespace Gallean.Engine;

public sealed partial record ScenarioPopupText(string? Speaker, string? Direction, string Speech)
{
    public static ScenarioPopupText Parse(string text)
    {
        text = text.Trim();

        Lexer lexer = new(text);
        IReadOnlyList<Token> tokens = lexer.ReadTokens();
        Parser parser = new(text, tokens);

        return parser.Parse();
    }
}
