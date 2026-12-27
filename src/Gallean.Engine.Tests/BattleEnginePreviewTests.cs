namespace Gallean.Engine.Tests;

public sealed class BattleEnginePreviewTests
{
    [Test]
    public void AttackTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 60, damage: 5) with
        {
            Attack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("attacker"), initiative: 60, damage: 40, accuracy: 40, reach: UnitAttackReach.Any)
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 100, initiative: 40, damage: 5) with
        {
            Armor = 25
        };

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 100) with
        {
            StatusEffects = [new BattlePoisonStatusEffect(2, 10)]
        };

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .Build();

        BattleState result = engine.CheckCommand(new BattlePreviewCommand(new BattleAttackCommand(attacker.Id, new BattleAttackUnitTarget(defender.Id))), [], dryRun: true);

        Assert.That(result, Is.EqualTo(
            engine.State with
            {
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(defender with { Hitpoints = 70 }, GridPosition.FrontBottom, false)
                    .Build()
            }));
    }

    [Test]
    public void ItemTest()
    {
        UnitDefinition attackerDefinition = TestHelpers.SimpleUnitDefinition("attacker", maxHitpoints: 100, initiative: 60, damage: 5) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            LeaderAbilities = LeaderAbility.TalismanUse,
            Leadership = 1
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 100, initiative: 40, damage: 5) with
        {
            Armor = 25
        };
        UnitAttackDefinition frostAttack = TestHelpers.SimpleAttack(new UnitAttackDefinitionId("frost"), initiative: 50, damage: 20, accuracy: 100, reach: UnitAttackReach.All) with
        {
            Source = UnitAttackSource.Water
        };
        ItemDefinition talisman = new(
            new ItemDefinitionId("talisman"),
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            ItemCategory.Talisman,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: new AttackItemEffect(frostAttack.Id),
            AnimationUnitId: null);

        BattleUnit attacker = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, attackerDefinition.Id, BattleSide.Attacker, hitpoints: 100);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 100);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithDefinition(attackerDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(frostAttack)
            .WithDefinition(talisman)
            .WithAttacker(attacker, GridPosition.FrontBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .WithItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, talisman.Id, Charges: 5, Used: false))
            .Build();

        BattleState result = engine.CheckCommand(
            new BattlePreviewCommand(new BattleUseItemCommand(attacker.Id, LeaderEquipmentSlot.Battle1, new BattleAttackUnitTarget(defender.Id))),
            [],
            dryRun: true);

        Assert.That(result, Is.EqualTo(
            engine.State with
            {
                DefenderGrid = new UnitGrid<BattleUnit>.Builder()
                    .Place(defender with { Hitpoints = 85 }, GridPosition.FrontBottom, false)
                    .Build(),
                Items = [new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, talisman.Id, Charges: 5, Used: true)]
            }));
    }
}
