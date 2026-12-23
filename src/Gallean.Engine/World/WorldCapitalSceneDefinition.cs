using System.Collections.Immutable;

namespace Gallean.Engine;

public sealed record WorldCapitalSceneDefinition(WorldRace Race, ImmutableArray<WorldCapitalSceneLayer> Layers);
