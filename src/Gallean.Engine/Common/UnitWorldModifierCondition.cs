using System.Collections.Immutable;
using Gallean.Common;

namespace Gallean.Engine;

public closed record UnitWorldModifierCondition
{
    public sealed record Lord(LordCategory Category) : UnitWorldModifierCondition;

    public sealed record Terrain(WorldMapTerrain Value) : UnitWorldModifierCondition;

    public sealed record OwnTerrain : UnitWorldModifierCondition;

    public sealed record Feature(WorldMapFeature Value) : UnitWorldModifierCondition;

    public sealed record Fortification(WorldRace? OwnerRace) : UnitWorldModifierCondition;

    public sealed record Ruin : UnitWorldModifierCondition;

    public sealed record Position(GridPosition Value) : UnitWorldModifierCondition;

    public sealed record Nearby(UnitModifierDefinitionId ModifierId, int Radius, bool IsHostile) : UnitWorldModifierCondition;

    public sealed record NearbyRuin(int Radius) : UnitWorldModifierCondition;

    public sealed record NearbyFortification(int Radius) : UnitWorldModifierCondition;

    public sealed record NearbyResourceNode(int Radius) : UnitWorldModifierCondition;

    public sealed record EquipmentItem(ImmutableArray<LeaderEquipmentSlot> Slots, ItemDefinitionId ItemId) : UnitWorldModifierCondition
    {
        public bool Equals(EquipmentItem? other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return Slots.SequenceEqual(other.Slots) &&
                   ItemId == other.ItemId;
        }

        public override int GetHashCode()
        {
            HashCode hash = new();

            hash.AddSequence(Slots);
            hash.Add(ItemId);

            return hash.ToHashCode();
        }
    }

    public sealed record EquipmentOccupied(ImmutableArray<LeaderEquipmentSlot> Slots) : UnitWorldModifierCondition
    {
        public bool Equals(EquipmentOccupied? other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return Slots.SequenceEqual(other.Slots);
        }

        public override int GetHashCode()
        {
            HashCode hash = new();

            hash.AddSequence(Slots);

            return hash.ToHashCode();
        }
    }

    public sealed record EquipmentEmpty(ImmutableArray<LeaderEquipmentSlot> Slots) : UnitWorldModifierCondition
    {
        public bool Equals(EquipmentEmpty? other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return Slots.SequenceEqual(other.Slots);
        }

        public override int GetHashCode()
        {
            HashCode hash = new();

            hash.AddSequence(Slots);

            return hash.ToHashCode();
        }
    }

    public sealed record EquipmentValue(ImmutableArray<LeaderEquipmentSlot> Slots, int Gold) : UnitWorldModifierCondition
    {
        public bool Equals(EquipmentValue? other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return Slots.SequenceEqual(other.Slots) &&
                   Gold == other.Gold;
        }

        public override int GetHashCode()
        {
            HashCode hash = new();

            hash.AddSequence(Slots);
            hash.Add(Gold);

            return hash.ToHashCode();
        }
    }

    public sealed record Pick(int Index, int Count) : UnitWorldModifierCondition;

    public sealed record TotalExperience(int Value) : UnitWorldModifierCondition;

    public sealed record ScenarioVariable(string Name, ImmutableArray<UnitModifierDefinitionId> IgnoredByModifierIds) : UnitWorldModifierCondition
    {
        public bool Equals(ScenarioVariable? other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return Name == other.Name &&
                   IgnoredByModifierIds.SequenceEqual(other.IgnoredByModifierIds);
        }

        public override int GetHashCode()
        {
            HashCode hash = new();

            hash.Add(Name);
            hash.AddSequence(IgnoredByModifierIds);

            return hash.ToHashCode();
        }
    }
}
