using SkiaSharp;

namespace Gallean.Client;

internal static class BattleMarkerGeometry
{
    public const double HaloOuterRadius = 1.25;
    public const double HaloInnerRadius = 0.55;

    public const double OuterRingOuterRadius = 1.0;
    public const double OuterRingInnerRadius = 0.895;
    public const double InnerRingOuterRadius = 0.845;
    public const double InnerRingInnerRadius = 0.8;

    public const double RuneBandOuterRadius = 0.788;

    private const double LongSpikeRadius = 1.382;
    private const double ShortSpikeRadius = 1.25;
    private const double LongSpikeHalfAngle = 5.15;
    private const double ShortSpikeHalfAngle = 3.55;
    private const int SpikeCount = 8;

    private const double RuneBandInnerRadius = 0.55;
    private const int RunePairCount = 8;

    private const double CoreRadius = 0.515;
    private const double StarOffsetAngle = 19.0;
    private const double CoreGapRadius = 0.488;
    private const double CoreGapCornerRadius = 0.015;
    private const double StarBaseRadius = 0.329;
    private const double StarPointHalfWidth = 0.03;
    private const double StarGapOffset = 0.24;
    private const double StarGapHalfSide = 0.022;
    private const double StarGapCornerRadius = 0.012;
    private const int StarPoints = 4;

    private const double RotationDegreesPerSecond = 90.0;

    private const double LargeRingRadius = 86.0;
    private const double SmallRingRadius = 46.44;

    private const double FrameTilt = 0.3886;
    private const double DiscTilt = 0.3853;
    private const double Perspective = 0.0186;

    private const double RingCenterX = 404.956;
    private const double RingCenterY = 311.687;
    private const double DiscOffsetX = 0.00367;
    private const double DiscOffsetY = -0.00526;

    private const string RuneOutline =
        "M0.7268 -0.2471 A0.7676 0.7676 0 0 1 0.7658 -0.0529 C0.767 -0.0353 0.7471 -0.0353 0.7441 -0.05 Q0.7412 -0.0647 0.7353 -0.0853 C0.7265 -0.0706 0.6971 -0.0765 0.6882 -0.0382 C0.6842 -0.0206 0.6647 -0.0235 0.6632 -0.0441 C0.6592 -0.1 0.6735 -0.1529 0.7059 -0.1941 C0.6529 -0.1794 0.6206 -0.15 0.5926 -0.1147 Q0.5853 -0.1412 0.575 -0.1706 C0.5709 -0.1824 0.5735 -0.1882 0.5824 -0.1971 Q0.6118 -0.2265 0.7059 -0.2559 C0.7176 -0.2596 0.7228 -0.2588 0.7268 -0.2471 Z";

    private const string CenterOutline =
        "M-0.1412 -0.1706 L-0.1412 -0.2176 Q-0.1147 -0.2029 -0.0853 -0.2176 Q0 -0.2603 0.0853 -0.2176 Q0.1147 -0.2029 0.1412 -0.2176 L0.1412 -0.1706 Q0.1147 -0.1853 0.0912 -0.1735 C0.0676 -0.1618 0.0471 -0.1765 0.0235 -0.1765 L0.0235 -0.1588 Q0.0235 -0.1471 0.0353 -0.1412 L0.0588 -0.1294 L0.0324 -0.0706 L-0.0324 -0.0706 L-0.0588 -0.1294 L-0.0353 -0.1412 Q-0.0235 -0.1471 -0.0235 -0.1588 L-0.0235 -0.1765 C-0.0471 -0.1765 -0.0676 -0.1618 -0.0912 -0.1735 Q-0.1147 -0.1853 -0.1412 -0.1706 Z";

    public static SKPath Halo { get; } = BuildCircle(HaloOuterRadius);
    public static SKPath OuterRing { get; } = BuildRing(OuterRingOuterRadius, OuterRingInnerRadius);
    public static SKPath InnerRing { get; } = BuildRing(InnerRingOuterRadius, InnerRingInnerRadius);
    public static SKPath Frame { get; } = BuildFrame();
    public static SKPath Disc { get; } = BuildDisc();

    public static SKMatrix GetFrameMatrix(bool isLarge, TimeSpan loopTime)
    {
        return GetMatrix(GetRingRadius(isLarge), FrameTilt, RingCenterX, RingCenterY, -GetTurn(loopTime));
    }

    public static SKMatrix GetDiscMatrix(bool isLarge, TimeSpan loopTime)
    {
        double radius = GetRingRadius(isLarge);
        double centerX = RingCenterX + DiscOffsetX * radius;
        double centerY = RingCenterY + DiscOffsetY * radius;

        return GetMatrix(radius, DiscTilt, centerX, centerY, GetTurn(loopTime));
    }

    public static SKMatrix GetBevelMatrix(bool isLarge)
    {
        return GetMatrix(GetRingRadius(isLarge), FrameTilt, RingCenterX, RingCenterY, turn: 0);
    }

    private static SKPath BuildCircle(double radius)
    {
        using SKPathBuilder builder = new();
        builder.AddCircle(0, 0, (float)radius);

        return builder.Detach();
    }

    private static SKPath BuildRing(double outerRadius, double innerRadius)
    {
        using SKPathBuilder builder = new();
        builder.FillType = SKPathFillType.EvenOdd;

        builder.AddCircle(0, 0, (float)outerRadius);
        builder.AddCircle(0, 0, (float)innerRadius);

        return builder.Detach();
    }

    private static SKPath BuildFrame()
    {
        using SKPath spikes = BuildSpikes();
        using SKPath spiked = OuterRing.Op(spikes, SKPathOp.Union);

        return spiked.Op(InnerRing, SKPathOp.Union);
    }

    private static SKPath BuildSpikes()
    {
        using SKPathBuilder builder = new();
        builder.FillType = SKPathFillType.Winding;

        for (int spike = 0; spike < SpikeCount; spike++)
        {
            double center = spike * 360.0 / SpikeCount;
            double halfAngle = GetSpikeHalfAngle(spike);

            AppendPoint(builder, center - halfAngle, OuterRingOuterRadius, move: true);
            AppendPoint(builder, center, GetSpikeRadius(spike), move: false);
            AppendPoint(builder, center + halfAngle, OuterRingOuterRadius, move: false);

            builder.Close();
        }

        return builder.Detach();
    }

    private static SKPath BuildDisc()
    {
        using SKPath rune = SKPath.ParseSvgPathData(RuneOutline);
        using SKPath core = BuildCore();
        using SKPathBuilder builder = new();
        builder.FillType = SKPathFillType.EvenOdd;

        builder.AddCircle(0, 0, (float)RuneBandOuterRadius);
        builder.AddCircle(0, 0, (float)RuneBandInnerRadius);

        for (int pair = 0; pair < RunePairCount; pair++)
        {
            SKMatrix placement = SKMatrix.CreateRotationDegrees(pair * 360.0f / RunePairCount);
            SKMatrix mirrored = placement.PreConcat(SKMatrix.CreateScale(1, -1));

            builder.AddPath(rune, in placement, SKPathAddMode.Append);
            builder.AddPath(rune, in mirrored, SKPathAddMode.Append);
        }

        SKMatrix offset = SKMatrix.CreateRotationDegrees((float)StarOffsetAngle);
        builder.AddPath(core, in offset, SKPathAddMode.Append);

        return builder.Detach();
    }

    private static SKPath BuildCore()
    {
        using SKPath coreGaps = BuildCoreGaps();
        using SKPath starGap = BuildStarGap();
        using SKPath center = SKPath.ParseSvgPathData(CenterOutline);
        using SKPathBuilder builder = new();
        builder.FillType = SKPathFillType.EvenOdd;

        builder.AddCircle(0, 0, (float)CoreRadius);
        builder.AddPath(coreGaps, SKPathAddMode.Append);

        for (int point = 0; point < StarPoints; point++)
        {
            SKMatrix placement = SKMatrix.CreateRotationDegrees(point * 360.0f / StarPoints);

            builder.AddPath(center, in placement, SKPathAddMode.Append);
            builder.AddPath(starGap, in placement, SKPathAddMode.Append);
        }

        return builder.Detach();
    }

    private static SKPath BuildCoreGaps()
    {
        float baseRadius = (float)StarBaseRadius;
        float halfWidth = (float)StarPointHalfWidth;
        float tipRadius = (float)CoreRadius;

        using SKPathBuilder builder = new();
        builder.FillType = SKPathFillType.Winding;

        builder.AddRect(new SKRect(-baseRadius, -baseRadius, baseRadius, baseRadius));
        builder.AddRect(new SKRect(-tipRadius, -halfWidth, tipRadius, halfWidth));
        builder.AddRect(new SKRect(-halfWidth, -tipRadius, halfWidth, tipRadius));

        using SKPath star = builder.Detach();
        using SKPath gap = BuildCircle(CoreGapRadius);
        using SKPath coreGaps = gap.Op(star, SKPathOp.Difference);

        using SKPathEffect corner = SKPathEffect.CreateCorner((float)CoreGapCornerRadius);
        using SKPaint paint = new();
        paint.Style = SKPaintStyle.Fill;
        paint.PathEffect = corner;

        return paint.GetFillPath(coreGaps);
    }

    private static SKPath BuildStarGap()
    {
        float offset = (float)StarGapOffset;
        float halfSide = (float)StarGapHalfSide;
        float corner = (float)StarGapCornerRadius;

        using SKPathBuilder builder = new();
        builder.AddRoundRect(new SKRect(offset - halfSide, -offset - halfSide, offset + halfSide, -offset + halfSide), corner, corner);

        return builder.Detach();
    }

    private static void AppendPoint(SKPathBuilder builder, double angleDegrees, double radius, bool move)
    {
        double angle = angleDegrees * Math.PI / 180.0;
        float x = (float)(radius * Math.Cos(angle));
        float y = (float)(radius * Math.Sin(angle));

        if (move)
        {
            builder.MoveTo(x, y);
        }
        else
        {
            builder.LineTo(x, y);
        }
    }

    private static double GetSpikeRadius(int spike)
    {
        if (spike % 2 == 0)
        {
            return LongSpikeRadius;
        }
        else
        {
            return ShortSpikeRadius;
        }
    }

    private static double GetSpikeHalfAngle(int spike)
    {
        if (spike % 2 == 0)
        {
            return LongSpikeHalfAngle;
        }
        else
        {
            return ShortSpikeHalfAngle;
        }
    }

    private static SKMatrix GetMatrix(double radius, double tilt, double centerX, double centerY, double turn)
    {
        SKMatrix placement = SKMatrix.CreateScaleTranslation((float)radius, (float)(radius * tilt), (float)centerX, (float)centerY);
        SKMatrix perspective = new(1, 0, 0, 0, 1, 0, 0, (float)-Perspective, 1);
        SKMatrix projection = placement.PreConcat(perspective);

        return projection.PreConcat(SKMatrix.CreateRotationDegrees((float)turn));
    }

    private static double GetRingRadius(bool isLarge)
    {
        if (isLarge)
        {
            return LargeRingRadius;
        }
        else
        {
            return SmallRingRadius;
        }
    }

    private static double GetTurn(TimeSpan loopTime)
    {
        return loopTime.TotalSeconds * RotationDegreesPerSecond % 360.0;
    }
}
