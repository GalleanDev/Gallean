namespace Gallean.Client;

internal sealed record GameSnapshot(
    WorldState WorldState,
    BattleState? BattleState,
    WorldPlayerId ViewPlayerId)
{
    public bool IsViewPlayerTurn => WorldState.TurnInfo.CurrentPlayerId == ViewPlayerId;

    public bool IsSaveAllowed => IsViewPlayerTurn && BattleState is null;

    public bool IsGameEnded => WorldState.ScenarioState.IsEnded;
}
