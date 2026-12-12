namespace Gallean.Entities.GameData;

public static class GameDataCommon
{
    public static string Path => System.IO.Path.Combine(AppContext.BaseDirectory, "Common.galleandata");
}
