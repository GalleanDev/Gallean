using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Gallean.Client;

internal sealed partial class ParchmentPill : Control
{
    private const int Steps = 160;
    private const double SwellAngle = -0.7;
    private const double SwellStrength = 0.65;
    private const double WaveHeight = 0.35;
    private const double WavePhase = 0.8;

    static ParchmentPill()
    {
        AffectsRender<ParchmentPill>(StrokeProperty, StrokeThicknessProperty);
    }

    [GeneratedStyledProperty]
    public partial IBrush? Stroke { get; set; }

    [GeneratedStyledProperty(DefaultValue = 1.5)]
    public partial double StrokeThickness { get; set; }

    private static (Point Point, Vector Normal) GetStadiumPoint(Rect rect, double distance)
    {
        double radius = rect.Height / 2.0;
        double width = rect.Width - rect.Height;
        double arc = Math.PI * radius;
        double topEnd = width;
        double leftArcEnd = topEnd + arc;
        double bottomEnd = leftArcEnd + width;

        if (distance < topEnd)
        {
            return (new Point(rect.Right - radius - distance, rect.Top), new Vector(0, -1));
        }
        else if (distance < leftArcEnd)
        {
            double angle = (-Math.PI / 2.0) - ((distance - topEnd) / radius);
            Vector normal = new(Math.Cos(angle), Math.Sin(angle));

            return (new Point(rect.Left + radius, rect.Center.Y) + (normal * radius), normal);
        }
        else if (distance < bottomEnd)
        {
            return (new Point(rect.Left + radius + distance - leftArcEnd, rect.Bottom), new Vector(0, 1));
        }
        else
        {
            double angle = (Math.PI / 2.0) - ((distance - bottomEnd) / radius);
            Vector normal = new(Math.Cos(angle), Math.Sin(angle));

            return (new Point(rect.Right - radius, rect.Center.Y) + (normal * radius), normal);
        }
    }

    private static double GetWave(double progress)
    {
        double angle = 2 * Math.PI * progress;

        return WaveHeight * ((0.6 * Math.Sin((2 * angle) + WavePhase)) + (0.4 * Math.Sin((5 * angle) - WavePhase)));
    }

    private double GetHalfWidth(Vector normal)
    {
        double angle = Math.Atan2(normal.Y, normal.X);
        double swell = Math.Abs(Math.Cos(angle - SwellAngle));

        return StrokeThickness * (1 - (SwellStrength * (1 - swell))) / 2.0;
    }

    private Point GetEdgePoint(Rect rect, double length, double progress, double side)
    {
        (Point point, Vector normal) = GetStadiumPoint(rect, progress * length);
        double offset = GetWave(progress) + (side * GetHalfWidth(normal));

        return point + (normal * offset);
    }

    public override void Render(DrawingContext context)
    {
        IBrush? stroke = Stroke;

        if (stroke is null)
        {
            return;
        }

        Rect bounds = new(Bounds.Size);
        Rect rect = bounds.Deflate(StrokeThickness / 2.0);
        double length = (2 * (rect.Width - rect.Height)) + (Math.PI * rect.Height);
        StreamGeometry geometry = new();

        using (StreamGeometryContext geometryContext = geometry.Open())
        {
            geometryContext.SetFillRule(FillRule.EvenOdd);

            foreach (double side in (double[])[1.0, -1.0])
            {
                geometryContext.BeginFigure(GetEdgePoint(rect, length, 0, side), true);

                for (int step = 1; step < Steps; step++)
                {
                    geometryContext.LineTo(GetEdgePoint(rect, length, (double)step / Steps, side));
                }

                geometryContext.EndFigure(true);
            }
        }

        context.DrawGeometry(stroke, null, geometry);
    }
}
