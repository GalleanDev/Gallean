using Gallean.Common;

namespace Gallean.Engine;

internal sealed partial class WorldAiEstimator(IEngineContext context)
{
    private readonly EngineContext engineContext = new(
        new FixedRandomProvider(),
        context.Definitions,
        context.UnitStats,
        context.Scenario,
        context.Globals);

    public PowerEstimate EstimatePower(BattleState state)
    {
        int attackerPower = EstimateStackPower(state, BattleSide.Attacker);
        int defenderPower = EstimateStackPower(state, BattleSide.Defender);

        return new PowerEstimate(attackerPower, defenderPower);
    }

    public ThreatEstimate EstimateThreat(WorldState state, WorldStack stack, int powerPercent)
    {
        ImmutableBitmap.Builder? cells = null;

        foreach (WorldStack other in state.Stacks.Values)
        {
            if (!other.Concealed &&
                StackCalculator.IsHostile(stack, other, state) &&
                IsHumanStack(state, other) &&
                IsOutmatched(state, stack, other, powerPercent))
            {
                cells ??= ImmutableBitmap.Create(state.Map.Width, state.Map.Height).ToBuilder();

                foreach (WorldPosition position in EnumerateReach(state, other))
                {
                    foreach (WorldPosition cell in ScenarioLocationCalculator.EnumerateTiles(position, 1, state.Map))
                    {
                        cells.Set(cell.X, cell.Y);
                    }
                }
            }
        }

        return new ThreatEstimate(cells?.ToImmutable());
    }

    public WorldState? EstimateCommand(WorldState state, IWorldCommand<Empty> command)
    {
        WorldEngine engine = new(engineContext, state);
        WorldCommandResult commandResult = engine.DispatchCommand(command);

        if (commandResult.Failed)
        {
            return null;
        }

        return engine.State;
    }

    public BattleEstimate EstimateBattle(BattleState initialState)
    {
        BattleEngine engine = new(
            engineContext with { Random = new QuasiRandomProvider() },
            initialState,
            NullBattleUnitUpgradeResolver.Instance);

        engine.DispatchCommand(new BattleStartCommand());
        engine.DispatchCommand(new BattleAutoResolveCommand());

        BattleState finalState = engine.State;
        BattleOutcome? outcome = finalState.Outcome;
        if (outcome is null)
        {
            throw new InvalidOperationException("Auto-resolve completed without a battle outcome.");
        }

        (int unitsBefore, int experienceBefore, int experienceDeadBefore, int _) = GetStats(initialState);
        (int unitsAfter, int _, int experienceDeadAfter, int experienceGained) = GetStats(finalState);
        int experienceLost = experienceDeadAfter - experienceDeadBefore;
        int attackerHitpointsBefore = GetHitpoints(initialState.AttackerGrid);
        int attackerHitpointsAfter = GetHitpoints(finalState.AttackerGrid);
        int defenderHitpointsBefore = GetHitpoints(initialState.DefenderGrid);
        int defenderHitpointsAfter = GetHitpoints(finalState.DefenderGrid);

        return new BattleEstimate(
            outcome,
            unitsBefore,
            unitsAfter,
            attackerHitpointsBefore,
            attackerHitpointsAfter,
            defenderHitpointsBefore,
            defenderHitpointsAfter,
            experienceBefore,
            experienceLost,
            experienceGained,
            IsAttackerLeaderAlive(finalState));
    }

    private static bool IsHumanStack(WorldState state, WorldStack stack)
    {
        WorldPlayer owner = state.Players[stack.OwnerId];

        return owner.Race != WorldRace.Neutral && !owner.IsAi;
    }

    private bool IsOutmatched(WorldState state, WorldStack stack, WorldStack other, int powerPercent)
    {
        BattleState battle = WorldCommandHelpers.CreateStackBattleState(state, stack, other, context);
        PowerEstimate power = EstimatePower(battle);

        return !power.AtLeast(BattleSide.Attacker, powerPercent);
    }

    private IEnumerable<WorldPosition> EnumerateReach(WorldState state, WorldStack stack)
    {
        WorldPlan plan = WorldPlan.For(state);
        WorldMovementCalculator.MovementProfile profile = WorldMovementCalculator.GetMovementProfile(stack, context.Definitions);
        WorldPathMap? pathMap = plan.GetPathMap(stack.Position, fogOfWar: null, profile, interceptingCells: null, context.Globals);

        yield return stack.Position;

        if (pathMap is not null)
        {
            StackStats stackStats = context.UnitStats.GetWorldStackStats(stack);

            foreach (WorldPosition position in pathMap.GetReachablePositions(stackStats.MaxMovementPoints))
            {
                yield return position;
            }
        }
    }

    private bool IsAttackerLeaderAlive(BattleState state)
    {
        foreach ((BattleUnit unit, _) in state.AttackerGrid.GetUnits())
        {
            UnitDefinition definition = engineContext.Definitions.GetUnit(unit.DefinitionId);

            if (definition.Leadership is > 0)
            {
                return unit.IsAlive;
            }
        }

        return false;
    }

    private int EstimateStackPower(BattleState state, BattleSide side)
    {
        UnitGrid<BattleUnit> units = state.GetGrid(side);
        UnitGrid<BattleUnit> targets = state.GetGrid(side.GetOpposite());
        int targetCount = targets.GetUnits().Count(entry => entry.Unit.IsActive());

        int power = 0;

        foreach ((BattleUnit unit, _) in units.GetUnits())
        {
            if (unit.IsActive())
            {
                UnitDefinition definition = context.Definitions.GetUnit(unit.DefinitionId);
                UnitStats stats = context.UnitStats.GetBattleUnitStats(state, unit.Id);
                UnitAttacks attacks = context.UnitStats.GetBattleUnitAttacks(state, unit.Id);
                UnitAttackStats attackStats = context.UnitStats.GetBattleAttackStats(state, unit.Id, attacks.Attack);
                power += EstimateUnitPower(unit.Hitpoints, definition, attacks.Attack, stats, attackStats, targetCount);
            }
        }

        return power;
    }

    private int EstimateUnitPower(
        int hitpoints,
        UnitDefinition definition,
        UnitAttackDefinition attack,
        UnitStats stats,
        UnitAttackStats attackStats,
        int targetCount)
    {
        if (hitpoints <= 0)
        {
            return 0;
        }

        int armor = Math.Min(stats.Armor, context.Globals.MaxArmor);
        long effectiveHitpoints = (long)hitpoints * 100 / (100 - armor);
        int impact = EstimateImpact(attack, stats, attackStats);

        if (definition.AttacksTwice)
        {
            impact *= 2;
        }

        if (attack.Reach.Area is UnitAttackArea.All)
        {
            impact = impact * (10 + (4 * (targetCount - 1))) / 10;
        }

        return Math.Max(1, (int)Math.Round(Math.Sqrt(effectiveHitpoints * impact)));
    }

    private int EstimateImpact(UnitAttackDefinition attack, UnitStats stats, UnitAttackStats attackStats)
    {
        int impact = attack.Type switch
        {
            UnitAttackType.Damage => attackStats.Damage * attackStats.Accuracy / 100,
            UnitAttackType.DrainLife => attackStats.Damage * attackStats.Accuracy / 100,
            UnitAttackType.Poison => attackStats.Damage * attackStats.Accuracy / 100,
            UnitAttackType.Frostbite => attackStats.Damage * attackStats.Accuracy / 100,
            UnitAttackType.DrainLifeOverflow => attackStats.Damage * attackStats.Accuracy / 100,
            UnitAttackType.Blister => attackStats.Damage * attackStats.Accuracy / 100,
            UnitAttackType.Heal => attackStats.Heal,
            UnitAttackType.Revive => context.Globals.ReviveHitpointsPercent,
            UnitAttackType.Paralyze => EstimateSpecialImpact(stats),
            UnitAttackType.Fear => EstimateSpecialImpact(stats),
            UnitAttackType.IncreaseDamage => EstimateSpecialImpact(stats),
            UnitAttackType.Petrify => EstimateSpecialImpact(stats),
            UnitAttackType.ReduceDamage => EstimateSpecialImpact(stats),
            UnitAttackType.ReduceInitiative => EstimateSpecialImpact(stats),
            UnitAttackType.Cure => EstimateSpecialImpact(stats),
            UnitAttackType.Summon => EstimateSpecialImpact(stats),
            UnitAttackType.ReduceLevel => EstimateSpecialImpact(stats),
            UnitAttackType.GiveAdditionalAttack => EstimateSpecialImpact(stats),
            UnitAttackType.Doppelganger => EstimateSpecialImpact(stats),
            UnitAttackType.TransformSelf => EstimateSpecialImpact(stats),
            UnitAttackType.TransformEnemy => EstimateSpecialImpact(stats),
            UnitAttackType.GiveProtection => EstimateSpecialImpact(stats),
            UnitAttackType.ReduceArmor => EstimateSpecialImpact(stats)
        };

        return Math.Max(1, impact);

        static int EstimateSpecialImpact(UnitStats stats)
        {
            return stats.ExperienceKilled * stats.ExperienceKilled / Math.Max(1, stats.MaxHitpoints);
        }
    }

    private static int GetHitpoints(UnitGrid<BattleUnit> grid)
    {
        int hitpoints = 0;

        foreach ((BattleUnit unit, _) in grid.GetUnits())
        {
            if (unit.IsAlive)
            {
                hitpoints += unit.Hitpoints;
            }
        }

        return hitpoints;
    }

    private static (int Units, int Experience, int ExperienceLost, int ExperienceGained) GetStats(BattleState state)
    {
        int units = 0;
        int experience = 0;
        int experienceLost = 0;
        int experienceGained = 0;

        foreach ((BattleUnit unit, _) in state.AttackerGrid.GetUnits())
        {
            if (unit.IsAlive)
            {
                units++;
                experience += unit.Experience;
                experienceGained += unit.ExperienceGained;
            }
            else
            {
                experienceLost += unit.Experience + unit.ExperienceGained;
            }
        }

        return (units, experience, experienceLost, experienceGained);
    }
}
