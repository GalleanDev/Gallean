using Avalonia;

namespace Gallean.Client.Tests;

public sealed class WorldCameraTests
{
    private static WorldRenderState.StackMove CreateMove()
    {
        AssetAnimationKey.StackUnit unit = new(new UnitDefinitionId("leader"), AssetAnimationKey.StackUnitPose.Move, 6) { ModId = null };
        AssetAnimationKey.StackUnit turn = new(unit.DefinitionId, AssetAnimationKey.StackUnitPose.Move, 2) { ModId = null };

        return new WorldRenderState.StackMove(
            new WorldStackId("s1"),
            new AssetSoundKey.StackUnitMove(unit.DefinitionId, 1) { ModId = null },
            new AssetSpriteKey.StackBanner(1) { ModId = null },
            [
                new WorldRenderState.StackMoveStep(new WorldPosition(0, 0), 0, unit, null, null, TimeSpan.Zero),
                new WorldRenderState.StackMoveStep(new WorldPosition(1, 0), 1, turn, null, null, TimeSpan.FromMilliseconds(200)),
                new WorldRenderState.StackMoveStep(new WorldPosition(1, 1), 2, turn, null, null, TimeSpan.FromMilliseconds(400))
            ],
            Opacity: 1.0,
            IsObjective: false,
            Highlight: null);
    }

    [Test]
    public void FollowTracksSpriteAndTurnsAtBoundaryTest()
    {
        WorldRenderState.StackMove move = CreateMove();
        WorldCamera camera = new();

        for (int frame = 0; frame <= 96; frame++)
        {
            TimeSpan elapsed = TimeSpan.FromSeconds(frame / 240.0);
            camera.Follow(move, elapsed, dragging: false);
            Assert.That(camera.Center, Is.EqualTo(move.Sample(elapsed).Center));
        }

        Assert.That(move.Sample(TimeSpan.FromMilliseconds(199)).Step, Is.SameAs(move.Steps[0]));
        Assert.That(move.Sample(TimeSpan.FromMilliseconds(200)).Step, Is.SameAs(move.Steps[1]));
        Assert.That(camera.Center, Is.EqualTo(WorldTransform.ToWorldPoint(1, 1)));
    }

    [Test]
    public void EmbarkingStillSwitchesAtMidpointTest()
    {
        WorldRenderState.StackMove move = CreateMove();
        AssetAnimationKey boat = new AssetAnimationKey.StackBoat(WorldRace.Human, AssetAnimationKey.StackUnitPose.Move, 6) { ModId = null };
        move = move with { Steps = [move.Steps[0], move.Steps[1] with { AssetKey = boat }] };

        Assert.That(move.Sample(TimeSpan.FromMilliseconds(99)).Step.AssetKey, Is.InstanceOf<AssetAnimationKey.StackUnit>());
        Assert.That(move.Sample(TimeSpan.FromMilliseconds(100)).Step.AssetKey, Is.SameAs(boat));
    }

    [Test]
    public void ManualCameraInterruptsFollowingThroughContinuationTest()
    {
        WorldRenderState.StackMove move = CreateMove();
        WorldRenderState.StackMove first = move with { Steps = [move.Steps[0], move.Steps[1]] };
        WorldCamera camera = new();
        camera.Follow(first, TimeSpan.FromMilliseconds(50), dragging: false);
        Point manualTarget = new(80, 60);
        camera.PanTo(manualTarget);
        camera.Follow(move, TimeSpan.FromMilliseconds(225), dragging: false);
        Assert.That(camera.Target, Is.EqualTo(manualTarget));
        camera.Follow(null, TimeSpan.Zero, dragging: false);
        camera.Follow(move, TimeSpan.FromMilliseconds(250), dragging: false);
        Assert.That(camera.Center, Is.EqualTo(move.Sample(TimeSpan.FromMilliseconds(250)).Center));
    }

    [Test]
    public void PanByTest()
    {
        WorldCamera camera = new() { MapWidth = 4, MapHeight = 4 };
        camera.LookAt(new Point(0, 48));

        camera.PanBy(new Vector(8, 0));

        Assert.That(camera.Target, Is.EqualTo(new Point(8, 48)));
    }

    [Test]
    public void PanByBoundTest()
    {
        WorldCamera camera = new() { MapWidth = 4, MapHeight = 4 };
        camera.LookAt(new Point(0, 48));

        camera.PanBy(new Vector(1000, 0));

        Assert.That(camera.Target, Is.EqualTo(new Point(96, 48)));
    }

    [Test]
    public void PanToTest()
    {
        WorldCamera camera = new();
        camera.LookAt(new Point(0, 0));

        camera.PanTo(new Point(100, 0));
        camera.Animate(TimeSpan.FromSeconds(0.2));

        Assert.That(camera.Center, Is.EqualTo(new Point(98.77044761785129, 0)));
    }

    [Test]
    public void FocusOnTest()
    {
        WorldCamera camera = new();
        camera.LookAt(new Point(0, 0));

        camera.FocusOn(new Point(100, 0), TimeSpan.Zero);
        camera.Animate(TimeSpan.FromSeconds(0.2));

        Assert.That(camera.Center, Is.EqualTo(new Point(54.25510048511551, 0)));
    }

    [Test]
    public void FocusOnInterruptTest()
    {
        WorldCamera camera = new();
        camera.LookAt(new Point(0, 0));

        camera.FocusOn(new Point(100, 0), TimeSpan.Zero);
        camera.Animate(TimeSpan.FromSeconds(0.2));
        camera.FocusOn(new Point(54, 0), TimeSpan.Zero);
        camera.Animate(TimeSpan.FromSeconds(0.016));

        Assert.That(camera.Center, Is.EqualTo(new Point(57.96430971117457, 0)));
    }

    [Test]
    public void FocusOnEndTest()
    {
        WorldCamera camera = new();
        camera.LookAt(new Point(0, 0));

        camera.FocusOn(new Point(100, 0), TimeSpan.Zero);

        for (int i = 0; i < 1000; i++)
        {
            camera.Animate(TimeSpan.FromSeconds(0.016));
        }

        Assert.That(camera.Center, Is.EqualTo(new Point(100, 0)));
    }

    [Test]
    public void FocusOnDurationTest()
    {
        WorldCamera camera = new();
        camera.LookAt(new Point(0, 0));

        camera.FocusOn(new Point(100, 0), TimeSpan.FromSeconds(0.4));
        camera.Animate(TimeSpan.FromSeconds(0.1));

        Assert.That(camera.Center, Is.EqualTo(new Point(25, 0)));
    }

    [Test]
    public void FocusOnDurationInterruptTest()
    {
        WorldCamera camera = new();
        camera.LookAt(new Point(0, 0));

        camera.FocusOn(new Point(100, 0), TimeSpan.FromSeconds(0.4));
        camera.Animate(TimeSpan.FromSeconds(0.3));
        camera.FocusOn(new Point(75, 100), TimeSpan.FromSeconds(0.2));
        camera.Animate(TimeSpan.FromSeconds(0.1));

        Assert.That(camera.Center, Is.EqualTo(new Point(75, 50)));
    }

    [Test]
    public void FocusOnDurationEndTest()
    {
        WorldCamera camera = new();
        camera.LookAt(new Point(0, 0));

        camera.FocusOn(new Point(100, 0), TimeSpan.FromSeconds(0.4));
        camera.Animate(TimeSpan.FromSeconds(0.3));
        camera.Animate(TimeSpan.FromSeconds(0.3));

        Assert.That(camera.Center, Is.EqualTo(new Point(100, 0)));
    }

    [Test]
    public void LookAtBoundTest()
    {
        WorldCamera camera = new() { MapWidth = 4, MapHeight = 4 };

        camera.LookAt(new Point(0, 10000));

        Assert.That(camera.Center, Is.EqualTo(new Point(0, 96)));
        Assert.That(camera.Target, Is.EqualTo(new Point(0, 96)));
    }

    [Test]
    public void MoveBoundTest()
    {
        WorldCamera camera = new() { MapWidth = 4, MapHeight = 4 };
        camera.LookAt(new Point(0, 48));

        camera.Move(new Vector(-1000, 0));

        Assert.That(camera.Center, Is.EqualTo(new Point(-96, 48)));
        Assert.That(camera.Target, Is.EqualTo(new Point(-96, 48)));
    }

    [Test]
    public void AnimateBoundTest()
    {
        WorldCamera camera = new() { MapWidth = 4, MapHeight = 4 };
        camera.LookAt(new Point(0, 48));

        camera.PanBy(new Vector(0, 1000));

        for (int i = 0; i < 1000; i++)
        {
            camera.Animate(TimeSpan.FromSeconds(0.016));
        }

        Assert.That(camera.Center, Is.EqualTo(new Point(0, 96)));
    }

    [Test]
    public void ZoomAnimateTest()
    {
        WorldCamera camera = new() { MapWidth = 4, MapHeight = 4, ViewportSize = new Size(200, 100) };
        camera.LookAt(new Point(0, 48));

        camera.ZoomTo(1.25, new Point(100, 50));

        Assert.That(camera.Zoom, Is.EqualTo(1.0));
        Assert.That(camera.TargetZoom, Is.EqualTo(1.25));

        camera.Animate(TimeSpan.FromSeconds(0.016));

        Assert.That(camera.Zoom, Is.EqualTo(1.0684627407315772));

        for (int i = 0; i < 1000; i++)
        {
            camera.Animate(TimeSpan.FromSeconds(0.016));
        }

        Assert.That(camera.Zoom, Is.EqualTo(1.25));
    }

    [Test]
    public void ZoomAnchorTest()
    {
        WorldCamera camera = new() { ViewportSize = new Size(200, 100) };
        camera.LookAt(new Point(0, 0));

        Point anchor = new(150, 25);

        Assert.That(camera.ScreenToWorld(anchor), Is.EqualTo(new Point(50, -25)));

        camera.ZoomTo(1.25, anchor);

        for (int i = 0; i < 1000; i++)
        {
            camera.Animate(TimeSpan.FromSeconds(0.016));
        }

        Point zoomedAnchor = camera.ScreenToWorld(anchor);

        Assert.That(zoomedAnchor, Is.EqualTo(new Point(50.0, -25.000003814697237)));
    }

    [Test]
    public void UiScaleTest()
    {
        WorldCamera camera = new() { ViewportSize = new Size(200, 100), UiScale = 2.0 };
        camera.LookAt(new Point(0, 0));

        Assert.That(camera.ScreenToWorld(new Point(150, 25)), Is.EqualTo(new Point(100, -50)));
    }

    [Test]
    public void UiScaleZoomAnchorTest()
    {
        WorldCamera camera = new() { ViewportSize = new Size(200, 100), UiScale = 2.0 };
        camera.LookAt(new Point(0, 0));

        Point anchor = new(150, 25);
        camera.ZoomTo(1.25, anchor);

        for (int i = 0; i < 1000; i++)
        {
            camera.Animate(TimeSpan.FromSeconds(0.016));
        }

        Assert.That(camera.Zoom, Is.EqualTo(1.25));
        Assert.That(camera.ScreenToWorld(anchor), Is.EqualTo(new Point(100, -50.000007629394474)));
    }

    [Test]
    public void ZoomClampTest()
    {
        WorldCamera camera = new();

        camera.SetZoom(10.0);

        Assert.That(camera.Zoom, Is.EqualTo(1.6));

        camera.SetZoom(0.1);

        Assert.That(camera.Zoom, Is.EqualTo(0.75));
    }

    [Test]
    public void NoBoundsTest()
    {
        WorldCamera camera = new();

        camera.PanBy(new Vector(10000, 10000));

        Assert.That(camera.Target, Is.EqualTo(new Point(10000, 10000)));
    }
}
