using Gallean.Common;

namespace Gallean.Engine;

internal abstract class WorldAbstractModifierSpellResolver<TEffect> : WorldAbstractUnitSpellResolver<TEffect>
    where TEffect : WorldAbstractSpellEffect
{
    protected override WorldCommandResult OnHit(
        IEngineContext context,
        WorldPlayerId? casterId,
        WorldStack stack,
        int powerPercent,
        TEffect effect)
    {
        List<WorldEvent> events = [];
        UnitModifier modifier = CreateModifier(effect, context.Globals.SpellModifierDurationTurns, casterId);

        foreach ((WorldUnit unit, GridPosition _) in stack.Units.GetUnits())
        {
            if (unit.IsAlive && unit.Modifiers.All(unitModifier => unitModifier.DefinitionId != modifier.DefinitionId))
            {
                events.Add(new WorldUnitModifierAppliedEvent(new WorldUnitGroup.Stack(stack.Id), unit.Id, modifier));
            }
        }

        return WorldCommandResult.Success(Empty.Value, events);
    }

    protected abstract UnitModifier CreateModifier(TEffect effect, int remainingTurns, WorldPlayerId? casterId);
}
