using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace Gallean.Client;

internal sealed partial class ParchmentDecorator : Decorator
{
    private const double VineInset = 31;
    private const double VineTop = 6;
    private const double VineLength = 276;
    private const double VineCornerHeight = 143;

    private static readonly Lazy<Geometry> Vine = new(() => OrnamentDecoration.CreateGlyph(IconMoniker.OrnamentVine));
    private static readonly Lazy<Geometry> VineWithCorner = new(CreateVineWithCorner);

    private WriteableBitmap? texture;
    private Size textureSize;

    static ParchmentDecorator()
    {
        AffectsRender<ParchmentDecorator>(
            HasRodProperty,
            VineBrushProperty);
        ClipToBoundsProperty.OverrideDefaultValue<ParchmentDecorator>(false);
    }

    [GeneratedStyledProperty(DefaultValue = true)]
    public partial bool HasRod { get; set; }

    [GeneratedStyledProperty]
    public partial IBrush? VineBrush { get; set; }

    protected override Size ArrangeOverride(Size finalSize)
    {
        Size size = base.ArrangeOverride(finalSize);

        if (texture is null || textureSize != size)
        {
            texture?.Dispose();
            texture = ParchmentTexture.Create(size);
            textureSize = size;
        }

        return size;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        texture?.Dispose();
        texture = null;
    }

    public override void Render(DrawingContext context)
    {
        if (texture is not null)
        {
            context.DrawImage(texture, new Rect(textureSize));
        }

        if (VineBrush is not null)
        {
            DrawVines(context, VineBrush);

            using (context.PushTransform(OrnamentPlacement.MirrorHorizontally(Bounds.Width / 2.0)))
            {
                DrawVines(context, VineBrush);
            }
        }

        if (HasRod)
        {
            ParchmentRod.Draw(context, Bounds.Width);
        }
    }

    private void DrawVines(DrawingContext context, IBrush brush)
    {
        double bottom = Bounds.Height - VineCornerHeight;

        using (context.PushClip(new Rect(0, VineTop, Bounds.Width, Bounds.Height - VineTop)))
        {
            DrawOrnament(context, brush, VineWithCorner.Value, OrnamentPlacement.At(new Point(VineInset, bottom), VineLength));

            for (int index = 1; index * VineLength < bottom; index++)
            {
                double top = bottom - ((index + 1) * VineLength);
                Matrix placement = OrnamentPlacement.At(new Point(VineInset, top + VineLength), VineLength);

                if (index % 2 == 1)
                {
                    placement *= OrnamentPlacement.MirrorVertically(top + (VineLength / 2.0));
                }

                DrawOrnament(context, brush, Vine.Value, placement);
            }
        }
    }

    private static Geometry CreateVineWithCorner()
    {
        return new GeometryGroup
        {
            FillRule = FillRule.NonZero,
            Children =
            {
                OrnamentDecoration.CreateGlyph(IconMoniker.OrnamentVine),
                OrnamentDecoration.CreateGlyph(IconMoniker.OrnamentVineCorner)
            }
        };
    }

    private static void DrawOrnament(
        DrawingContext context,
        IBrush brush,
        Geometry shape,
        Matrix placement)
    {
        using (context.PushTransform(placement))
        {
            context.DrawGeometry(brush, null, shape);
        }
    }
}
