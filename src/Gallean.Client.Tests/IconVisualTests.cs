using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using SkiaSharp;

namespace Gallean.Client.Tests;

[NonParallelizable]
public sealed class IconVisualTests
{
    private static SKColor ReadColor(Control control)
    {
        control.Measure(new Size(24, 24));
        control.Arrange(new Rect(0, 0, 24, 24));

        using RenderTargetBitmap target = new(new PixelSize(24, 24));
        target.Render(control);

        using MemoryStream stream = new();
        target.Save(stream, PngBitmapEncoderOptions.Default);
        stream.Position = 0;

        using SKBitmap bitmap = SKBitmap.Decode(stream);

        return bitmap.GetPixel(18, 4);
    }

    [AvaloniaTest]
    public void PackIconTest()
    {
        AssetIconKey source = new AssetIconKey.AttackSource(new UnitAttackSource(8)) { ModId = null };
        AssetIconKey missing = new AssetIconKey.AttackSource(new UnitAttackSource(9)) { ModId = null };
        Dictionary<AssetKey, AssetIcon> icons = new()
        {
            [source] = new AssetIcon(24.0, [new AssetIconPath("M0 0H24V24H0Z", AssetIconFillRule.NonZero, "#0000ff")])
        };

        using TestAssetProvider assets = new TestAssetProviderBuilder()
            .ResolveSprite(_ => null, long.MaxValue)
            .ResolveAnimation(_ => null, long.MaxValue)
            .ResolveSound(_ => null, long.MaxValue)
            .ResolveIcon(icons.GetValueOrDefault)
            .Build();

        IconVisual visual = new() { Moniker = IconMoniker.Damage, IconKey = source, Foreground = Brushes.Red };
        Panel panel = new();
        panel.Children.Add(visual);

        Assert.That(ReadColor(panel), Is.EqualTo(SKColors.Red));

        AssetScope.SetAssets(panel, assets);

        Assert.That(ReadColor(panel), Is.EqualTo(SKColors.Blue));

        visual.IconKey = missing;

        Assert.That(ReadColor(panel), Is.EqualTo(SKColors.Red));
    }
}
