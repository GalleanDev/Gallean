namespace Gallean.Engine.Tests;

public sealed class BattleEngineUseItemAttacksTwiceTests
{
    [Test]
    public void ItemThenAttackTest()
    {
        UnitDefinition leaderDefinition = TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10) with
        {
            AttacksTwice = true,
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            Leadership = 1
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 100, initiative: 40, damage: 5);
        ItemDefinition potion = new(
            new ItemDefinitionId("potion"),
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            ItemCategory.PotionHeal,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new HealItemEffect(50),
            AnimationUnitId: null);

        BattleUnit leader = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 40);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(potion)
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .WithItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, potion.Id, Charges: null, Used: false))
            .Build();

        engine.CheckCommand(new BattleUseItemCommand(leader.Id, LeaderEquipmentSlot.Battle1, new BattleAttackUnitTarget(leader.Id)), [
            new BattleItemUsedEvent(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, potion.Id, leader.Id, new BattleAttackUnitTarget(leader.Id)),
            new BattleUnitHealedEvent(leader.Id, 90),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(leader.Id, BattleUnitTurnType.SecondAttack))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder().Place(leader with { Hitpoints = 90 }, GridPosition.FrontBottom, false).Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder().Place(defender, GridPosition.FrontBottom, false).Build(),
            CurrentUnitTurn: new BattleUnitTurn(leader.Id, BattleUnitTurnType.SecondAttack),
            TurnQueue: [new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, potion.Id, Charges: null, Used: true)],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));

        engine.CheckCommandError(new BattleWaitCommand(leader.Id), BattleCommandError.ActionNotAvailable);
        engine.CheckCommandError(new BattleRetreatCommand(leader.Id), BattleCommandError.ActionNotAvailable);

        engine.CheckCommand(new BattleAttackCommand(leader.Id, new BattleAttackUnitTarget(defender.Id)), [
            new BattleUnitAttackEvent(leader.Id, new BattleAttackUnitTarget(defender.Id), [new UnitAttackDefinitionId("leader")]),
            new BattleUnitAttackedEvent(leader.Id, defender.Id, new UnitAttackDefinitionId("leader")),
            new BattleUnitAttackHitEvent(leader.Id, defender.Id, new UnitAttackDefinitionId("leader"), 10, 0),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder().Place(leader with { Hitpoints = 90 }, GridPosition.FrontBottom, false).Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder().Place(defender with { Hitpoints = 90 }, GridPosition.FrontBottom, false).Build(),
            CurrentUnitTurn: new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal),
            TurnQueue: [],
            WaitingQueue: [],
            Items: [new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, potion.Id, Charges: null, Used: true)],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void AttackThenItemTest()
    {
        UnitDefinition leaderDefinition = TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10) with
        {
            AttacksTwice = true,
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            LeaderAbilities = LeaderAbility.TalismanUse,
            Leadership = 1
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 100, initiative: 40, damage: 5);
        UnitAttackDefinition fireAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("fire"), initiative: 50, damage: 25, accuracy: 100, reach: UnitAttackReach.Any) with
        {
            Source = UnitAttackSource.Fire
        };
        ItemDefinition talisman = new(
            new ItemDefinitionId("talisman"),
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            ItemCategory.Talisman,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new AttackItemEffect(fireAttack.Id),
            AnimationUnitId: null);

        BattleUnit leader = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(fireAttack)
            .WithDefinition(talisman)
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .WithItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, talisman.Id, Charges: 5, Used: false))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(leader.Id, new BattleAttackUnitTarget(defender.Id)), [
            new BattleUnitAttackEvent(leader.Id, new BattleAttackUnitTarget(defender.Id), [new UnitAttackDefinitionId("leader")]),
            new BattleUnitAttackedEvent(leader.Id, defender.Id, new UnitAttackDefinitionId("leader")),
            new BattleUnitAttackHitEvent(leader.Id, defender.Id, new UnitAttackDefinitionId("leader"), 10, 0),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(leader.Id, BattleUnitTurnType.SecondAttack))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder().Place(leader, GridPosition.FrontBottom, false).Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder().Place(defender with { Hitpoints = 90 }, GridPosition.FrontBottom, false).Build(),
            CurrentUnitTurn: new BattleUnitTurn(leader.Id, BattleUnitTurnType.SecondAttack),
            TurnQueue: [new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, talisman.Id, Charges: 5, Used: false)],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));

        engine.CheckCommand(new BattleUseItemCommand(leader.Id, LeaderEquipmentSlot.Battle1, new BattleAttackUnitTarget(defender.Id)), [
            new BattleItemUsedEvent(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, talisman.Id, leader.Id, new BattleAttackUnitTarget(defender.Id)),
            new BattleUnitAttackedEvent(leader.Id, defender.Id, new UnitAttackDefinitionId("fire")),
            new BattleUnitAttackHitEvent(leader.Id, defender.Id, new UnitAttackDefinitionId("fire"), 25, 0),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder().Place(leader, GridPosition.FrontBottom, false).Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder().Place(defender with { Hitpoints = 65 }, GridPosition.FrontBottom, false).Build(),
            CurrentUnitTurn: new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal),
            TurnQueue: [],
            WaitingQueue: [],
            Items: [new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, talisman.Id, Charges: 5, Used: true)],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void ItemEndsBattleTest()
    {
        UnitDefinition leaderDefinition = TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10) with
        {
            AttacksTwice = true,
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            LeaderAbilities = LeaderAbility.TalismanUse,
            Leadership = 1
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 100, initiative: 40, damage: 5);
        UnitAttackDefinition fireAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("fire"), initiative: 50, damage: 25, accuracy: 100, reach: UnitAttackReach.Any) with
        {
            Source = UnitAttackSource.Fire
        };
        ItemDefinition talisman = new(
            new ItemDefinitionId("talisman"),
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            ItemCategory.Talisman,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new AttackItemEffect(fireAttack.Id),
            AnimationUnitId: null);

        BattleUnit leader = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 20);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(fireAttack)
            .WithDefinition(talisman)
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .WithItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, talisman.Id, Charges: 5, Used: false))
            .Build();

        engine.CheckCommand(new BattleUseItemCommand(leader.Id, LeaderEquipmentSlot.Battle1, new BattleAttackUnitTarget(defender.Id)), [
            new BattleItemUsedEvent(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, talisman.Id, leader.Id, new BattleAttackUnitTarget(defender.Id)),
            new BattleUnitAttackedEvent(leader.Id, defender.Id, new UnitAttackDefinitionId("fire")),
            new BattleUnitAttackHitEvent(leader.Id, defender.Id, new UnitAttackDefinitionId("fire"), 25, 0),
            new BattleUnitDiedEvent(defender.Id),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleRoundEndedEvent(),
            new BattleEndedEvent(BattleSide.Attacker),
            new BattleUnitExperienceGainedEvent(leader.Id, 1)
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder().Place(leader with { ExperienceGained = 1 }, GridPosition.FrontBottom, false).Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder().Place(defender with { Hitpoints = 0 }, GridPosition.FrontBottom, false).Build(),
            CurrentUnitTurn: new BattleUnitTurn(leader.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(leader.Id, BattleUnitTurnType.SecondAttack)],
            WaitingQueue: [],
            Items: [new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, talisman.Id, Charges: 5, Used: true)],
            CurrentRound: BattleRound.Normal(1),
            Outcome: new BattleOutcome(BattleSide.Attacker),
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));

        engine.CheckCommandError(new BattleAttackCommand(leader.Id, new BattleAttackUnitTarget(defender.Id)), BattleCommandError.NoActiveBattle);
    }

    [Test]
    public void TransformSelfOrbThenAttackTest()
    {
        UnitDefinition leaderDefinition = TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10) with
        {
            AttacksTwice = true,
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            LeaderAbilities = LeaderAbility.OrbUse,
            Leadership = 1
        };
        UnitDefinition formDefinition = TestHelpers.SimpleUnitDefinition("form", maxHitpoints: 50, initiative: 50, damage: 9) with
        {
            AttacksTwice = true
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 100, initiative: 40, damage: 5);
        UnitAttackDefinition transformAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("transform"), initiative: 50, damage: 0, accuracy: 100, reach: UnitAttackReach.Any) with
        {
            Type = UnitAttackType.TransformSelf,
            Source = UnitAttackSource.Mind,
            IsInfinite = true,
            TransformUnitIds = [formDefinition.Id]
        };
        ItemDefinition orb = new(
            new ItemDefinitionId("orb"),
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            ItemCategory.Orb,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new AttackItemEffect(transformAttack.Id),
            AnimationUnitId: null);

        BattleUnit leader = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 80);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(leaderDefinition)
            .WithDefinition(formDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(transformAttack)
            .WithDefinition(orb)
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .WithItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, orb.Id, Charges: null, Used: false))
            .Build();

        engine.CheckCommand(new BattleUseItemCommand(leader.Id, LeaderEquipmentSlot.Battle1, new BattleAttackUnitTarget(leader.Id)), [
            new BattleItemUsedEvent(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, orb.Id, leader.Id, new BattleAttackUnitTarget(leader.Id)),
            new BattleUnitTransformAppliedEvent(leader.Id, leader.Id, BattleTransformType.TransformSelf, formDefinition.Id, 1, 40, 50, null)
        ]);

        BattleUnit transformed = leader with
        {
            DefinitionId = formDefinition.Id,
            Hitpoints = 40,
            StatusEffects = [new BattleTransformStatusEffect(BattleTransformType.TransformSelf, leaderDefinition.Id, 1, null)]
        };

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder().Place(transformed, GridPosition.FrontBottom, false).Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder().Place(defender, GridPosition.FrontBottom, false).Build(),
            CurrentUnitTurn: new BattleUnitTurn(leader.Id, BattleUnitTurnType.Normal),
            TurnQueue: [new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, orb.Id, Charges: null, Used: true)],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));

        engine.CheckCommand(new BattleAttackCommand(leader.Id, new BattleAttackUnitTarget(defender.Id)), [
            new BattleUnitAttackEvent(leader.Id, new BattleAttackUnitTarget(defender.Id), [new UnitAttackDefinitionId("form")]),
            new BattleUnitAttackedEvent(leader.Id, defender.Id, new UnitAttackDefinitionId("form")),
            new BattleUnitAttackHitEvent(leader.Id, defender.Id, new UnitAttackDefinitionId("form"), 9, 0),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(leader.Id, BattleUnitTurnType.SecondAttack))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder().Place(transformed, GridPosition.FrontBottom, false).Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder().Place(defender with { Hitpoints = 91 }, GridPosition.FrontBottom, false).Build(),
            CurrentUnitTurn: new BattleUnitTurn(leader.Id, BattleUnitTurnType.SecondAttack),
            TurnQueue: [new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal)],
            WaitingQueue: [],
            Items: [new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, orb.Id, Charges: null, Used: true)],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));

        engine.CheckCommand(new BattleAttackCommand(leader.Id, new BattleAttackUnitTarget(defender.Id)), [
            new BattleUnitAttackEvent(leader.Id, new BattleAttackUnitTarget(defender.Id), [new UnitAttackDefinitionId("form")]),
            new BattleUnitAttackedEvent(leader.Id, defender.Id, new UnitAttackDefinitionId("form")),
            new BattleUnitAttackHitEvent(leader.Id, defender.Id, new UnitAttackDefinitionId("form"), 9, 0),
            new BattleUnitTurnEndingEvent(leader.Id),
            new BattleUnitTurnEndedEvent(leader.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder().Place(transformed, GridPosition.FrontBottom, false).Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder().Place(defender with { Hitpoints = 82 }, GridPosition.FrontBottom, false).Build(),
            CurrentUnitTurn: new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal),
            TurnQueue: [],
            WaitingQueue: [],
            Items: [new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, orb.Id, Charges: null, Used: true)],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }
}
