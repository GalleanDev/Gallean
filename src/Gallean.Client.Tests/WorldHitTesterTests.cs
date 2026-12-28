using Avalonia;
using Gallean.Common;

namespace Gallean.Client.Tests;

public sealed class WorldHitTesterTests
{
    [Test]
    public void PointInsideTargetTest()
    {
        WorldRenderContent.HitTarget target = new(new WorldPosition(3, 4), new Rect(100, 100, 40, 60), ImmutableBitmap.Create(40, 60, initialValue: true));

        WorldPosition? hit = WorldHitTester.HitTest([target], new Point(120, 130));

        Assert.That(hit, Is.EqualTo(new WorldPosition(3, 4)));
    }

    [Test]
    public void EmptyMaskTest()
    {
        WorldRenderContent.HitTarget target = new(new WorldPosition(3, 4), new Rect(100, 100, 40, 60), ImmutableBitmap.Create(40, 60));

        WorldPosition? hit = WorldHitTester.HitTest([target], new Point(120, 130));

        Assert.That(hit, Is.Null);
    }

    [Test]
    public void OverlappingTargetsTest1()
    {
        WorldRenderContent.HitTarget bottom = new(new WorldPosition(1, 1), new Rect(100, 100, 40, 60), ImmutableBitmap.Create(40, 60, initialValue: true));
        WorldRenderContent.HitTarget top = new(new WorldPosition(2, 2), new Rect(110, 110, 40, 60), ImmutableBitmap.Create(40, 60, initialValue: true));

        WorldPosition? hit = WorldHitTester.HitTest([bottom, top], new Point(128, 138));

        Assert.That(hit, Is.EqualTo(new WorldPosition(2, 2)));
    }

    [Test]
    public void OverlappingTargetsTest2()
    {
        WorldRenderContent.HitTarget bottom = new(new WorldPosition(1, 1), new Rect(100, 100, 40, 60), ImmutableBitmap.Create(40, 60, initialValue: true));
        WorldRenderContent.HitTarget top = new(new WorldPosition(2, 2), new Rect(110, 110, 40, 60), ImmutableBitmap.Create(40, 60, initialValue: true));

        WorldPosition? hit = WorldHitTester.HitTest([bottom, top], new Point(122, 132));

        Assert.That(hit, Is.EqualTo(new WorldPosition(1, 1)));
    }

    [Test]
    public void OverlappingTargetsTest3()
    {
        WorldRenderContent.HitTarget bottom = new(new WorldPosition(1, 1), new Rect(100, 100, 40, 60), ImmutableBitmap.Create(40, 60, initialValue: true));
        WorldRenderContent.HitTarget top = new(new WorldPosition(2, 2), new Rect(100, 100, 40, 60), ImmutableBitmap.Create(40, 60, initialValue: true));

        WorldPosition? hit = WorldHitTester.HitTest([bottom, top], new Point(120, 130));

        Assert.That(hit, Is.EqualTo(new WorldPosition(2, 2)));
    }

    [Test]
    public void OverlappingEmptyMaskTest()
    {
        WorldRenderContent.HitTarget bottom = new(new WorldPosition(1, 1), new Rect(100, 100, 40, 60), ImmutableBitmap.Create(40, 60, initialValue: true));
        WorldRenderContent.HitTarget top = new(new WorldPosition(2, 2), new Rect(110, 110, 40, 60), ImmutableBitmap.Create(40, 60));

        WorldPosition? hit = WorldHitTester.HitTest([bottom, top], new Point(120, 130));

        Assert.That(hit, Is.EqualTo(new WorldPosition(1, 1)));
    }

    [Test]
    public void NoTargetTest()
    {
        WorldPosition? hit = WorldHitTester.HitTest([], WorldTransform.ToWorldPoint(3, 2));

        Assert.That(hit, Is.Null);
    }
}
