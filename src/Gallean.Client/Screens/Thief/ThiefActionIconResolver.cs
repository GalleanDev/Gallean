namespace Gallean.Client;

internal static class ThiefActionIconResolver
{
    public static IconMoniker Resolve(WorldThiefActionType type)
    {
        return type switch
        {
            WorldThiefActionType.PoisonStack => IconMoniker.ThiefActionPoisonStack,
            WorldThiefActionType.Spy => IconMoniker.ThiefActionSpy,
            WorldThiefActionType.StealItem => IconMoniker.ThiefActionStealItem,
            WorldThiefActionType.Assassinate => IconMoniker.ThiefActionAssassinate,
            WorldThiefActionType.CounterfeitOrders => IconMoniker.ThiefActionCounterfeitOrders,
            WorldThiefActionType.Duel => IconMoniker.ThiefActionDuel,
            WorldThiefActionType.PoisonCity => IconMoniker.ThiefActionPoisonCity,
            WorldThiefActionType.StealSpell => IconMoniker.ThiefActionStealSpell,
            WorldThiefActionType.Bribe => IconMoniker.ThiefActionBribe,
            WorldThiefActionType.StealGold => IconMoniker.ThiefActionStealGold,
            WorldThiefActionType.StealMerchant => IconMoniker.ThiefActionStealMerchant,
            WorldThiefActionType.StealMage => IconMoniker.ThiefActionStealMage,
            WorldThiefActionType.SpyRuin => IconMoniker.ThiefActionSpyRuin,
            WorldThiefActionType.RiotCity => IconMoniker.ThiefActionRiotCity,
            WorldThiefActionType.StealMarket => IconMoniker.ThiefActionStealMarket,
            WorldThiefActionType.SabotageMarket => IconMoniker.ThiefActionSabotageMarket
        };
    }
}
