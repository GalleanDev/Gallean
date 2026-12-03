using Avalonia;
using Avalonia.Media;

namespace Gallean.Client;

internal sealed record BattleSnowConfiguration(
    AnimationRate Rate,
    double Resolution,
    BattleSnowLayer Backdrop,
    BattleSnowLayer Overlay,
    Color FlakeColor,
    Color DriftColor,
    Color HazeColor,
    double Exposure,
    double SkyGain,
    Vector FlakeSpacing,
    double FlakeFall,
    double FlakeRadius,
    double FlakeStretch,
    double FlakeChance,
    double FlakeOpacity,
    double WindSpeed,
    double WindSpread,
    double Gust,
    double GustRate,
    double Turbulence,
    double TurbulenceRate,
    double DepthSpread,
    double DepthFade,
    double DriftSpacing,
    double DriftStretch,
    double DriftSpeed,
    double DriftCoverage,
    double GroundFacing,
    double Haze)
{
    public static BattleSnowConfiguration MakeRightToLeft()
    {
        return new BattleSnowConfiguration(
            new AnimationRate(30.0),
            Resolution: 0.5,
            new BattleSnowLayer(NearDepth: 0.5, FarDepth: 1.0, DriftOpacity: 0.35),
            new BattleSnowLayer(NearDepth: 0.0, FarDepth: 0.5, DriftOpacity: 0.0),
            Theme.Battle.Snow.FlakeColor,
            Theme.Battle.Snow.DriftColor,
            Theme.Battle.Snow.HazeColor,
            Exposure: 0.3,
            SkyGain: 1.0,
            FlakeSpacing: new Vector(70.0, 80.0),
            FlakeFall: 260.0,
            FlakeRadius: 4.0,
            FlakeStretch: 2.0,
            FlakeChance: 0.85,
            FlakeOpacity: 0.85,
            WindSpeed: 338.0,
            WindSpread: 0.25,
            Gust: 600.0,
            GustRate: 0.2,
            Turbulence: 6.0,
            TurbulenceRate: 3.0,
            DepthSpread: 4.0,
            DepthFade: 0.6,
            DriftSpacing: 0.14,
            DriftStretch: 8.0,
            DriftSpeed: 2.6,
            DriftCoverage: 0.75,
            GroundFacing: 0.6,
            Haze: 0.3);
    }

    public static BattleSnowConfiguration MakeLeftToRight()
    {
        BattleSnowConfiguration rightToLeft = MakeRightToLeft();

        return rightToLeft with { WindSpeed = -338.0, DriftSpeed = -2.6 };
    }
}
