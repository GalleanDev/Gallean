using System.Collections.Immutable;
using Gallean.Common;
using CommandResult = Gallean.Engine.ICommandResult<Gallean.Engine.WorldCommandError, Gallean.Engine.WorldEvent, Gallean.Engine.WorldGetQuickcastInfoCommand.Result>;

namespace Gallean.Engine;

public sealed record WorldGetQuickcastInfoCommand(WorldPlayerId PlayerId) : IWorldCommand<WorldGetQuickcastInfoCommand.Result>
{
    public sealed record Spell(
        WorldSpellDefinitionId SpellId,
        WorldResourceSet Cost,
        WorldCommandError? Error,
        bool IsPinned);

    public sealed record Result(ImmutableArray<Spell?> Slots)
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

            return Slots.SequenceEqual(other.Slots);
        }

        public override int GetHashCode()
        {
            HashCode hash = new();

            hash.AddSequence(Slots);

            return hash.ToHashCode();
        }
    }

    public CommandResult Execute(WorldState state, IEngineContext context)
    {
        WorldPlayer player = state.Players[PlayerId];
        ImmutableArray<Spell?>.Builder slots = ImmutableArray.CreateBuilder<Spell?>();

        foreach (PlayerSpellbookCalculator.QuickcastSpell? quickcastSpell in PlayerSpellbookCalculator.GetQuickcastSlots(player.Spellbook, context))
        {
            if (quickcastSpell is not null)
            {
                slots.Add(GetSpell(state, context, player, quickcastSpell));
            }
            else
            {
                slots.Add(null);
            }
        }

        return CommandResult.Success(new Result(slots.ToImmutable()), []);
    }

    private static Spell GetSpell(
        WorldState state,
        IEngineContext context,
        WorldPlayer player,
        PlayerSpellbookCalculator.QuickcastSpell quickcastSpell)
    {
        SpellCalculator.CastInfo castInfo = SpellCalculator.GetSpellCastInfo(quickcastSpell.SpellId, player, context);

        if (player.Id == state.TurnInfo.CurrentPlayerId)
        {
            return new Spell(quickcastSpell.SpellId, castInfo.Cost, castInfo.Error, quickcastSpell.IsPinned);
        }
        else
        {
            return new Spell(quickcastSpell.SpellId, castInfo.Cost, WorldCommandError.NotPlayerTurn, quickcastSpell.IsPinned);
        }
    }
}
