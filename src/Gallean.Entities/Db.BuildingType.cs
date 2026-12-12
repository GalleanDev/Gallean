using System.Text.Json.Serialization;

namespace Gallean.Entities;

public static partial class Db
{
    public enum BuildingType
    {
        [JsonStringEnumMemberName("L_GUILD")]
        Guild,

        [JsonStringEnumMemberName("L_HEAL")]
        Heal,

        [JsonStringEnumMemberName("L_MAGIC")]
        Magic,

        [JsonStringEnumMemberName("L_UNIT")]
        Unit,

        [JsonStringEnumMemberName("L_FIGHTER")]
        Fighter,

        [JsonStringEnumMemberName("L_MAGE")]
        Mage,

        [JsonStringEnumMemberName("L_ARCHER")]
        Archer,

        [JsonStringEnumMemberName("L_SPECIAL")]
        Special,

        [JsonStringEnumMemberName("L_CUSTOM")]
        Custom
    }
}
