namespace Gallean.Engine.Tests;

public sealed class WorldMovementCalculatorTests
{
    private static WorldStack BuildStack(params WorldUnit[] units)
    {
        UnitGrid<WorldUnit>.Builder builder = new();

        for (int index = 0; index < units.Length; index++)
        {
            builder.Place(units[index], GridPosition.FromIndex(index), false);
        }

        return TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            new WorldPlayerId(1),
            new WorldPosition(0, 0),
            builder.Build(),
            movementPoints: 20);
    }

    [Test]
    public void GetMovementProfileTest()
    {
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = BuildStack(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition));

        WorldMovementCalculator.MovementProfile profile = WorldMovementCalculator.GetMovementProfile(stack, definitions);

        Assert.That(profile, Is.EqualTo(new WorldMovementCalculator.MovementProfile(
            MoveAbility: UnitMoveAbility.None,
            IsWaterOnly: false,
            IsLeaderDead: false,
            IsThief: false,
            IsIllusion: false,
            IsRodPlanter: false)));
    }

    [Test]
    public void GetMovementProfileThiefTest()
    {
        UnitDefinition thief = TestHelpers.SimpleThiefDefinition();

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(thief)
            .Build();

        WorldStack stack = BuildStack(TestHelpers.SimpleUnit(new WorldUnitId("thief"), thief));

        WorldMovementCalculator.MovementProfile profile = WorldMovementCalculator.GetMovementProfile(stack, definitions);

        Assert.That(profile, Is.EqualTo(new WorldMovementCalculator.MovementProfile(
            MoveAbility: UnitMoveAbility.None,
            IsWaterOnly: false,
            IsLeaderDead: false,
            IsThief: true,
            IsIllusion: false,
            IsRodPlanter: false)));
    }

    [Test]
    public void GetMovementProfileRodTest()
    {
        UnitDefinition rodLeader = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("rod-leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 20, leadership: 1) with
        {
            LeaderCategory = UnitLeaderCategory.Rod,
            LeaderAbilities = LeaderAbility.Rod
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(rodLeader)
            .Build();

        WorldStack stack = BuildStack(TestHelpers.SimpleUnit(new WorldUnitId("rod-leader"), rodLeader));

        WorldMovementCalculator.MovementProfile profile = WorldMovementCalculator.GetMovementProfile(stack, definitions);

        Assert.That(profile, Is.EqualTo(new WorldMovementCalculator.MovementProfile(
            MoveAbility: UnitMoveAbility.None,
            IsWaterOnly: false,
            IsLeaderDead: false,
            IsThief: false,
            IsIllusion: false,
            IsRodPlanter: true)));
    }

    [Test]
    public void WaterMovementInnateTest()
    {
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 6, leadership: 6) with
            {
                MoveAbility = UnitMoveAbility.Water
            };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = BuildStack(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition));

        WorldMovementCalculator.MovementProfile profile = WorldMovementCalculator.GetMovementProfile(stack, definitions);

        Assert.That(profile, Is.EqualTo(new WorldMovementCalculator.MovementProfile(
            MoveAbility: UnitMoveAbility.Water,
            IsWaterOnly: false,
            IsLeaderDead: false,
            IsThief: false,
            IsIllusion: false,
            IsRodPlanter: false)));
    }

    [Test]
    public void ForestMovementInnateTest()
    {
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 6, leadership: 6) with
            {
                MoveAbility = UnitMoveAbility.Forest
            };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = BuildStack(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition));

        WorldMovementCalculator.MovementProfile profile = WorldMovementCalculator.GetMovementProfile(stack, definitions);

        Assert.That(profile, Is.EqualTo(new WorldMovementCalculator.MovementProfile(
            MoveAbility: UnitMoveAbility.Forest,
            IsWaterOnly: false,
            IsLeaderDead: false,
            IsThief: false,
            IsIllusion: false,
            IsRodPlanter: false)));
    }

    [Test]
    public void WaterMovementModifierTest()
    {
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        UnitModifierDefinition waterModifier = TestHelpers.SimpleModifier("water-modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                MoveAbility = UnitMoveAbility.Water
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnitModifier(waterModifier)
            .Build();

        WorldStack stack = BuildStack(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Modifiers = [UnitModifier.Permanent(waterModifier.Id)] });

        WorldMovementCalculator.MovementProfile profile = WorldMovementCalculator.GetMovementProfile(stack, definitions);

        Assert.That(profile, Is.EqualTo(new WorldMovementCalculator.MovementProfile(
            MoveAbility: UnitMoveAbility.Water,
            IsWaterOnly: false,
            IsLeaderDead: false,
            IsThief: false,
            IsIllusion: false,
            IsRodPlanter: false)));
    }

    [Test]
    public void ForestMovementModifierTest()
    {
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        UnitModifierDefinition forestModifier = TestHelpers.SimpleModifier("forest-modifier") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                MoveAbility = UnitMoveAbility.Forest
            }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnitModifier(forestModifier)
            .Build();

        WorldStack stack = BuildStack(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Modifiers = [UnitModifier.Permanent(forestModifier.Id)] });

        WorldMovementCalculator.MovementProfile profile = WorldMovementCalculator.GetMovementProfile(stack, definitions);

        Assert.That(profile, Is.EqualTo(new WorldMovementCalculator.MovementProfile(
            MoveAbility: UnitMoveAbility.Forest,
            IsWaterOnly: false,
            IsLeaderDead: false,
            IsThief: false,
            IsIllusion: false,
            IsRodPlanter: false)));
    }

    [Test]
    public void WaterOnlyProfileTest()
    {
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 6, leadership: 6) with
            {
                IsWaterOnly = true
            };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = BuildStack(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition));

        WorldMovementCalculator.MovementProfile profile = WorldMovementCalculator.GetMovementProfile(stack, definitions);

        Assert.That(profile, Is.EqualTo(new WorldMovementCalculator.MovementProfile(
            MoveAbility: UnitMoveAbility.None,
            IsWaterOnly: true,
            IsLeaderDead: false,
            IsThief: false,
            IsIllusion: false,
            IsRodPlanter: false)));
    }

    [Test]
    public void DeadLeaderProfileTest()
    {
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .Build();

        WorldStack stack = BuildStack(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with { Hitpoints = 0 });

        WorldMovementCalculator.MovementProfile profile = WorldMovementCalculator.GetMovementProfile(stack, definitions);

        Assert.That(profile, Is.EqualTo(new WorldMovementCalculator.MovementProfile(
            MoveAbility: UnitMoveAbility.None,
            IsWaterOnly: false,
            IsLeaderDead: true,
            IsThief: false,
            IsIllusion: false,
            IsRodPlanter: false)));
    }

    [Test]
    public void NonLeaderMovementTest()
    {
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        UnitDefinition soldierDefinition = TestHelpers.SimpleUnitDefinition("soldier", maxHitpoints: 10, initiative: 10, damage: 10) with
        {
            MoveAbility = UnitMoveAbility.Flying
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnit(soldierDefinition)
            .Build();

        WorldStack stack = BuildStack(
            TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition),
            TestHelpers.SimpleUnit(new WorldUnitId("soldier"), soldierDefinition));

        WorldMovementCalculator.MovementProfile profile = WorldMovementCalculator.GetMovementProfile(stack, definitions);

        Assert.That(profile, Is.EqualTo(new WorldMovementCalculator.MovementProfile(
            MoveAbility: UnitMoveAbility.None,
            IsWaterOnly: false,
            IsLeaderDead: false,
            IsThief: false,
            IsIllusion: false,
            IsRodPlanter: false)));
    }

    [Test]
    public void GetMovementCostTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            ".+^~="
        ]);

        WorldMovementCalculator.MovementProfile profile = new(MoveAbility: UnitMoveAbility.None, IsWaterOnly: false, IsLeaderDead: false, IsThief: false, IsIllusion: false, IsRodPlanter: false);

        GlobalVariables globals = new();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(0, 0), profile, globals), Is.EqualTo(2));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(1, 0), profile, globals), Is.EqualTo(4));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(2, 0), profile, globals), Is.EqualTo(int.MaxValue));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(3, 0), profile, globals), Is.EqualTo(6));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(4, 0), profile, globals), Is.EqualTo(1));
        }
    }

    [Test]
    public void WaterBonusCostTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            ".+^~="
        ]);

        WorldMovementCalculator.MovementProfile profile = new(MoveAbility: UnitMoveAbility.Water, IsWaterOnly: false, IsLeaderDead: false, IsThief: false, IsIllusion: false, IsRodPlanter: false);

        GlobalVariables globals = new();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(0, 0), profile, globals), Is.EqualTo(2));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(1, 0), profile, globals), Is.EqualTo(4));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(2, 0), profile, globals), Is.EqualTo(int.MaxValue));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(3, 0), profile, globals), Is.EqualTo(2));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(4, 0), profile, globals), Is.EqualTo(1));
        }
    }

    [Test]
    public void ForestBonusCostTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            ".+^~="
        ]);

        WorldMovementCalculator.MovementProfile profile = new(MoveAbility: UnitMoveAbility.Forest, IsWaterOnly: false, IsLeaderDead: false, IsThief: false, IsIllusion: false, IsRodPlanter: false);

        GlobalVariables globals = new();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(0, 0), profile, globals), Is.EqualTo(2));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(1, 0), profile, globals), Is.EqualTo(2));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(2, 0), profile, globals), Is.EqualTo(int.MaxValue));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(3, 0), profile, globals), Is.EqualTo(6));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(4, 0), profile, globals), Is.EqualTo(1));
        }
    }

    [Test]
    public void ForestAndWaterBonusCostTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            ".+^~="
        ]);

        WorldMovementCalculator.MovementProfile profile = new(MoveAbility: UnitMoveAbility.Forest | UnitMoveAbility.Water, IsWaterOnly: false, IsLeaderDead: false, IsThief: false, IsIllusion: false, IsRodPlanter: false);

        GlobalVariables globals = new();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(0, 0), profile, globals), Is.EqualTo(2));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(1, 0), profile, globals), Is.EqualTo(2));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(2, 0), profile, globals), Is.EqualTo(int.MaxValue));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(3, 0), profile, globals), Is.EqualTo(2));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(4, 0), profile, globals), Is.EqualTo(1));
        }
    }

    [Test]
    public void PlainBonusCostTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            ".+^~="
        ]);

        WorldMovementCalculator.MovementProfile profile = new(MoveAbility: UnitMoveAbility.Plain | UnitMoveAbility.Forest, IsWaterOnly: false, IsLeaderDead: false, IsThief: false, IsIllusion: false, IsRodPlanter: false);

        GlobalVariables globals = new();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(0, 0), profile, globals), Is.EqualTo(2));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(1, 0), profile, globals), Is.EqualTo(2));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(2, 0), profile, globals), Is.EqualTo(int.MaxValue));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(3, 0), profile, globals), Is.EqualTo(6));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(4, 0), profile, globals), Is.EqualTo(2));
        }
    }

    [Test]
    public void FlyingCostTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            ".+^~="
        ]);

        WorldMovementCalculator.MovementProfile profile = new(MoveAbility: UnitMoveAbility.Flying, IsWaterOnly: false, IsLeaderDead: false, IsThief: false, IsIllusion: false, IsRodPlanter: false);

        GlobalVariables globals = new();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(0, 0), profile, globals), Is.EqualTo(2));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(1, 0), profile, globals), Is.EqualTo(2));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(2, 0), profile, globals), Is.EqualTo(int.MaxValue));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(3, 0), profile, globals), Is.EqualTo(2));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(4, 0), profile, globals), Is.EqualTo(2));
        }
    }

    [Test]
    public void WaterOnlyCostTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            "~~~.",
            "~~~~",
            "~~~~"
        ]);

        WorldMovementCalculator.MovementProfile profile = new(MoveAbility: UnitMoveAbility.None, IsWaterOnly: true, IsLeaderDead: false, IsThief: false, IsIllusion: false, IsRodPlanter: false);

        GlobalVariables globals = new();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(1, 1), profile, globals), Is.EqualTo(2));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(2, 1), profile, globals), Is.EqualTo(int.MaxValue));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(3, 0), profile, globals), Is.EqualTo(int.MaxValue));
        }
    }

    [Test]
    public void DeadLeaderCostTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            ".+^~="
        ]);

        WorldMovementCalculator.MovementProfile profile = new(MoveAbility: UnitMoveAbility.None, IsWaterOnly: false, IsLeaderDead: true, IsThief: false, IsIllusion: false, IsRodPlanter: false);

        GlobalVariables globals = new();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(0, 0), profile, globals), Is.EqualTo(4));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(1, 0), profile, globals), Is.EqualTo(8));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(2, 0), profile, globals), Is.EqualTo(int.MaxValue));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(3, 0), profile, globals), Is.EqualTo(12));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(4, 0), profile, globals), Is.EqualTo(4));
        }
    }

    [Test]
    public void DeadLeaderFlyingCostTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            ".+^~="
        ]);

        WorldMovementCalculator.MovementProfile profile = new(MoveAbility: UnitMoveAbility.Flying, IsWaterOnly: false, IsLeaderDead: true, IsThief: false, IsIllusion: false, IsRodPlanter: false);

        GlobalVariables globals = new();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(0, 0), profile, globals), Is.EqualTo(4));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(1, 0), profile, globals), Is.EqualTo(8));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(2, 0), profile, globals), Is.EqualTo(int.MaxValue));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(3, 0), profile, globals), Is.EqualTo(12));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(4, 0), profile, globals), Is.EqualTo(4));
        }
    }

    [Test]
    public void IsPassableTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            ".+^~="
        ]);

        WorldMovementCalculator.MovementProfile profile = new(MoveAbility: UnitMoveAbility.None, IsWaterOnly: false, IsLeaderDead: false, IsThief: false, IsIllusion: false, IsRodPlanter: false);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(WorldMovementCalculator.IsPassable(map, new WorldPosition(0, 0), profile), Is.True);
            Assert.That(WorldMovementCalculator.IsPassable(map, new WorldPosition(1, 0), profile), Is.True);
            Assert.That(WorldMovementCalculator.IsPassable(map, new WorldPosition(2, 0), profile), Is.False);
            Assert.That(WorldMovementCalculator.IsPassable(map, new WorldPosition(3, 0), profile), Is.True);
            Assert.That(WorldMovementCalculator.IsPassable(map, new WorldPosition(4, 0), profile), Is.True);
        }
    }

    [Test]
    public void IsPassableWaterOnlyTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            ".+^~~~="
        ]);

        WorldMovementCalculator.MovementProfile profile = new(MoveAbility: UnitMoveAbility.None, IsWaterOnly: true, IsLeaderDead: false, IsThief: false, IsIllusion: false, IsRodPlanter: false);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(WorldMovementCalculator.IsPassable(map, new WorldPosition(0, 0), profile), Is.False);
            Assert.That(WorldMovementCalculator.IsPassable(map, new WorldPosition(1, 0), profile), Is.False);
            Assert.That(WorldMovementCalculator.IsPassable(map, new WorldPosition(2, 0), profile), Is.False);
            Assert.That(WorldMovementCalculator.IsPassable(map, new WorldPosition(3, 0), profile), Is.False);
            Assert.That(WorldMovementCalculator.IsPassable(map, new WorldPosition(4, 0), profile), Is.True);
            Assert.That(WorldMovementCalculator.IsPassable(map, new WorldPosition(5, 0), profile), Is.False);
            Assert.That(WorldMovementCalculator.IsPassable(map, new WorldPosition(6, 0), profile), Is.False);
        }
    }

    [Test]
    public void MovementCostsTest()
    {
        WorldMap map = TestHelpers.BuildMap([
            ".+^~="
        ]);

        GlobalVariables globals = new()
        {
            MovementCosts = new WorldMovementCosts(
                Plain: 11,
                PlainLeaderDead: 12,
                Road: 13,
                Forest: 14,
                ForestLeaderDead: 15,
                ForestWithAbility: 16,
                Water: 17,
                WaterLeaderDead: 18,
                WaterWithAbility: 19,
                WaterOnly: 20)
        };

        WorldMovementCalculator.MovementProfile profile = new(MoveAbility: UnitMoveAbility.None, IsWaterOnly: false, IsLeaderDead: false, IsThief: false, IsIllusion: false, IsRodPlanter: false);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(0, 0), profile, globals), Is.EqualTo(11));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(1, 0), profile, globals), Is.EqualTo(14));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(2, 0), profile, globals), Is.EqualTo(int.MaxValue));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(3, 0), profile, globals), Is.EqualTo(17));
            Assert.That(WorldMovementCalculator.GetMovementCost(map, new WorldPosition(4, 0), profile, globals), Is.EqualTo(13));
        }
    }

    [Test]
    public void BoostSpellStrengthTest()
    {
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
            movementPoints: 6, leadership: 6);
        UnitModifierDefinition blessing = TestHelpers.SimpleModifier("blessing") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with
            {
                MoveAbility = UnitMoveAbility.Forest,
                LeaderAbilities = LeaderAbility.Rod
            }
        };
        UnitModifierDefinition weaker = TestHelpers.SimpleModifier("weaker") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { BoostSpellStrengthPercent = -60 }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnitModifier(blessing)
            .AddUnitModifier(weaker)
            .Build();

        WorldStack stack = BuildStack(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with
        {
            Modifiers = [UnitModifier.FromSpell(blessing.Id, 2, null), UnitModifier.Permanent(weaker.Id)]
        });
        WorldStack weakestStack = BuildStack(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with
        {
            Modifiers = [UnitModifier.FromSpell(blessing.Id, 2, null), UnitModifier.Permanent(weaker.Id), UnitModifier.Permanent(weaker.Id)]
        });

        WorldMovementCalculator.MovementProfile profile = WorldMovementCalculator.GetMovementProfile(stack, definitions);
        WorldMovementCalculator.MovementProfile weakestProfile = WorldMovementCalculator.GetMovementProfile(weakestStack, definitions);

        Assert.That(profile, Is.EqualTo(new WorldMovementCalculator.MovementProfile(
            MoveAbility: UnitMoveAbility.Forest,
            IsWaterOnly: false,
            IsLeaderDead: false,
            IsThief: false,
            IsIllusion: false,
            IsRodPlanter: true)));
        Assert.That(weakestProfile, Is.EqualTo(new WorldMovementCalculator.MovementProfile(
            MoveAbility: UnitMoveAbility.None,
            IsWaterOnly: false,
            IsLeaderDead: false,
            IsThief: false,
            IsIllusion: false,
            IsRodPlanter: false)));
    }

    [Test]
    public void RemovedMoveAbilityTest()
    {
        UnitDefinition leaderDefinition = TestHelpers.SimpleLeaderDefinition(
                TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
                movementPoints: 6, leadership: 6) with
            {
                MoveAbility = UnitMoveAbility.Flying
            };
        UnitModifierDefinition forestModifier = TestHelpers.SimpleModifier("forest") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { MoveAbility = UnitMoveAbility.Forest }
        };
        UnitModifierDefinition roadModifier = TestHelpers.SimpleModifier("road") with
        {
            Effects = TestHelpers.SimpleModifierEffects() with { RemovedMoveAbility = UnitMoveAbility.Plain | UnitMoveAbility.Forest }
        };

        IGameDefinitionProvider definitions = new TestGameDefinitionProviderBuilder()
            .AddUnit(leaderDefinition)
            .AddUnitModifier(forestModifier)
            .AddUnitModifier(roadModifier)
            .Build();

        WorldStack stack = BuildStack(TestHelpers.SimpleUnit(new WorldUnitId("leader"), leaderDefinition) with
        {
            Modifiers = [UnitModifier.Permanent(roadModifier.Id), UnitModifier.Permanent(forestModifier.Id)]
        });

        WorldMovementCalculator.MovementProfile profile = WorldMovementCalculator.GetMovementProfile(stack, definitions);

        Assert.That(profile, Is.EqualTo(new WorldMovementCalculator.MovementProfile(
            MoveAbility: UnitMoveAbility.Water,
            IsWaterOnly: false,
            IsLeaderDead: false,
            IsThief: false,
            IsIllusion: false,
            IsRodPlanter: false)));
    }
}
