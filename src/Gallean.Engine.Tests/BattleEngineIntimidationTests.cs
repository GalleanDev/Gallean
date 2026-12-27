namespace Gallean.Engine.Tests;

public sealed class BattleEngineIntimidationTests
{
    [Test]
    public void LargeOppositeTest()
    {
        UnitModifierDefinition intimidation = TestHelpers.SimpleModifier("intimidation") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { CanBeIntimidated = true }
        };
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 50, damage: 4) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("attacker"), 50, 4, accuracy: 100, reach: UnitAttackReach.Any)
        };
        UnitDefinition largeDefinition = TestHelpers.SimpleUnitDefinition("large", maxHitpoints: 20, initiative: 40, damage: 5) with
        {
            IsLarge = true
        };
        UnitDefinition smallDefinition = TestHelpers.SimpleUnitDefinition("small", maxHitpoints: 10, initiative: 30, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30) with
        {
            Modifiers = [UnitModifier.Permanent(intimidation.Id)]
        };
        BattleUnit large = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, largeDefinition.Id, BattleSide.Defender, hitpoints: 20);
        BattleUnit small = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, smallDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(largeDefinition)
            .WithDefinition(smallDefinition)
            .WithDefinition(intimidation)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(large, GridPosition.FrontBottom)
            .WithDefender(small, GridPosition.FrontCenter)
            .Build();

        engine.CheckCommandError(
            new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(large.Id)),
            BattleCommandError.TargetNotReachable);
        engine.CheckCommandError(
            new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(small.Id)),
            BattleCommandError.TargetNotReachable);
    }

    [Test]
    public void LargeAgainstLargeTest()
    {
        UnitModifierDefinition intimidation = TestHelpers.SimpleModifier("intimidation") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { CanBeIntimidated = true }
        };
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 50, damage: 4) with
        {
            IsLarge = true,
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("attacker"), 50, 4, accuracy: 100, reach: UnitAttackReach.Any)
        };
        UnitDefinition largeDefinition = TestHelpers.SimpleUnitDefinition("large", maxHitpoints: 20, initiative: 40, damage: 5) with
        {
            IsLarge = true
        };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30) with
        {
            Modifiers = [UnitModifier.Permanent(intimidation.Id)]
        };
        BattleUnit large = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, largeDefinition.Id, BattleSide.Defender, hitpoints: 20) with
        {
            Modifiers = [UnitModifier.Permanent(intimidation.Id)]
        };

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(largeDefinition)
            .WithDefinition(intimidation)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(large, GridPosition.FrontBottom)
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0
            })
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(large.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(large.Id), [new UnitAttackDefinitionId("attacker")]),
            new BattleUnitAttackedEvent(attacker.Id, large.Id, new UnitAttackDefinitionId("attacker")),
            new BattleUnitAttackHitEvent(attacker.Id, large.Id, new UnitAttackDefinitionId("attacker"), 4, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(large.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, true)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(large with { Hitpoints = 16 }, GridPosition.FrontBottom, true)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(large.Id, BattleUnitTurnType.Normal),
            TurnQueue: [],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }
}
