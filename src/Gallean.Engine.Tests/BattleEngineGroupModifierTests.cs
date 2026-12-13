namespace Gallean.Engine.Tests;

public sealed class BattleEngineGroupModifierTests
{
    [Test]
    public void UnitDiedTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 60, damage: 20);
        UnitDefinition giantDefinition = TestHelpers.SimpleUnitDefinition("giant", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition guardDefinition = TestHelpers.SimpleUnitDefinition("guard", maxHitpoints: 100, initiative: 30, damage: 5);

        UnitModifierDefinition shield = TestHelpers.SimpleModifier("shield") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) }
        };
        UnitModifierDefinition aura = TestHelpers.SimpleModifier("aura") with { GroupModifiers = [new UnitGroupModifier(UnitGroupModifierType.All, shield.Id, false)] };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit giant = new(new BattleUnitId(1), null, giantDefinition.Id, BattleSide.Defender, 10, 0, 0, 1, [UnitModifier.Permanent(aura.Id)], [], null, [], null, false);
        BattleUnit guard = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, guardDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(giantDefinition)
            .WithDefinition(guardDefinition)
            .WithDefinition(shield)
            .WithDefinition(aura)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(giant, GridPosition.FrontBottom)
            .WithDefender(guard, GridPosition.FrontCenter)
            .Build();

        Assert.That(engine.State.DefenderGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(giant with { Modifiers = [UnitModifier.Permanent(aura.Id), UnitModifier.FromGroup(shield.Id)] }, GridPosition.FrontBottom, false)
            .Place(guard with { Modifiers = [UnitModifier.FromGroup(shield.Id)] }, GridPosition.FrontCenter, false)
            .Build()));

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(giant.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(giant.Id), [new UnitAttackDefinitionId("attacker")]),
            new BattleUnitAttackedEvent(attacker.Id, giant.Id, new UnitAttackDefinitionId("attacker")),
            new BattleUnitAttackHitEvent(attacker.Id, giant.Id, new UnitAttackDefinitionId("attacker"), 18),
            new BattleUnitDiedEvent(giant.Id),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(guard.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State.DefenderGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(giant with { Hitpoints = 0 }, GridPosition.FrontBottom, false)
            .Place(guard, GridPosition.FrontCenter, false)
            .Build()));
    }

    [Test]
    public void SummonTest()
    {
        UnitModifierDefinition shield = TestHelpers.SimpleModifier("shield") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) }
        };
        UnitModifierDefinition aura = TestHelpers.SimpleModifier("aura") with { GroupModifiers = [new UnitGroupModifier(UnitGroupModifierType.All, shield.Id, false)] };

        UnitDefinition impDefinition = TestHelpers.SimpleUnitDefinition("imp", maxHitpoints: 20, initiative: 35, damage: 8);
        UnitDefinition summonerDefinition = TestHelpers.SimpleUnitDefinition("summoner", maxHitpoints: 30, initiative: 50, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("summoner"), initiative: 50, damage: 5, accuracy: 100, reach: UnitAttackReach.Any) with
            {
                Type = UnitAttackType.Summon,
                SummonUnitIds = [impDefinition.Id]
            }
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);

        BattleUnit summoner = new(new BattleUnitId(0), null, summonerDefinition.Id, BattleSide.Attacker, 30, 0, 0, 1, [UnitModifier.Permanent(aura.Id)], [], null, [], null, false);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(summonerDefinition)
            .WithDefinition(impDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(shield)
            .WithDefinition(aura)
            .WithAttacker(summoner, GridPosition.FrontBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        BattleUnitId summonId = new(2);
        BattleUnit summon = new(summonId, null, impDefinition.Id, BattleSide.Attacker, 20, 0, 0, 1, [UnitModifier.FromGroup(shield.Id)], [], summoner.Id, [], null, false);

        engine.CheckCommand(new BattleAttackCommand(summoner.Id, new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter)), [
            new BattleUnitAttackEvent(summoner.Id, new BattleAttackTileTarget(BattleSide.Attacker, GridPosition.FrontCenter), [new UnitAttackDefinitionId("summoner")]),
            new BattleUnitSummonedEvent(summonId, impDefinition.Id, BattleSide.Attacker, GridPosition.FrontCenter, 20, 1, summoner.Id),
            new BattleUnitTurnEndingEvent(summoner.Id),
            new BattleUnitTurnEndedEvent(summoner.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State, Is.EqualTo(new BattleState(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder()
                .Place(summoner with { Modifiers = [UnitModifier.Permanent(aura.Id), UnitModifier.FromGroup(shield.Id)] }, GridPosition.FrontBottom, false)
                .PlaceOverlay(summon, GridPosition.FrontCenter, false)
                .Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder().Place(defender, GridPosition.FrontBottom, false).Build(),
            CurrentUnitTurn: new BattleUnitTurn(defender.Id, BattleUnitTurnType.Normal),
            TurnQueue: [],
            WaitingQueue: [],
            Items: [],
            CurrentRound: BattleRound.Normal(1),
            Outcome: null,
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo())));
    }

    [Test]
    public void TypeTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 60, damage: 20);
        UnitDefinition giantDefinition = TestHelpers.SimpleUnitDefinition("giant", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition guardDefinition = TestHelpers.SimpleUnitDefinition("guard", maxHitpoints: 100, initiative: 30, damage: 5);

        UnitModifierDefinition cover = TestHelpers.SimpleModifier("cover") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) }
        };
        UnitModifierDefinition flank = TestHelpers.SimpleModifier("flank") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(5, 0, 0) }
        };
        UnitModifierDefinition revenge = TestHelpers.SimpleModifier("revenge") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Initiative = new UnitStatModifier(5, 0, 0) }
        };
        UnitModifierDefinition aura = TestHelpers.SimpleModifier("aura") with
        {
            GroupModifiers =
            [
                new UnitGroupModifier(UnitGroupModifierType.Behind, cover.Id, false),
                new UnitGroupModifier(UnitGroupModifierType.LineNeighbor, flank.Id, false),
                new UnitGroupModifier(UnitGroupModifierType.All, revenge.Id, true)
            ]
        };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit giant = new(new BattleUnitId(1), null, giantDefinition.Id, BattleSide.Defender, 10, 0, 0, 1, [UnitModifier.Permanent(aura.Id)], [], null, [], null, false);
        BattleUnit behind = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, guardDefinition.Id, BattleSide.Defender, hitpoints: 100);
        BattleUnit beside = TestHelpers.SimpleBattleUnit(new BattleUnitId(3), null, guardDefinition.Id, BattleSide.Defender, hitpoints: 100);
        BattleUnit far = TestHelpers.SimpleBattleUnit(new BattleUnitId(4), null, guardDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(giantDefinition)
            .WithDefinition(guardDefinition)
            .WithDefinition(cover)
            .WithDefinition(flank)
            .WithDefinition(revenge)
            .WithDefinition(aura)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(giant, GridPosition.FrontBottom)
            .WithDefender(behind, GridPosition.BackBottom)
            .WithDefender(beside, GridPosition.FrontCenter)
            .WithDefender(far, GridPosition.BackCenter)
            .Build();

        Assert.That(engine.State.DefenderGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(giant, GridPosition.FrontBottom, false)
            .Place(behind with { Modifiers = [UnitModifier.FromGroup(cover.Id)] }, GridPosition.BackBottom, false)
            .Place(beside with { Modifiers = [UnitModifier.FromGroup(flank.Id)] }, GridPosition.FrontCenter, false)
            .Place(far, GridPosition.BackCenter, false)
            .Build()));

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(giant.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(giant.Id), [new UnitAttackDefinitionId("attacker")]),
            new BattleUnitAttackedEvent(attacker.Id, giant.Id, new UnitAttackDefinitionId("attacker")),
            new BattleUnitAttackHitEvent(attacker.Id, giant.Id, new UnitAttackDefinitionId("attacker"), 20),
            new BattleUnitDiedEvent(giant.Id),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(behind.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State.DefenderGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(giant with { Hitpoints = 0 }, GridPosition.FrontBottom, false)
            .Place(behind with { Modifiers = [UnitModifier.FromGroup(revenge.Id)] }, GridPosition.BackBottom, false)
            .Place(beside with { Modifiers = [UnitModifier.FromGroup(revenge.Id)] }, GridPosition.FrontCenter, false)
            .Place(far with { Modifiers = [UnitModifier.FromGroup(revenge.Id)] }, GridPosition.BackCenter, false)
            .Build()));
    }

    [Test]
    public void WorldModifierTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 60, damage: 20);
        UnitDefinition giantDefinition = TestHelpers.SimpleUnitDefinition("giant", maxHitpoints: 10, initiative: 40, damage: 5);
        UnitDefinition guardDefinition = TestHelpers.SimpleUnitDefinition("guard", maxHitpoints: 100, initiative: 30, damage: 5);

        UnitModifierDefinition shield = TestHelpers.SimpleModifier("shield") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { Armor = new UnitStatModifier(10, 0, 0) }
        };
        UnitModifierDefinition frontLine = TestHelpers.SimpleModifier("frontLine") with { GroupModifiers = [new UnitGroupModifier(UnitGroupModifierType.All, shield.Id, false)] };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit giant = new(new BattleUnitId(1), null, giantDefinition.Id, BattleSide.Defender, 10, 0, 0, 1, [UnitModifier.FromWorld(frontLine.Id)], [], null, [], null, false);
        BattleUnit guard = TestHelpers.SimpleBattleUnit(new BattleUnitId(2), null, guardDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(giantDefinition)
            .WithDefinition(guardDefinition)
            .WithDefinition(shield)
            .WithDefinition(frontLine)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(giant, GridPosition.FrontBottom)
            .WithDefender(guard, GridPosition.FrontCenter)
            .Build();

        Assert.That(engine.State.DefenderGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(giant with { Modifiers = [UnitModifier.FromWorld(frontLine.Id), UnitModifier.FromGroup(shield.Id)] }, GridPosition.FrontBottom, false)
            .Place(guard with { Modifiers = [UnitModifier.FromGroup(shield.Id)] }, GridPosition.FrontCenter, false)
            .Build()));

        engine.CheckCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(giant.Id)), [
            new BattleUnitAttackEvent(attacker.Id, new BattleAttackUnitTarget(giant.Id), [new UnitAttackDefinitionId("attacker")]),
            new BattleUnitAttackedEvent(attacker.Id, giant.Id, new UnitAttackDefinitionId("attacker")),
            new BattleUnitAttackHitEvent(attacker.Id, giant.Id, new UnitAttackDefinitionId("attacker"), 18),
            new BattleUnitDiedEvent(giant.Id),
            new BattleUnitTurnEndingEvent(attacker.Id),
            new BattleUnitTurnEndedEvent(attacker.Id),
            new BattleUnitTurnStartedEvent(new BattleUnitTurn(guard.Id, BattleUnitTurnType.Normal))
        ]);

        Assert.That(engine.State.DefenderGrid, Is.EqualTo(new UnitGrid<BattleUnit>.Builder()
            .Place(giant with { Hitpoints = 0 }, GridPosition.FrontBottom, false)
            .Place(guard, GridPosition.FrontCenter, false)
            .Build()));
    }
}
