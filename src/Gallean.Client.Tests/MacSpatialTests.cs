using SkiaSharp;

namespace Gallean.Client.Tests;

public sealed class MacSpatialTests
{
    [Test]
    public void UseOnlyForTheCompleteSceneAtTheQualityPreset()
    {
        SKRectI full = new(0, 0, 3840, 2160);
        SKRect scene = new(0, 0, 3840, 2160);

        Assert.That(MacSpatial.CanScale(0.75f, full, scene), Is.True);
        Assert.That(MacSpatial.CanScale(0.67f, full, scene), Is.False);
        Assert.That(MacSpatial.CanScale(1, full, scene), Is.False);
        Assert.That(MacSpatial.CanScale(0.75f, new SKRectI(80, 0, 3840, 2160), scene), Is.False);
        Assert.That(MacSpatial.CanScale(0.75f, new SKRectI(100, 0, 3940, 2160), scene), Is.False);
        Assert.That(MacSpatial.CanScale(0.75f, full, new SKRect(100, 0, 3820, 2160)), Is.False);
    }
}
