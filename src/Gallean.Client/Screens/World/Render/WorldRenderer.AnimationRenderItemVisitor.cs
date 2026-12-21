using Avalonia;
using Gallean.Common;
using static Gallean.Client.WorldRenderState;

namespace Gallean.Client;

internal sealed partial class WorldRenderer
{
    private sealed class AnimationRenderItemVisitor : IWorldAnimationVisitor<TimeSpan, IReadOnlyList<AnimationRenderItem>>
    {
        public IReadOnlyList<AnimationRenderItem> Visit(StackMove animation, TimeSpan animationTime)
        {
            (Point center, StackMoveStep step, int depth) = animation.Sample(animationTime);

            return
            [
                new AnimationRenderItem.StackObject(
                    center,
                    step.AssetKey,
                    step.ShadowKey,
                    step.AuraKey,
                    animation.BannerKey,
                    animation.Opacity,
                    animation.IsObjective,
                    animation.Highlight,
                    depth)
            ];
        }

        public IReadOnlyList<AnimationRenderItem> Visit(Effect animation, TimeSpan animationTime)
        {
            int frameIndex = AnimationRate.Sprites.GetFrameIndex(animationTime);

            return [new AnimationRenderItem.Effect(animation.AssetKey, animation.FrameCount, animation.Position, frameIndex, animation.Depth)];
        }

        public IReadOnlyList<AnimationRenderItem> Visit(SpellCast animation, TimeSpan animationTime)
        {
            List<AnimationRenderItem> items = [];
            SpellCastLayerRenderItemVisitor visitor = new(animation.Position, animation.Rate.GetFrameIndex(animationTime));

            foreach (SpellCastLayer layer in animation.Layers)
            {
                AnimationRenderItem? item = layer.Accept(visitor, Empty.Value);

                if (item is not null)
                {
                    items.Add(item);
                }
            }

            return items;
        }

        public IReadOnlyList<AnimationRenderItem> Visit(Pause animation, TimeSpan animationTime)
        {
            return [];
        }

        public IReadOnlyList<AnimationRenderItem> Visit(StackBattle animation, TimeSpan animationTime)
        {
            int frameIndex = AnimationRate.Sprites.GetFrameIndex(animationTime).Mod(animation.FrameCount);

            return [new AnimationRenderItem.StackBattle(animation.AssetKey, animation.FrameCount, animation.Position, frameIndex, animation.Depth)];
        }

        public IReadOnlyList<AnimationRenderItem> Visit(BattleTransition animation, TimeSpan animationTime)
        {
            return [];
        }
    }
}
