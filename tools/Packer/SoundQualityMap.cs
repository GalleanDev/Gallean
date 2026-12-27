namespace Packer;

internal static class SoundQualityMap
{
    private const float LowQuality = 0.0f;
    private const float StandardQuality = 0.5f;

    public static float GetQuality(AssetSoundKey key)
    {
        return key switch
        {
            AssetSoundKey.MenuMusic => StandardQuality,
            AssetSoundKey.WorldMusic => StandardQuality,
            AssetSoundKey.AmbientMusic => StandardQuality,
            AssetSoundKey.CapitalMusic => StandardQuality,
            AssetSoundKey.BattleMusic => StandardQuality,
            AssetSoundKey.BriefingMusic => StandardQuality,
            AssetSoundKey.StartupMusic => StandardQuality,
            AssetSoundKey.VictoryMusic => LowQuality,
            AssetSoundKey.BriefingVoice => LowQuality,
            AssetSoundKey.VictoryVoice => StandardQuality,
            AssetSoundKey.ScenarioEventVoice => LowQuality,
            AssetSoundKey.InterfaceOpen => StandardQuality,
            AssetSoundKey.Beep => StandardQuality,
            AssetSoundKey.BookOpen => StandardQuality,
            AssetSoundKey.BookClose => StandardQuality,
            AssetSoundKey.TurnStart => StandardQuality,
            AssetSoundKey.WorldBattleStart => StandardQuality,
            AssetSoundKey.Occupy => StandardQuality,
            AssetSoundKey.RuinEnter => StandardQuality,
            AssetSoundKey.RuinLoot => StandardQuality,
            AssetSoundKey.BuildingConstruct => StandardQuality,
            AssetSoundKey.CityGrow => StandardQuality,
            AssetSoundKey.CityEnter => StandardQuality,
            AssetSoundKey.CityExit => StandardQuality,
            AssetSoundKey.CityRiotEnd => StandardQuality,
            AssetSoundKey.BagPickUp => StandardQuality,
            AssetSoundKey.UnitPurchase => StandardQuality,
            AssetSoundKey.SitePurchase => StandardQuality,
            AssetSoundKey.SiteEnter => StandardQuality,
            AssetSoundKey.ItemUse => StandardQuality,
            AssetSoundKey.SpellResearch => StandardQuality,
            AssetSoundKey.ThiefAction => StandardQuality,
            AssetSoundKey.BattleUnitAttack => StandardQuality,
            AssetSoundKey.BattleUnitHit => StandardQuality,
            AssetSoundKey.BattleUnitTouch => StandardQuality,
            AssetSoundKey.BattleUnitDamaged => StandardQuality,
            AssetSoundKey.BattleEffect.Heal => StandardQuality,
            AssetSoundKey.BattleEffect.Death => StandardQuality,
            AssetSoundKey.BattleEffect.Status => StandardQuality,
            AssetSoundKey.BattleEffect.Potion => StandardQuality,
            AssetSoundKey.StackUnitMove => StandardQuality,
            AssetSoundKey.StackBoatMove => StandardQuality,
            AssetSoundKey.StackUnitResponse => StandardQuality,
            AssetSoundKey.StackUnitAttack => StandardQuality,
            AssetSoundKey.StackUnitIdle => StandardQuality,
            AssetSoundKey.StackUnitDeath => StandardQuality,
            AssetSoundKey.StackDestroy => StandardQuality,
            AssetSoundKey.StackSummonDestroy => StandardQuality,
            AssetSoundKey.StackCreate => StandardQuality,
            AssetSoundKey.WorldSpellCast => StandardQuality,
            AssetSoundKey.Ambient => StandardQuality,
            AssetSoundKey.AmbientCapital => StandardQuality,
            AssetSoundKey.AmbientRuin => StandardQuality
        };
    }
}
