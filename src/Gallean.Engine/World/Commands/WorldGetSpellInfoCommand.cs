using System.Collections.Immutable;
using Gallean.Common;
using CommandResult = Gallean.Engine.ICommandResult<Gallean.Engine.WorldCommandError, Gallean.Engine.WorldEvent, Gallean.Engine.WorldGetSpellInfoCommand.Result>;

namespace Gallean.Engine;

public sealed record WorldGetSpellInfoCommand(WorldSpellDefinitionId SpellId, WorldPosition Target) : IWorldCommand<WorldGetSpellInfoCommand.Result>
{
    public sealed record Result(ImmutableArray<WorldPosition> Area)
    {
        public bool Equals(Result? other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return Area.SequenceEqual(other.Area);
        }

        public override int GetHashCode()
        {
            HashCode hash = new();

            hash.AddSequence(Area);

            return hash.ToHashCode();
        }
    }

    public CommandResult Execute(WorldState state, IEngineContext context)
    {
        WorldSpellDefinition spell = context.Definitions.GetSpell(SpellId);
        WorldSpellTarget target = new(Target, Radius: 0);

        if (!SpellTargetCalculator.IsTargetValid(state, state.CurrentPlayer, spell, target))
        {
            return CommandResult.Fail(WorldCommandError.SpellTargetInvalid);
        }

        ImmutableArray<WorldPosition> area = [.. SpellTargetCalculator.GetArea(state, Target, spell.AreaRadius)];

        return CommandResult.Success(new Result(area), []);
    }
}
