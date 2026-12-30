using Gallean.Common;
using Gallean.Engine;
using Gallean.Engine.Tests;

namespace Gallean.Client.Tests;

public sealed class BattleStalemateDetectorTests
{
    private static readonly UnitDefinition WarriorDefinition = TestHelpers.SimpleUnitDefinition("warrior", maxHitpoints: 100, initiative: 50, damage: 5);
    private static readonly UnitDefinition ScoutDefinition = TestHelpers.SimpleUnitDefinition("scout", maxHitpoints: 100, initiative: 40, damage: 5);

    [Test]
    public void StalemateAfterRoundsWithoutChangeTest()
    {
        BattleStalemateDetector detector = new();

        for (int round = 1; round <= BattleStalemateDetector.StalemateRounds; round++)
        {
            Assert.That(detector.Observe(State(round, 100, 60)), Is.False, $"round {round}");
        }

        Assert.That(detector.Observe(State(BattleStalemateDetector.StalemateRounds + 1, 100, 60)), Is.True);
    }

    [Test]
    public void OnlyFirstStateOfRoundCountsTest()
    {
        BattleStalemateDetector detector = new();

        for (int round = 1; round <= BattleStalemateDetector.StalemateRounds; round++)
        {
            Assert.That(detector.Observe(State(round, 100, 60)), Is.False);
            Assert.That(detector.Observe(State(round, 90, 60)), Is.False);
            Assert.That(detector.Observe(State(round, 100, 60)), Is.False);
        }

        Assert.That(detector.Observe(State(BattleStalemateDetector.StalemateRounds + 1, 100, 60)), Is.True);
    }

    [Test]
    public void HitpointsChangeRestartsCountTest()
    {
        BattleStalemateDetector detector = new();

        for (int round = 1; round <= 5; round++)
        {
            Assert.That(detector.Observe(State(round, 100, 60)), Is.False);
        }

        int changedRound = 6;
        Assert.That(detector.Observe(State(changedRound, 100, 55)), Is.False);

        for (int round = changedRound + 1; round < changedRound + BattleStalemateDetector.StalemateRounds; round++)
        {
            Assert.That(detector.Observe(State(round, 100, 55)), Is.False, $"round {round}");
        }

        Assert.That(detector.Observe(State(changedRound + BattleStalemateDetector.StalemateRounds, 100, 55)), Is.True);
    }

    [Test]
    public void ResetForgetsRoundsTest()
    {
        BattleStalemateDetector detector = new();

        for (int round = 1; round <= BattleStalemateDetector.StalemateRounds; round++)
        {
            detector.Observe(State(round, 100, 60));
        }

        detector.Reset();

        Assert.That(detector.Observe(State(BattleStalemateDetector.StalemateRounds + 1, 100, 60)), Is.False);
    }

    private static BattleState State(int round, int warriorHitpoints, int scoutHitpoints)
    {
        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(WarriorDefinition)
            .AddUnit(ScoutDefinition)
            .Build();

        BattleUnit warrior = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, WarriorDefinition.Id, BattleSide.Attacker, hitpoints: warriorHitpoints);
        BattleUnit scout = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, ScoutDefinition.Id, BattleSide.Defender, hitpoints: scoutHitpoints);

        BattleState state = new BattleStateBuilder(definitions)
            .Add(warrior)
            .Add(scout)
            .Build(BattleModifiers.None, TestHelpers.SimpleBattleInfo());

        return state with { CurrentRound = BattleRound.Normal(round) };
    }
}
