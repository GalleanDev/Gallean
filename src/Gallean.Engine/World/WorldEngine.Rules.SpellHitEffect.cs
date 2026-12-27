namespace Gallean.Engine;

internal partial class WorldEngine
{
    private sealed class SpellHitEffectRule(IEngineContext context) : WorldEventRule(context)
    {
        public override EventRuleResult<WorldEvent> Visit(WorldSpellHitEvent ev, WorldState state)
        {
            WorldCommandResult result = WorldSpellEffectResolver.ResolveHit(state, Context, ev);

            if (result.Failed)
            {
                return EventRuleResult<WorldEvent>.Consume();
            }
            else
            {
                return EventRuleResult<WorldEvent>.Consume([.. result.Events]);
            }
        }
    }
}
