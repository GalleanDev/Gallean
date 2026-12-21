using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Gallean.Client;

internal sealed partial class UnitStatusBadgeChrome : Control
{
    private const double BackgroundGlowOpacity = 0.22;
    private const double StrokeOpacity = 0.5;
    private const double GlowOpacity = 0.314;
    private const double GlowWidth = 2;
    private const double GlowRadius = 1.5;
    private const double OuterShadowWidth = 1.5;
    private const double OuterShadowRadius = 2;
    private const double GlowReach = 6;

    static UnitStatusBadgeChrome()
    {
        AffectsRender<UnitStatusBadgeChrome>(
            ColorProperty,
            BackgroundColorProperty,
            StrokeThicknessProperty,
            OuterShadowProperty,
            InnerShadowProperty,
            InnerShadowDepthProperty);
    }

    [GeneratedStyledProperty]
    public partial Color Color { get; set; }

    [GeneratedStyledProperty]
    public partial Color BackgroundColor { get; set; }

    [GeneratedStyledProperty(DefaultValue = 1.5)]
    public partial double StrokeThickness { get; set; }

    [GeneratedStyledProperty]
    public partial IBrush? OuterShadow { get; set; }

    [GeneratedStyledProperty]
    public partial IBrush? InnerShadow { get; set; }

    [GeneratedStyledProperty(DefaultValue = 3.0)]
    public partial double InnerShadowDepth { get; set; }

    private static Color Mix(Color from, Color to, double amount)
    {
        return Color.FromRgb(
            (byte)Math.Round(from.R + ((to.R - from.R) * amount)),
            (byte)Math.Round(from.G + ((to.G - from.G) * amount)),
            (byte)Math.Round(from.B + ((to.B - from.B) * amount)));
    }

    private static IBrush MakeBackgroundBrush(Color background, Color glow)
    {
        RelativePoint center = new(0.5, 0.42, RelativeUnit.Relative);
        RelativeScalar radius = new(0.75, RelativeUnit.Relative);

        return new ImmutableRadialGradientBrush(
            [
                new ImmutableGradientStop(0.0, Mix(background, glow, BackgroundGlowOpacity)),
                new ImmutableGradientStop(0.5, Mix(background, glow, BackgroundGlowOpacity * 0.55)),
                new ImmutableGradientStop(1.0, Mix(background, glow, BackgroundGlowOpacity * 0.15))
            ],
            center: center,
            gradientOrigin: center,
            radiusX: radius,
            radiusY: radius);
    }

    private static void DrawGlow(DrawingContext context, IBrush? brush, double thickness, double radius, Geometry geometry, Rect reach)
    {
        using (context.PushEffect(new ImmutableBlurEffect(radius), reach))
        {
            context.DrawGeometry(null, new Pen(brush, thickness), geometry);
        }
    }

    public override void Render(DrawingContext context)
    {
        Rect bounds = new(Bounds.Size);
        Rect reach = bounds.Inflate(GlowReach);
        double thickness = StrokeThickness;
        double depth = InnerShadowDepth;
        Rect backgroundRect = bounds.Deflate(thickness);
        EllipseGeometry outline = new(bounds.Deflate(thickness / 2.0));
        EllipseGeometry background = new(backgroundRect);
        Color strokeColor = Mix(BackgroundColor, Color, StrokeOpacity);
        ImmutableSolidColorBrush stroke = new(strokeColor);
        ImmutableSolidColorBrush glow = new(strokeColor, GlowOpacity);

        DrawGlow(context, OuterShadow, thickness + OuterShadowWidth, OuterShadowRadius, outline, reach);
        context.DrawGeometry(MakeBackgroundBrush(BackgroundColor, Color), null, background);

        using (context.PushGeometryClip(background))
        {
            DrawGlow(context, InnerShadow, depth, depth / 2.0, background, backgroundRect.Inflate(depth * 2));
        }

        DrawGlow(context, glow, thickness + GlowWidth, GlowRadius, outline, reach);
        context.DrawGeometry(null, new Pen(stroke, thickness), outline);
    }
}
