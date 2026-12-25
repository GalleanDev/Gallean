using Gallean.Common;
using Gallean.Engine;
using Gallean.Entities.GameData;

namespace Gallean.Client.Tests;

public sealed class LeaderAbilityFormatterTests
{
    [Test]
    public void OriginalNamesTest()
    {
        GameLoader gameLoader = new(new RandomProvider(0), GameDataCommon.Path, modDataPaths: [], mod: null);
        (_, IGameTextProvider texts, _, _) = gameLoader.LoadCampaigns(Language.English);

        LeaderAbility abilities =
            LeaderAbility.Incorruptible |
            LeaderAbility.WeaponMaster |
            LeaderAbility.WandScrollUse |
            LeaderAbility.WeaponArmorUse |
            LeaderAbility.BannerUse |
            LeaderAbility.JewelryUse |
            LeaderAbility.Rod |
            LeaderAbility.OrbUse |
            LeaderAbility.TalismanUse |
            LeaderAbility.TravelItemUse |
            LeaderAbility.CriticalHit;

        Assert.That(LeaderAbilityFormatter.Format(abilities, texts), Is.EqualTo([
            "Incorruptible",
            "Weapon Master",
            "Read Parchments",
            "Artifact Lore",
            "Banner Bearer",
            "Arcane Knowledge",
            "Plants Rods",
            "Arcane Lore",
            "Arcane Power",
            "Travel Lore",
            "Critical Hit"
        ]));
    }
}
