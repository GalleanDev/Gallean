using Gallean.Engine;

namespace Gallean.Client.Tests;

public sealed class AttackReachDiagramBuilderTests
{
    [Test]
    public void ChanceTest()
    {
        UnitAttackReachPreview preview = new(
            TargetsAllies: false,
            AttackerPosition: GridPosition.BackBottom,
            TargetPosition: null,
            Tiles:
            [
                new UnitAttackReachTile(GridPosition.FrontBottom, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.Always),
                new UnitAttackReachTile(GridPosition.FrontCenter, IsOccupied: false, UnitAttackReachability.None, UnitAttackHitType.None),
                new UnitAttackReachTile(GridPosition.BackBottom, IsOccupied: true, UnitAttackReachability.None, UnitAttackHitType.Chance)
            ],
            ChancePercent: 50,
            RandomHitCount: 0,
            ChainPositions: [],
            UnitAttackReachCondition.None);

        AttackReachDiagram diagram = AttackReachDiagramBuilder.Build(preview, BattleSide.Attacker);

        Assert.That(diagram, Is.EqualTo(new AttackReachDiagram(
            AttackerSide: BattleSide.Attacker,
            AttackerPosition: GridPosition.BackBottom,
            TargetSide: BattleSide.Defender,
            TargetPosition: null,
            Tiles:
            [
                new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid),
                new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.None, AttackReachTileOutline.None),
                new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.Partial, AttackReachTileOutline.Muted)
            ],
            HitColor: Theme.Parchment.BarHitpointsFillColor,
            PartialShare: 0.5,
            RandomHitCount: 0,
            ChainPositions: [],
            ConditionIcon: null)));
    }

    [Test]
    public void RandomChainTest()
    {
        UnitAttackReachPreview preview = new(
            TargetsAllies: false,
            AttackerPosition: GridPosition.BackBottom,
            TargetPosition: GridPosition.FrontBottom,
            Tiles:
            [
                new UnitAttackReachTile(GridPosition.FrontBottom, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.Always),
                new UnitAttackReachTile(GridPosition.FrontCenter, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.Random),
                new UnitAttackReachTile(GridPosition.FrontTop, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.Random)
            ],
            ChancePercent: 0,
            RandomHitCount: 2,
            ChainPositions: [GridPosition.FrontCenter, GridPosition.FrontTop],
            UnitAttackReachCondition.None);

        AttackReachDiagram diagram = AttackReachDiagramBuilder.Build(preview, BattleSide.Attacker);

        Assert.That(diagram, Is.EqualTo(new AttackReachDiagram(
            AttackerSide: BattleSide.Attacker,
            AttackerPosition: GridPosition.BackBottom,
            TargetSide: BattleSide.Defender,
            TargetPosition: GridPosition.FrontBottom,
            Tiles:
            [
                new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid),
                new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.Hatched, AttackReachTileOutline.Solid),
                new AttackReachTile(GridPosition.FrontTop, AttackReachTileFill.Hatched, AttackReachTileOutline.Solid)
            ],
            HitColor: Theme.Parchment.BarHitpointsFillColor,
            PartialShare: 0.0,
            RandomHitCount: 2,
            ChainPositions: [GridPosition.FrontCenter, GridPosition.FrontTop],
            ConditionIcon: null)));
    }

    [Test]
    public void InitiativeConditionTest()
    {
        UnitAttackReachPreview preview = new(
            TargetsAllies: false,
            AttackerPosition: GridPosition.FrontBottom,
            TargetPosition: GridPosition.FrontBottom,
            Tiles:
            [
                new UnitAttackReachTile(GridPosition.FrontBottom, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.Always),
                new UnitAttackReachTile(GridPosition.BackBottom, IsOccupied: true, UnitAttackReachability.Conditional, UnitAttackHitType.None)
            ],
            ChancePercent: 0,
            RandomHitCount: 0,
            ChainPositions: [],
            UnitAttackReachCondition.Initiative);

        AttackReachDiagram diagram = AttackReachDiagramBuilder.Build(preview, BattleSide.Defender);

        Assert.That(diagram, Is.EqualTo(new AttackReachDiagram(
            AttackerSide: BattleSide.Defender,
            AttackerPosition: GridPosition.FrontBottom,
            TargetSide: BattleSide.Attacker,
            TargetPosition: GridPosition.FrontBottom,
            Tiles:
            [
                new AttackReachTile(GridPosition.FrontBottom, AttackReachTileFill.Solid, AttackReachTileOutline.Solid),
                new AttackReachTile(GridPosition.BackBottom, AttackReachTileFill.None, AttackReachTileOutline.Dashed)
            ],
            HitColor: Theme.Parchment.BarHitpointsFillColor,
            PartialShare: 0.0,
            RandomHitCount: 0,
            ChainPositions: [],
            ConditionIcon: IconMoniker.Initiative)));
    }

    [Test]
    public void AlliesTest()
    {
        UnitAttackReachPreview preview = new(
            TargetsAllies: true,
            AttackerPosition: GridPosition.BackCenter,
            TargetPosition: GridPosition.FrontCenter,
            Tiles:
            [
                new UnitAttackReachTile(GridPosition.FrontCenter, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.Always),
                new UnitAttackReachTile(GridPosition.BackCenter, IsOccupied: true, UnitAttackReachability.Always, UnitAttackHitType.None)
            ],
            ChancePercent: 0,
            RandomHitCount: 0,
            ChainPositions: [],
            UnitAttackReachCondition.None);

        AttackReachDiagram diagram = AttackReachDiagramBuilder.Build(preview, BattleSide.Attacker);

        Assert.That(diagram, Is.EqualTo(new AttackReachDiagram(
            AttackerSide: BattleSide.Attacker,
            AttackerPosition: GridPosition.BackCenter,
            TargetSide: BattleSide.Attacker,
            TargetPosition: GridPosition.FrontCenter,
            Tiles:
            [
                new AttackReachTile(GridPosition.FrontCenter, AttackReachTileFill.Solid, AttackReachTileOutline.Solid),
                new AttackReachTile(GridPosition.BackCenter, AttackReachTileFill.None, AttackReachTileOutline.Solid)
            ],
            HitColor: Theme.Parchment.IncreaseColor,
            PartialShare: 0.0,
            RandomHitCount: 0,
            ChainPositions: [],
            ConditionIcon: null)));
    }
}
