using Avalonia.Media;
using Gallean.Engine;

namespace Gallean.Client;

internal static class AttackReachDiagramBuilder
{
    public static AttackReachDiagram Build(UnitAttackReachPreview preview, BattleSide side)
    {
        BattleSide targetSide;
        Color hitColor;

        if (preview.TargetsAllies)
        {
            targetSide = side;
            hitColor = Theme.Parchment.IncreaseColor;
        }
        else
        {
            targetSide = side.GetOpposite();
            hitColor = Theme.Parchment.BarHitpointsFillColor;
        }

        List<AttackReachTile> tiles = [];

        foreach (UnitAttackReachTile tile in preview.Tiles)
        {
            tiles.Add(BuildTile(tile));
        }

        return new AttackReachDiagram(
            side,
            preview.AttackerPosition,
            targetSide,
            preview.TargetPosition,
            tiles,
            hitColor,
            preview.ChancePercent / 100.0,
            preview.RandomHitCount,
            preview.ChainPositions,
            GetConditionIcon(preview.Condition));
    }

    private static AttackReachTile BuildTile(UnitAttackReachTile tile)
    {
        if (tile.IsOccupied)
        {
            return new AttackReachTile(tile.Position, GetFill(tile.Hit), GetOutline(tile.Reachability));
        }
        else
        {
            return new AttackReachTile(tile.Position, AttackReachTileFill.None, AttackReachTileOutline.None);
        }
    }

    private static AttackReachTileFill GetFill(UnitAttackHitType hit)
    {
        return hit switch
        {
            UnitAttackHitType.None => AttackReachTileFill.None,
            UnitAttackHitType.Chance => AttackReachTileFill.Partial,
            UnitAttackHitType.Random => AttackReachTileFill.Hatched,
            UnitAttackHitType.Conditional => AttackReachTileFill.Hatched,
            UnitAttackHitType.Always => AttackReachTileFill.Solid
        };
    }

    private static AttackReachTileOutline GetOutline(UnitAttackReachability reachability)
    {
        return reachability switch
        {
            UnitAttackReachability.None => AttackReachTileOutline.Muted,
            UnitAttackReachability.Conditional => AttackReachTileOutline.Dashed,
            UnitAttackReachability.Always => AttackReachTileOutline.Solid
        };
    }

    private static IconMoniker? GetConditionIcon(UnitAttackReachCondition condition)
    {
        return condition switch
        {
            UnitAttackReachCondition.None => null,
            UnitAttackReachCondition.Initiative => IconMoniker.Initiative,
            UnitAttackReachCondition.Hitpoints => IconMoniker.Hitpoint
        };
    }
}
