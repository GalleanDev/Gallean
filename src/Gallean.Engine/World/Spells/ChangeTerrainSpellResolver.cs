using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine;

internal sealed class ChangeTerrainSpellResolver : IWorldSpellResolver<WorldChangeTerrainSpellEffect>, IStaticInstance<ChangeTerrainSpellResolver>
{
    public WorldCommandResult Resolve(
        WorldState state,
        IEngineContext context,
        WorldPlayerId? casterId,
        WorldSpellTarget? target,
        WorldSpellDefinition spell,
        WorldChangeTerrainSpellEffect effect)
    {
        WorldPlan plan = WorldPlan.For(state);
        ImmutableArray<WorldPosition>.Builder changed = ImmutableArray.CreateBuilder<WorldPosition>();

        foreach (WorldPosition tile in SpellTargetCalculator.GetArea(state, target?.Center, spell.AreaRadius))
        {
            if (CanChange(state, plan, tile, effect))
            {
                changed.Add(tile);
            }
        }

        if (changed.Count > 0)
        {
            return WorldCommandResult.Success(
                Empty.Value,
                [new WorldMapChangedEvent(changed.ToImmutable(), effect.Terrain, effect.Feature)]);
        }
        else
        {
            return WorldCommandResult.Fail(WorldCommandError.SpellTargetInvalid);
        }
    }

    private static bool CanChange(WorldState state, WorldPlan plan, WorldPosition tile, WorldChangeTerrainSpellEffect effect)
    {
        WorldMapCell cell = state.Map.GetCellAt(tile);

        return cell.Terrain != WorldMapTerrain.Water &&
               cell.Feature is WorldMapFeature.None or WorldMapFeature.Forest &&
               (cell.Feature != effect.Feature || effect.Terrain is not null) &&
               !plan.HasStructureAt(tile) &&
               plan.GetRodAt(tile) is null &&
               CanCover(plan, tile, effect.Feature) &&
               state.ResourceNodes.Values.All(node => node.Position.GetDistance(tile) > 1);
    }

    private static bool CanCover(WorldPlan plan, WorldPosition tile, WorldMapFeature feature)
    {
        return feature switch
        {
            WorldMapFeature.Mountain => plan.GetStackAt(tile) is null && plan.GetBagAt(tile) is null,
            WorldMapFeature.None => true,
            WorldMapFeature.Forest => true,
            WorldMapFeature.Road => true
        };
    }
}
