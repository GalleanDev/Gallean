using CommunityToolkit.Mvvm.ComponentModel;
using Gallean.Engine;
using static Gallean.Client.BattleUnitState;

namespace Gallean.Client;

// One entry per action. A granted attack must not replace its owner's regular turn.
internal sealed partial class BattleTurnViewModel : ObservableObject
{
    public required BattleGridUnitViewModel Unit { get; init; }
    public required BattleUnitTurnType Type { get; init; }
    public required BattleRound Round { get; init; }
    public required int Number { get; init; }
    public required bool IsOpponent { get; init; }
    public required bool StartsWaiting { get; init; }
    public required string Caption { get; init; }
    public required bool IsCurrent { get; init; }
    public bool IsCurrentResumed => IsCurrent && IsResumed;
    public bool IsFacingLeft => Unit.Facing == BattleSide.Defender;
    public bool IsResumed => Type == BattleUnitTurnType.Resumed;
    public string Badge => Type switch
    {
        BattleUnitTurnType.SecondAttack => "II",
        BattleUnitTurnType.GrantedAttack => "+1",
        _ => string.Empty
    };

    public const int WindowSize = 12;
    public required bool IsForecast { get; init; }
    public required bool StartsRound { get; init; }
    public required bool IsLastKnown { get; init; }
    public string RoundLabel => Tr("Round {0}", Round.Number);
    public string PositionLabel => IsForecast ? $"≈{Number}" : Number.ToString();
    public double WaitPreviewLeft => Number == 1 ? 0 : -78;
    public int FlagWidth => IsForecast ? 54 : 38;

    [ObservableProperty]
    public partial bool IsHovered { get; set; }

    internal static IReadOnlyList<BattleUnitTurn> GetTurns(BattleState state)
    {
        if (state.Outcome is not null)
        {
            return [];
        }

        List<BattleUnitTurn> result = [];
        Add(state.CurrentUnitTurn);
        foreach (BattleUnitTurn turn in state.TurnQueue)
        {
            Add(turn);
        }

        // UnitTurnStarted removes only from TurnQueue. A resumed turn stays
        // in WaitingQueue until UnitTurnEnding, including during its animation.
        bool removeCurrent = state.CurrentUnitTurn.Type == BattleUnitTurnType.Resumed;
        foreach (BattleUnitTurn turn in state.WaitingQueue)
        {
            if (removeCurrent && turn == state.CurrentUnitTurn)
            {
                removeCurrent = false;
                continue;
            }

            Add(turn);
        }

        return result;

        void Add(BattleUnitTurn turn)
        {
            if (state.TryGetUnit(turn.UnitId) is { IsAlive: true } unit &&
                !unit.HasStatusEffect<BattleRetreatedStatusEffect>())
            {
                result.Add(turn);
            }
        }
    }

    internal readonly record struct Entry(BattleUnitTurn Turn, BattleRound Round, bool Forecast);

    // Keep all confirmed attacks. Fill vacancies from public initiative only.
    // No RNG, speculative commands, predicted damage, or future extra attacks.
    internal static IReadOnlyList<Entry> GetWindow(
        BattleState state,
        IEnumerable<BattleUnitId> visibleIds,
        Func<BattleUnitId, int> initiative)
    {
        HashSet<BattleUnitId> active = [.. visibleIds.Where(id =>
            state.TryGetUnit(id) is { IsAlive: true } unit && !unit.HasStatusEffect<BattleRetreatedStatusEffect>())];
        List<Entry> result = [.. GetTurns(state).Where(t => active.Contains(t.UnitId))
            .Select(t => new Entry(t, state.CurrentRound, false))];

        if (result.Count == 0 || result.Count >= WindowSize || state.CurrentRound.Type == BattleRoundType.Recovery ||
            !active.Any(id => state.GetUnit(id).Side == BattleSide.Attacker) ||
            !active.Any(id => state.GetUnit(id).Side == BattleSide.Defender))
        {
            return result;
        }

        // Match the engine's tie break. Repeat the visible formation as an estimate
        // in small battles. RoundStarted always supersedes the estimate.
        BattleUnitId[] forecast = [.. active.OrderByDescending(initiative).ThenBy(id => id.Value)];
        int first = state.RoundNumber + (state.CurrentRound.Type == BattleRoundType.Opening ? 0 : 1);
        for (int i = 0; result.Count < WindowSize; i++)
        {
            BattleUnitTurn turn = new(forecast[i % forecast.Length], BattleUnitTurnType.Normal);
            result.Add(new Entry(turn, BattleRound.Normal(first + i / forecast.Length), true));
        }

        return result;
    }

    public static IReadOnlyList<BattleTurnViewModel> Create(
        BattleState state,
        IEnumerable<BattleGridUnitViewModel> grid,
        BattleViewerSide viewer,
        Func<BattleUnitId, string> formatName,
        IUnitStatsProvider stats)
    {
        Dictionary<BattleUnitId, BattleGridUnitViewModel> visible = grid
            .Where(unit => unit.Presence == Presence.Alive)
            .ToDictionary(unit => unit.UnitId);
        List<BattleTurnViewModel> entries = [];
        BattleSide primary = viewer == BattleViewerSide.Defender ? BattleSide.Defender : BattleSide.Attacker;
        IReadOnlyList<Entry> window = GetWindow(state, visible.Keys, id => stats.GetBattleUnitInitiative(state, id, 0));

        for (int i = 0; i < window.Count; i++)
        {
            (BattleUnitTurn turn, BattleRound round, bool forecast) = window[i];
            BattleGridUnitViewModel unit = visible[turn.UnitId];
            string name = formatName(turn.UnitId);
            string caption = turn.Type switch
            {
                BattleUnitTurnType.GrantedAttack => $"{name} · {Tr("Extra attack")}",
                BattleUnitTurnType.SecondAttack => $"{name} · {Tr("Attack")} II",
                BattleUnitTurnType.Resumed => $"{name} · {Tr("Waiting")}",
                BattleUnitTurnType.Doppelganger => $"{name} · {Tr("Doppelganger")}",
                _ => name
            };

            caption += $" · {unit.Hitpoints}/{unit.MaxHitpoints}";
            if (unit.Statuses.Count > 0)
            {
                caption += " · " + string.Join(", ", unit.Statuses.Select(status => status.Name));
            }

            if (forecast)
            {
                caption += $"\n≈ {Tr("Round {0}", round.Number)} · {Tr("Forecast by initiative")}";
            }

            entries.Add(new BattleTurnViewModel
            {
                Unit = unit,
                Type = turn.Type,
                Round = round,
                Number = i + 1,
                IsCurrent = i == 0 && turn == state.CurrentUnitTurn,
                IsForecast = forecast,
                StartsRound = forecast && (i == 0 || window[i - 1].Round != round),
                IsLastKnown = !forecast && (i == window.Count - 1 || window[i + 1].Forecast),
                StartsWaiting = turn.Type == BattleUnitTurnType.Resumed && i > 0 && !entries[^1].IsResumed,
                IsOpponent = unit.Tile.Side != primary,
                Caption = caption
            });
        }

        return entries;
    }
}
