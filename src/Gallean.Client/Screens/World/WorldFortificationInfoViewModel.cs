using Gallean.Engine;

namespace Gallean.Client;

internal sealed record WorldFortificationInfoViewModel(
    string Title,
    IReadOnlyList<TextSpans> Lines,
    string? Note,
    string? StackTitle,
    WorldUnitGroupInfoGridViewModel Stack,
    TextSpans? StackExperienceLine,
    WorldUnitGroupInfoGridViewModel Garrison,
    TextSpans? GarrisonExperienceLine) : WorldPositionInfoViewModel
{
    public static WorldFortificationInfoViewModel CreateCapital(
        WorldState world,
        WorldPlayerId viewPlayerId,
        WorldCapital capital,
        WorldStack? stack,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts,
        IUnitStatsProvider stats)
    {
        WorldPlayer owner = world.Players[capital.OwnerId];
        WorldRaceDefinition race = definitions.GetRace(owner.Race);

        string name = texts.GetScenarioText(capital.NameTextId);

        return Create(
            name,
            TrSpans("City level: {0:*}", Tr("Capital")),
            race.CapitalRegeneration,
            capital,
            owner,
            stack,
            world,
            viewPlayerId,
            definitions,
            texts,
            stats);
    }

    public static WorldFortificationInfoViewModel CreateCity(
        WorldState world,
        WorldPlayerId viewPlayerId,
        WorldCity city,
        WorldStack? stack,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts,
        IUnitStatsProvider stats)
    {
        WorldPlayer owner = world.Players[city.OwnerId];
        WorldCityDefinition definition = definitions.GetCity(city.DefinitionId);

        string name = texts.GetScenarioText(city.NameTextId);

        return Create(
            FormatCityTitle(city, name),
            TrSpans("City level: {0:*}", definition.Level),
            definition.Regeneration,
            city,
            owner,
            stack,
            world,
            viewPlayerId,
            definitions,
            texts,
            stats);
    }

    private static WorldFortificationInfoViewModel Create(
        string title,
        TextSpans levelLine,
        int regeneration,
        WorldFortification fortification,
        WorldPlayer owner,
        WorldStack? stack,
        WorldState world,
        WorldPlayerId viewPlayerId,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts,
        IUnitStatsProvider stats)
    {
        string raceName = WorldPlayerFormatter.FormatRaceName(definitions, texts, owner);
        TextSpans ownerLine = TrSpans("Owner: {0:*}", raceName);
        TextSpans regenerationLine = TrSpans("Hit point regeneration per turn: {0:*}", Tr("{0}%", regeneration));
        string? stackTitle = FormatStackTitle(stack, definitions, texts);

        if (WorldVisibility.KnowsPlayerContents(world, viewPlayerId, owner.Id))
        {
            WorldUnitGroupInfoGridViewModel stackGrid = CreateStackGrid(stack, world, viewPlayerId, definitions, texts, stats);
            WorldUnitGroupInfoGridViewModel garrisonGrid = WorldUnitGroupInfoGridViewModel.Create(fortification.Garrison, isFacingLeft: true, owner, definitions, texts, stats);

            return new WorldFortificationInfoViewModel(
                title,
                [levelLine, ownerLine, regenerationLine],
                null,
                stackTitle,
                stackGrid,
                FormatExperienceLine(owner, stackGrid),
                garrisonGrid,
                FormatExperienceLine(owner, garrisonGrid));
        }
        else
        {
            return new WorldFortificationInfoViewModel(
                title,
                [levelLine, ownerLine, regenerationLine],
                Tr("A thief must spy on this city to gain information about it."),
                stackTitle,
                WorldUnitGroupInfoGridViewModel.Empty,
                null,
                WorldUnitGroupInfoGridViewModel.Empty,
                null);
        }
    }

    private static WorldUnitGroupInfoGridViewModel CreateStackGrid(
        WorldStack? stack,
        WorldState world,
        WorldPlayerId viewPlayerId,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts,
        IUnitStatsProvider stats)
    {
        if (stack is not null && WorldVisibility.KnowsPlayerContents(world, viewPlayerId, stack.OwnerId))
        {
            WorldPlayer owner = world.Players[stack.OwnerId];

            return WorldUnitGroupInfoGridViewModel.Create(stack.Units, isFacingLeft: false, owner, definitions, texts, stats);
        }
        else
        {
            return WorldUnitGroupInfoGridViewModel.Empty;
        }
    }

    private static TextSpans? FormatExperienceLine(WorldPlayer owner, WorldUnitGroupInfoGridViewModel grid)
    {
        if (owner.Race == WorldRace.Neutral && grid.ExperienceKilled > 0)
        {
            return TrSpans("Experience for victory: {0:*}", grid.ExperienceKilled);
        }
        else
        {
            return null;
        }
    }

    private static string? FormatStackTitle(WorldStack? stack, IGameDefinitionProvider definitions, IGameTextProvider texts)
    {
        if (stack is not null)
        {
            (WorldUnit leader, GridPosition _, UnitDefinition _) = stack.GetLeader(definitions);
            string leaderName = UnitNameResolver.Resolve(leader, definitions, texts);

            return Tr("{0}'s party", leaderName);
        }
        else
        {
            return null;
        }
    }

    private static string FormatCityTitle(WorldCity city, string name)
    {
        if (city.RiotTurns > 0)
        {
            return Tr("{0} (RIOT)", name);
        }
        else
        {
            return name;
        }
    }
}
