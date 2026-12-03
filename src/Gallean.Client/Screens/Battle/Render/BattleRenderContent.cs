namespace Gallean.Client;

internal sealed record BattleRenderContent(
    BattleGround Ground,
    BattleUnitShaderProgram UnitShaderProgram,
    BattleBackgroundShaderProgram BackgroundShaderProgram,
    IReadOnlyList<BattleFluidShaderProgram> FluidShaderPrograms,
    BattleFluidCoverShaderProgram FluidCoverShaderProgram,
    BattleRainShaderProgram RainShaderProgram,
    BattleSnowShaderProgram SnowShaderProgram,
    BattleShadowShaderProgram ShadowShaderProgram,
    BattleWorldTransitionShaderProgram TransitionShaderProgram,
    BattleSideSwitchShaderProgram SideSwitchShaderProgram,
    double ShadowStrength);
