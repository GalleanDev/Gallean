namespace Gallean.Client;

internal interface IGamepadStateReader
{
    GamepadSnapshot? ReadSnapshot();
}
