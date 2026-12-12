namespace Gallean.Engine;

internal partial class BattleEngine
{
    BattleState IBattleEventVisitor<BattleState, BattleState>.Visit(BattleUnitUpgradedEvent ev, BattleState state)
    {
        BattleUnit unit = state.GetUnit(ev.UnitId);
        UnitDefinition definition = Context.Definitions.GetUnit(ev.ToDefinitionId);
        BattleUnit upgradedUnit = unit with
        {
            DefinitionId = ev.ToDefinitionId,
            Level = ev.Level,
            Hitpoints = ev.Hitpoints,
            Experience = ev.Experience,
            ExperienceGained = 0,
            Modifiers = UnitNativeModifierCalculator.GetModifiers(definition, unit.Modifiers)
        };

        state = state.WithUnit(upgradedUnit);

        return UnitGroupModifierCalculator.UpdateUnitModifiers(state, Context.Definitions);
    }
}
