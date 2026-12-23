using Avalonia.Media;

namespace Gallean.Client;

internal sealed record UnitPermanentModifierViewModel(
    IconMoniker Icon,
    string Name,
    string? Description,
    string Source,
    string? Effects,
    int Count)
{
    public Color Color => UnitModifierColorResolver.Resolve(Icon);
    public string CountText => $"×{Count}";
}
