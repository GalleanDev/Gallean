using Avalonia;

namespace Gallean.Client.Tests;

public sealed class BattleHitTesterTests
{
    [Test]
    public void PointInsideTargetTest()
    {
        Rect bounds = new(100, 100, 60, 120);
        Rect marker = new(100, 200, 60, 20);
        BattleRenderState.HitTarget[] targets = [new(new BattleGridTile(BattleSide.Attacker, GridPosition.FrontBottom), bounds, marker)];

        Assert.That(BattleHitTester.HitTest(targets, bounds.Center), Is.EqualTo(new BattleGridTile(BattleSide.Attacker, GridPosition.FrontBottom)));
        Assert.That(BattleHitTester.HitTest(targets, new Point(0, 0)), Is.Null);
    }

    [Test]
    public void TopmostTargetTest()
    {
        Rect bounds = new(100, 100, 60, 120);
        Rect marker = new(100, 200, 60, 20);

        BattleRenderState.HitTarget[] targets =
        [
            new(new BattleGridTile(BattleSide.Attacker, GridPosition.FrontBottom), bounds, marker),
            new(new BattleGridTile(BattleSide.Defender, GridPosition.FrontTop), bounds, marker)
        ];

        Assert.That(BattleHitTester.HitTest(targets, bounds.Center), Is.EqualTo(new BattleGridTile(BattleSide.Defender, GridPosition.FrontTop)));
    }

    [Test]
    public void NoTargetTest()
    {
        Assert.That(BattleHitTester.HitTest([], new Point(100, 100)), Is.Null);
    }

    [Test]
    public void EnclosedTargetTest()
    {
        Rect outer = new(100, 100, 200, 400);
        Rect outerMarker = new(100, 480, 200, 40);
        Rect inner = new(140, 200, 60, 120);
        Rect innerMarker = new(140, 300, 60, 20);

        BattleRenderState.HitTarget[] targets =
        [
            new(new BattleGridTile(BattleSide.Attacker, GridPosition.FrontBottom), outer, outerMarker),
            new(new BattleGridTile(BattleSide.Defender, GridPosition.FrontTop), inner, innerMarker)
        ];

        Assert.That(BattleHitTester.HitTest(targets, inner.Center), Is.EqualTo(new BattleGridTile(BattleSide.Defender, GridPosition.FrontTop)));
    }

    [Test]
    public void LaterDrawnEncloserTest()
    {
        Rect inner = new(140, 200, 60, 120);
        Rect innerMarker = new(140, 300, 60, 20);
        Rect outer = new(100, 100, 200, 400);
        Rect outerMarker = new(100, 480, 200, 40);

        BattleRenderState.HitTarget[] targets =
        [
            new(new BattleGridTile(BattleSide.Attacker, GridPosition.FrontBottom), inner, innerMarker),
            new(new BattleGridTile(BattleSide.Defender, GridPosition.FrontTop), outer, outerMarker)
        ];

        Assert.That(BattleHitTester.HitTest(targets, inner.Center), Is.EqualTo(new BattleGridTile(BattleSide.Attacker, GridPosition.FrontBottom)));
    }

    [Test]
    public void OuterOnlyRegionTest()
    {
        Rect outer = new(100, 100, 200, 400);
        Rect outerMarker = new(100, 480, 200, 40);
        Rect inner = new(140, 200, 60, 120);
        Rect innerMarker = new(140, 300, 60, 20);

        BattleRenderState.HitTarget[] targets =
        [
            new(new BattleGridTile(BattleSide.Attacker, GridPosition.FrontBottom), outer, outerMarker),
            new(new BattleGridTile(BattleSide.Defender, GridPosition.FrontTop), inner, innerMarker)
        ];

        Assert.That(BattleHitTester.HitTest(targets, new Point(110, 110)), Is.EqualTo(new BattleGridTile(BattleSide.Attacker, GridPosition.FrontBottom)));
    }

    [Test]
    public void OverlappingSmallerTest()
    {
        Rect large = new(100, 100, 200, 400);
        Rect largeMarker = new(100, 480, 200, 40);
        Rect small = new(260, 300, 80, 120);
        Rect smallMarker = new(260, 400, 80, 20);

        BattleRenderState.HitTarget[] targets =
        [
            new(new BattleGridTile(BattleSide.Attacker, GridPosition.FrontBottom), small, smallMarker),
            new(new BattleGridTile(BattleSide.Defender, GridPosition.FrontTop), large, largeMarker)
        ];

        Assert.That(BattleHitTester.HitTest(targets, new Point(280, 350)), Is.EqualTo(new BattleGridTile(BattleSide.Attacker, GridPosition.FrontBottom)));
    }

    [Test]
    public void LargerRegionOnlyTest()
    {
        Rect large = new(100, 100, 200, 400);
        Rect largeMarker = new(100, 480, 200, 40);
        Rect small = new(260, 300, 80, 120);
        Rect smallMarker = new(260, 400, 80, 20);

        BattleRenderState.HitTarget[] targets =
        [
            new(new BattleGridTile(BattleSide.Attacker, GridPosition.FrontBottom), small, smallMarker),
            new(new BattleGridTile(BattleSide.Defender, GridPosition.FrontTop), large, largeMarker)
        ];

        Assert.That(BattleHitTester.HitTest(targets, new Point(150, 150)), Is.EqualTo(new BattleGridTile(BattleSide.Defender, GridPosition.FrontTop)));
    }

    [Test]
    public void MarkerOverBodyTest()
    {
        Rect back = new(150, 0, 80, 230);
        Rect backMarker = new(150, 190, 80, 30);
        Rect front = new(120, 150, 80, 150);
        Rect frontMarker = new(120, 280, 80, 30);

        BattleRenderState.HitTarget[] targets =
        [
            new(new BattleGridTile(BattleSide.Attacker, GridPosition.BackCenter), back, backMarker),
            new(new BattleGridTile(BattleSide.Attacker, GridPosition.FrontCenter), front, frontMarker)
        ];

        Assert.That(BattleHitTester.HitTest(targets, new Point(190, 205)), Is.EqualTo(new BattleGridTile(BattleSide.Attacker, GridPosition.BackCenter)));
    }

    [Test]
    public void TopmostMarkerTest()
    {
        Rect firstMarker = new(100, 100, 100, 40);
        Rect secondMarker = new(180, 100, 100, 40);

        BattleRenderState.HitTarget[] targets =
        [
            new(new BattleGridTile(BattleSide.Attacker, GridPosition.FrontCenter), new Rect(100, 0, 100, 100), firstMarker),
            new(new BattleGridTile(BattleSide.Attacker, GridPosition.FrontBottom), new Rect(180, 0, 100, 100), secondMarker)
        ];

        Assert.That(BattleHitTester.HitTest(targets, new Point(150, 120)), Is.EqualTo(new BattleGridTile(BattleSide.Attacker, GridPosition.FrontCenter)));
        Assert.That(BattleHitTester.HitTest(targets, new Point(190, 120)), Is.EqualTo(new BattleGridTile(BattleSide.Attacker, GridPosition.FrontBottom)));
    }

    [Test]
    public void MarkerCornerTest()
    {
        Rect body = new(0, 0, 400, 400);
        Rect bodyMarker = new(0, 380, 400, 40);
        Rect other = new(100, 200, 100, 100);
        Rect otherMarker = new(100, 300, 100, 40);

        BattleRenderState.HitTarget[] targets =
        [
            new(new BattleGridTile(BattleSide.Attacker, GridPosition.FrontCenter), body, bodyMarker),
            new(new BattleGridTile(BattleSide.Attacker, GridPosition.FrontBottom), other, otherMarker)
        ];

        Assert.That(BattleHitTester.HitTest(targets, new Point(102, 302)), Is.EqualTo(new BattleGridTile(BattleSide.Attacker, GridPosition.FrontCenter)));
        Assert.That(BattleHitTester.HitTest(targets, new Point(150, 320)), Is.EqualTo(new BattleGridTile(BattleSide.Attacker, GridPosition.FrontBottom)));
    }
}
