using Gallean.Common;

namespace Gallean.Engine;

internal static class WorldSpellEffectResolver
{
    private readonly record struct Context(
        WorldState State,
        IEngineContext EngineContext,
        WorldPlayerId? CasterId,
        WorldSpellTarget? Target,
        WorldSpellDefinition Spell);

    private sealed class EffectVisitor :
        IWorldSpellEffectVisitor<Context, WorldCommandResult>,
        IStaticInstance<EffectVisitor>
    {
        public WorldCommandResult Visit(WorldAttackSpellEffect effect, Context context) => Resolve(AttackSpellResolver.Instance, context, effect);
        public WorldCommandResult Visit(WorldWeakenSpellEffect effect, Context context) => Resolve(WeakenSpellResolver.Instance, context, effect);
        public WorldCommandResult Visit(WorldHealSpellEffect effect, Context context) => Resolve(HealSpellResolver.Instance, context, effect);
        public WorldCommandResult Visit(WorldBoostSpellEffect effect, Context context) => Resolve(BoostSpellResolver.Instance, context, effect);
        public WorldCommandResult Visit(WorldSummonStackSpellEffect effect, Context context) => Resolve(SummonSpellResolver.Instance, context, effect);
        public WorldCommandResult Visit(WorldFogSpellEffect effect, Context context) => Resolve(FogSpellResolver.Instance, context, effect);
        public WorldCommandResult Visit(WorldUnfogSpellEffect effect, Context context) => Resolve(UnfogSpellResolver.Instance, context, effect);
        public WorldCommandResult Visit(WorldRestoreMovementSpellEffect effect, Context context) => Resolve(RestoreMovementSpellResolver.Instance, context, effect);
        public WorldCommandResult Visit(WorldInvisibilitySpellEffect effect, Context context) => Resolve(InvisibilitySpellResolver.Instance, context, effect);
        public WorldCommandResult Visit(WorldRemoveRodSpellEffect effect, Context context) => Resolve(RemoveRodSpellResolver.Instance, context, effect);
        public WorldCommandResult Visit(WorldChangeTerrainSpellEffect effect, Context context) => Resolve(ChangeTerrainSpellResolver.Instance, context, effect);
    }

    private readonly record struct HitContext(
        IEngineContext EngineContext,
        WorldPlayerId? CasterId,
        WorldStack Stack,
        int PowerPercent);

    private sealed class HitVisitor :
        IWorldSpellEffectVisitor<HitContext, WorldCommandResult>,
        IStaticInstance<HitVisitor>
    {
        public WorldCommandResult Visit(WorldAttackSpellEffect effect, HitContext context) => ResolveHit(AttackSpellResolver.Instance, context, effect);
        public WorldCommandResult Visit(WorldWeakenSpellEffect effect, HitContext context) => ResolveHit(WeakenSpellResolver.Instance, context, effect);
        public WorldCommandResult Visit(WorldHealSpellEffect effect, HitContext context) => ResolveHit(HealSpellResolver.Instance, context, effect);
        public WorldCommandResult Visit(WorldBoostSpellEffect effect, HitContext context) => ResolveHit(BoostSpellResolver.Instance, context, effect);
        public WorldCommandResult Visit(WorldSummonStackSpellEffect effect, HitContext context) => WorldCommandResult.Fail(WorldCommandError.SpellTargetInvalid);
        public WorldCommandResult Visit(WorldFogSpellEffect effect, HitContext context) => WorldCommandResult.Fail(WorldCommandError.SpellTargetInvalid);
        public WorldCommandResult Visit(WorldUnfogSpellEffect effect, HitContext context) => WorldCommandResult.Fail(WorldCommandError.SpellTargetInvalid);
        public WorldCommandResult Visit(WorldRestoreMovementSpellEffect effect, HitContext context) => ResolveHit(RestoreMovementSpellResolver.Instance, context, effect);
        public WorldCommandResult Visit(WorldInvisibilitySpellEffect effect, HitContext context) => ResolveHit(InvisibilitySpellResolver.Instance, context, effect);
        public WorldCommandResult Visit(WorldRemoveRodSpellEffect effect, HitContext context) => WorldCommandResult.Fail(WorldCommandError.SpellTargetInvalid);
        public WorldCommandResult Visit(WorldChangeTerrainSpellEffect effect, HitContext context) => WorldCommandResult.Fail(WorldCommandError.SpellTargetInvalid);
    }

    public static WorldCommandResult Resolve(
        WorldState state,
        IEngineContext context,
        WorldPlayerId? casterId,
        WorldSpellTarget? target,
        WorldSpellDefinition spell)
    {
        return spell.Effect.Accept(EffectVisitor.Instance, new Context(state, context, casterId, target, spell));
    }

    public static WorldCommandResult ResolveHit(WorldState state, IEngineContext context, WorldSpellHitEvent hit)
    {
        if (state.Stacks.TryGetValue(hit.StackId, out WorldStack? stack))
        {
            WorldSpellDefinition spell = context.Definitions.GetSpell(hit.SpellId);

            return spell.Effect.Accept(HitVisitor.Instance, new HitContext(context, hit.CasterId, stack, hit.PowerPercent));
        }
        else
        {
            return WorldCommandResult.Fail(WorldCommandError.StackNotFound);
        }
    }

    private static WorldCommandResult Resolve<TEffect>(
        IWorldSpellResolver<TEffect> resolver,
        Context context,
        TEffect effect)
        where TEffect : WorldAbstractSpellEffect
    {
        return resolver.Resolve(
            context.State,
            context.EngineContext,
            context.CasterId,
            context.Target,
            context.Spell,
            effect);
    }

    private static WorldCommandResult Resolve<TEffect>(
        WorldAbstractUnitSpellResolver<TEffect> resolver,
        Context context,
        TEffect effect)
        where TEffect : WorldAbstractSpellEffect
    {
        WorldState state = context.State;
        IEngineContext engineContext = context.EngineContext;
        WorldPlayerId? casterId = context.CasterId;
        WorldSpellTarget? target = context.Target;
        WorldSpellDefinition spell = context.Spell;
        WorldPosition? position = null;

        if (target is not null)
        {
            position = SpellTargetCalculator.FindStackTarget(state, target) ?? target.Center;
        }

        WorldPlan plan = WorldPlan.For(state);

        if (position is not null && plan.GetFortificationAt(position.Value) is WorldCity or WorldCapital)
        {
            return WorldCommandResult.Fail(WorldCommandError.SpellTargetInCity);
        }

        List<(WorldStack Stack, int PowerPercent)> footprint = [];
        List<(WorldStack Stack, int PowerPercent)> targets = [];
        bool targetInCity = false;

        foreach (WorldStack stack in EnumerateStacks(plan, state, position, spell.AreaRadius))
        {
            if (spell.AreaRadius is not null && plan.GetFortificationAt(stack.Position) is WorldCity or WorldCapital)
            {
                targetInCity = true;
            }
            else
            {
                int powerPercent = SpellTargetCalculator.GetPowerPercent(position, stack.Position, engineContext.Globals);

                footprint.Add((stack, powerPercent));

                if (casterId is null || resolver.IsTarget(state, engineContext.Definitions, casterId.Value, stack, spell))
                {
                    targets.Add((stack, powerPercent));
                }
            }
        }

        if (footprint.Count <= 0 && targetInCity)
        {
            return WorldCommandResult.Fail(WorldCommandError.SpellTargetInCity);
        }

        WorldCommandResult hitResult = HitStacks(resolver, engineContext, casterId, targets, spell, effect);

        if (hitResult.Failed)
        {
            return hitResult;
        }

        if (spell.AreaRadius is not null)
        {
            hitResult = HitStacks(resolver, engineContext, casterId, footprint, spell, effect);
        }

        return hitResult;
    }

    private static WorldCommandResult ResolveHit<TEffect>(
        WorldAbstractUnitSpellResolver<TEffect> resolver,
        HitContext context,
        TEffect effect)
        where TEffect : WorldAbstractSpellEffect
    {
        return resolver.Resolve(
            context.EngineContext,
            context.CasterId,
            context.Stack,
            context.PowerPercent,
            effect);
    }

    private static WorldCommandResult HitStacks<TEffect>(
        WorldAbstractUnitSpellResolver<TEffect> resolver,
        IEngineContext context,
        WorldPlayerId? casterId,
        List<(WorldStack Stack, int PowerPercent)> stacks,
        WorldSpellDefinition spell,
        TEffect effect)
        where TEffect : WorldAbstractSpellEffect
    {
        List<WorldEvent> events = [];
        List<WorldCommandResult> failures = [];

        foreach ((WorldStack stack, int powerPercent) in stacks)
        {
            WorldCommandResult hitResult = resolver.Resolve(context, casterId, stack, powerPercent, effect);

            if (hitResult.Failed)
            {
                failures.Add(hitResult);
            }
            else if (hitResult.Events.Count > 0)
            {
                events.Add(new WorldSpellHitEvent(casterId, spell.Id, stack.Id, powerPercent));
            }
        }

        if (events.Count > 0)
        {
            return WorldCommandResult.Success(Empty.Value, events);
        }
        else if (failures.Count > 0)
        {
            return failures[0];
        }
        else
        {
            return WorldCommandResult.Fail(WorldCommandError.SpellTargetInvalid);
        }
    }

    private static IEnumerable<WorldStack> EnumerateStacks(
        WorldPlan plan,
        WorldState state,
        WorldPosition? position,
        int? areaRadius)
    {
        foreach (WorldPosition tile in SpellTargetCalculator.GetArea(state, position, areaRadius))
        {
            WorldStack? stack = plan.GetStackAt(tile);

            if (stack is not null)
            {
                yield return stack;
            }
        }
    }
}
