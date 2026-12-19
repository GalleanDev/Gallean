using Avalonia;
using Avalonia.Media;
using Gallean.Common;

namespace Gallean.Client;

internal sealed partial record WorldRenderState
{
    public closed record WorldAnimation : IAnimationObject
    {
        public abstract TimeSpan Duration { get; }

        public virtual bool StopsSoundOnCompletion => false;

        public abstract TResult Accept<TContext, TResult>(IWorldAnimationVisitor<TContext, TResult> visitor, TContext context);

        public virtual bool Continues(WorldAnimation previous)
        {
            return false;
        }
    }

    public sealed record StackMoveStep(
        WorldPosition Position,
        int Depth,
        AssetAnimationKey AssetKey,
        AssetAnimationKey? ShadowKey,
        AssetAnimationKey? AuraKey,
        TimeSpan Start);

    public sealed record StackMove(
        WorldStackId StackId,
        AssetSoundKey SoundKey,
        AssetSpriteKey BannerKey,
        IReadOnlyList<StackMoveStep> Steps,
        double Opacity,
        bool IsObjective,
        Color? Highlight) : WorldAnimation
    {
        public override TimeSpan Duration => Steps[^1].Start;

        public override bool StopsSoundOnCompletion => true;

        public override TResult Accept<TContext, TResult>(IWorldAnimationVisitor<TContext, TResult> visitor, TContext context)
        {
            return visitor.Visit(this, context);
        }

        public override bool Continues(WorldAnimation previous)
        {
            return previous is StackMove move &&
                   move.StackId == StackId &&
                   move.Steps.Count <= Steps.Count &&
                   move.Steps[^1].Position == Steps[move.Steps.Count - 1].Position;
        }

        public (Point Center, StackMoveStep Step, int Depth) Sample(TimeSpan elapsed)
        {
            for (int index = 1; index < Steps.Count; index++)
            {
                StackMoveStep to = Steps[index];

                if (elapsed < to.Start)
                {
                    StackMoveStep from = Steps[index - 1];
                    double offset = elapsed.ToAnimationProgress(from.Start, to.Start - from.Start);
                    Point a = WorldTransform.ToWorldPoint(from.Position);
                    Point b = WorldTransform.ToWorldPoint(to.Position);
                    Point center = new(double.Lerp(a.X, b.X, offset), double.Lerp(a.Y, b.Y, offset));
                    int depth = (int)Math.Floor(from.Depth + ((to.Depth - from.Depth) * offset));

                    // Turn on reaching the tile. Embarking and disembarking
                    // still switch the sprite halfway across the shoreline.
                    bool sameSurface = (from.AssetKey is AssetAnimationKey.StackUnit && to.AssetKey is AssetAnimationKey.StackUnit) ||
                                       (from.AssetKey is AssetAnimationKey.StackBoat && to.AssetKey is AssetAnimationKey.StackBoat);

                    return (center, sameSurface || offset < 0.5 ? from : to, depth);
                }
            }

            StackMoveStep end = Steps[^1];

            return (WorldTransform.ToWorldPoint(end.Position), end, end.Depth);
        }

        public bool Equals(StackMove? other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return StackId == other.StackId &&
                   SoundKey == other.SoundKey &&
                   BannerKey == other.BannerKey &&
                   Steps.SequenceEqual(other.Steps) &&
                   Opacity == other.Opacity &&
                   IsObjective == other.IsObjective &&
                   Highlight == other.Highlight;
        }

        public override int GetHashCode()
        {
            HashCode hash = new();

            hash.Add(StackId);
            hash.Add(SoundKey);
            hash.Add(BannerKey);
            hash.AddSequence(Steps);
            hash.Add(Opacity);
            hash.Add(IsObjective);
            hash.Add(Highlight);

            return hash.ToHashCode();
        }
    }

    public sealed record Effect(
        AssetSoundKey? SoundKey,
        WorldPosition Position,
        int Depth,
        AssetAnimationKey AssetKey,
        int FrameCount) : WorldAnimation
    {
        public override TimeSpan Duration => AnimationRate.Sprites.GetDuration(FrameCount);

        public override TResult Accept<TContext, TResult>(IWorldAnimationVisitor<TContext, TResult> visitor, TContext context)
        {
            return visitor.Visit(this, context);
        }
    }

    public sealed record Pause(TimeSpan Duration) : WorldAnimation
    {
        public override TimeSpan Duration { get; } = Duration;

        public override TResult Accept<TContext, TResult>(IWorldAnimationVisitor<TContext, TResult> visitor, TContext context)
        {
            return visitor.Visit(this, context);
        }
    }

    public sealed record StackBattle(
        WorldPosition Position,
        int Depth,
        AssetAnimationKey AssetKey,
        int FrameCount) : WorldAnimation
    {
        public override TimeSpan Duration => TimeSpan.MaxValue;

        public override TResult Accept<TContext, TResult>(IWorldAnimationVisitor<TContext, TResult> visitor, TContext context)
        {
            return visitor.Visit(this, context);
        }
    }

    public sealed record BattleTransition(WorldPosition Position, BattleTransitionType Type) : WorldAnimation
    {
        public override TimeSpan Duration => Type switch
        {
            BattleTransitionType.In => TimeSpan.FromSeconds(1.2),
            BattleTransitionType.Out => TimeSpan.FromSeconds(0.8)
        };

        public override TResult Accept<TContext, TResult>(IWorldAnimationVisitor<TContext, TResult> visitor, TContext context)
        {
            return visitor.Visit(this, context);
        }
    }

    public sealed record TerrainExpansionAnimation(
        AssetSoundKey SoundKey,
        MapTerrain OldTerrain,
        IReadOnlyList<TerrainExpansionTile> Tiles,
        IReadOnlyList<TerrainExpansionTree> Trees,
        TimeSpan Fade,
        TimeSpan Duration) : IAnimationObject
    {
        public bool Equals(TerrainExpansionAnimation? other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return SoundKey == other.SoundKey &&
                   OldTerrain == other.OldTerrain &&
                   Tiles.SequenceEqual(other.Tiles) &&
                   Trees.SequenceEqual(other.Trees) &&
                   Fade == other.Fade &&
                   Duration == other.Duration;
        }

        public override int GetHashCode()
        {
            HashCode hash = new();

            hash.Add(SoundKey);
            hash.Add(OldTerrain);
            hash.AddSequence(Tiles);
            hash.AddSequence(Trees);
            hash.Add(Fade);
            hash.Add(Duration);

            return hash.ToHashCode();
        }
    }

    public sealed record TerrainExpansionTile(
        WorldPosition Position,
        TimeSpan TopStart,
        TimeSpan RightStart,
        TimeSpan BottomStart,
        TimeSpan LeftStart);

    public sealed record TerrainExpansionTree(
        WorldPosition Position,
        int Depth,
        AssetSpriteKey AssetKey,
        TimeSpan Start);

    public closed record SpellCastLayer(int Depth)
    {
        public sealed record Effect(
            AssetAnimationKey AssetKey,
            int Depth,
            int FrameCount) : SpellCastLayer(Depth)
        {
            public override TResult Accept<TContext, TResult>(ISpellCastLayerVisitor<TContext, TResult> visitor, TContext context)
            {
                return visitor.Visit(this, context);
            }
        }

        public sealed record Summon(
            Stack Stack,
            int RevealFrame) : SpellCastLayer(Stack.Depth)
        {
            public override TResult Accept<TContext, TResult>(ISpellCastLayerVisitor<TContext, TResult> visitor, TContext context)
            {
                return visitor.Visit(this, context);
            }
        }

        public abstract TResult Accept<TContext, TResult>(ISpellCastLayerVisitor<TContext, TResult> visitor, TContext context);
    }

    public sealed record SpellCast(
        AssetSoundKey SoundKey,
        WorldPosition Position,
        IReadOnlyList<SpellCastLayer> Layers,
        WorldStackId? SummonedStackId,
        int FrameCount,
        AnimationRate Rate) : WorldAnimation
    {
        public override TimeSpan Duration => Rate.GetDuration(FrameCount);

        public override TResult Accept<TContext, TResult>(IWorldAnimationVisitor<TContext, TResult> visitor, TContext context)
        {
            return visitor.Visit(this, context);
        }

        public bool Equals(SpellCast? other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return SoundKey == other.SoundKey &&
                   Position == other.Position &&
                   Layers.SequenceEqual(other.Layers) &&
                   SummonedStackId == other.SummonedStackId &&
                   FrameCount == other.FrameCount &&
                   Rate == other.Rate;
        }

        public override int GetHashCode()
        {
            HashCode hash = new();

            hash.Add(SoundKey);
            hash.Add(Position);
            hash.AddSequence(Layers);
            hash.Add(SummonedStackId);
            hash.Add(FrameCount);
            hash.Add(Rate);

            return hash.ToHashCode();
        }
    }
}
