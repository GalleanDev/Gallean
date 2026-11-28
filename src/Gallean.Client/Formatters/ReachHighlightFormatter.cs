namespace Gallean.Client;

internal static class ReachHighlightFormatter
{
    public static string Format(bool enabled)
    {
        if (enabled)
        {
            return Tr("On");
        }
        else
        {
            return Tr("Off");
        }
    }
}
