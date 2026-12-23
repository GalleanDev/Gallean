using System.Collections.Immutable;

namespace Gallean.Engine.Tests;

public sealed class UnitAttackReachCalculatorTests
{
    [Test]
    public void AdjacentTest()
    {
        UnitAttackReach reach = UnitAttackReach.Adjacent;

        ImmutableArray<UnitAttackReachPreview> previews = UnitAttackReachCalculator.GetPreviews(reach, UnitAttackType.Damage, levelDifference: 0);

        Assert.That(previews, Is.EqualTo(
        [
            new UnitAttackReachPreview(
                TargetsAllies: false,
                AttackerPosition: GridPosition.FrontBottom,
                TargetPosition: GridPosition.FrontBottom,
                Tiles:
                [
                    new UnitAttackReachTile(GridPosition.FrontBottom, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.Always),
                    new UnitAttackReachTile(GridPosition.FrontCenter, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.None),
                    new UnitAttackReachTile(GridPosition.FrontTop, IsOccupied: true, UnitAttackReachability.None, UnitAttackHitType.None),
                    new UnitAttackReachTile(GridPosition.BackBottom, IsOccupied: true, UnitAttackReachability.None, UnitAttackHitType.None),
                    new UnitAttackReachTile(GridPosition.BackCenter, IsOccupied: true, UnitAttackReachability.None, UnitAttackHitType.None),
                    new UnitAttackReachTile(GridPosition.BackTop, IsOccupied: true, UnitAttackReachability.None, UnitAttackHitType.None)
                ],
                ChancePercent: 0,
                RandomHitCount: 0,
                ChainPositions: [],
                UnitAttackReachCondition.None)
        ]));
    }

    [Test]
    public void AllUncoveredTest()
    {
        UnitAttackReach reach = new(
            IsMelee: false,
            UnitAttackRange.Uncovered,
            new UnitAttackArea.AllReachable(),
            MaxTargets: 6,
            NameTextId: null,
            TargetsTextId: null);

        ImmutableArray<UnitAttackReachPreview> previews = UnitAttackReachCalculator.GetPreviews(reach, UnitAttackType.Damage, levelDifference: 0);

        Assert.That(previews, Is.EqualTo(
        [
            new UnitAttackReachPreview(
                TargetsAllies: false,
                AttackerPosition: GridPosition.BackBottom,
                TargetPosition: null,
                Tiles:
                [
                    new UnitAttackReachTile(GridPosition.FrontBottom, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.Always),
                    new UnitAttackReachTile(GridPosition.FrontCenter, IsOccupied: false, UnitAttackReachability.None, UnitAttackHitType.None),
                    new UnitAttackReachTile(GridPosition.FrontTop, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.Always),
                    new UnitAttackReachTile(GridPosition.BackBottom, IsOccupied: true, UnitAttackReachability.None, UnitAttackHitType.None),
                    new UnitAttackReachTile(GridPosition.BackCenter, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.Always),
                    new UnitAttackReachTile(GridPosition.BackTop, IsOccupied: true, UnitAttackReachability.None, UnitAttackHitType.None)
                ],
                ChancePercent: 0,
                RandomHitCount: 0,
                ChainPositions: [],
                UnitAttackReachCondition.None)
        ]));
    }

    [Test]
    public void RandomTargetsTest()
    {
        UnitAttackReach reach = new(
            IsMelee: false,
            UnitAttackRange.Any,
            new UnitAttackArea.RandomPick(UnitAttackPickType.Any, Count: 2, LevelsPerCount: null, IsChained: false, LargeUnitWeight: 1),
            MaxTargets: 3,
            NameTextId: null,
            TargetsTextId: null);

        ImmutableArray<UnitAttackReachPreview> previews = UnitAttackReachCalculator.GetPreviews(reach, UnitAttackType.Damage, levelDifference: 0);

        Assert.That(previews, Is.EqualTo(
        [
            new UnitAttackReachPreview(
                TargetsAllies: false,
                AttackerPosition: GridPosition.BackBottom,
                TargetPosition: GridPosition.FrontBottom,
                Tiles:
                [
                    new UnitAttackReachTile(GridPosition.FrontBottom, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.Always),
                    new UnitAttackReachTile(GridPosition.FrontCenter, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.Random),
                    new UnitAttackReachTile(GridPosition.FrontTop, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.Random),
                    new UnitAttackReachTile(GridPosition.BackBottom, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.Random),
                    new UnitAttackReachTile(GridPosition.BackCenter, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.Random),
                    new UnitAttackReachTile(GridPosition.BackTop, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.Random)
                ],
                ChancePercent: 0,
                RandomHitCount: 2,
                ChainPositions: [],
                UnitAttackReachCondition.None)
        ]));
    }

    [Test]
    public void WhenWoundedTest()
    {
        UnitAttackReach reach = new(
            IsMelee: true,
            UnitAttackRange.Adjacent,
            new UnitAttackArea.WhenWounded(HitpointsPercent: 50, new UnitAttackArea.AllReachable()),
            MaxTargets: 3,
            NameTextId: null,
            TargetsTextId: null);

        ImmutableArray<UnitAttackReachPreview> previews = UnitAttackReachCalculator.GetPreviews(reach, UnitAttackType.Damage, levelDifference: 0);

        Assert.That(previews, Is.EqualTo(
        [
            new UnitAttackReachPreview(
                TargetsAllies: false,
                AttackerPosition: GridPosition.FrontCenter,
                TargetPosition: GridPosition.FrontCenter,
                Tiles:
                [
                    new UnitAttackReachTile(GridPosition.FrontBottom, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.Conditional),
                    new UnitAttackReachTile(GridPosition.FrontCenter, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.Always),
                    new UnitAttackReachTile(GridPosition.FrontTop, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.Conditional),
                    new UnitAttackReachTile(GridPosition.BackBottom, IsOccupied: true, UnitAttackReachability.None, UnitAttackHitType.None),
                    new UnitAttackReachTile(GridPosition.BackCenter, IsOccupied: true, UnitAttackReachability.None, UnitAttackHitType.None),
                    new UnitAttackReachTile(GridPosition.BackTop, IsOccupied: true, UnitAttackReachability.None, UnitAttackHitType.None)
                ],
                ChancePercent: 0,
                RandomHitCount: 0,
                ChainPositions: [],
                UnitAttackReachCondition.Hitpoints)
        ]));
    }

    [Test]
    public void HealTest()
    {
        UnitAttackReach reach = UnitAttackReach.Any;

        ImmutableArray<UnitAttackReachPreview> previews = UnitAttackReachCalculator.GetPreviews(reach, UnitAttackType.Heal, levelDifference: 0);

        Assert.That(previews, Is.EqualTo(
        [
            new UnitAttackReachPreview(
                TargetsAllies: true,
                AttackerPosition: GridPosition.BackCenter,
                TargetPosition: GridPosition.FrontCenter,
                Tiles:
                [
                    new UnitAttackReachTile(GridPosition.FrontBottom, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.None),
                    new UnitAttackReachTile(GridPosition.FrontCenter, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.Always),
                    new UnitAttackReachTile(GridPosition.FrontTop, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.None),
                    new UnitAttackReachTile(GridPosition.BackBottom, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.None),
                    new UnitAttackReachTile(GridPosition.BackCenter, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.None),
                    new UnitAttackReachTile(GridPosition.BackTop, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.None)
                ],
                ChancePercent: 0,
                RandomHitCount: 0,
                ChainPositions: [],
                UnitAttackReachCondition.None)
        ]));
    }
}
