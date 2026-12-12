namespace Gallean.Engine;

public sealed record WorldChangeTerrainSpellEffect(WorldMapTerrain? Terrain, WorldMapFeature Feature) : WorldAbstractSpellEffect
{
    public override TResult Accept<TContext, TResult>(IWorldSpellEffectVisitor<TContext, TResult> visitor, TContext context)
    {
        return visitor.Visit(this, context);
    }
}
