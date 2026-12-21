using Gallean.Engine.Tests;

namespace Gallean.Client.Tests;

public sealed class BattleTurnViewModelTests
{
    private static readonly BattleUnitId First = new(0);
    private static readonly BattleUnitId Second = new(1);

    private static BattleState State(BattleUnitTurnType type = BattleUnitTurnType.Normal)
    {
        BattleUnit a = TestHelpers.SimpleBattleUnit(First, null, new UnitDefinitionId("a"), BattleSide.Attacker, 80);
        BattleUnit b = TestHelpers.SimpleBattleUnit(Second, null, new UnitDefinitionId("b"), BattleSide.Defender, 90);
        return new BattleState(
            new UnitGrid<BattleUnit>.Builder().Place(a, GridPosition.FrontBottom, false).Build(),
            new UnitGrid<BattleUnit>.Builder().Place(b, GridPosition.FrontBottom, false).Build(),
            new BattleUnitTurn(First, type), [], [], [], BattleRound.Normal(2), null,
            BattleModifiers.None, TestHelpers.SimpleBattleInfo());
    }

    [Test]
    public void ResumedTurnAppearsOnlyOnceTest()
    {
        BattleState state = State(BattleUnitTurnType.Resumed);
        BattleUnitTurn second = new(Second, BattleUnitTurnType.Resumed);
        state = state with { WaitingQueue = [state.CurrentUnitTurn, second] };

        Assert.That(BattleTurnViewModel.GetTurns(state), Is.EqualTo(new[] { state.CurrentUnitTurn, second }));
        Assert.That(state.WaitingQueue, Has.Length.EqualTo(2));
    }

    [TestCase(BattleUnitTurnType.GrantedAttack)]
    [TestCase(BattleUnitTurnType.SecondAttack)]
    public void PreserveMultipleActionsTest(BattleUnitTurnType type)
    {
        BattleState state = State(type);
        BattleUnitTurn other = new(Second, BattleUnitTurnType.Normal);
        BattleUnitTurn resumed = new(First, BattleUnitTurnType.Resumed);
        state = state with { TurnQueue = [other], WaitingQueue = [resumed] };
        Assert.That(BattleTurnViewModel.GetTurns(state), Is.EqualTo(new[] { state.CurrentUnitTurn, other, resumed }));
    }

    [Test]
    public void OnlyActiveUnitsTest()
    {
        BattleState state = State() with
        {
            TurnQueue = [new BattleUnitTurn(Second, BattleUnitTurnType.Normal), new BattleUnitTurn(new BattleUnitId(9), BattleUnitTurnType.Normal)]
        };
        BattleUnit unit = state.DefenderGrid[GridPosition.FrontBottom]!;
        Assert.That(BattleTurnViewModel.GetTurns(state), Has.Count.EqualTo(2));
        Assert.That(BattleTurnViewModel.GetTurns(Replace(unit with { Hitpoints = 0 })), Has.Count.EqualTo(1));
        Assert.That(BattleTurnViewModel.GetTurns(Replace(unit with { StatusEffects = [new BattleRetreatedStatusEffect()] })), Has.Count.EqualTo(1));
        Assert.That(BattleTurnViewModel.GetTurns(Replace(unit with { StatusEffects = [new BattleParalyzeStatusEffect(1)] })), Has.Count.EqualTo(2));
        Assert.That(BattleTurnViewModel.GetTurns(Replace(unit with { StatusEffects = [new BattlePetrifyStatusEffect(1)] })), Has.Count.EqualTo(2));
        Assert.That(BattleTurnViewModel.GetTurns(state with { Outcome = new BattleOutcome(BattleSide.Attacker) }), Is.Empty);

        BattleState Replace(BattleUnit value) => state with
        {
            DefenderGrid = new UnitGrid<BattleUnit>.Builder().Place(value, GridPosition.FrontBottom, false).Build()
        };
    }

    [Test]
    public void WaitArcTest()
    {
        const double distance = -1045;
        (double x, double y) = BattleTurnPanel.GetOffset(distance, 0, true);
        Assert.That(x, Is.EqualTo(distance));
        Assert.That(y, Is.Zero);
        for (int i = 1; i <= 30; i++)
        {
            (double next, double height) = BattleTurnPanel.GetOffset(distance, i / 30d, true);
            Assert.That(next, Is.InRange(x, 0d));
            if (i is >= 10 and <= 20)
            {
                Assert.That(height, Is.GreaterThan(122));
            }

            x = next;
            y = height;
        }

        Assert.That(x, Is.Zero);
        Assert.That(y, Is.EqualTo(0).Within(1e-8));
        Assert.That(BattleTurnPanel.GetOffset(0, 0.5, true), Is.EqualTo((0d, 0d)));
        Assert.That(BattleTurnPanel.GetOffset(88, 0.5, false), Is.EqualTo((22d, 0d)));
    }

    [Test]
    public void KeepTwelveActionsFromTheLastTurnOfARoundTest()
    {
        BattleState state = State();
        int reads = 0;
        var entries = BattleTurnViewModel.GetWindow(state, [First, Second], id =>
        {
            reads++;
            return id == Second ? 50 : 25;
        });

        Assert.That(entries, Has.Count.EqualTo(12));
        Assert.That(reads, Is.EqualTo(2));
        Assert.That(entries[0].Forecast, Is.False);
        Assert.That(entries.Skip(1).All(t => t.Forecast), Is.True);
        Assert.That(entries[1].Round, Is.EqualTo(BattleRound.Normal(3)));
        Assert.That(entries[1].Turn.UnitId, Is.EqualTo(Second));
        Assert.That(entries[2].Turn.UnitId, Is.EqualTo(First));
        Assert.That(entries[3].Round, Is.EqualTo(BattleRound.Normal(4)));
        Assert.That(state.TurnQueue, Is.Empty);

        BattleState actual = state with
        {
            CurrentRound = BattleRound.Normal(3),
            TurnQueue = [new BattleUnitTurn(Second, BattleUnitTurnType.Normal)]
        };
        var rerolled = BattleTurnViewModel.GetWindow(actual, [Second, First], _ => 40);
        Assert.That(rerolled[0].Turn.UnitId, Is.EqualTo(First));
        Assert.That(rerolled[1].Forecast, Is.False);
        Assert.That(rerolled[2].Round, Is.EqualTo(BattleRound.Normal(4)));
        Assert.That(rerolled[2].Turn.UnitId, Is.EqualTo(First));
    }

    [Test]
    public void ConfirmedAttacksAndWaitingComeBeforeTheForecastTest()
    {
        BattleState state = State(BattleUnitTurnType.GrantedAttack) with
        {
            TurnQueue = [new BattleUnitTurn(Second, BattleUnitTurnType.Normal)],
            WaitingQueue = [new BattleUnitTurn(First, BattleUnitTurnType.Resumed)]
        };

        var window = BattleTurnViewModel.GetWindow(state, [First, Second], _ => 0);
        Assert.That(window.Take(3).Select(t => t.Turn), Is.EqualTo(BattleTurnViewModel.GetTurns(state)));
        Assert.That(window[2].Forecast, Is.False);
        Assert.That(window[3].Forecast, Is.True);
        var full = state with { TurnQueue = [.. Enumerable.Repeat(state.TurnQueue[0], 11)] };
        Assert.That(BattleTurnViewModel.GetWindow(full, [First, Second], _ => throw new InvalidOperationException()), Has.Count.EqualTo(13));
    }

    [Test]
    public void ForecastRespectsBattlePhasesAndVisibilityTest()
    {
        BattleState state = State(BattleUnitTurnType.Doppelganger) with { CurrentRound = BattleRound.Opening(1) };
        var window = BattleTurnViewModel.GetWindow(state, [First, Second], _ => 1);
        Assert.That(window[1].Round, Is.EqualTo(BattleRound.Normal(1)));
        Assert.That(BattleTurnViewModel.GetWindow(state, [First], _ => 0), Has.Count.EqualTo(1));
        Assert.That(BattleTurnViewModel.GetWindow(state with { CurrentRound = BattleRound.Recovery(2) }, [First, Second], _ => 0), Has.Count.EqualTo(1));
        Assert.That(BattleTurnViewModel.GetWindow(state with { Outcome = new BattleOutcome(BattleSide.Attacker) }, [First, Second], _ => 0), Is.Empty);
        BattleUnit enemy = state.DefenderGrid[GridPosition.FrontBottom]!;
        foreach (BattleUnit gone in new[] { enemy with { Hitpoints = 0 }, enemy with { StatusEffects = [new BattleRetreatedStatusEffect()] } })
        {
            BattleState end = state with
            {
                DefenderGrid = new UnitGrid<BattleUnit>.Builder().Place(gone, GridPosition.FrontBottom, false).Build()
            };
            Assert.That(BattleTurnViewModel.GetWindow(end, [First, Second], _ => 0), Has.Count.EqualTo(1));
        }
    }
}
