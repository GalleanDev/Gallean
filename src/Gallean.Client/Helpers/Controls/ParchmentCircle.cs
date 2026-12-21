using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Gallean.Client;

internal sealed partial class ParchmentCircle : Control
{
    private const int Steps = 120;
    private const double StartAngle = -0.5;
    private const double SweepAngle = 2.3 * Math.PI;
    private const double Rotation = -0.05;
    private const double StartScale = 0.95;
    private const double EndScale = 1.07;
    private const double SuperellipseExponent = 2.8;
    private const double TipWidth = 0.12;

    static ParchmentCircle()
    {
        AffectsRender<ParchmentCircle>(StrokeProperty, StrokeThicknessProperty);
    }

    [GeneratedStyledProperty]
    public partial IBrush? Stroke { get; set; }

    [GeneratedStyledProperty(DefaultValue = 1.5)]
    public partial double StrokeThickness { get; set; }

    private Point GetSpinePoint(double progress, Matrix placement)
    {
        double angle = StartAngle - (progress * SweepAngle);
        double scale = StartScale + ((EndScale - StartScale) * progress);
        double radiusX = Bounds.Width / 2.0 * scale;
        double radiusY = Bounds.Height / 2.0 * scale;
        double cos = Math.Cos(angle);
        double sin = Math.Sin(angle);
        Point point = new(
            radiusX * Math.Sign(cos) * Math.Pow(Math.Abs(cos), 2.0 / SuperellipseExponent),
            radiusY * Math.Sign(sin) * Math.Pow(Math.Abs(sin), 2.0 / SuperellipseExponent));

        return point.Transform(placement);
    }

    private double GetHalfWidth(double progress)
    {
        double swell = Math.Pow(Math.Sin(Math.PI * progress), 0.6) * Math.Pow(1 - progress, 0.15);

        return StrokeThickness * (TipWidth + ((1 - TipWidth) * swell)) / 2.0;
    }

    private Point GetEdgePoint(Point[] spine, int step, double side)
    {
        Point previous = spine[Math.Max(step - 1, 0)];
        Point next = spine[Math.Min(step + 1, Steps)];
        Vector tangent = next - previous;
        double offset = side * GetHalfWidth((double)step / Steps) / tangent.Length;

        return spine[step] + new Vector(-tangent.Y * offset, tangent.X * offset);
    }

    public override void Render(DrawingContext context)
    {
        IBrush? stroke = Stroke;

        if (stroke is null)
        {
            return;
        }

        Matrix transform = Matrix.CreateRotation(Rotation) * Matrix.CreateTranslation(Bounds.Width / 2.0, Bounds.Height / 2.0);
        Point[] spine = new Point[Steps + 1];

        for (int step = 0; step <= Steps; step++)
        {
            spine[step] = GetSpinePoint((double)step / Steps, transform);
        }

        StreamGeometry geometry = new();

        using (StreamGeometryContext geometryContext = geometry.Open())
        {
            geometryContext.SetFillRule(FillRule.NonZero);
            geometryContext.BeginFigure(GetEdgePoint(spine, 0, 1));

            for (int step = 1; step <= Steps; step++)
            {
                geometryContext.LineTo(GetEdgePoint(spine, step, 1));
            }

            for (int step = Steps; step >= 0; step--)
            {
                geometryContext.LineTo(GetEdgePoint(spine, step, -1));
            }

            geometryContext.EndFigure(true);
        }

        context.DrawGeometry(stroke, null, geometry);
    }
}
