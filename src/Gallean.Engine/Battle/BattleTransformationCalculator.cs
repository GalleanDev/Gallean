using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class BattleTransformationCalculator
{
    public static BattleState Transform(
        BattleState state,
        IEngineContext context,
        BattleUnitId targetId,
        BattleTransformType type,
        UnitDefinitionId definitionId,
        int level,
        int hitpointsAfter,
        int? remainingTurns)
    {
        state = Restore(state, context, targetId);
        BattleUnit target = state.GetUnit(targetId);
        BattleTransformStatusEffect effect = new(type, target.DefinitionId, target.Level, remainingTurns);

        return Apply(state, context, targetId, definitionId, level, hitpointsAfter, effect);
    }

    public static BattleTransformStatusEffect? GetTransformEffect(BattleUnit unit)
    {
        return unit.StatusEffects.OfType<BattleTransformStatusEffect>().SingleOrDefault();
    }

    public static BattleUnitTransformRestoredEvent GetRestoreEvent(
        BattleState state,
        IEngineContext context,
        BattleUnitId unitId,
        BattleTransformStatusEffect effect)
    {
        BattleState restoredState = Restore(state, context, unitId);
        BattleUnit restoredUnit = restoredState.GetUnit(unitId);
        UnitStats restoredStats = context.UnitStats.GetBattleUnitStats(restoredState, unitId);

        return new BattleUnitTransformRestoredEvent(unitId, effect.Type, effect.RestoreDefinitionId, restoredUnit.Hitpoints, restoredStats.MaxHitpoints);
    }

    public static BattleState Restore(BattleState state, IEngineContext context, BattleUnitId unitId)
    {
        BattleUnit unit = state.GetUnit(unitId);
        BattleTransformStatusEffect? effect = GetTransformEffect(unit);

        if (effect is null)
        {
            return state;
        }

        UnitDefinition restoredDefinition = context.Definitions.GetUnit(effect.RestoreDefinitionId);
        BattleUnit restoredUnit = unit with
        {
            DefinitionId = effect.RestoreDefinitionId,
            Level = effect.RestoreLevel,
            Modifiers = UnitNativeModifierCalculator.GetModifiers(restoredDefinition, unit.Modifiers),
            StatusEffects = unit.StatusEffects.Remove(effect)
        };

        restoredUnit = restoredUnit with { Hitpoints = GetScaledHitpoints(state, context, restoredUnit) };

        return state.WithUnit(restoredUnit);
    }

    public static ImmutableArray<BattleEvent> GetRestoreEvents(BattleState state, IEngineContext context)
    {
        ImmutableArray<BattleEvent>.Builder events = ImmutableArray.CreateBuilder<BattleEvent>();

        foreach (BattleUnitId unitId in state.GetAllUnitIds())
        {
            if (GetTransformEffect(state.GetUnit(unitId)) is { } effect)
            {
                events.Add(GetRestoreEvent(state, context, unitId, effect));
            }
        }

        return events.ToImmutable();
    }

    public static ImmutableArray<UnitDefinition> GetForms(IEngineContext context, BattleUnit unit, UnitAttackDefinition attack)
    {
        UnitDefinition unitDefinition = context.Definitions.GetUnit(unit.DefinitionId);
        ImmutableArray<UnitDefinition>.Builder forms = ImmutableArray.CreateBuilder<UnitDefinition>();

        foreach (UnitDefinitionId formId in attack.TransformUnitIds)
        {
            UnitDefinition form = context.Definitions.GetUnit(formId);

            if (form.IsLarge == unitDefinition.IsLarge)
            {
                forms.Add(form);
            }
        }

        return forms.ToImmutable();
    }

    public static UnitDefinition SelectForm(BattleState state, IEngineContext context, BattleUnit unit, ImmutableArray<UnitDefinition> forms)
    {
        int start = 0;

        if (forms.Length > 1)
        {
            start = context.Random.Next(forms.Length);
        }

        GridPosition position = state.GetUnitPosition(unit.Id);

        if (position.IsBackLine)
        {
            for (int offset = 0; offset < forms.Length; offset++)
            {
                UnitDefinition form = forms[(start + offset) % forms.Length];

                if (!form.Attack.Reach.IsMelee)
                {
                    return form;
                }
            }
        }

        return forms[start];
    }

    public static (int Hitpoints, int MaxHitpoints) GetTransformedHitpoints(
        BattleState state,
        IEngineContext context,
        BattleUnitId targetId,
        BattleTransformType type,
        UnitDefinitionId definitionId,
        int level)
    {
        BattleState restoredState = Restore(state, context, targetId);
        BattleUnit target = restoredState.GetUnit(targetId);
        BattleTransformStatusEffect effect = new(type, target.DefinitionId, target.Level, null);

        UnitDefinition definition = context.Definitions.GetUnit(definitionId);
        BattleUnit transformed = target with
        {
            DefinitionId = definitionId,
            Level = level,
            Modifiers = UnitNativeModifierCalculator.GetModifiers(definition, target.Modifiers),
            StatusEffects = target.StatusEffects.Add(effect)
        };

        int hitpoints = GetScaledHitpoints(restoredState, context, transformed);
        UnitStats transformedStats = context.UnitStats.GetBattleUnitStats(restoredState.WithUnit(transformed), targetId);

        return (hitpoints, transformedStats.MaxHitpoints);
    }

    private static int GetScaledHitpoints(BattleState state, IEngineContext context, BattleUnit changedUnit)
    {
        BattleUnit unit = state.GetUnit(changedUnit.Id);
        UnitStats stats = context.UnitStats.GetBattleUnitStats(state, unit.Id);
        UnitStats changedStats = context.UnitStats.GetBattleUnitStats(state.WithUnit(changedUnit), unit.Id);

        if (unit.Hitpoints > 0 && stats.MaxHitpoints != changedStats.MaxHitpoints)
        {
            return Math.Max(1, changedStats.MaxHitpoints * unit.Hitpoints / stats.MaxHitpoints);
        }
        else
        {
            return unit.Hitpoints;
        }
    }

    public static int GetDoppelgangerLevel(BattleState state, IEngineContext context, BattleUnitId attackerId, BattleUnitId targetId)
    {
        BattleUnit attacker = state.GetUnit(attackerId);
        BattleUnit target = state.GetUnit(targetId);
        UnitDefinition transformDefinition = context.Definitions.GetUnit(target.DefinitionId);

        if (!context.Globals.DoppelgangerDefinitionLevelCategories.Contains(transformDefinition.Category))
        {
            int unitLevel = Math.Min(attacker.Level, target.Level);

            ImmutableArray<UnitModifierEffects> attackerEffects = UnitModifierCalculator.GetEffects(
                attacker.Modifiers,
                context.Definitions.GetUnit(attacker.DefinitionId),
                attacker.Level,
                attacker.Hitpoints,
                context.Definitions,
                context.Globals);

            int levelBonus = attackerEffects.Sum(modifierEffects => modifierEffects.DoppelgangerLevelBonus);
            int experiencePercent = attackerEffects.Sum(modifierEffects => modifierEffects.DoppelgangerExperiencePercent);

            int inheritedLevel = BattleUnitLevelInheritanceCalculator.GetLevel(
                context.Globals.DoppelgangerLevelInheritance,
                state,
                context,
                transformDefinition,
                attacker.Id,
                unitLevel,
                experiencePercent);

            return Math.Max(transformDefinition.Level, inheritedLevel + levelBonus);
        }
        else
        {
            return transformDefinition.Level;
        }
    }

    public static bool IsTransformableCategory(UnitCategory category)
    {
        return category switch
        {
            UnitCategory.Soldier => true,
            UnitCategory.Thief => true,
            UnitCategory.Leader => true,
            UnitCategory.Summon => true,
            UnitCategory.Illusion => false,
            UnitCategory.NeutralLeader => true,
            UnitCategory.NeutralSoldier => true,
            UnitCategory.Guardian => false
        };
    }

    private static BattleState Apply(
        BattleState state,
        IEngineContext context,
        BattleUnitId targetId,
        UnitDefinitionId definitionId,
        int level,
        int hitpointsAfter,
        BattleTransformStatusEffect effect)
    {
        BattleUnit target = state.GetUnit(targetId);
        UnitDefinition definition = context.Definitions.GetUnit(definitionId);

        BattleUnit transformedUnit = target with
        {
            DefinitionId = definitionId,
            Level = level,
            Hitpoints = hitpointsAfter,
            Modifiers = UnitNativeModifierCalculator.GetModifiers(definition, target.Modifiers),
            StatusEffects = target.StatusEffects.Add(effect)
        };

        return state.WithUnit(transformedUnit);
    }
}
