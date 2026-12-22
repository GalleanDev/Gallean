using System.Collections.Immutable;

namespace Gallean.Client;

internal closed partial record WorldEventAction
{
    public sealed record ObjectiveChange(
        ImmutableArray<AssetSoundKey> Sounds,
        WorldPosition? FocusPosition,
        string Objective) : Screen(Sounds, FocusPosition);
}
