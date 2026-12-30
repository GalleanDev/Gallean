using System.Collections.Immutable;

namespace Gallean.Client;

internal sealed class BattleStalemateDetector
{
    public const int StalemateRounds = 10;

    private int observedRound = -1;
    private ImmutableArray<(BattleUnitId Unit, int Hitpoints)> lastHitpoints = [];
    private int unchangedRounds;

    public void Reset()
    {
        observedRound = -1;
        lastHitpoints = [];
        unchangedRounds = 0;
    }

    public bool Observe(BattleState state)
    {
        if (state.RoundNumber == observedRound)
        {
            return false;
        }

        ImmutableArray<(BattleUnitId Unit, int Hitpoints)> hitpoints = GetHitpoints(state);

        if (observedRound >= 0 && hitpoints.SequenceEqual(lastHitpoints))
        {
            unchangedRounds++;
        }
        else
        {
            unchangedRounds = 0;
        }

        observedRound = state.RoundNumber;
        lastHitpoints = hitpoints;

        return unchangedRounds >= StalemateRounds;
    }

    private static ImmutableArray<(BattleUnitId Unit, int Hitpoints)> GetHitpoints(BattleState state)
    {
        return
        [
            .. state.AttackerGrid.GetUnits().Select(entry => (entry.Unit.Id, entry.Unit.Hitpoints)),
            .. state.DefenderGrid.GetUnits().Select(entry => (entry.Unit.Id, entry.Unit.Hitpoints))
        ];
    }
}
