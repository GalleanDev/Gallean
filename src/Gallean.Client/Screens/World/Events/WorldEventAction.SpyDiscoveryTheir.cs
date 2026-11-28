using System.Collections.Immutable;

namespace Gallean.Client;

internal closed partial record WorldEventAction
{
    public sealed record SpyDiscoveryTheir(
        ImmutableArray<AssetSoundKey> Sounds,
        WorldPosition? FocusPosition,
        string ActionName,
        string TheirLordName,
        string TheirRaceName) : Screen(Sounds, FocusPosition);
}
