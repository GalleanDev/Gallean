using Avalonia;
using Gallean.Common;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed class BuildingGraphBuilder(
    IGameDefinitionProvider definitions,
    IGameTextProvider texts,
    IUnitStatsProvider stats,
    LordDefinition lord,
    WorldPlayerBuildings buildings,
    WorldResourceSet resources,
    WorldGetBuildingsInfoCommand.Result info)
{
    private const double CommonSpacing = 1.6;
    private const double CommonDiameter = 1.3125;

    private const double RootRadius = 2.65;
    private const double ExtentMargin = 0.6;
    private const double LevelStep = 1.25;
    private const double ProjectionY = 0.8;
    private const double UnitSectorHalfSpanDegrees = 38.0;
    private const double CustomSectorHalfSpanDegrees = 10.0;

    private const double HubRadiusX = 1.7;
    private const double HubRadiusY = 1.9;
    private const double HubRowPadding = 1.1;
    private const double HubEntryRadius = 115.75 / 1024.0;
    private const double HubSize = CommonDiameter / 2.0 / HubEntryRadius;

    private static readonly IReadOnlyList<Point> HubEntries =
    [
        new(0.0, -131.3 / 1024.0),
        new(-178.0 / 1024.0, 65.7 / 1024.0),
        new(178.0 / 1024.0, 65.7 / 1024.0)
    ];

    private readonly IReadOnlyList<WorldPlayerBuildingDefinition> available = CollectBuildings(definitions, lord, info);
    private readonly IReadOnlyDictionary<WorldPlayerBuildingDefinitionId, WorldGetBuildingsInfoCommand.Building> buildingInfos = CollectBuildingInfos(info);

    public BuildingGraphViewModel Build()
    {
        if (available.Count <= 0)
        {
            return BuildingGraphViewModel.Empty;
        }

        IReadOnlyDictionary<WorldPlayerBuildingDefinitionId, BuildingBranchType?> branches = ResolveBranches();
        List<int> levels = CollectLevels(branches);
        IReadOnlyList<WorldPlayerBuildingDefinition> commons = CollectMembers(null, branches);

        double hubRadiusX = Math.Max(HubRadiusX, (commons.Count - 1) / 2.0 * CommonSpacing + HubRowPadding);
        double hubSize = commons.Count == HubEntries.Count ? HubSize : 0.0;
        List<BuildingNodeViewModel> commonNodes = ProcessCommons(commons, hubSize);
        List<BuildingNodeViewModel> nodes = [.. commonNodes];
        List<BuildingLink> links = [];

        foreach (BuildingBranchType type in Enum.GetValues<BuildingBranchType>())
        {
            IReadOnlyList<WorldPlayerBuildingDefinition> members = CollectMembers(type, branches);

            if (members.Count > 0)
            {
                BuildingBranchViewModel branch = new(type);
                (List<BuildingNodeViewModel> branchNodes, List<BuildingLink> branchLinks) = ProcessBranch(branch, members, commonNodes, branches, levels);

                nodes.AddRange(branchNodes);
                links.AddRange(branchLinks);
            }
        }

        List<BuildingRingViewModel> rings = [];

        for (int index = 0; index < levels.Count; index++)
        {
            double radius = GetRingRadius(index);

            rings.Add(new BuildingRingViewModel(radius, Tr("Tier {0}", levels[index])));
        }

        double outerRadius = ResolveOuterRadius(branches, levels);

        return new BuildingGraphViewModel(
            nodes,
            links,
            rings,
            hubRadiusX,
            HubRadiusY,
            hubSize,
            ProjectionY,
            Math.Max(outerRadius, hubRadiusX) + ExtentMargin,
            Math.Max(outerRadius * ProjectionY, HubRadiusY) + ExtentMargin);
    }

    private static IReadOnlyList<WorldPlayerBuildingDefinition> CollectBuildings(
        IGameDefinitionProvider definitions,
        LordDefinition lord,
        WorldGetBuildingsInfoCommand.Result info)
    {
        List<WorldPlayerBuildingDefinitionId> ids = [.. lord.BuildingIds];

        foreach (WorldGetBuildingsInfoCommand.Building buildingInfo in info.Available)
        {
            if (!ids.Contains(buildingInfo.BuildingId))
            {
                ids.Add(buildingInfo.BuildingId);
            }
        }

        List<WorldPlayerBuildingDefinition> buildings = [];

        foreach (WorldPlayerBuildingDefinitionId id in ids)
        {
            buildings.Add(definitions.GetPlayerBuilding(id));
        }

        return buildings;
    }

    private static IReadOnlyDictionary<WorldPlayerBuildingDefinitionId, WorldGetBuildingsInfoCommand.Building> CollectBuildingInfos(
        WorldGetBuildingsInfoCommand.Result info)
    {
        Dictionary<WorldPlayerBuildingDefinitionId, WorldGetBuildingsInfoCommand.Building> buildingInfos = [];

        foreach (WorldGetBuildingsInfoCommand.Building buildingInfo in info.Available)
        {
            buildingInfos.Add(buildingInfo.BuildingId, buildingInfo);
        }

        return buildingInfos;
    }

    private static double GetRingRadius(int ringIndex)
    {
        return RootRadius + ringIndex * LevelStep;
    }

    private static double GetSectorCenterDegrees(BuildingBranchType branch)
    {
        return branch switch
        {
            BuildingBranchType.Fighter => 228.0,
            BuildingBranchType.Ranger => 312.0,
            BuildingBranchType.Mage => 132.0,
            BuildingBranchType.Special => 48.0,
            BuildingBranchType.Custom => 0.0
        };
    }

    private static double GetSectorHalfSpanDegrees(BuildingBranchType branch)
    {
        return branch switch
        {
            BuildingBranchType.Fighter => UnitSectorHalfSpanDegrees,
            BuildingBranchType.Ranger => UnitSectorHalfSpanDegrees,
            BuildingBranchType.Mage => UnitSectorHalfSpanDegrees,
            BuildingBranchType.Special => UnitSectorHalfSpanDegrees,
            BuildingBranchType.Custom => CustomSectorHalfSpanDegrees
        };
    }

    private static List<WorldPlayerBuildingDefinition> CollectChildren(
        WorldPlayerBuildingDefinition building,
        IReadOnlyList<WorldPlayerBuildingDefinition> members)
    {
        List<WorldPlayerBuildingDefinition> children = [];

        foreach (WorldPlayerBuildingDefinition candidate in members)
        {
            if (candidate.RequiredId == building.Id)
            {
                children.Add(candidate);
            }
        }

        children.Sort(CompareBuildings);

        return children;
    }

    private static int CountLeaves(WorldPlayerBuildingDefinition building, IReadOnlyList<WorldPlayerBuildingDefinition> members)
    {
        List<WorldPlayerBuildingDefinition> children = CollectChildren(building, members);

        if (children.Count == 0)
        {
            return 1;
        }

        int leaves = 0;

        foreach (WorldPlayerBuildingDefinition child in children)
        {
            leaves += CountLeaves(child, members);
        }

        return leaves;
    }

    private static bool ContainsId(IReadOnlyList<WorldPlayerBuildingDefinition> members, WorldPlayerBuildingDefinitionId? id)
    {
        foreach (WorldPlayerBuildingDefinition member in members)
        {
            if (member.Id == id)
            {
                return true;
            }
        }

        return false;
    }

    private static bool ContainsUnit(BuildingNodeViewModel node, UnitDefinitionId? id)
    {
        foreach (BuildingUnitViewModel unit in node.Units)
        {
            if (unit.UnitId == id)
            {
                return true;
            }
        }

        return false;
    }

    private static BuildingNodeViewModel? FindNode(IReadOnlyList<BuildingNodeViewModel> nodes, WorldPlayerBuildingDefinitionId? id)
    {
        foreach (BuildingNodeViewModel node in nodes)
        {
            if (node.BuildingId == id)
            {
                return node;
            }
        }

        return null;
    }

    private static BuildingBranchType? ConvertBranch(WorldPlayerBuildingDefinition building)
    {
        return building.UnitBranch switch
        {
            UnitBranch.Fighter => BuildingBranchType.Fighter,
            UnitBranch.Ranger => BuildingBranchType.Ranger,
            UnitBranch.Mage => BuildingBranchType.Mage,
            UnitBranch.Special => BuildingBranchType.Special,
            UnitBranch.Sideshow => null,
            UnitBranch.Leader => null,
            null => building.IsSideshow ? BuildingBranchType.Custom : null
        };
    }

    private IReadOnlyDictionary<WorldPlayerBuildingDefinitionId, BuildingBranchType?> ResolveBranches()
    {
        Dictionary<WorldPlayerBuildingDefinitionId, BuildingBranchType?> branches = [];

        foreach (WorldPlayerBuildingDefinition building in available)
        {
            branches.Add(building.Id, ConvertBranch(building));
        }

        return branches;
    }

    private List<int> CollectLevels(IReadOnlyDictionary<WorldPlayerBuildingDefinitionId, BuildingBranchType?> branches)
    {
        List<int> levels = [];

        foreach (WorldPlayerBuildingDefinition building in available)
        {
            if (branches[building.Id] is not null && !levels.Contains(building.Level))
            {
                levels.Add(building.Level);
            }
        }

        foreach (BuildingBranchType type in Enum.GetValues<BuildingBranchType>())
        {
            IReadOnlyList<WorldPlayerBuildingDefinition> members = CollectMembers(type, branches);

            if (type != BuildingBranchType.Custom && members.Count > 0)
            {
                UnitDefinition baseUnit = FindBaseUnit(members);

                if (!levels.Contains(baseUnit.Level))
                {
                    levels.Add(baseUnit.Level);
                }
            }
        }

        levels.Sort();

        return levels;
    }

    private int ResolveRingIndex(
        WorldPlayerBuildingDefinition building,
        IReadOnlyDictionary<WorldPlayerBuildingDefinitionId, BuildingBranchType?> branches,
        List<int> levels)
    {
        int ringIndex = levels.IndexOf(building.Level);

        if (building.RequiredId is not null &&
            branches.TryGetValue(building.RequiredId.Value, out BuildingBranchType? requiredBranch) &&
            requiredBranch is not null)
        {
            WorldPlayerBuildingDefinition required = definitions.GetPlayerBuilding(building.RequiredId.Value);

            return Math.Max(ringIndex, ResolveRingIndex(required, branches, levels) + 1);
        }
        else
        {
            return ringIndex;
        }
    }

    private double ResolveOuterRadius(IReadOnlyDictionary<WorldPlayerBuildingDefinitionId, BuildingBranchType?> branches, List<int> levels)
    {
        double outerRadius = 0;

        foreach (WorldPlayerBuildingDefinition building in available)
        {
            if (branches[building.Id] is not null)
            {
                outerRadius = Math.Max(outerRadius, GetRingRadius(ResolveRingIndex(building, branches, levels)));
            }
        }

        return outerRadius;
    }

    private IReadOnlyList<WorldPlayerBuildingDefinition> CollectMembers(
        BuildingBranchType? branch,
        IReadOnlyDictionary<WorldPlayerBuildingDefinitionId, BuildingBranchType?> branches)
    {
        List<WorldPlayerBuildingDefinition> members = [];

        foreach (WorldPlayerBuildingDefinition building in available)
        {
            if (branches[building.Id] == branch)
            {
                members.Add(building);
            }
        }

        members.Sort(CompareBuildings);

        return members;
    }

    private List<BuildingNodeViewModel> ProcessCommons(IReadOnlyList<WorldPlayerBuildingDefinition> commons, double hubSize)
    {
        List<BuildingNodeViewModel> nodes = [];

        if (hubSize > 0.0)
        {
            for (int index = 0; index < commons.Count; index++)
            {
                Point entry = HubEntries[index];
                double x = Math.Round(entry.X * hubSize, 2);
                double y = Math.Round(entry.Y * hubSize, 2);

                nodes.Add(BuildNode(commons[index], branch: null, x, y));
            }
        }
        else
        {
            for (int index = 0; index < commons.Count; index++)
            {
                double x = (index - (commons.Count - 1) / 2.0) * CommonSpacing;

                nodes.Add(BuildNode(commons[index], branch: null, x, 0.0));
            }
        }

        return nodes;
    }

    private (List<BuildingNodeViewModel> Nodes, List<BuildingLink> Links) ProcessBranch(
        BuildingBranchViewModel branch,
        IReadOnlyList<WorldPlayerBuildingDefinition> members,
        IReadOnlyList<BuildingNodeViewModel> commonNodes,
        IReadOnlyDictionary<WorldPlayerBuildingDefinitionId, BuildingBranchType?> branches,
        List<int> levels)
    {
        List<WorldPlayerBuildingDefinition> roots = [];
        int totalLeaves = 0;

        foreach (WorldPlayerBuildingDefinition member in members)
        {
            if (!ContainsId(members, member.RequiredId))
            {
                roots.Add(member);
                totalLeaves += CountLeaves(member, members);
            }
        }

        double centerDegrees = GetSectorCenterDegrees(branch.Type);
        double halfSpanDegrees = GetSectorHalfSpanDegrees(branch.Type);
        double slotDegrees = 2.0 * halfSpanDegrees / totalLeaves;
        double startDegrees = centerDegrees - halfSpanDegrees;
        BuildingNodeViewModel? baseNode = null;
        List<BuildingNodeViewModel> nodes = [];
        List<BuildingLink> links = [];

        if (branch.Type != BuildingBranchType.Custom)
        {
            UnitDefinition baseUnit = FindBaseUnit(members);
            double angle = double.DegreesToRadians(centerDegrees);
            double radius = GetRingRadius(levels.IndexOf(baseUnit.Level));
            double x = Math.Round(Math.Cos(angle) * radius, 2);
            double y = Math.Round(Math.Sin(angle) * radius * ProjectionY, 2);

            baseNode = BuildBaseNode(baseUnit, branch, x, y);
            nodes.Add(baseNode);
        }

        int firstLeaf = 0;

        foreach (WorldPlayerBuildingDefinition root in roots)
        {
            (List<BuildingNodeViewModel> subtreeNodes, List<BuildingLink> subtreeLinks) =
                ProcessSubtree(root, branch, firstLeaf, members, branches, levels, startDegrees, slotDegrees);

            BuildingNodeViewModel? source = FindNode(commonNodes, root.RequiredId) ?? baseNode;

            if (source is not null)
            {
                links.Add(new BuildingLink(source, subtreeNodes[0], ResolveLinkType(source, root)));
            }

            nodes.AddRange(subtreeNodes);
            links.AddRange(subtreeLinks);
            firstLeaf += CountLeaves(root, members);
        }

        return (nodes, links);
    }

    private (List<BuildingNodeViewModel> Nodes, List<BuildingLink> Links) ProcessSubtree(
        WorldPlayerBuildingDefinition building,
        BuildingBranchViewModel branch,
        int firstLeaf,
        IReadOnlyList<WorldPlayerBuildingDefinition> members,
        IReadOnlyDictionary<WorldPlayerBuildingDefinitionId, BuildingBranchType?> branches,
        List<int> levels,
        double startDegrees,
        double slotDegrees)
    {
        List<WorldPlayerBuildingDefinition> children = CollectChildren(building, members);
        int leaves = CountLeaves(building, members);
        double angle = double.DegreesToRadians(startDegrees + slotDegrees * (firstLeaf + leaves / 2.0));
        double radius = GetRingRadius(ResolveRingIndex(building, branches, levels));
        double x = Math.Round(Math.Cos(angle) * radius, 2);
        double y = Math.Round(Math.Sin(angle) * radius * ProjectionY, 2);

        BuildingNodeViewModel node = BuildNode(building, branch, x, y);
        List<BuildingNodeViewModel> nodes = [node];
        List<BuildingLink> links = [];
        int childFirstLeaf = firstLeaf;

        foreach (WorldPlayerBuildingDefinition child in children)
        {
            (List<BuildingNodeViewModel> childNodes, List<BuildingLink> childLinks) =
                ProcessSubtree(child, branch, childFirstLeaf, members, branches, levels, startDegrees, slotDegrees);

            links.Add(new BuildingLink(node, childNodes[0], ResolveLinkType(node, child)));
            nodes.AddRange(childNodes);
            links.AddRange(childLinks);
            childFirstLeaf += CountLeaves(child, members);
        }

        return (nodes, links);
    }

    private BuildingLinkType ResolveLinkType(BuildingNodeViewModel source, WorldPlayerBuildingDefinition building)
    {
        if (building.IsSideshow && !UpgradesUnit(source, building))
        {
            return BuildingLinkType.Requirement;
        }
        else
        {
            return BuildingLinkType.Upgrade;
        }
    }

    private bool UpgradesUnit(BuildingNodeViewModel source, WorldPlayerBuildingDefinition building)
    {
        foreach (UnitDefinitionId unitId in building.UnitIds)
        {
            UnitDefinition? unitDefinition = definitions.TryGetUnit(unitId);

            if (unitDefinition is not null && ContainsUnit(source, unitDefinition.PreviousUnitId))
            {
                return true;
            }
        }

        return false;
    }

    private BuildingNodeViewModel BuildNode(
        WorldPlayerBuildingDefinition building,
        BuildingBranchViewModel? branch,
        double x,
        double y)
    {
        string name = texts.GetGlobalText(building.NameTextId).Text;
        GlobalText description = texts.GetGlobalText(building.DescriptionTextId);
        BuildingStatus status;
        TextSpans? lockedText;
        IReadOnlyList<WorldPlayerBuildingDefinitionId> lockedIds;

        if (buildingInfos.TryGetValue(building.Id, out WorldGetBuildingsInfoCommand.Building? buildingInfo))
        {
            status = ResolveStatus(building, buildingInfo.Error);
            lockedText = FormatLockedText(buildingInfo.LockedIds);
            lockedIds = CollectLockedIds(buildingInfo.LockedIds);
        }
        else
        {
            status = new BuildingStatus.ScenarioLocked();
            lockedText = null;
            lockedIds = [];
        }

        return new BuildingNodeViewModel(
            building.Id,
            definitions.ModId,
            name,
            GlobalTextFormatter.Format(description),
            building.Category,
            branch is null ? Tr("Building") : Tr("Tier {0}", building.Level),
            building.Cost,
            resources,
            status,
            BuildUnits(building),
            branch,
            isBranchRoot: false,
            x,
            y,
            lockedText,
            lockedIds);
    }

    private BuildingNodeViewModel BuildBaseNode(
        UnitDefinition unitDefinition,
        BuildingBranchViewModel branch,
        double x,
        double y)
    {
        GlobalText description = texts.GetGlobalText(unitDefinition.DescriptionTextId);

        return new BuildingNodeViewModel(
            null,
            definitions.ModId,
            texts.GetGlobalText(unitDefinition.NameTextId).Text,
            GlobalTextFormatter.Format(description),
            WorldPlayerBuildingCategory.Unit,
            Tr("Level {0}", unitDefinition.Level),
            WorldResourceSet.Empty,
            resources,
            new BuildingStatus.Built(),
            [BuildUnit(unitDefinition)],
            branch,
            isBranchRoot: true,
            x,
            y,
            null,
            []);
    }

    private IReadOnlyList<WorldPlayerBuildingDefinitionId> CollectLockedIds(IReadOnlyList<WorldPlayerBuildingDefinitionId> lockedIds)
    {
        List<WorldPlayerBuildingDefinitionId> result = [];

        Queue<WorldPlayerBuildingDefinitionId> queue = new(lockedIds);

        while (queue.TryDequeue(out WorldPlayerBuildingDefinitionId lockedId))
        {
            result.Add(lockedId);

            foreach (WorldPlayerBuildingDefinition building in available)
            {
                if (building.RequiredId == lockedId)
                {
                    queue.Enqueue(building.Id);
                }
            }
        }

        return result;
    }

    private TextSpans? FormatLockedText(IReadOnlyList<WorldPlayerBuildingDefinitionId> lockedIds)
    {
        if (lockedIds.Count > 0)
        {
            JoinStringBuilder names = new(", ");

            foreach (WorldPlayerBuildingDefinitionId lockedId in lockedIds)
            {
                WorldPlayerBuildingDefinition locked = definitions.GetPlayerBuilding(lockedId);

                names.Add(texts.GetGlobalText(locked.NameTextId).Text);
            }

            return TrSpans("Permanently locks out {0}", names.ToString());
        }
        else
        {
            return null;
        }
    }

    private BuildingStatus ResolveStatus(WorldPlayerBuildingDefinition building, WorldCommandError? error)
    {
        if (buildings.Acquired.Contains(building.Id))
        {
            return new BuildingStatus.Built();
        }
        else
        {
            switch (error)
            {
                case null:
                    return new BuildingStatus.Constructible();
                case WorldCommandError.BuildingBranchLocked:
                    return new BuildingStatus.BranchLocked();
                case WorldCommandError.BuildingMissingPrerequisite when building.RequiredId is not null:
                    WorldPlayerBuildingDefinition required = definitions.GetPlayerBuilding(building.RequiredId.Value);
                    return new BuildingStatus.MissingPrerequisite(texts.GetGlobalText(required.NameTextId).Text);
                default:
                    return new BuildingStatus.Unavailable(WorldCommandErrorFormatter.Format(error.Value));
            }
        }
    }

    private IReadOnlyList<BuildingUnitViewModel> BuildUnits(WorldPlayerBuildingDefinition building)
    {
        List<BuildingUnitViewModel> units = [];

        foreach (UnitDefinitionId unitId in building.UnitIds)
        {
            UnitDefinition? unitDefinition = definitions.TryGetUnit(unitId);

            if (unitDefinition is not null)
            {
                units.Add(BuildUnit(unitDefinition));
            }
        }

        return units;
    }

    private UnitDefinition FindBaseUnit(IReadOnlyList<WorldPlayerBuildingDefinition> members)
    {
        UnitDefinition unitDefinition = definitions.GetUnit(members[0].UnitIds[0]);

        while (unitDefinition.PreviousUnitId is not null)
        {
            unitDefinition = definitions.GetUnit(unitDefinition.PreviousUnitId.Value);
        }

        return unitDefinition;
    }

    private BuildingUnitViewModel BuildUnit(UnitDefinition unitDefinition)
    {
        WorldUnit unit = new(UnitDetailsViewModel.PreviewUnitId, unitDefinition.Id, unitDefinition.MaxHitpoints, Experience: 0, unitDefinition.Level, [], null, false);

        return new BuildingUnitViewModel(
            unitDefinition.Id,
            new AssetSpriteKey.UnitFace(unitDefinition.Id) { ModId = definitions.ModId },
            new AssetSpriteKey.UnitPortrait(unitDefinition.Id) { ModId = definitions.ModId },
            texts.GetGlobalText(unitDefinition.NameTextId).Text,
            UnitDetailsViewModel.CreateFromWorld(unit, null, definitions, texts, stats));
    }

    private static int CompareBuildings(WorldPlayerBuildingDefinition left, WorldPlayerBuildingDefinition right)
    {
        int rv;

        rv = left.IsSideshow.CompareTo(right.IsSideshow);
        if (rv != 0)
        {
            return rv;
        }

        rv = left.Id.CompareTo(right.Id);
        if (rv != 0)
        {
            return rv;
        }

        return 0;
    }
}
