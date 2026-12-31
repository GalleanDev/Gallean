using Avalonia;
using Gallean.Configuration;

namespace Gallean.Client.Tests;

public sealed class BattleRenderLayoutTests
{
    private static Point GetFootPoint(BattlePosition battlePosition, GridPosition position, bool isLarge)
    {
        return BattleRenderLayout.GetFootPoint(new BattleGridFootprint(battlePosition, position, isLarge));
    }

    [Test]
    public void AttackerFootPointsTest()
    {
        Assert.That(GetFootPoint(BattlePosition.Left, GridPosition.FrontBottom, isLarge: false), Is.EqualTo(new Point(290.841, 372.666)));
        Assert.That(GetFootPoint(BattlePosition.Left, GridPosition.FrontCenter, isLarge: false), Is.EqualTo(new Point(432.741, 308.866)));
        Assert.That(GetFootPoint(BattlePosition.Left, GridPosition.FrontTop, isLarge: false), Is.EqualTo(new Point(542.741, 253.866)));
        Assert.That(GetFootPoint(BattlePosition.Left, GridPosition.BackBottom, isLarge: false), Is.EqualTo(new Point(185.241, 292.366)));
        Assert.That(GetFootPoint(BattlePosition.Left, GridPosition.BackCenter, isLarge: false), Is.EqualTo(new Point(322.741, 232.966)));
        Assert.That(GetFootPoint(BattlePosition.Left, GridPosition.BackTop, isLarge: false), Is.EqualTo(new Point(451.441, 196.666)));
    }

    [Test]
    public void DefenderFootPointsTest()
    {
        Assert.That(GetFootPoint(BattlePosition.Right, GridPosition.FrontBottom, isLarge: false), Is.EqualTo(new Point(385.441, 446.366)));
        Assert.That(GetFootPoint(BattlePosition.Right, GridPosition.FrontCenter, isLarge: false), Is.EqualTo(new Point(528.441, 381.466)));
        Assert.That(GetFootPoint(BattlePosition.Right, GridPosition.FrontTop, isLarge: false), Is.EqualTo(new Point(649.441, 314.366)));
        Assert.That(GetFootPoint(BattlePosition.Right, GridPosition.BackBottom, isLarge: false), Is.EqualTo(new Point(497.641, 540.966)));
        Assert.That(GetFootPoint(BattlePosition.Right, GridPosition.BackCenter, isLarge: false), Is.EqualTo(new Point(653.841, 477.166)));
        Assert.That(GetFootPoint(BattlePosition.Right, GridPosition.BackTop, isLarge: false), Is.EqualTo(new Point(759.441, 385.866)));
    }

    [Test]
    public void LargeFootPointsTest()
    {
        Assert.That(GetFootPoint(BattlePosition.Left, GridPosition.FrontCenter, isLarge: true), Is.EqualTo(new Point(380.216, 271.301)));
        Assert.That(GetFootPoint(BattlePosition.Right, GridPosition.FrontCenter, isLarge: true), Is.EqualTo(new Point(580.966, 419.031)));
    }

    [Test]
    public void GroundPlaneTest()
    {
        Assert.That(BattleRenderLayout.GroundNormal, Is.EqualTo(new Vector3D(0.0, -0.8116564171172348, 0.5841351389468137)));
        Assert.That(BattleRenderLayout.GroundDepthPerPixel, Is.EqualTo(1.7119326219665265));
        Assert.That(BattleRenderLayout.SceneDepthPerPixel, Is.EqualTo(1.3895010982914644));
        Assert.That(BattleRenderLayout.HeightPerPixel, Is.EqualTo(1.2320484122477664));
        Assert.That(BattleRenderLayout.SceneToGroundTransform, Is.EqualTo(new Matrix(0.004584425518456239, 0.0038259480900732887, -0.006410141098280686, 0.007960656903205124, 0.0, -0.0)));
    }

    [Test]
    public void MarkerBoundsTest()
    {
        BattleMarkerConfiguration configuration = new(0.4, 0.6);

        Assert.That(BattleRenderLayout.GetMarkerBounds(configuration, new BattleGridFootprint(BattlePosition.Left, GridPosition.BackTop, IsLarge: false)), Is.EqualTo(new Rect(402.86681018884616, 191.19432407553847, 97.14837962230764, 38.85935184892306)));
        Assert.That(BattleRenderLayout.GetMarkerBounds(configuration, new BattleGridFootprint(BattlePosition.Left, GridPosition.FrontCenter, IsLarge: false)), Is.EqualTo(new Rect(382.49183812639257, 299.9393100038427, 100.49832374721481, 46.74937999231462)));
        Assert.That(BattleRenderLayout.GetMarkerBounds(configuration, new BattleGridFootprint(BattlePosition.Right, GridPosition.BackBottom, IsLarge: false)), Is.EqualTo(new Rect(443.8743967952401, 524.1760380771441, 107.53320640951986, 64.51992384571192)));
    }

    [Test]
    public void LargeMarkerBoundsTest()
    {
        BattleMarkerConfiguration configuration = new(0.4, 0.6);

        Assert.That(BattleRenderLayout.GetMarkerBounds(configuration, new BattleGridFootprint(BattlePosition.Left, GridPosition.FrontTop, IsLarge: true)), Is.EqualTo(new Rect(416.39802818378917, 211.85660530104323, 183.2419436324217, 75.38678939791356)));
        Assert.That(BattleRenderLayout.GetMarkerBounds(configuration, new BattleGridFootprint(BattlePosition.Right, GridPosition.FrontBottom, IsLarge: true)), Is.EqualTo(new Rect(324.7811566965027, 432.8982575803849, 198.65168660699462, 112.60948483923019)));
    }

    [Test]
    public void BackgroundBoundsTest()
    {
        Assert.That(BattleRenderLayout.BackgroundBounds, Is.EqualTo(new Rect(-245.0, 0.0, 1440.0, 600.0)));
    }

    [Test]
    public void SceneHeightSuperUltraWideViewTest()
    {
        Assert.That(BattleRenderLayout.GetViewMatrix(5120, 1440), Is.EqualTo(new Matrix(2.4, 0.0, 0.0, 2.4, 1420, 0)));
    }

    [Test]
    public void SceneHeightWideScreenViewTest()
    {
        Assert.That(BattleRenderLayout.GetViewMatrix(1920, 1080), Is.EqualTo(new Matrix(1.8, 0, 0, 1.8, 105, 0)));
    }

    [Test]
    public void SceneHeightWideViewTest()
    {
        Assert.That(BattleRenderLayout.GetViewMatrix(1600, 1200), Is.EqualTo(new Matrix(2, 0, 0, 2, -150, 0)));
    }

    [Test]
    public void SceneHeightViewTest()
    {
        Assert.That(BattleRenderLayout.GetViewMatrix(500, 600), Is.EqualTo(new Matrix(1, 0, 0, 1, -225, 0)));
    }

    [Test]
    public void ScreenToSceneTest()
    {
        Point scene = BattleRenderLayout.ScreenToScene(new Point(-150, 240), 1600, 1200);

        Assert.That(scene, Is.EqualTo(new Point(0, 120)));
    }

    [Test]
    public void SmallMarkerRadiusTest()
    {
        BattleGridFootprint footprint = new(BattlePosition.Left, GridPosition.FrontCenter, IsLarge: false);

        Assert.That(BattleRenderLayout.GetMarkerRadius(footprint), Is.EqualTo(0.3));
    }

    [Test]
    public void LargeMarkerRadiusTest()
    {
        BattleGridFootprint footprint = new(BattlePosition.Left, GridPosition.FrontCenter, IsLarge: true);

        Assert.That(BattleRenderLayout.GetMarkerRadius(footprint), Is.EqualTo(0.556));
    }

    [Test]
    public void SmallUnitBoundsTest()
    {
        BattleGridFootprint footprint = new(BattlePosition.Left, GridPosition.FrontCenter, IsLarge: false);

        Assert.That(
            BattleRenderLayout.GetContentBounds(BattleRenderLayout.GetUnitPlacement(footprint), new Rect(365, 410, 100, 200)),
            Is.EqualTo(new Rect(391.461, 232.498, 103.2, 206.4)));
    }

    [Test]
    public void LargeUnitBoundsTest()
    {
        BattleGridFootprint footprint = new(BattlePosition.Left, GridPosition.FrontCenter, IsLarge: true);

        Assert.That(
            BattleRenderLayout.GetContentBounds(BattleRenderLayout.GetUnitPlacement(footprint), new Rect(365, 410, 100, 200)),
            Is.EqualTo(new Rect(357.521, 215.354, 102, 204)));
    }

    [Test]
    public void MarkerSpriteBoundsTest()
    {
        BattleGridFootprint footprint = new(BattlePosition.Left, GridPosition.FrontCenter, IsLarge: false);

        Assert.That(
            BattleRenderLayout.GetContentBounds(BattleRenderLayout.GetMarkerPlacement(footprint), new Rect(336, 278, 137, 68)),
            Is.EqualTo(new Rect(361.533, 292.354, 141.384, 70.176)));
    }

    [Test]
    public void ContentTransformTest()
    {
        BattleGridFootprint footprint = new(BattlePosition.Left, GridPosition.FrontCenter, IsLarge: false);

        Assert.That(
            BattleRenderLayout.GetContentTransform(BattleRenderLayout.GetMarkerPlacement(footprint)),
            Is.EqualTo(new Matrix(1.032, 0.0, 0.0, 1.032, 14.781, 5.458)));
    }

    [Test]
    public void CorpseBoundsTest()
    {
        BattleGridFootprint footprint = new(BattlePosition.Left, GridPosition.FrontCenter, IsLarge: false);

        Assert.That(
            BattleRenderLayout.GetContentBounds(BattleRenderLayout.GetCorpsePlacement(footprint), new Rect(-20, -10, 40, 20)),
            Is.EqualTo(new Rect(412.101, 298.546, 41.28, 20.64)));
    }

    [Test]
    public void PlaceholderBoundsTest()
    {
        BattleGridFootprint footprint = new(BattlePosition.Left, GridPosition.FrontCenter, IsLarge: false);

        Assert.That(
            BattleRenderLayout.GetPlaceholderBounds(footprint),
            Is.EqualTo(new Rect(391.461, 232.498, 82.56, 82.56)));
    }

    [Test]
    public void FrameBoundsTest()
    {
        BattleGridFootprint footprint = new(BattlePosition.Left, GridPosition.FrontCenter, IsLarge: false);

        Assert.That(
            BattleRenderLayout.GetFrameBounds(BattleRenderLayout.GetUnitPlacement(footprint), new Rect(365, 410, 100, 200)),
            Is.EqualTo(new Rect(391.461, 232.498, 103.2, 206.4)));
    }

    [Test]
    public void TopAnchoredFrameBoundsTest()
    {
        BattleGridFootprint footprint = new(BattlePosition.Right, GridPosition.BackBottom, IsLarge: true);

        Assert.That(
            BattleRenderLayout.GetFrameBounds(BattleRenderLayout.GetUnitPlacement(footprint), new Rect(300, 0, 200, 500)),
            Is.EqualTo(new Rect(418.639, 0, 223.4, 586.182)));
    }

    [Test]
    public void AttackerGridPlacementTest()
    {
        Assert.That(
            BattleRenderLayout.GetGridPlacement(BattlePosition.Left),
            Is.EqualTo(new AnimationPlacement(new Point(-27.259, -213.084), 1.02, new Point(377.741, 270.916))));
    }

    [Test]
    public void DefenderGridPlacementTest()
    {
        Assert.That(
            BattleRenderLayout.GetGridPlacement(BattlePosition.Right),
            Is.EqualTo(new AnimationPlacement(new Point(186.141, -54.684), 1.07, new Point(591.141, 429.316))));
    }
}
