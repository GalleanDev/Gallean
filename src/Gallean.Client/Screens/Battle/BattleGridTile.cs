namespace Gallean.Client;

internal sealed record BattleGridTile(BattleSide Side, GridPosition Position) : IDragTargetReference;
