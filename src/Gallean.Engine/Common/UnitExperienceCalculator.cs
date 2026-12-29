namespace Gallean.Engine;

internal static class UnitExperienceCalculator
{
    public static UnitExperience GetExperience(
        UnitDefinition definition,
        int level,
        int experience,
        UnitStats stats,
        ScenarioDefinition scenario)
    {
        bool isMaxLevel;
        bool isPendingUpgrade;

        if (CanGainExperience(definition.Category))
        {
            isMaxLevel = definition.Leadership is > 0 && level >= scenario.MaxLeaderLevel;

            if (isMaxLevel)
            {
                isPendingUpgrade = false;
            }
            else
            {
                isPendingUpgrade = experience >= stats.ExperienceNextLevel - 1;
            }
        }
        else
        {
            isMaxLevel = true;
            isPendingUpgrade = false;
        }

        return new UnitExperience(experience, stats.ExperienceNextLevel, isMaxLevel, isPendingUpgrade);
    }

    public static int GetTotalExperience(
        UnitDefinition definition,
        int level,
        int experience,
        IGameDefinitionProvider definitions)
    {
        int total = experience;

        for (int gainedLevel = definition.Level; gainedLevel < level; gainedLevel++)
        {
            UnitDynamicUpgrade upgrade = UnitDynamicUpgradeCalculator.Calculate(definition, gainedLevel, definitions);

            total += definition.ExperienceNextLevel + upgrade.ExperienceNextLevel;
        }

        return total;
    }

    private static bool CanGainExperience(UnitCategory category)
    {
        return category switch
        {
            UnitCategory.Soldier => true,
            UnitCategory.Thief => false,
            UnitCategory.Leader => true,
            UnitCategory.Summon => false,
            UnitCategory.Illusion => false,
            UnitCategory.NeutralLeader => true,
            UnitCategory.NeutralSoldier => true,
            UnitCategory.Guardian => false
        };
    }
}
