namespace Gallean.Engine.Tests;

public sealed class BattleEngineModifierChanceTests
{
    [Test]
    public void AttacksTwiceTest()
    {
        UnitModifierDefinition frenzy = TestHelpers.SimpleModifier("frenzy") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttacksTwice = true }
        };
        UnitModifierDefinition rage = TestHelpers.SimpleModifier("rage") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { ModifierChances = [new UnitModifierChance(frenzy.Id, 100)] }
        };
        UnitDefinition scoutDefinition = TestHelpers.SimpleUnitDefinition("scout", maxHitpoints: 30, initiative: 50, damage: 1);
        UnitDefinition berserkerDefinition = TestHelpers.SimpleUnitDefinition("berserker", maxHitpoints: 30, initiative: 40, damage: 4);

        BattleUnit scout = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, scoutDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit berserker = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, berserkerDefinition.Id, BattleSide.Defender, hitpoints: 30) with
        {
            Modifiers = [UnitModifier.Permanent(rage.Id)]
        };

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(scoutDefinition)
            .WithDefinition(berserkerDefinition)
            .WithDefinition(frenzy)
            .WithDefinition(rage)
            .WithAttacker(scout, GridPosition.FrontBottom)
            .WithDefender(berserker, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(scout.Id, new BattleAttackUnitTarget(berserker.Id)), [
            new BattleUnitAttackEvent(scout.Id, new BattleAttackUnitTarget(berserker.Id), [new UnitAttackDefinitionId("scout")]),
            new BattleUnitAttackedEvent(scout.Id, berserker.Id, new UnitAttackDefinitionId("scout")),
            new BattleUnitAttackHitEvent(scout.Id, berserker.Id, new UnitAttackDefinitionId("scout"), 1, 0),
            new BattleUnitTurnEndingEvent(scout.Id),
            new BattleUnitTurnEndedEvent(scout.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(berserker.Id, BattleUnitTurnType.Normal)),
            new BattleUnitModifierAppliedEvent(berserker.Id, UnitModifier.FromChance(frenzy.Id))
        ]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(scout, GridPosition.FrontBottom, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(berserker with { Hitpoints = 29, Modifiers = [UnitModifier.Permanent(rage.Id), UnitModifier.FromChance(frenzy.Id)] }, GridPosition.FrontBottom, false)
                    .Build(),
                CurrentUnitTurn = new BattleUnitTurn(berserker.Id, BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(1)
            }));

        engine.CheckCommand(new BattleAttackCommand(berserker.Id, new BattleAttackUnitTarget(scout.Id)), [
            new BattleUnitAttackEvent(berserker.Id, new BattleAttackUnitTarget(scout.Id), [new UnitAttackDefinitionId("berserker")]),
            new BattleUnitAttackedEvent(berserker.Id, scout.Id, new UnitAttackDefinitionId("berserker")),
            new BattleUnitAttackHitEvent(berserker.Id, scout.Id, new UnitAttackDefinitionId("berserker"), 4, 0),
            new BattleUnitTurnEndingEvent(berserker.Id),
            new BattleUnitTurnEndedEvent(berserker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(berserker.Id, BattleUnitTurnType.SecondAttack)),
            new BattleUnitModifierAppliedEvent(berserker.Id, UnitModifier.FromChance(frenzy.Id))
        ]);

        engine.CheckCommand(new BattleAttackCommand(berserker.Id, new BattleAttackUnitTarget(scout.Id)), [
            new BattleUnitAttackEvent(berserker.Id, new BattleAttackUnitTarget(scout.Id), [new UnitAttackDefinitionId("berserker")]),
            new BattleUnitAttackedEvent(berserker.Id, scout.Id, new UnitAttackDefinitionId("berserker")),
            new BattleUnitAttackHitEvent(berserker.Id, scout.Id, new UnitAttackDefinitionId("berserker"), 4, 0),
            new BattleUnitTurnEndingEvent(berserker.Id),
            new BattleUnitTurnEndedEvent(berserker.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(2), [new BattleUnitTurn(scout.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(berserker.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(scout.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(scout with { Hitpoints = 22 }, GridPosition.FrontBottom, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(berserker with { Hitpoints = 29 }, GridPosition.FrontBottom, false)
                    .Build(),
                CurrentUnitTurn = new BattleUnitTurn(scout.Id, BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(2)
            }));
    }

    [Test]
    public void ChanceTest()
    {
        UnitModifierDefinition frenzy = TestHelpers.SimpleModifier("frenzy") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttacksTwice = true }
        };
        UnitModifierDefinition rage = TestHelpers.SimpleModifier("rage") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { ModifierChances = [new UnitModifierChance(frenzy.Id, 40)] },
            ConditionalEffects =
            [
                new UnitModifierConditionalEffects(
                    [new UnitModifierCondition.Level(UnitModifierCondition.ComparisonType.GreaterOrEqual, 1)],
                    TestHelpers.SimpleModifierEffects() with { ModifierChances = [new UnitModifierChance(frenzy.Id, 20)] },
                    IsSecondaryAttack: false,
                    IsWoundScaled: false)
            ]
        };
        UnitDefinition scoutDefinition = TestHelpers.SimpleUnitDefinition("scout", maxHitpoints: 30, initiative: 50, damage: 1);
        UnitDefinition berserkerDefinition = TestHelpers.SimpleUnitDefinition("berserker", maxHitpoints: 30, initiative: 40, damage: 4);

        BattleUnit scout = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, scoutDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit berserker = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, berserkerDefinition.Id, BattleSide.Defender, hitpoints: 30) with
        {
            Modifiers = [UnitModifier.Permanent(rage.Id)]
        };

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(scoutDefinition)
            .WithDefinition(berserkerDefinition)
            .WithDefinition(frenzy)
            .WithDefinition(rage)
            .WithAttacker(scout, GridPosition.FrontBottom)
            .WithDefender(berserker, GridPosition.FrontBottom)
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 60, 1, 1, 1, 1, 1, 1, 1, 1, 59))
            .Build();

        engine.CheckCommand(new BattleAttackCommand(scout.Id, new BattleAttackUnitTarget(berserker.Id)), [
            new BattleUnitAttackEvent(scout.Id, new BattleAttackUnitTarget(berserker.Id), [new UnitAttackDefinitionId("scout")]),
            new BattleUnitAttackedEvent(scout.Id, berserker.Id, new UnitAttackDefinitionId("scout")),
            new BattleUnitAttackHitEvent(scout.Id, berserker.Id, new UnitAttackDefinitionId("scout"), 1, 0),
            new BattleUnitTurnEndingEvent(scout.Id),
            new BattleUnitTurnEndedEvent(scout.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(berserker.Id, BattleUnitTurnType.Normal))
        ]);

        engine.CheckCommand(new BattleAttackCommand(berserker.Id, new BattleAttackUnitTarget(scout.Id)), [
            new BattleUnitAttackEvent(berserker.Id, new BattleAttackUnitTarget(scout.Id), [new UnitAttackDefinitionId("berserker")]),
            new BattleUnitAttackedEvent(berserker.Id, scout.Id, new UnitAttackDefinitionId("berserker")),
            new BattleUnitAttackHitEvent(berserker.Id, scout.Id, new UnitAttackDefinitionId("berserker"), 4, 0),
            new BattleUnitTurnEndingEvent(berserker.Id),
            new BattleUnitTurnEndedEvent(berserker.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(2), [new BattleUnitTurn(scout.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(berserker.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(scout.Id, BattleUnitTurnType.Normal))
        ]);

        engine.CheckCommand(new BattleAttackCommand(scout.Id, new BattleAttackUnitTarget(berserker.Id)), [
            new BattleUnitAttackEvent(scout.Id, new BattleAttackUnitTarget(berserker.Id), [new UnitAttackDefinitionId("scout")]),
            new BattleUnitAttackedEvent(scout.Id, berserker.Id, new UnitAttackDefinitionId("scout")),
            new BattleUnitAttackHitEvent(scout.Id, berserker.Id, new UnitAttackDefinitionId("scout"), 1, 0),
            new BattleUnitTurnEndingEvent(scout.Id),
            new BattleUnitTurnEndedEvent(scout.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(berserker.Id, BattleUnitTurnType.Normal)),
            new BattleUnitModifierAppliedEvent(berserker.Id, UnitModifier.FromChance(frenzy.Id))
        ]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(scout with { Hitpoints = 26 }, GridPosition.FrontBottom, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(berserker with { Hitpoints = 28, Modifiers = [UnitModifier.Permanent(rage.Id), UnitModifier.FromChance(frenzy.Id)] }, GridPosition.FrontBottom, false)
                    .Build(),
                CurrentUnitTurn = new BattleUnitTurn(berserker.Id, BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(2)
            }));
    }

    [Test]
    public void BattleEndTest()
    {
        UnitModifierDefinition frenzy = TestHelpers.SimpleModifier("frenzy") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { AttacksTwice = true }
        };
        UnitModifierDefinition rage = TestHelpers.SimpleModifier("rage") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { ModifierChances = [new UnitModifierChance(frenzy.Id, 100)] }
        };
        UnitDefinition scoutDefinition = TestHelpers.SimpleUnitDefinition("scout", maxHitpoints: 4, initiative: 50, damage: 1);
        UnitDefinition berserkerDefinition = TestHelpers.SimpleUnitDefinition("berserker", maxHitpoints: 30, initiative: 40, damage: 4);

        BattleUnit scout = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, scoutDefinition.Id, BattleSide.Attacker, hitpoints: 4);
        BattleUnit berserker = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, berserkerDefinition.Id, BattleSide.Defender, hitpoints: 30) with
        {
            Modifiers = [UnitModifier.Permanent(rage.Id)]
        };

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(scoutDefinition)
            .WithDefinition(berserkerDefinition)
            .WithDefinition(frenzy)
            .WithDefinition(rage)
            .WithAttacker(scout, GridPosition.FrontBottom)
            .WithDefender(berserker, GridPosition.FrontBottom)
            .Build();

        engine.CheckCommand(new BattleAttackCommand(scout.Id, new BattleAttackUnitTarget(berserker.Id)), [
            new BattleUnitAttackEvent(scout.Id, new BattleAttackUnitTarget(berserker.Id), [new UnitAttackDefinitionId("scout")]),
            new BattleUnitAttackedEvent(scout.Id, berserker.Id, new UnitAttackDefinitionId("scout")),
            new BattleUnitAttackHitEvent(scout.Id, berserker.Id, new UnitAttackDefinitionId("scout"), 1, 0),
            new BattleUnitTurnEndingEvent(scout.Id),
            new BattleUnitTurnEndedEvent(scout.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(berserker.Id, BattleUnitTurnType.Normal)),
            new BattleUnitModifierAppliedEvent(berserker.Id, UnitModifier.FromChance(frenzy.Id))
        ]);

        engine.CheckCommand(new BattleAttackCommand(berserker.Id, new BattleAttackUnitTarget(scout.Id)), [
            new BattleUnitAttackEvent(berserker.Id, new BattleAttackUnitTarget(scout.Id), [new UnitAttackDefinitionId("berserker")]),
            new BattleUnitAttackedEvent(berserker.Id, scout.Id, new UnitAttackDefinitionId("berserker")),
            new BattleUnitAttackHitEvent(berserker.Id, scout.Id, new UnitAttackDefinitionId("berserker"), 4, 0),
            new BattleUnitDiedEvent(scout.Id),
            new BattleUnitTurnEndingEvent(berserker.Id),
            new BattleRoundEndedEvent(),
            new BattleEndedEvent(BattleSide.Defender),
            new BattleUnitExperienceGainedEvent(berserker.Id, 1)
        ]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(scout with { Hitpoints = 0 }, GridPosition.FrontBottom, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(berserker with { Hitpoints = 29, ExperienceGained = 1 }, GridPosition.FrontBottom, false)
                    .Build(),
                CurrentUnitTurn = new BattleUnitTurn(berserker.Id, BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(1),
                Outcome = new BattleOutcome(BattleSide.Defender)
            }));
    }
}
