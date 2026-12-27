namespace Gallean.Engine.Tests;

public sealed class BattleEngineDamageRatioTests
{
    [Test]
    public void AdditionalTargetsTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 100) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                initiative: 50,
                damage: 100,
                accuracy: 100,
                reach: new UnitAttackReach(false, UnitAttackRange.Any, new UnitAttackArea.Pattern([new UnitAttackAreaOffset(0, 1), new UnitAttackAreaOffset(0, 2)], false), 3, null, null)) with
            {
                DamageRatio = new UnitAttackDamageRatio.Additional(50)
            }
        };
        UnitDefinition selectedDefinition = TestHelpers.SimpleUnitDefinition("selected", maxHitpoints: 200, initiative: 40, damage: 5);
        UnitDefinition centerDefinition = TestHelpers.SimpleUnitDefinition("center", maxHitpoints: 200, initiative: 30, damage: 5);
        UnitDefinition topDefinition = TestHelpers.SimpleUnitDefinition("top", maxHitpoints: 200, initiative: 20, damage: 5);
        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit selected = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, selectedDefinition.Id, BattleSide.Defender, hitpoints: 200);
        BattleUnit center = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, centerDefinition.Id, BattleSide.Defender, hitpoints: 200);
        BattleUnit top = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, topDefinition.Id, BattleSide.Defender, hitpoints: 200);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(selectedDefinition)
            .WithDefinition(centerDefinition)
            .WithDefinition(topDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(selected, GridPosition.FrontBottom)
            .WithDefender(center, GridPosition.FrontCenter)
            .WithDefender(top, GridPosition.FrontTop)
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0
            })
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(selected.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(selected.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, selected.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, selected.Id, attackerDefinition.Attack.Id, 100, 0),
            new BattleUnitAttackedEvent(attacker.Id, center.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, center.Id, attackerDefinition.Attack.Id, 50, 0),
            new BattleUnitAttackedEvent(attacker.Id, top.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, top.Id, attackerDefinition.Attack.Id, 50, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(selected.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(selected with { Hitpoints = 100 }, GridPosition.FrontBottom, false)
                .Place(center with { Hitpoints = 150 }, GridPosition.FrontCenter, false)
                .Place(top with { Hitpoints = 150 }, GridPosition.FrontTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(selected.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(center.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(top.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void RepeatTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 100) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                initiative: 50,
                damage: 100,
                accuracy: 100,
                reach: new UnitAttackReach(false, UnitAttackRange.Any, new UnitAttackArea.Pattern([new UnitAttackAreaOffset(0, 1), new UnitAttackAreaOffset(0, 2)], false), 3, null, null)) with
            {
                DamageRatio = new UnitAttackDamageRatio.Repeat(50)
            }
        };
        UnitDefinition selectedDefinition = TestHelpers.SimpleUnitDefinition("selected", maxHitpoints: 200, initiative: 40, damage: 5);
        UnitDefinition centerDefinition = TestHelpers.SimpleUnitDefinition("center", maxHitpoints: 200, initiative: 30, damage: 5);
        UnitDefinition topDefinition = TestHelpers.SimpleUnitDefinition("top", maxHitpoints: 200, initiative: 20, damage: 5);
        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit selected = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, selectedDefinition.Id, BattleSide.Defender, hitpoints: 200);
        BattleUnit center = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, centerDefinition.Id, BattleSide.Defender, hitpoints: 200);
        BattleUnit top = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, topDefinition.Id, BattleSide.Defender, hitpoints: 200);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(selectedDefinition)
            .WithDefinition(centerDefinition)
            .WithDefinition(topDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(selected, GridPosition.FrontBottom)
            .WithDefender(center, GridPosition.FrontCenter)
            .WithDefender(top, GridPosition.FrontTop)
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0
            })
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(selected.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(selected.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, selected.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, selected.Id, attackerDefinition.Attack.Id, 100, 0),
            new BattleUnitAttackedEvent(attacker.Id, center.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, center.Id, attackerDefinition.Attack.Id, 50, 0),
            new BattleUnitAttackedEvent(attacker.Id, top.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, top.Id, attackerDefinition.Attack.Id, 25, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(selected.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(selected with { Hitpoints = 100 }, GridPosition.FrontBottom, false)
                .Place(center with { Hitpoints = 150 }, GridPosition.FrontCenter, false)
                .Place(top with { Hitpoints = 175 }, GridPosition.FrontTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(selected.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(center.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(top.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void AllAreaTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 100) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("attacker"), initiative: 50, damage: 100, accuracy: 100, reach: UnitAttackReach.All) with
            {
                DamageRatio = new UnitAttackDamageRatio.Additional(25)
            }
        };
        UnitDefinition firstDefinition = TestHelpers.SimpleUnitDefinition("first", maxHitpoints: 200, initiative: 40, damage: 5);
        UnitDefinition secondDefinition = TestHelpers.SimpleUnitDefinition("second", maxHitpoints: 200, initiative: 30, damage: 5);
        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit first = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, firstDefinition.Id, BattleSide.Defender, hitpoints: 200);
        BattleUnit second = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, secondDefinition.Id, BattleSide.Defender, hitpoints: 200);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(firstDefinition)
            .WithDefinition(secondDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(first, GridPosition.FrontBottom)
            .WithDefender(second, GridPosition.FrontCenter)
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0
            })
            .WithRandom(new TestSequenceRandomProvider(0, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(first.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(first.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, second.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, second.Id, attackerDefinition.Attack.Id, 100, 0),
            new BattleUnitAttackedEvent(attacker.Id, first.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, first.Id, attackerDefinition.Attack.Id, 25, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(first.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(first with { Hitpoints = 175 }, GridPosition.FrontBottom, false)
                .Place(second with { Hitpoints = 100 }, GridPosition.FrontCenter, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(first.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(second.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void CriticalHitTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 30) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                initiative: 50,
                damage: 30,
                accuracy: 100,
                reach: new UnitAttackReach(false, UnitAttackRange.Any, new UnitAttackArea.Pattern([new UnitAttackAreaOffset(1, 0)], false), 2, null, null)) with
            {
                HasCriticalHit = true,
                DamageRatio = new UnitAttackDamageRatio.Additional(25)
            }
        };
        UnitDefinition frontDefinition = TestHelpers.SimpleUnitDefinition("front", maxHitpoints: 200, initiative: 40, damage: 5);
        UnitDefinition backDefinition = TestHelpers.SimpleUnitDefinition("back", maxHitpoints: 200, initiative: 30, damage: 5);
        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit front = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, frontDefinition.Id, BattleSide.Defender, hitpoints: 200);
        BattleUnit back = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, backDefinition.Id, BattleSide.Defender, hitpoints: 200);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(frontDefinition)
            .WithDefinition(backDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(front, GridPosition.FrontBottom)
            .WithDefender(back, GridPosition.BackBottom)
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0
            })
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(front.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(front.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, front.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, front.Id, attackerDefinition.Attack.Id, 31, 1),
            new BattleUnitAttackedEvent(attacker.Id, back.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, back.Id, attackerDefinition.Attack.Id, 9, 1),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(front.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(front with { Hitpoints = 169 }, GridPosition.FrontBottom, false)
                .Place(back with { Hitpoints = 191 }, GridPosition.BackBottom, false)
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
    public void DrainTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 40) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                initiative: 50,
                damage: 40,
                accuracy: 100,
                reach: new UnitAttackReach(false, UnitAttackRange.Any, new UnitAttackArea.Pattern([new UnitAttackAreaOffset(1, 0)], false), 2, null, null)) with
            {
                Type = UnitAttackType.DrainLife,
                DamageRatio = new UnitAttackDamageRatio.Additional(50)
            }
        };
        UnitDefinition frontDefinition = TestHelpers.SimpleUnitDefinition("front", maxHitpoints: 200, initiative: 40, damage: 5);
        UnitDefinition backDefinition = TestHelpers.SimpleUnitDefinition("back", maxHitpoints: 200, initiative: 30, damage: 5);
        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 50);
        BattleUnit front = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, frontDefinition.Id, BattleSide.Defender, hitpoints: 200);
        BattleUnit back = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, backDefinition.Id, BattleSide.Defender, hitpoints: 200);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(frontDefinition)
            .WithDefinition(backDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(front, GridPosition.FrontBottom)
            .WithDefender(back, GridPosition.BackBottom)
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0
            })
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(front.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(front.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, front.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, front.Id, attackerDefinition.Attack.Id, 40, 0),
            new BattleUnitHealedEvent(attacker.Id, 70),
            new BattleUnitAttackedEvent(attacker.Id, back.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, back.Id, attackerDefinition.Attack.Id, 20, 0),
            new BattleUnitHealedEvent(attacker.Id, 80),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(front.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker with { Hitpoints = 80 }, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(front with { Hitpoints = 160 }, GridPosition.FrontBottom, false)
                .Place(back with { Hitpoints = 180 }, GridPosition.BackBottom, false)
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
    public void SecondaryAttackTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 100) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                initiative: 50,
                damage: 100,
                accuracy: 100,
                reach: new UnitAttackReach(false, UnitAttackRange.Any, new UnitAttackArea.Pattern([new UnitAttackAreaOffset(1, 0)], false), 2, null, null)),
            SecondaryAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("attacker-secondary"), initiative: 50, damage: 20, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                DamageRatio = new UnitAttackDamageRatio.Additional(50)
            }
        };
        UnitDefinition frontDefinition = TestHelpers.SimpleUnitDefinition("front", maxHitpoints: 200, initiative: 40, damage: 5);
        UnitDefinition backDefinition = TestHelpers.SimpleUnitDefinition("back", maxHitpoints: 200, initiative: 30, damage: 5);
        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit front = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, frontDefinition.Id, BattleSide.Defender, hitpoints: 200);
        BattleUnit back = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, backDefinition.Id, BattleSide.Defender, hitpoints: 200);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(frontDefinition)
            .WithDefinition(backDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(front, GridPosition.FrontBottom)
            .WithDefender(back, GridPosition.BackBottom)
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0
            })
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(front.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(front.Id), [attackerDefinition.Attack.Id, new UnitAttackDefinitionId("attacker-secondary")]),
            new BattleUnitAttackedEvent(attacker.Id, front.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, front.Id, attackerDefinition.Attack.Id, 100, 0),
            new BattleUnitAttackedEvent(attacker.Id, back.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, back.Id, attackerDefinition.Attack.Id, 100, 0),
            new BattleUnitAttackedEvent(attacker.Id, front.Id, new UnitAttackDefinitionId("attacker-secondary")),
            new BattleUnitAttackHitEvent(attacker.Id, front.Id, new UnitAttackDefinitionId("attacker-secondary"), 20, 0),
            new BattleUnitAttackedEvent(attacker.Id, back.Id, new UnitAttackDefinitionId("attacker-secondary")),
            new BattleUnitAttackHitEvent(attacker.Id, back.Id, new UnitAttackDefinitionId("attacker-secondary"), 10, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(front.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(front with { Hitpoints = 80 }, GridPosition.FrontBottom, false)
                .Place(back with { Hitpoints = 90 }, GridPosition.BackBottom, false)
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
    public void SplitTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 100) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                initiative: 50,
                damage: 100,
                accuracy: 100,
                reach: new UnitAttackReach(false, UnitAttackRange.Any, new UnitAttackArea.Pattern([new UnitAttackAreaOffset(0, 1), new UnitAttackAreaOffset(0, 2)], false), 3, null, null)) with
            {
                DamageRatio = new UnitAttackDamageRatio.Split()
            }
        };
        UnitDefinition selectedDefinition = TestHelpers.SimpleUnitDefinition("selected", maxHitpoints: 200, initiative: 40, damage: 5);
        UnitDefinition centerDefinition = TestHelpers.SimpleUnitDefinition("center", maxHitpoints: 200, initiative: 30, damage: 5);
        UnitDefinition topDefinition = TestHelpers.SimpleUnitDefinition("top", maxHitpoints: 200, initiative: 20, damage: 5);
        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit selected = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, selectedDefinition.Id, BattleSide.Defender, hitpoints: 200);
        BattleUnit center = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, centerDefinition.Id, BattleSide.Defender, hitpoints: 200);
        BattleUnit top = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, topDefinition.Id, BattleSide.Defender, hitpoints: 200);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(selectedDefinition)
            .WithDefinition(centerDefinition)
            .WithDefinition(topDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(selected, GridPosition.FrontBottom)
            .WithDefender(center, GridPosition.FrontCenter)
            .WithDefender(top, GridPosition.FrontTop)
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0
            })
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(selected.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(selected.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, selected.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, selected.Id, attackerDefinition.Attack.Id, 33, 0),
            new BattleUnitAttackedEvent(attacker.Id, center.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, center.Id, attackerDefinition.Attack.Id, 33, 0),
            new BattleUnitAttackedEvent(attacker.Id, top.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, top.Id, attackerDefinition.Attack.Id, 33, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(selected.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(selected with { Hitpoints = 167 }, GridPosition.FrontBottom, false)
                .Place(center with { Hitpoints = 167 }, GridPosition.FrontCenter, false)
                .Place(top with { Hitpoints = 167 }, GridPosition.FrontTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(selected.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(center.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(top.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void SplitMultiplierTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 100) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                initiative: 50,
                damage: 100,
                accuracy: 100,
                reach: new UnitAttackReach(false, UnitAttackRange.Any, new UnitAttackArea.Pattern([new UnitAttackAreaOffset(0, 1), new UnitAttackAreaOffset(0, 2)], false), 3, null, null)) with
            {
                DamageRatio = new UnitAttackDamageRatio.Split()
            }
        };
        UnitDefinition selectedDefinition = TestHelpers.SimpleUnitDefinition("selected", maxHitpoints: 200, initiative: 40, damage: 5);
        UnitDefinition centerDefinition = TestHelpers.SimpleUnitDefinition("center", maxHitpoints: 200, initiative: 30, damage: 5);
        UnitDefinition topDefinition = TestHelpers.SimpleUnitDefinition("top", maxHitpoints: 200, initiative: 20, damage: 5);
        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit selected = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, selectedDefinition.Id, BattleSide.Defender, hitpoints: 200);
        BattleUnit center = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, centerDefinition.Id, BattleSide.Defender, hitpoints: 200);
        BattleUnit top = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, topDefinition.Id, BattleSide.Defender, hitpoints: 200);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(selectedDefinition)
            .WithDefinition(centerDefinition)
            .WithDefinition(topDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(selected, GridPosition.FrontBottom)
            .WithDefender(center, GridPosition.FrontCenter)
            .WithDefender(top, GridPosition.FrontTop)
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                SplitDamageMultiplier = 2,
                BattleDamageVariance = 0
            })
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(selected.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(selected.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, selected.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, selected.Id, attackerDefinition.Attack.Id, 67, 0),
            new BattleUnitAttackedEvent(attacker.Id, center.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, center.Id, attackerDefinition.Attack.Id, 67, 0),
            new BattleUnitAttackedEvent(attacker.Id, top.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, top.Id, attackerDefinition.Attack.Id, 67, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(selected.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(selected with { Hitpoints = 133 }, GridPosition.FrontBottom, false)
                .Place(center with { Hitpoints = 133 }, GridPosition.FrontCenter, false)
                .Place(top with { Hitpoints = 133 }, GridPosition.FrontTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(selected.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(center.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(top.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void ModifierTest()
    {
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("sweep") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                AttackReach = new UnitAttackReach(false, UnitAttackRange.Any, new UnitAttackArea.Pattern([new UnitAttackAreaOffset(0, 1), new UnitAttackAreaOffset(0, 2)], false), 3, null, null),
                AttackDamageRatioPercent = 50
            }
        };
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 100) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("attacker"), initiative: 50, damage: 100, accuracy: 100, reach: UnitAttackReach.Adjacent)
        };
        UnitDefinition selectedDefinition = TestHelpers.SimpleUnitDefinition("selected", maxHitpoints: 200, initiative: 40, damage: 5);
        UnitDefinition centerDefinition = TestHelpers.SimpleUnitDefinition("center", maxHitpoints: 200, initiative: 30, damage: 5);
        UnitDefinition topDefinition = TestHelpers.SimpleUnitDefinition("top", maxHitpoints: 200, initiative: 20, damage: 5);
        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100) with
        {
            Modifiers = [UnitModifier.Permanent(modifier.Id)]
        };
        BattleUnit selected = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, selectedDefinition.Id, BattleSide.Defender, hitpoints: 200);
        BattleUnit center = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, centerDefinition.Id, BattleSide.Defender, hitpoints: 200);
        BattleUnit top = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, topDefinition.Id, BattleSide.Defender, hitpoints: 200);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(selectedDefinition)
            .WithDefinition(centerDefinition)
            .WithDefinition(topDefinition)
            .WithDefinition(modifier)
            .WithAttacker(attacker, GridPosition.BackBottom)
            .WithDefender(selected, GridPosition.FrontBottom)
            .WithDefender(center, GridPosition.FrontCenter)
            .WithDefender(top, GridPosition.FrontTop)
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0
            })
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(selected.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(selected.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, selected.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, selected.Id, attackerDefinition.Attack.Id, 100, 0),
            new BattleUnitAttackedEvent(attacker.Id, center.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, center.Id, attackerDefinition.Attack.Id, 50, 0),
            new BattleUnitAttackedEvent(attacker.Id, top.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, top.Id, attackerDefinition.Attack.Id, 50, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(selected.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.BackBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(selected with { Hitpoints = 100 }, GridPosition.FrontBottom, false)
                .Place(center with { Hitpoints = 150 }, GridPosition.FrontCenter, false)
                .Place(top with { Hitpoints = 150 }, GridPosition.FrontTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(selected.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(center.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(top.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void ModifierBonusTest()
    {
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("sweep") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                AttackDamageRatioBonus = 25
            }
        };
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 100) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                initiative: 50,
                damage: 100,
                accuracy: 100,
                reach: new UnitAttackReach(false, UnitAttackRange.Any, new UnitAttackArea.Pattern([new UnitAttackAreaOffset(0, 1), new UnitAttackAreaOffset(0, 2)], false), 3, null, null)) with
            {
                DamageRatio = new UnitAttackDamageRatio.Additional(50)
            }
        };
        UnitDefinition selectedDefinition = TestHelpers.SimpleUnitDefinition("selected", maxHitpoints: 200, initiative: 40, damage: 5);
        UnitDefinition centerDefinition = TestHelpers.SimpleUnitDefinition("center", maxHitpoints: 200, initiative: 30, damage: 5);
        UnitDefinition topDefinition = TestHelpers.SimpleUnitDefinition("top", maxHitpoints: 200, initiative: 20, damage: 5);
        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100) with
        {
            Modifiers = [UnitModifier.Permanent(modifier.Id)]
        };
        BattleUnit selected = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, selectedDefinition.Id, BattleSide.Defender, hitpoints: 200);
        BattleUnit center = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, centerDefinition.Id, BattleSide.Defender, hitpoints: 200);
        BattleUnit top = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, topDefinition.Id, BattleSide.Defender, hitpoints: 200);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(selectedDefinition)
            .WithDefinition(centerDefinition)
            .WithDefinition(topDefinition)
            .WithDefinition(modifier)
            .WithAttacker(attacker, GridPosition.BackBottom)
            .WithDefender(selected, GridPosition.FrontBottom)
            .WithDefender(center, GridPosition.FrontCenter)
            .WithDefender(top, GridPosition.FrontTop)
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0
            })
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(selected.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(selected.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, selected.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, selected.Id, attackerDefinition.Attack.Id, 100, 0),
            new BattleUnitAttackedEvent(attacker.Id, center.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, center.Id, attackerDefinition.Attack.Id, 75, 0),
            new BattleUnitAttackedEvent(attacker.Id, top.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, top.Id, attackerDefinition.Attack.Id, 75, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(selected.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.BackBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(selected with { Hitpoints = 100 }, GridPosition.FrontBottom, false)
                .Place(center with { Hitpoints = 125 }, GridPosition.FrontCenter, false)
                .Place(top with { Hitpoints = 125 }, GridPosition.FrontTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(selected.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(center.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(top.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void ModifierRepeatTest()
    {
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("sweep") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                RepeatAttackDamageRatio = true
            }
        };
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 100) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                initiative: 50,
                damage: 100,
                accuracy: 100,
                reach: new UnitAttackReach(false, UnitAttackRange.Any, new UnitAttackArea.Pattern([new UnitAttackAreaOffset(0, 1), new UnitAttackAreaOffset(0, 2)], false), 3, null, null)) with
            {
                DamageRatio = new UnitAttackDamageRatio.Additional(50)
            }
        };
        UnitDefinition selectedDefinition = TestHelpers.SimpleUnitDefinition("selected", maxHitpoints: 200, initiative: 40, damage: 5);
        UnitDefinition centerDefinition = TestHelpers.SimpleUnitDefinition("center", maxHitpoints: 200, initiative: 30, damage: 5);
        UnitDefinition topDefinition = TestHelpers.SimpleUnitDefinition("top", maxHitpoints: 200, initiative: 20, damage: 5);
        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100) with
        {
            Modifiers = [UnitModifier.Permanent(modifier.Id)]
        };
        BattleUnit selected = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, selectedDefinition.Id, BattleSide.Defender, hitpoints: 200);
        BattleUnit center = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, centerDefinition.Id, BattleSide.Defender, hitpoints: 200);
        BattleUnit top = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, topDefinition.Id, BattleSide.Defender, hitpoints: 200);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(selectedDefinition)
            .WithDefinition(centerDefinition)
            .WithDefinition(topDefinition)
            .WithDefinition(modifier)
            .WithAttacker(attacker, GridPosition.BackBottom)
            .WithDefender(selected, GridPosition.FrontBottom)
            .WithDefender(center, GridPosition.FrontCenter)
            .WithDefender(top, GridPosition.FrontTop)
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0
            })
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(selected.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(selected.Id), [attackerDefinition.Attack.Id]),
            new BattleUnitAttackedEvent(attacker.Id, selected.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, selected.Id, attackerDefinition.Attack.Id, 100, 0),
            new BattleUnitAttackedEvent(attacker.Id, center.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, center.Id, attackerDefinition.Attack.Id, 50, 0),
            new BattleUnitAttackedEvent(attacker.Id, top.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, top.Id, attackerDefinition.Attack.Id, 25, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(selected.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.BackBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(selected with { Hitpoints = 100 }, GridPosition.FrontBottom, false)
                .Place(center with { Hitpoints = 150 }, GridPosition.FrontCenter, false)
                .Place(top with { Hitpoints = 175 }, GridPosition.FrontTop, false)
                .Build(),
            CurrentUnitTurn: new BattleUnitTurn(selected.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(center.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(top.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void SecondaryAttackModifierTest()
    {
        UnitModifierDefinition modifier = TestHelpers.SimpleModifier("glancing") with
        {
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [],
                    TestHelpers.SimpleModifierEffects() with { AttackDamageRatioPercent = 50 },
                    IsSecondaryAttack: true,
                    IsWoundScaled: false)
            ]
        };
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 50, damage: 100) with
        {
            Attack = TestHelpers.SimpleAttack(
                new UnitAttackDefinitionId("attacker"),
                initiative: 50,
                damage: 100,
                accuracy: 100,
                reach: new UnitAttackReach(false, UnitAttackRange.Any, new UnitAttackArea.Pattern([new UnitAttackAreaOffset(1, 0)], false), 2, null, null)),
            SecondaryAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("attacker-secondary"), initiative: 50, damage: 20, accuracy: 100, reach: UnitAttackReach.Any)
        };
        UnitDefinition frontDefinition = TestHelpers.SimpleUnitDefinition("front", maxHitpoints: 200, initiative: 40, damage: 5);
        UnitDefinition backDefinition = TestHelpers.SimpleUnitDefinition("back", maxHitpoints: 200, initiative: 30, damage: 5);
        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100) with
        {
            Modifiers = [UnitModifier.Permanent(modifier.Id)]
        };
        BattleUnit front = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, frontDefinition.Id, BattleSide.Defender, hitpoints: 200);
        BattleUnit back = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, backDefinition.Id, BattleSide.Defender, hitpoints: 200);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(frontDefinition)
            .WithDefinition(backDefinition)
            .WithDefinition(modifier)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(front, GridPosition.FrontBottom)
            .WithDefender(back, GridPosition.BackBottom)
            .WithGlobals(new GlobalVariables
            {
                BattleInitiativeVariance = 0,
                BattleDamageVariance = 0
            })
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1, 1, 1, 1, 1, 1))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(front.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(front.Id), [attackerDefinition.Attack.Id, new UnitAttackDefinitionId("attacker-secondary")]),
            new BattleUnitAttackedEvent(attacker.Id, front.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, front.Id, attackerDefinition.Attack.Id, 100, 0),
            new BattleUnitAttackedEvent(attacker.Id, back.Id, attackerDefinition.Attack.Id),
            new BattleUnitAttackHitEvent(attacker.Id, back.Id, attackerDefinition.Attack.Id, 100, 0),
            new BattleUnitAttackedEvent(attacker.Id, front.Id, new UnitAttackDefinitionId("attacker-secondary")),
            new BattleUnitAttackHitEvent(attacker.Id, front.Id, new UnitAttackDefinitionId("attacker-secondary"), 20, 0),
            new BattleUnitAttackedEvent(attacker.Id, back.Id, new UnitAttackDefinitionId("attacker-secondary")),
            new BattleUnitAttackHitEvent(attacker.Id, back.Id, new UnitAttackDefinitionId("attacker-secondary"), 10, 0),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(front.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(attacker, GridPosition.FrontBottom, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(front with { Hitpoints = 80 }, GridPosition.FrontBottom, false)
                .Place(back with { Hitpoints = 90 }, GridPosition.BackBottom, false)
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
