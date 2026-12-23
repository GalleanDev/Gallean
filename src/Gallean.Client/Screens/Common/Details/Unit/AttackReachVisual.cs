using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Gallean.Configuration;

namespace Gallean.Client;

internal sealed partial class AttackReachVisual : Control
{
    private const double Scale = 0.13;
    private const double TileScale = 0.43;
    private const double DashedTileScale = 0.38;
    private const double SmallTileScale = 0.2;
    private const double FrontLineDepth = 0.62;
    private const double Padding = 1.5;
    private const double HatchStep = 3.2;
    private const double IconSize = 13;

    private static readonly Vector FlankStep = new Vector(118.6, -57.0) * Scale;
    private static readonly Vector DepthStep = new Vector(95.5, 68.3) * Scale;
    private static readonly Vector MarkerOffset = new(4, -21);
    private static readonly Vector RandomHitColumnStep = new(-11, 0);
    private static readonly Vector RandomHitRowStep = new(0, -7.5);

    private static readonly IImmutableSolidColorBrush AttackerBrush = new ImmutableSolidColorBrush(Gallean.Client.Theme.Parchment.EffectColor);
    private static readonly IImmutableSolidColorBrush TrackBrush = new ImmutableSolidColorBrush(Gallean.Client.Theme.Parchment.BarTrackColor);
    private static readonly IImmutableSolidColorBrush InkBrush = new ImmutableSolidColorBrush(Gallean.Client.Theme.Parchment.InkColor);
    private static readonly IImmutableSolidColorBrush LightBrush = new ImmutableSolidColorBrush(Gallean.Client.Theme.Parchment.LeatherTextColor);
    private static readonly IImmutableSolidColorBrush MutedBrush = new ImmutableSolidColorBrush(Gallean.Client.Theme.Parchment.RuleColor, 0.45);

    private static readonly ImmutablePen InkPen = new(InkBrush, 1.4);
    private static readonly ImmutablePen DashedPen = new(InkBrush, 1.2, new ImmutableDashStyle([2.0, 1.6], 0));
    private static readonly ImmutablePen MutedPen = new(MutedBrush, 1);
    private static readonly ImmutablePen LightPen = new(LightBrush, 1.2);
    private static readonly ImmutablePen ChainBackdropPen = new(InkBrush, 3.2);

    static AttackReachVisual()
    {
        AffectsRender<AttackReachVisual>(DiagramProperty, SettingsScope.SettingsProperty);
        AffectsMeasure<AttackReachVisual>(DiagramProperty, SettingsScope.SettingsProperty);
    }

    [GeneratedStyledProperty]
    public partial AttackReachDiagram? Diagram { get; set; }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Diagram is not null)
        {
            return GetBounds(Diagram).Size;
        }
        else
        {
            return default;
        }
    }

    public override void Render(DrawingContext context)
    {
        if (Diagram is null)
        {
            return;
        }

        Rect bounds = GetBounds(Diagram);

        using (context.PushTransform(Matrix.CreateTranslation(-bounds.X, -bounds.Y)))
        {
            if (Diagram.AttackerSide != Diagram.TargetSide)
            {
                DrawAttackerSide(context, Diagram);
            }

            DrawTargetSide(context, Diagram);
            DrawChain(context, Diagram);
            DrawTarget(context, Diagram);
            DrawRandomHits(context, Diagram);
            DrawConditionIcon(context, Diagram);
        }
    }

    private Rect GetBounds(AttackReachDiagram diagram)
    {
        Rect bounds = GetTile(GetCenter(diagram.TargetSide, GridPosition.FrontBottom), TileScale).Bounds;

        foreach (GridPosition position in GridPosition.All)
        {
            bounds = bounds.Union(GetTile(GetCenter(diagram.TargetSide, position), TileScale).Bounds);
            bounds = bounds.Union(GetTile(GetCenter(diagram.AttackerSide, position), TileScale).Bounds);
        }

        foreach (Point center in GetRandomHitCenters(diagram))
        {
            bounds = bounds.Union(GetTile(center, SmallTileScale).Bounds);
        }

        if (diagram.ConditionIcon is not null)
        {
            bounds = bounds.Union(GetIconBounds(diagram));
        }

        return bounds.Inflate(Padding);
    }

    private Point GetCenter(BattleSide side, GridPosition position)
    {
        Point center = default(Point) + (FlankStep * position.Flank);
        Vector depth = DepthStep * (position.Line + FrontLineDepth);

        return GetBattlePosition(side) switch
        {
            BattlePosition.Left => center - depth,
            BattlePosition.Right => center + depth
        };
    }

    private Point GetMarkerCenter(AttackReachDiagram diagram, Vector offset)
    {
        return GetBattlePosition(diagram.TargetSide) switch
        {
            BattlePosition.Left => GetCenter(diagram.TargetSide, GridPosition.BackBottom) - MarkerOffset - offset,
            BattlePosition.Right => GetCenter(diagram.TargetSide, GridPosition.BackTop) + MarkerOffset + offset
        };
    }

    private BattlePosition GetBattlePosition(BattleSide side)
    {
        GameSettings settings = SettingsScope.GetSettings(this);

        return side switch
        {
            BattleSide.Attacker => settings.BattlePosition,
            BattleSide.Defender => settings.BattlePosition.GetOpposite()
        };
    }

    private IReadOnlyList<Point> GetRandomHitCenters(AttackReachDiagram diagram)
    {
        List<Point> centers = [];

        if (diagram.ChainPositions.Count == 0)
        {
            for (int index = 0; index < diagram.RandomHitCount; index++)
            {
                int column = index % 2;
                int row = index / 2;

                centers.Add(GetMarkerCenter(diagram, (RandomHitColumnStep * column) + (RandomHitRowStep * row)));
            }
        }

        return centers;
    }

    private Rect GetIconBounds(AttackReachDiagram diagram)
    {
        Point center = GetMarkerCenter(diagram, default);

        return new Rect(center.X - (IconSize / 2.0), center.Y - (IconSize / 2.0), IconSize, IconSize);
    }

    private static StreamGeometry GetTile(Point center, double scale)
    {
        return GetPartialTile(center, scale, 1);
    }

    private static StreamGeometry GetPartialTile(Point center, double scale, double share)
    {
        Vector flank = FlankStep * scale;
        Vector depth = DepthStep * scale;
        Vector width = flank * 2 * share;
        StreamGeometry geometry = new();

        using (StreamGeometryContext context = geometry.Open())
        {
            context.BeginFigure(center - flank - depth);
            context.LineTo(center - flank - depth + width);
            context.LineTo(center - flank + depth + width);
            context.LineTo(center - flank + depth);
            context.EndFigure(true);
        }

        return geometry;
    }

    private void DrawAttackerSide(DrawingContext context, AttackReachDiagram diagram)
    {
        foreach (GridPosition position in GridPosition.All)
        {
            StreamGeometry geometry = GetTile(GetCenter(diagram.AttackerSide, position), TileScale);

            if (position == diagram.AttackerPosition)
            {
                context.DrawGeometry(AttackerBrush, InkPen, geometry);
            }
            else
            {
                context.DrawGeometry(TrackBrush, null, geometry);
            }
        }
    }

    private void DrawTargetSide(DrawingContext context, AttackReachDiagram diagram)
    {
        ImmutableSolidColorBrush hitBrush = new(diagram.HitColor);

        foreach (AttackReachTile tile in diagram.Tiles)
        {
            Point center = GetCenter(diagram.TargetSide, tile.Position);
            bool isAttacker = diagram.AttackerSide == diagram.TargetSide && diagram.AttackerPosition == tile.Position;

            if (isAttacker && tile.Fill == AttackReachTileFill.None)
            {
                context.DrawGeometry(AttackerBrush, InkPen, GetTile(center, TileScale));
            }
            else
            {
                DrawFill(context, tile, center, hitBrush, diagram.PartialShare);
                DrawOutline(context, tile, center);

                if (isAttacker)
                {
                    context.DrawGeometry(AttackerBrush, LightPen, GetTile(center, SmallTileScale));
                }
            }
        }
    }

    private static void DrawFill(DrawingContext context, AttackReachTile tile, Point center, ImmutableSolidColorBrush brush, double partialShare)
    {
        switch (tile.Fill)
        {
            case AttackReachTileFill.None:
                break;

            case AttackReachTileFill.Solid:
                context.DrawGeometry(brush, null, GetTile(center, TileScale));
                break;

            case AttackReachTileFill.Partial:
                context.DrawGeometry(brush, null, GetPartialTile(center, TileScale, partialShare));
                break;

            case AttackReachTileFill.Hatched:
                DrawHatch(context, center, brush);
                break;
        }
    }

    private static void DrawHatch(DrawingContext context, Point center, ImmutableSolidColorBrush brush)
    {
        StreamGeometry geometry = GetTile(center, TileScale);
        Rect bounds = geometry.Bounds;
        Vector line = new(bounds.Height, -bounds.Height);
        ImmutablePen pen = new(brush, 1.4);

        using (context.PushGeometryClip(geometry))
        {
            for (double x = bounds.Left - bounds.Height; x < bounds.Right; x += HatchStep)
            {
                Point start = new(x, bounds.Bottom);

                context.DrawLine(pen, start, start + line);
            }
        }
    }

    private static void DrawOutline(DrawingContext context, AttackReachTile tile, Point center)
    {
        switch (tile.Outline)
        {
            case AttackReachTileOutline.None:
                context.DrawLine(MutedPen, center + new Vector(-2.5, -2.5), center + new Vector(2.5, 2.5));
                context.DrawLine(MutedPen, center + new Vector(-2.5, 2.5), center + new Vector(2.5, -2.5));
                break;

            case AttackReachTileOutline.Muted:
                context.DrawGeometry(null, MutedPen, GetTile(center, TileScale));
                break;

            case AttackReachTileOutline.Dashed:
                context.DrawGeometry(null, DashedPen, GetTile(center, DashedTileScale));
                break;

            case AttackReachTileOutline.Solid:
                context.DrawGeometry(null, InkPen, GetTile(center, TileScale));
                break;
        }
    }

    private void DrawChain(DrawingContext context, AttackReachDiagram diagram)
    {
        if (diagram.TargetPosition is null)
        {
            return;
        }

        Point start = GetCenter(diagram.TargetSide, diagram.TargetPosition);

        foreach (GridPosition position in diagram.ChainPositions)
        {
            Point end = GetCenter(diagram.TargetSide, position);

            context.DrawLine(ChainBackdropPen, start, end);
            context.DrawLine(LightPen, start, end);

            start = end;
        }

        foreach (GridPosition position in diagram.ChainPositions)
        {
            context.DrawEllipse(LightBrush, null, GetCenter(diagram.TargetSide, position), 2.8, 2.2);
        }
    }

    private void DrawTarget(DrawingContext context, AttackReachDiagram diagram)
    {
        if (diagram.TargetPosition is not null)
        {
            Point center = GetCenter(diagram.TargetSide, diagram.TargetPosition);

            context.DrawEllipse(null, LightPen, center, 4.6, 3.1);
            context.DrawEllipse(LightBrush, null, center, 1.5, 1.1);
        }
    }

    private void DrawRandomHits(DrawingContext context, AttackReachDiagram diagram)
    {
        ImmutableSolidColorBrush hitBrush = new(diagram.HitColor);

        foreach (Point center in GetRandomHitCenters(diagram))
        {
            context.DrawGeometry(hitBrush, null, GetTile(center, SmallTileScale));
        }
    }

    private void DrawConditionIcon(DrawingContext context, AttackReachDiagram diagram)
    {
        if (diagram.ConditionIcon is null)
        {
            return;
        }

        IconGeometry icon = Icons.Get(diagram.ConditionIcon.Value);
        Rect bounds = GetIconBounds(diagram);
        double scale = IconSize / icon.ViewBox;

        using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(bounds.X, bounds.Y)))
        {
            foreach (IconLayer layer in icon.Layers)
            {
                context.DrawGeometry(InkBrush, null, layer.Geometry);
            }
        }
    }
}
