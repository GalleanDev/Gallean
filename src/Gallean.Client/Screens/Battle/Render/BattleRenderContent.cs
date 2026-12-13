namespace Gallean.Client;

internal sealed record BattleRenderContent(
    BattleGround Ground,
    BattleUnitShaderProgram UnitShaderProgram,
    ColorTableShaderProgram ColorTableShaderProgram,
    BattleBackgroundShaderProgram BackgroundShaderProgram,
    IReadOnlyList<BattleFluidShaderProgram> FluidShaderPrograms,
    BattleFluidCoverShaderProgram FluidCoverShaderProgram,
    BattleRainShaderProgram RainShaderProgram,
    BattleSnowShaderProgram SnowShaderProgram,
    BattleShadowShaderProgram ShadowShaderProgram,
    BattleWorldTransitionShaderProgram TransitionShaderProgram,
    BattleSideSwitchShaderProgram SideSwitchShaderProgram,
    double ShadowStrength);
