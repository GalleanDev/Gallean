namespace Gallean.Client;

internal static class QuickcastHotkeyFormatter
{
    public static string Format(int slot)
    {
        return slot switch
        {
            0 => "1",
            1 => "2",
            2 => "3",
            3 => "4",
            4 => "5",
            _ => string.Empty
        };
    }
}
