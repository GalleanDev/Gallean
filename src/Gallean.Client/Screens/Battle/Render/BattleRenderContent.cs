namespace Gallean.Client;

internal sealed record BattleRenderContent(
    BattleGround Ground,
    BattleUnitShaderProgram UnitShaderProgram,
    ColorTableShaderProgram ColorTableShaderProgram,
    BattleBackgroundShaderProgram BackgroundShaderProgram,
    IReadOnlyList<BattleFluidShaderProgram> FluidShaderPrograms,
    IReadOnlyList<BattleFluidHazeShaderProgram?> FluidHazeShaderPrograms,
    BattleFluidCoverShaderProgram FluidCoverShaderProgram,
    BattleGroundCoverShaderProgram GroundCoverShaderProgram,
    BattleRainShaderProgram RainShaderProgram,
    BattleSnowShaderProgram SnowShaderProgram,
    BattleShadowShaderProgram ShadowShaderProgram,
    BattleWorldTransitionShaderProgram TransitionShaderProgram,
    BattleSideSwitchShaderProgram SideSwitchShaderProgram,
    double ShadowStrength);
