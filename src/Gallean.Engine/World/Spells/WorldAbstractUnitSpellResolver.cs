namespace Gallean.Engine;

internal abstract class WorldAbstractUnitSpellResolver<TEffect>
    where TEffect : WorldAbstractSpellEffect
{
    public abstract bool IsTarget(
        WorldState state,
        IGameDefinitionProvider definitions,
        WorldPlayerId casterId,
        WorldStack stack,
        WorldSpellDefinition spell);

    public abstract WorldCommandResult Resolve(
        IEngineContext context,
        WorldPlayerId? casterId,
        WorldStack stack,
        int powerPercent,
        TEffect effect);
}
