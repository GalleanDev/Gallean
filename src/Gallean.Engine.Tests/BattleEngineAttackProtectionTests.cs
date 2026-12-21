namespace Gallean.Engine.Tests;

public sealed class BattleEngineAttackProtectionTests
{
    [Test]
    public void ProtectsTest()
    {
        UnitModifierDefinition cover = TestHelpers.SimpleModifier("cover") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackProtectionPercent = 50 }
        };
        UnitModifierDefinition piercing = TestHelpers.SimpleModifier("piercing") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { IgnoreAttackProtection = true }
        };
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 50, damage: 4) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("attacker"), 50, 4, accuracy: 100, reach: UnitAttackReach.Any)
        };
        UnitDefinition frontDefinition = TestHelpers.SimpleUnitDefinition("front", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition backDefinition = TestHelpers.SimpleUnitDefinition("back", maxHitpoints: 10, initiative: 30, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30) with
        {
            Modifiers = []
        };
        BattleUnit front = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, frontDefinition.Id, BattleSide.Defender, hitpoints: 10) with
        {
            Modifiers = [UnitModifier.Permanent(cover.Id)]
        };
        BattleUnit back = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, backDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(frontDefinition)
            .WithDefinition(backDefinition)
            .WithDefinition(cover)
            .WithDefinition(piercing)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(front, GridPosition.FrontBottom)
            .WithDefender(back, GridPosition.BackBottom)
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0
            })
            .WithRandom(new TestSequenceRandomProvider(49, 1, 1, 1, 1, 1))
            .Build();

        var preview = engine.DispatchCommand(new BattleGetAttackInfoCommand(attacker.Id) { IncludeChances = true }, dryRun: true);
        var chances = preview.Data!.AttackInfos.Single(info => info.Target == new BattleAttackUnitTarget(back.Id)).Chances;
        Assert.That(chances.Single().CoverPercent, Is.EqualTo(50));
        Assert.That(chances.Single().Percent, Is.EqualTo(50m));

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(back.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(back.Id), [new UnitAttackDefinitionId("attacker")]),
            new BattleUnitAttackedEvent(attacker.Id, front.Id, new UnitAttackDefinitionId("attacker")),
            new BattleUnitAttackHitEvent(attacker.Id, front.Id, new UnitAttackDefinitionId("attacker"), 4),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(front.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(front with { Hitpoints = 6 }, GridPosition.FrontBottom, false)
                .Place(back with { Hitpoints = 10 }, GridPosition.BackBottom, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(front.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(back.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void RollFailsTest()
    {
        UnitModifierDefinition cover = TestHelpers.SimpleModifier("cover") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackProtectionPercent = 50 }
        };
        UnitModifierDefinition piercing = TestHelpers.SimpleModifier("piercing") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { IgnoreAttackProtection = true }
        };
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 50, damage: 4) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("attacker"), 50, 4, accuracy: 100, reach: UnitAttackReach.Any)
        };
        UnitDefinition frontDefinition = TestHelpers.SimpleUnitDefinition("front", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition backDefinition = TestHelpers.SimpleUnitDefinition("back", maxHitpoints: 10, initiative: 30, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30) with
        {
            Modifiers = []
        };
        BattleUnit front = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, frontDefinition.Id, BattleSide.Defender, hitpoints: 10) with
        {
            Modifiers = [UnitModifier.Permanent(cover.Id)]
        };
        BattleUnit back = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, backDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(frontDefinition)
            .WithDefinition(backDefinition)
            .WithDefinition(cover)
            .WithDefinition(piercing)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(front, GridPosition.FrontBottom)
            .WithDefender(back, GridPosition.BackBottom)
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0
            })
            .WithRandom(new TestSequenceRandomProvider(50, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(back.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(back.Id), [new UnitAttackDefinitionId("attacker")]),
            new BattleUnitAttackedEvent(attacker.Id, back.Id, new UnitAttackDefinitionId("attacker")),
            new BattleUnitAttackHitEvent(attacker.Id, back.Id, new UnitAttackDefinitionId("attacker"), 4),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(front.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(front with { Hitpoints = 10 }, GridPosition.FrontBottom, false)
                .Place(back with { Hitpoints = 6 }, GridPosition.BackBottom, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(front.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(back.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void IgnoredTest()
    {
        UnitModifierDefinition cover = TestHelpers.SimpleModifier("cover") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackProtectionPercent = 100 }
        };
        UnitModifierDefinition piercing = TestHelpers.SimpleModifier("piercing") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { IgnoreAttackProtection = true }
        };
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 50, damage: 4) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("attacker"), 50, 4, accuracy: 100, reach: UnitAttackReach.Any)
        };
        UnitDefinition frontDefinition = TestHelpers.SimpleUnitDefinition("front", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition backDefinition = TestHelpers.SimpleUnitDefinition("back", maxHitpoints: 10, initiative: 30, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30) with
        {
            Modifiers = [UnitModifier.Permanent(piercing.Id)]
        };
        BattleUnit front = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, frontDefinition.Id, BattleSide.Defender, hitpoints: 10) with
        {
            Modifiers = [UnitModifier.Permanent(cover.Id)]
        };
        BattleUnit back = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, backDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(frontDefinition)
            .WithDefinition(backDefinition)
            .WithDefinition(cover)
            .WithDefinition(piercing)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(front, GridPosition.FrontBottom)
            .WithDefender(back, GridPosition.BackBottom)
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0
            })
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(back.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(back.Id), [new UnitAttackDefinitionId("attacker")]),
            new BattleUnitAttackedEvent(attacker.Id, back.Id, new UnitAttackDefinitionId("attacker")),
            new BattleUnitAttackHitEvent(attacker.Id, back.Id, new UnitAttackDefinitionId("attacker"), 4),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(front.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(front with { Hitpoints = 10 }, GridPosition.FrontBottom, false)
                .Place(back with { Hitpoints = 6 }, GridPosition.BackBottom, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(front.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(back.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void NoProtectionTest()
    {
        UnitModifierDefinition cover = TestHelpers.SimpleModifier("cover") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttackProtectionPercent = 0 }
        };
        UnitModifierDefinition piercing = TestHelpers.SimpleModifier("piercing") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { IgnoreAttackProtection = true }
        };
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 30, initiative: 50, damage: 4) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("attacker"), 50, 4, accuracy: 100, reach: UnitAttackReach.Any)
        };
        UnitDefinition frontDefinition = TestHelpers.SimpleUnitDefinition("front", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition backDefinition = TestHelpers.SimpleUnitDefinition("back", maxHitpoints: 10, initiative: 30, damage: 5);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 30) with
        {
            Modifiers = []
        };
        BattleUnit front = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, frontDefinition.Id, BattleSide.Defender, hitpoints: 10) with
        {
            Modifiers = [UnitModifier.Permanent(cover.Id)]
        };
        BattleUnit back = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, backDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(frontDefinition)
            .WithDefinition(backDefinition)
            .WithDefinition(cover)
            .WithDefinition(piercing)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(front, GridPosition.FrontBottom)
            .WithDefender(back, GridPosition.BackBottom)
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0
            })
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(back.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(back.Id), [new UnitAttackDefinitionId("attacker")]),
            new BattleUnitAttackedEvent(attacker.Id, back.Id, new UnitAttackDefinitionId("attacker")),
            new BattleUnitAttackHitEvent(attacker.Id, back.Id, new UnitAttackDefinitionId("attacker"), 4),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(front.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(front with { Hitpoints = 10 }, GridPosition.FrontBottom, false)
                .Place(back with { Hitpoints = 6 }, GridPosition.BackBottom, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(front.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(back.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }
}
