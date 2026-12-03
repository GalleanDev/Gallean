namespace Gallean.Client;

internal sealed record BattleEnvironment(
    BattleTimeOfDay TimeOfDay,
    bool Rain,
    bool Storm,
    bool Snow,
    BattleWindDirection WindDirection);
