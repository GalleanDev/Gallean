using System.Text.Json.Serialization;

namespace Gallean.Entities;

public static partial class Db
{
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "Type")]
    [JsonDerivedType(typeof(Level), "Level")]
    [JsonDerivedType(typeof(Experience), "Experience")]
    [JsonDerivedType(typeof(ScaledExperience), "ScaledExperience")]
    public closed record GlobalsLevelInheritance
    {
        public sealed record Level : GlobalsLevelInheritance;

        public sealed record Experience(
            int Percent,
            int MaxLevel
        ) : GlobalsLevelInheritance;

        public sealed record ScaledExperience(
            int Percent,
            int MaxLevel,
            int NextLevelOffset,
            int NextLevelDivisor
        ) : GlobalsLevelInheritance;
    }
}
