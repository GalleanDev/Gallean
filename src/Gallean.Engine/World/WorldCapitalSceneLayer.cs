namespace Gallean.Engine;

public closed record WorldCapitalSceneLayer
{
    public sealed record Background(int Index) : WorldCapitalSceneLayer;

    public sealed record Animation(int Index) : WorldCapitalSceneLayer;

    public sealed record Building(WorldPlayerBuildingDefinitionId BuildingId) : WorldCapitalSceneLayer;
}
