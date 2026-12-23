using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class UnitAttackReachCalculator
{
    private sealed record Context(
        UnitAttackReach Reach,
        UnitAttackType Type,
        bool TargetsAllies,
        int LevelDifference,
        GridPosition AttackerPosition,
        GridPosition TargetPosition);

    public static ImmutableArray<UnitAttackReachPreview> GetPreviews(UnitAttackReach reach, UnitAttackType type, int levelDifference)
    {
        ImmutableArray<int> attackerLines = type.GetInfo().TargetType switch
        {
            UnitAttackTargetType.Enemy => GetAttackerLines(reach),
            UnitAttackTargetType.Ally => [GridPosition.BackLine],
            UnitAttackTargetType.Any => [],
            UnitAttackTargetType.Tile => []
        };

        ImmutableArray<UnitAttackReachPreview>.Builder previews = ImmutableArray.CreateBuilder<UnitAttackReachPreview>();

        foreach (int attackerLine in attackerLines)
        {
            previews.Add(GetPreview(reach, type, levelDifference, attackerLine));
        }

        return previews.ToImmutable();
    }

    private static ImmutableArray<int> GetAttackerLines(UnitAttackReach reach)
    {
        if (reach.Range == UnitAttackRange.None)
        {
            return [];
        }

        if (reach.Area is UnitAttackArea.NearestLineOrAll or UnitAttackArea.NearPierce)
        {
            return [GridPosition.FrontLine, GridPosition.BackLine];
        }

        return reach.Range switch
        {
            UnitAttackRange.Any => [GridPosition.BackLine],
            UnitAttackRange.Adjacent => [GridPosition.FrontLine],
            UnitAttackRange.Uncovered => [GridPosition.BackLine],
            UnitAttackRange.AdjacentUncovered => [GridPosition.FrontLine],
            UnitAttackRange.AdjacentFromAnyLine => [GridPosition.BackLine],
            UnitAttackRange.NearFlank => [GridPosition.BackLine],
            UnitAttackRange.AnyFromFrontLine => [GridPosition.FrontLine],
            UnitAttackRange.NearestLineOrAny => [GridPosition.FrontLine, GridPosition.BackLine],
            UnitAttackRange.AdjacentAndUncovered => [GridPosition.FrontLine],
            UnitAttackRange.AdjacentPastSlowerLine => [GridPosition.FrontLine],
            UnitAttackRange.AdjacentAndBehind => [GridPosition.FrontLine],
            UnitAttackRange.None => []
        };
    }

    private static ImmutableArray<GridPosition> GetAttackerPositions(UnitAttackReach reach, bool targetsAllies, int attackerLine)
    {
        if (targetsAllies)
        {
            return [GridPosition.BackCenter];
        }
        else if (attackerLine == GridPosition.FrontLine)
        {
            return [GridPosition.FrontBottom, GridPosition.FrontCenter];
        }
        else if (reach.Range == UnitAttackRange.AdjacentFromAnyLine)
        {
            return [GridPosition.BackBottom, GridPosition.BackCenter];
        }
        else
        {
            return [GridPosition.BackBottom];
        }
    }

    private static UnitAttackReachPreview GetPreview(UnitAttackReach reach, UnitAttackType type, int levelDifference, int attackerLine)
    {
        bool targetsAllies = type.GetInfo().TargetType == UnitAttackTargetType.Ally;
        UnitAttackReachPreview? result = null;
        int maxHitCount = 0;

        foreach (GridPosition attackerPosition in GetAttackerPositions(reach, targetsAllies, attackerLine))
        {
            GridPosition oppositePosition = GridPosition.AtFrontLine(attackerPosition.Flank);
            IReadOnlyList<GridPosition> targetPositions = [oppositePosition, .. GridPosition.All];

            foreach (GridPosition targetPosition in targetPositions)
            {
                Context context = new(reach, type, targetsAllies, levelDifference, attackerPosition, targetPosition);

                if (GetReachability(targetPosition, context) == UnitAttackReachability.Always)
                {
                    UnitAttackReachPreview preview = GetAreaPreview(reach.Area, context);
                    int hitCount = GetHitPositions(preview).Count;

                    if (hitCount > maxHitCount)
                    {
                        result = preview;
                        maxHitCount = hitCount;
                    }
                }
            }
        }

        return result ?? throw new InvalidOperationException("Attack reach has no reachable positions.");
    }

    private static UnitAttackReachPreview GetAreaPreview(UnitAttackArea area, Context context)
    {
        return area switch
        {
            UnitAttackArea.All => CreatePreview(GridPosition.All, context) with { TargetPosition = null },
            UnitAttackArea.AllReachable => CreatePreview(GetReachablePositions(context), context) with { TargetPosition = null },
            UnitAttackArea.NearestLineOrAll => CreatePreview(GetNearestLineOrAllPositions(context), context),
            UnitAttackArea.Pattern pattern => CreatePreview(GetPatternPositions(pattern, context), context),
            UnitAttackArea.Block block => CreatePreview(AttackAreaCalculator.GetBlockPositions(block, context.TargetPosition, context.AttackerPosition), context),
            UnitAttackArea.NearNeighbor => CreatePreview(GetNearNeighborPositions(context), context),
            UnitAttackArea.NearLine => CreatePreview(AttackAreaCalculator.GetNearLinePositions(context.TargetPosition, context.AttackerPosition), context),
            UnitAttackArea.NearPierce => CreatePreview(GetNearPiercePositions(context), context),
            UnitAttackArea.Pierce pierce => GetPiercePreview(pierce, context),
            UnitAttackArea.RandomPick { IsChained: true } pick => GetChainedPickPreview(pick, context),
            UnitAttackArea.RandomPick pick => GetRandomPickPreview(pick, context),
            UnitAttackArea.SlowerUnits => GetSlowerUnitsPreview(context),
            UnitAttackArea.WhenWounded whenWounded => GetWhenWoundedPreview(whenWounded, context),
            UnitAttackArea.StatusUnits statusUnits => GetAreaPreview(statusUnits.Area, context),
            UnitAttackArea.ChancePick chancePick => GetAreaPreview(chancePick.Area, context)
        };
    }

    private static IReadOnlyList<GridPosition> GetReachablePositions(Context context)
    {
        List<GridPosition> positions = [];

        foreach (GridPosition position in GridPosition.All)
        {
            if (GetReachability(position, context) == UnitAttackReachability.Always)
            {
                positions.Add(position);
            }
        }

        return positions;
    }

    private static IReadOnlyList<GridPosition> GetNearestLineOrAllPositions(Context context)
    {
        if (context.AttackerPosition.IsFrontLine)
        {
            return GridPosition.All;
        }
        else
        {
            return [GridPosition.FrontBottom, GridPosition.FrontCenter, GridPosition.FrontTop];
        }
    }

    private static IReadOnlyList<GridPosition> GetPatternPositions(UnitAttackArea.Pattern pattern, Context context)
    {
        List<GridPosition> positions = [];

        foreach (UnitAttackAreaOffset offset in pattern.Offsets)
        {
            positions.Add(new GridPosition(context.TargetPosition.Line + offset.Line, context.TargetPosition.Flank + offset.Flank));
        }

        return positions;
    }

    private static IReadOnlyList<GridPosition> GetNearNeighborPositions(Context context)
    {
        foreach (GridPosition position in AttackAreaCalculator.GetNearNeighborPositions(context.TargetPosition, context.AttackerPosition))
        {
            if (IsTarget(position, context))
            {
                return [position];
            }
        }

        return [];
    }

    private static IReadOnlyList<GridPosition> GetNearPiercePositions(Context context)
    {
        if (context.AttackerPosition.IsFrontLine && IsWithinOneFlank(context.TargetPosition, context))
        {
            return GetFlankPositions(context.TargetPosition.Flank);
        }
        else
        {
            return [];
        }
    }

    private static IReadOnlyList<GridPosition> GetFlankPositions(int flank)
    {
        return [GridPosition.AtFrontLine(flank), GridPosition.AtBackLine(flank)];
    }

    private static UnitAttackReachPreview GetPiercePreview(UnitAttackArea.Pierce pierce, Context context)
    {
        UnitAttackReachPreview preview = GetAreaPreview(pierce.Area, context);
        List<GridPosition> piercedPositions = [];

        foreach (GridPosition position in GetHitPositions(preview))
        {
            piercedPositions.AddRange(GetFlankPositions(position.Flank));
        }

        return AddHits(preview, piercedPositions, UnitAttackHitType.Chance, context) with { ChancePercent = pierce.ChancePercent };
    }

    private static UnitAttackReachPreview GetRandomPickPreview(UnitAttackArea.RandomPick pick, Context context)
    {
        UnitAttackReachPreview preview = CreatePreview([], context);
        int count = AttackAreaCalculator.GetRandomPickCount(pick, context.LevelDifference);
        IReadOnlyList<GridPosition> pool = GetRandomPickPool(context.TargetPosition, pick, GetHitPositions(preview), context);

        while (pool.Count > 0 && pool.Count <= count)
        {
            preview = AddHits(preview, pool, UnitAttackHitType.Always, context);
            count -= pool.Count;
            pool = GetRandomPickPool(context.TargetPosition, pick, GetHitPositions(preview), context);
        }

        if (pool.Count > 0 && count > 0)
        {
            return AddHits(preview, pool, UnitAttackHitType.Random, context) with { RandomHitCount = count };
        }
        else
        {
            return preview;
        }
    }

    private static UnitAttackReachPreview GetChainedPickPreview(UnitAttackArea.RandomPick pick, Context context)
    {
        UnitAttackReachPreview preview = CreatePreview([], context);
        int count = AttackAreaCalculator.GetRandomPickCount(pick, context.LevelDifference);
        List<GridPosition> chainPositions = [];
        GridPosition fromPosition = context.TargetPosition;

        for (int index = 0; index < count; index++)
        {
            foreach (GridPosition hitPosition in GetHitPositions(preview))
            {
                preview = AddHits(preview, GetRandomPickPool(hitPosition, pick, [], context), UnitAttackHitType.Random, context);
            }

            IReadOnlyList<GridPosition> pool = GetRandomPickPool(fromPosition, pick, [context.TargetPosition, .. chainPositions], context);

            if (pool.Count > 0)
            {
                fromPosition = pool[0];
                chainPositions.Add(fromPosition);
            }
        }

        return preview with { RandomHitCount = chainPositions.Count, ChainPositions = [.. chainPositions] };
    }

    private static IReadOnlyList<GridPosition> GetRandomPickPool(
        GridPosition fromPosition,
        UnitAttackArea.RandomPick pick,
        IReadOnlyList<GridPosition> hitPositions,
        Context context)
    {
        foreach (IReadOnlyList<GridPosition> positions in AttackAreaCalculator.GetRandomPickPositions(fromPosition, isLarge: false, pick.Type))
        {
            List<GridPosition> pool = [];

            foreach (GridPosition position in GridPosition.All)
            {
                if (positions.Contains(position) && !hitPositions.Contains(position) && CanPick(position, pick, context))
                {
                    pool.Add(position);
                }
            }

            if (pool.Count > 0)
            {
                return pool;
            }
        }

        return [];
    }

    private static bool CanPick(GridPosition position, UnitAttackArea.RandomPick pick, Context context)
    {
        return IsTarget(position, context) &&
               (pick.Type != UnitAttackPickType.AnyExceptAttacker || !IsAttacker(position, context));
    }

    private static UnitAttackReachPreview GetSlowerUnitsPreview(Context context)
    {
        UnitAttackReachPreview preview = CreatePreview([], context);

        return AddHits(preview, GridPosition.All, UnitAttackHitType.Conditional, context) with { Condition = UnitAttackReachCondition.Initiative };
    }

    private static UnitAttackReachPreview GetWhenWoundedPreview(UnitAttackArea.WhenWounded whenWounded, Context context)
    {
        UnitAttackReachPreview preview = CreatePreview([], context);
        UnitAttackReachPreview woundedPreview = GetAreaPreview(whenWounded.Area, context);

        return AddHits(preview, GetHitPositions(woundedPreview), UnitAttackHitType.Conditional, context) with { Condition = UnitAttackReachCondition.Hitpoints };
    }

    private static UnitAttackReachPreview CreatePreview(IReadOnlyList<GridPosition> hitPositions, Context context)
    {
        ImmutableArray<UnitAttackReachTile>.Builder tiles = ImmutableArray.CreateBuilder<UnitAttackReachTile>();
        UnitAttackReachCondition condition = UnitAttackReachCondition.None;

        foreach (GridPosition position in GridPosition.All)
        {
            UnitAttackReachability reachability = GetReachability(position, context);

            if (reachability == UnitAttackReachability.Conditional)
            {
                condition = UnitAttackReachCondition.Initiative;
            }

            tiles.Add(new UnitAttackReachTile(position, IsOccupied(position, context), reachability, UnitAttackHitType.None));
        }

        UnitAttackReachPreview preview = new(
            context.TargetsAllies,
            context.AttackerPosition,
            context.TargetPosition,
            tiles.ToImmutable(),
            ChancePercent: 0,
            RandomHitCount: 0,
            [],
            condition);

        return AddHits(preview, [context.TargetPosition, .. hitPositions], UnitAttackHitType.Always, context);
    }

    private static UnitAttackReachPreview AddHits(
        UnitAttackReachPreview preview,
        IReadOnlyList<GridPosition> positions,
        UnitAttackHitType hit,
        Context context)
    {
        ImmutableArray<UnitAttackReachTile>.Builder tiles = ImmutableArray.CreateBuilder<UnitAttackReachTile>();

        foreach (UnitAttackReachTile tile in preview.Tiles)
        {
            if (tile.Hit == UnitAttackHitType.None && positions.Contains(tile.Position) && IsTarget(tile.Position, context))
            {
                tiles.Add(tile with { Hit = hit });
            }
            else
            {
                tiles.Add(tile);
            }
        }

        return preview with { Tiles = tiles.ToImmutable() };
    }

    private static IReadOnlyList<GridPosition> GetHitPositions(UnitAttackReachPreview preview)
    {
        List<GridPosition> positions = [];

        foreach (UnitAttackReachTile tile in preview.Tiles)
        {
            if (tile.Hit != UnitAttackHitType.None)
            {
                positions.Add(tile.Position);
            }
        }

        return positions;
    }

    private static UnitAttackReachability GetReachability(GridPosition position, Context context)
    {
        if (!IsTarget(position, context))
        {
            return UnitAttackReachability.None;
        }

        if (context.TargetsAllies || IsReachable(position, context))
        {
            return UnitAttackReachability.Always;
        }
        else if (context.Reach.Range == UnitAttackRange.AdjacentPastSlowerLine && IsWithinOneFlank(position, context))
        {
            return UnitAttackReachability.Conditional;
        }
        else
        {
            return UnitAttackReachability.None;
        }
    }

    private static bool IsReachable(GridPosition position, Context context)
    {
        bool isAttackerInFrontLine = context.AttackerPosition.IsFrontLine;
        bool isNear = IsWithinOneFlank(position, context);
        bool isAdjacent = isAttackerInFrontLine && position.IsFrontLine && isNear;
        bool isUncovered = position.IsFrontLine || !IsOccupied(GridPosition.AtFrontLine(position.Flank), context);

        return context.Reach.Range switch
        {
            UnitAttackRange.Any => true,
            UnitAttackRange.Adjacent => isAdjacent,
            UnitAttackRange.Uncovered => isUncovered,
            UnitAttackRange.AdjacentUncovered => isAttackerInFrontLine && isUncovered && isNear,
            UnitAttackRange.AdjacentFromAnyLine => position.IsFrontLine && isNear,
            UnitAttackRange.NearFlank => isNear,
            UnitAttackRange.AnyFromFrontLine => isAttackerInFrontLine,
            UnitAttackRange.NearestLineOrAny => isAttackerInFrontLine || position.IsFrontLine,
            UnitAttackRange.AdjacentAndUncovered => isAttackerInFrontLine && isUncovered && isNear,
            UnitAttackRange.AdjacentPastSlowerLine => isAdjacent,
            UnitAttackRange.AdjacentAndBehind => isAttackerInFrontLine && isNear,
            UnitAttackRange.None => false
        };
    }

    private static bool IsWithinOneFlank(GridPosition position, Context context)
    {
        return Math.Abs(context.AttackerPosition.Flank - position.Flank) <= 1;
    }

    private static bool IsAttacker(GridPosition position, Context context)
    {
        return context.TargetsAllies && position == context.AttackerPosition;
    }

    private static bool IsTarget(GridPosition position, Context context)
    {
        if (IsAttacker(position, context))
        {
            return context.Type is not (UnitAttackType.IncreaseDamage or UnitAttackType.Revive or UnitAttackType.GiveAdditionalAttack);
        }
        else
        {
            return IsOccupied(position, context);
        }
    }

    private static bool IsOccupied(GridPosition position, Context context)
    {
        if (!context.TargetsAllies &&
            context.Reach.Range is UnitAttackRange.Uncovered or UnitAttackRange.AdjacentUncovered or UnitAttackRange.AdjacentAndUncovered)
        {
            return position != GridPosition.FrontCenter;
        }
        else
        {
            return true;
        }
    }
}
