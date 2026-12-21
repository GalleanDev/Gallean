using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace Gallean.Client;

internal sealed partial class UnitStatusIconVisual : Control
{
    static UnitStatusIconVisual()
    {
        AffectsRender<UnitStatusIconVisual>(
            MonikerProperty,
            ForegroundProperty,
            OutlineProperty,
            OutlineThicknessProperty,
            ShadowProperty,
            GlossProperty,
            EdgeLightProperty,
            InnerShadowProperty,
            EdgeThicknessProperty);
    }

    [GeneratedStyledProperty]
    public partial IconMoniker Moniker { get; set; }

    [GeneratedStyledProperty(AddOwnerFrom = typeof(TextElement))]
    public partial IBrush? Foreground { get; set; }

    [GeneratedStyledProperty]
    public partial IBrush? Outline { get; set; }

    [GeneratedStyledProperty]
    public partial double OutlineThickness { get; set; }

    [GeneratedStyledProperty]
    public partial IBrush? Shadow { get; set; }

    [GeneratedStyledProperty]
    public partial IBrush? Gloss { get; set; }

    [GeneratedStyledProperty]
    public partial IBrush? EdgeLight { get; set; }

    [GeneratedStyledProperty]
    public partial IBrush? InnerShadow { get; set; }

    [GeneratedStyledProperty(DefaultValue = 1.0)]
    public partial double EdgeThickness { get; set; }

    private static void DrawOffset(DrawingContext context, IBrush? brush, Geometry geometry, Vector offset)
    {
        using (context.PushTransform(Matrix.CreateTranslation(offset)))
        {
            context.DrawGeometry(brush, null, geometry);
        }
    }

    private void DrawInsets(DrawingContext context, Geometry geometry, double viewBox, double thickness)
    {
        RectangleGeometry surround = new(new Rect(0, 0, viewBox, viewBox).Inflate(viewBox));
        CombinedGeometry outside = new(GeometryCombineMode.Exclude, surround, geometry);
        Vector offset = new(thickness, thickness);

        using (context.PushGeometryClip(geometry))
        {
            DrawOffset(context, EdgeLight, outside, offset);
            DrawOffset(context, InnerShadow, outside, -offset);
        }
    }

    public override void Render(DrawingContext context)
    {
        IconGeometry icon = Icons.Get(Moniker);
        double scale = Math.Min(Bounds.Width, Bounds.Height) / icon.ViewBox;

        if (scale <= 0)
        {
            return;
        }

        double drawnSize = icon.ViewBox * scale;
        double offsetX = (Bounds.Width - drawnSize) / 2.0;
        double offsetY = (Bounds.Height - drawnSize) / 2.0;
        double edgeThickness = EdgeThickness / scale;
        Vector shadowOffset = new(edgeThickness * 0.5, edgeThickness);
        Pen outlinePen = new(Outline, OutlineThickness * 2 / scale, lineJoin: PenLineJoin.Round);

        using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(offsetX, offsetY)))
        {
            foreach (IconLayer layer in icon.Layers)
            {
                DrawOffset(context, Shadow, layer.Geometry, shadowOffset);
            }

            foreach (IconLayer layer in icon.Layers)
            {
                context.DrawGeometry(null, outlinePen, layer.Geometry);
            }

            foreach (IconLayer layer in icon.Layers)
            {
                context.DrawGeometry(layer.Brush ?? Foreground, null, layer.Geometry);
                context.DrawGeometry(Gloss, null, layer.Geometry);
                DrawInsets(context, layer.Geometry, icon.ViewBox, edgeThickness);
            }
        }
    }
}
