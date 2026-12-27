namespace Gallean.Engine.Tests;

public sealed class BattleEngineModifierPickTests
{
    [Test]
    public void RoundTest()
    {
        UnitModifierDefinition calm = TestHelpers.SimpleModifier("calm") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) }
        };
        UnitModifierDefinition fury = TestHelpers.SimpleModifier("fury") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Damage = new UnitStatModifier(2, 0, 0) }
        };
        UnitModifierDefinition mood = TestHelpers.SimpleModifier("mood") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { PickModifierIds = [calm.Id, fury.Id] }
        };
        UnitDefinition scoutDefinition = TestHelpers.SimpleUnitDefinition("scout", maxHitpoints: 30, initiative: 50, damage: 1);
        UnitDefinition guardDefinition = TestHelpers.SimpleUnitDefinition("guard", maxHitpoints: 30, initiative: 40, damage: 4);

        BattleUnit scout = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, scoutDefinition.Id, BattleSide.Attacker, hitpoints: 30);
        BattleUnit guard = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, guardDefinition.Id, BattleSide.Defender, hitpoints: 30) with
        {
            Modifiers = [UnitModifier.Permanent(mood.Id)]
        };

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(scoutDefinition)
            .WithDefinition(guardDefinition)
            .WithDefinition(calm)
            .WithDefinition(fury)
            .WithDefinition(mood)
            .WithAttacker(scout, GridPosition.FrontBottom)
            .WithDefender(guard, GridPosition.FrontBottom)
            .WithRandom(new TestSequenceRandomProvider(1, 1, 1, 1, 1, 1, 1, 1, 1, 0, 1, 1, 1, 1, 1, 1, 1, 1, 1))
            .Build();

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(scout, GridPosition.FrontBottom, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(guard with { Modifiers = [UnitModifier.Permanent(mood.Id), UnitModifier.FromPick(fury.Id)] }, GridPosition.FrontBottom, false)
                    .Build(),
                CurrentUnitTurn = new BattleUnitTurn(scout.Id, BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(1)
            }));

        engine.CheckCommand(new BattleAttackCommand(scout.Id, new BattleAttackUnitTarget(guard.Id)), [
            new BattleUnitAttackEvent(scout.Id, new BattleAttackUnitTarget(guard.Id), [new UnitAttackDefinitionId("scout")]),
            new BattleUnitAttackedEvent(scout.Id, guard.Id, new UnitAttackDefinitionId("scout")),
            new BattleUnitAttackHitEvent(scout.Id, guard.Id, new UnitAttackDefinitionId("scout"), 1, 0),
            new BattleUnitTurnEndingEvent(scout.Id),
            new BattleUnitTurnEndedEvent(scout.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(guard.Id, BattleUnitTurnType.Normal))
        ]);

        engine.CheckCommand(new BattleAttackCommand(guard.Id, new BattleAttackUnitTarget(scout.Id)), [
            new BattleUnitAttackEvent(guard.Id, new BattleAttackUnitTarget(scout.Id), [new UnitAttackDefinitionId("guard")]),
            new BattleUnitAttackedEvent(guard.Id, scout.Id, new UnitAttackDefinitionId("guard")),
            new BattleUnitAttackHitEvent(guard.Id, scout.Id, new UnitAttackDefinitionId("guard"), 6, 0),
            new BattleUnitTurnEndingEvent(guard.Id),
            new BattleUnitTurnEndedEvent(guard.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(2), [new BattleUnitTurn(scout.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(guard.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitModifierAppliedEvent(guard.Id, UnitModifier.FromPick(calm.Id)),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(scout.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(scout with { Hitpoints = 24 }, GridPosition.FrontBottom, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(guard with { Hitpoints = 29, Modifiers = [UnitModifier.Permanent(mood.Id), UnitModifier.FromPick(calm.Id)] }, GridPosition.FrontBottom, false)
                    .Build(),
                CurrentUnitTurn = new BattleUnitTurn(scout.Id, BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(2)
            }));

        engine.CheckCommand(new BattleAttackCommand(scout.Id, new BattleAttackUnitTarget(guard.Id)), [
            new BattleUnitAttackEvent(scout.Id, new BattleAttackUnitTarget(guard.Id), [new UnitAttackDefinitionId("scout")]),
            new BattleUnitAttackedEvent(scout.Id, guard.Id, new UnitAttackDefinitionId("scout")),
            new BattleUnitAttackHitEvent(scout.Id, guard.Id, new UnitAttackDefinitionId("scout"), 1, 0),
            new BattleUnitTurnEndingEvent(scout.Id),
            new BattleUnitTurnEndedEvent(scout.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(guard.Id, BattleUnitTurnType.Normal))
        ]);

        engine.CheckCommand(new BattleAttackCommand(guard.Id, new BattleAttackUnitTarget(scout.Id)), [
            new BattleUnitAttackEvent(guard.Id, new BattleAttackUnitTarget(scout.Id), [new UnitAttackDefinitionId("guard")]),
            new BattleUnitAttackedEvent(guard.Id, scout.Id, new UnitAttackDefinitionId("guard")),
            new BattleUnitAttackHitEvent(guard.Id, scout.Id, new UnitAttackDefinitionId("guard"), 4, 0),
            new BattleUnitTurnEndingEvent(guard.Id),
            new BattleUnitTurnEndedEvent(guard.Id),
            new BattleRoundEndedEvent(),
            new BattleRoundStartedEvent(BattleRound.Normal(3), [new BattleUnitTurn(scout.Id, BattleUnitTurnType.Normal), new BattleUnitTurn(guard.Id, BattleUnitTurnType.Normal)]),
            new BattleUnitModifierAppliedEvent(guard.Id, UnitModifier.FromPick(fury.Id)),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(scout.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(
            engine.State with
            {
                AttackerGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(scout with { Hitpoints = 20 }, GridPosition.FrontBottom, false)
                    .Build(),
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(guard with { Hitpoints = 28, Modifiers = [UnitModifier.Permanent(mood.Id), UnitModifier.FromPick(fury.Id)] }, GridPosition.FrontBottom, false)
                    .Build(),
                CurrentUnitTurn = new BattleUnitTurn(scout.Id, BattleUnitTurnType.Normal),
                CurrentRound = BattleRound.Normal(3)
            }));
    }
}
