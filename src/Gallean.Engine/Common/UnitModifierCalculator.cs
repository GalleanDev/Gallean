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

            return GetEffects(modifierDefinitions, condition => Check(condition, level, hitpoints, maxHitpoints));
        }
        else
        {
            return GetEffects(modifierDefinitions, condition => CheckAtAnyHitpoints(condition, level));
        }
    }

    public static ImmutableArray<UnitModifierEffects> GetEffectsAtAnyHitpoints(
        ImmutableArray<UnitModifier> modifiers,
        int level,
        IGameDefinitionProvider definitions)
    {
        ImmutableArray<UnitModifierDefinition> modifierDefinitions = [.. modifiers.Select(modifier => definitions.GetUnitModifier(modifier.DefinitionId))];

        return GetEffects(modifierDefinitions, condition => CheckAtAnyHitpoints(condition, level));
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
        return modifierDefinition.ConditionalEffects.Any(conditionalEffects => conditionalEffects.Conditions.Any(condition => condition is UnitModifierCondition.HitpointsPercent));
    }

    private static bool Check(UnitModifierCondition condition, int level, int hitpoints, int maxHitpoints)
    {
        return condition switch
        {
            UnitModifierCondition.HitpointsPercent hitpointsPercent => Compare(hitpoints * 100, hitpointsPercent.Percent * maxHitpoints, hitpointsPercent.Comparison),
            UnitModifierCondition.Level levelCondition => Compare(level, levelCondition.Value, levelCondition.Comparison)
        };
    }

    private static bool CheckAtAnyHitpoints(UnitModifierCondition condition, int level)
    {
        return condition switch
        {
            UnitModifierCondition.HitpointsPercent => false,
            UnitModifierCondition.Level levelCondition => Compare(level, levelCondition.Value, levelCondition.Comparison)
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
