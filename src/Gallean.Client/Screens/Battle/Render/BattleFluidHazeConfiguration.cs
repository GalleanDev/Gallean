using Avalonia;
using Avalonia.Media;

namespace Gallean.Client;

internal sealed record BattleFluidHazeConfiguration(
    Color Color,
    double Density,
    double Veil,
    double Reach,
    double FeatureSize,
    Vector Wind,
    double DistanceGain)
{
    public static BattleFluidHazeConfiguration MakeFog()
    {
        return new BattleFluidHazeConfiguration(
            Theme.Battle.Fluid.FogHazeColor,
            Density: 1.6,
            Veil: 0.45,
            Reach: 56.0,
            FeatureSize: 1.2,
            new Vector(0.05, 0.02),
            DistanceGain: 0.8);
    }

    public static BattleFluidHazeConfiguration MakeMiasma()
    {
        return new BattleFluidHazeConfiguration(
            Theme.Battle.Fluid.MiasmaHazeColor,
            Density: 1.6,
            Veil: 0.35,
            Reach: 56.0,
            FeatureSize: 1.0,
            new Vector(0.04, 0.02),
            DistanceGain: 0.8);
    }

    public static BattleFluidHazeConfiguration MakeDust()
    {
        return new BattleFluidHazeConfiguration(
            Theme.Battle.Fluid.DustHazeColor,
            Density: 1.2,
            Veil: 0.35,
            Reach: 44.0,
            FeatureSize: 1.4,
            new Vector(0.08, 0.02),
            DistanceGain: 0.6);
    }

    public static BattleFluidHazeConfiguration MakeVapor()
    {
        return new BattleFluidHazeConfiguration(
            Theme.Battle.Fluid.VaporHazeColor,
            Density: 1.0,
            Veil: 0.25,
            Reach: 44.0,
            FeatureSize: 1.0,
            new Vector(0.03, -0.02),
            DistanceGain: 0.4);
    }
}
