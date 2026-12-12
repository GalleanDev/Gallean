using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class UnitModifierCalculator
{
    public static ImmutableArray<UnitModifierEffects> GetEffects(
        ImmutableArray<UnitModifier> modifiers,
        UnitDefinition definition,
        int level,
        int hitpoints,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        ImmutableArray<UnitModifierDefinition> modifierDefinitions = [.. modifiers.Select(modifier => definitions.GetUnitModifier(modifier.DefinitionId))];

        if (modifierDefinitions.Any(ReadsHitpoints))
        {
            int maxHitpoints = UnitStatsCalculator.GetMaxHitpoints(definition, level, modifiers, definitions, globals);

            return GetEffects(modifierDefinitions, condition => Check(condition, modifiers, definition, level, hitpoints, maxHitpoints));
        }
        else
        {
            return GetEffects(modifierDefinitions, condition => CheckAtAnyHitpoints(condition, modifiers, definition, level));
        }
    }

    public static ImmutableArray<UnitModifierEffects> GetEffectsAtAnyHitpoints(
        ImmutableArray<UnitModifier> modifiers,
        UnitDefinition definition,
        int level,
        IGameDefinitionProvider definitions)
    {
        ImmutableArray<UnitModifierDefinition> modifierDefinitions = [.. modifiers.Select(modifier => definitions.GetUnitModifier(modifier.DefinitionId))];

        return GetEffects(modifierDefinitions, condition => CheckAtAnyHitpoints(condition, modifiers, definition, level));
    }

    private static ImmutableArray<UnitModifierEffects> GetEffects(
        ImmutableArray<UnitModifierDefinition> modifierDefinitions,
        Func<UnitModifierCondition, bool> conditionFunc)
    {
        ImmutableArray<UnitModifierEffects>.Builder effects = ImmutableArray.CreateBuilder<UnitModifierEffects>();

        foreach (UnitModifierDefinition modifierDefinition in modifierDefinitions)
        {
            effects.Add(modifierDefinition.Effects);

            foreach (UnitModifierConditionalEffects conditionalEffects in modifierDefinition.ConditionalEffects)
            {
                if (conditionalEffects.Conditions.All(conditionFunc))
                {
                    effects.Add(conditionalEffects.Effects);
                }
            }
        }

        return effects.ToImmutable();
    }

    private static bool ReadsHitpoints(UnitModifierDefinition modifierDefinition)
    {
        return modifierDefinition.ConditionalEffects.Any(conditionalEffects => conditionalEffects.Conditions.Any(condition => condition is UnitModifierCondition.HitpointsPercent or UnitModifierCondition.Hitpoints));
    }

    private static bool Check(
        UnitModifierCondition condition,
        ImmutableArray<UnitModifier> modifiers,
        UnitDefinition definition,
        int level,
        int hitpoints,
        int maxHitpoints)
    {
        return condition switch
        {
            UnitModifierCondition.HitpointsPercent hitpointsPercent => Compare(hitpoints * 100, hitpointsPercent.Percent * maxHitpoints, hitpointsPercent.Comparison),
            UnitModifierCondition.Hitpoints hitpointsCondition => Compare(hitpoints, hitpointsCondition.Value, hitpointsCondition.Comparison),
            UnitModifierCondition.Level levelCondition => Compare(level, levelCondition.Value, levelCondition.Comparison),
            UnitModifierCondition.Size size => definition.IsLarge == size.IsLarge,
            UnitModifierCondition.LeaderCategory leaderCategory => definition.LeaderCategory == leaderCategory.Category,
            UnitModifierCondition.Unit unit => definition.Id == unit.UnitId,
            UnitModifierCondition.Modifier modifierCondition => modifiers.Any(modifier => modifier.DefinitionId == modifierCondition.ModifierId)
        };
    }

    private static bool CheckAtAnyHitpoints(
        UnitModifierCondition condition,
        ImmutableArray<UnitModifier> modifiers,
        UnitDefinition definition,
        int level)
    {
        return condition switch
        {
            UnitModifierCondition.HitpointsPercent => false,
            UnitModifierCondition.Hitpoints => false,
            UnitModifierCondition.Level levelCondition => Compare(level, levelCondition.Value, levelCondition.Comparison),
            UnitModifierCondition.Size size => definition.IsLarge == size.IsLarge,
            UnitModifierCondition.LeaderCategory leaderCategory => definition.LeaderCategory == leaderCategory.Category,
            UnitModifierCondition.Unit unit => definition.Id == unit.UnitId,
            UnitModifierCondition.Modifier modifierCondition => modifiers.Any(modifier => modifier.DefinitionId == modifierCondition.ModifierId)
        };
    }

    private static bool Compare(int value, int other, UnitModifierCondition.ComparisonType type)
    {
        return type switch
        {
            UnitModifierCondition.ComparisonType.Less => value < other,
            UnitModifierCondition.ComparisonType.LessOrEqual => value <= other,
            UnitModifierCondition.ComparisonType.Greater => value > other,
            UnitModifierCondition.ComparisonType.GreaterOrEqual => value >= other
        };
    }
}
