using Gallean.Engine;

namespace Gallean.Client;

internal sealed record WorldPathSelection(
    WorldPathDestination Destination,
    WorldPath Path,
    WorldPath Remainder,
    WorldPathEncounter? Encounter);
