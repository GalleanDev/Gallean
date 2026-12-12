namespace Gallean.Engine;

public sealed partial record ScenarioPopupText
{
    private enum TokenType
    {
        Word,
        Quote,
        Colon,
        Dash,
        Asterisk,
        SentenceEnd,
        LineBreak,
        End
    }
}
