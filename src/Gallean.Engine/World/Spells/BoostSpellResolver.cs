using Gallean.Common;

namespace Gallean.Engine;

internal sealed class BoostSpellResolver : WorldAbstractModifierSpellResolver<WorldBoostSpellEffect>, IStaticInstance<BoostSpellResolver>
{
    public override bool IsTarget(
        WorldState state,
        IGameDefinitionProvider definitions,
        WorldPlayerId casterId,
        WorldStack stack,
        WorldSpellDefinition spell)
    {
        if (spell.AreaRadius is not null)
        {
            return !DiplomacyCalculator.IsHostile(state, casterId, stack.OwnerId);
        }
        else
        {
            return stack.OwnerId == casterId;
        }
    }

    protected override UnitModifier CreateModifier(WorldBoostSpellEffect effect, int remainingTurns, WorldPlayerId? casterId)
    {
        return UnitModifier.FromSpell(effect.Modifier, remainingTurns, casterId);
    }
}
