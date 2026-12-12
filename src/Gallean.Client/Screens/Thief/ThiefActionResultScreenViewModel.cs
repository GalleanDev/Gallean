using Gallean.Engine;

namespace Gallean.Client;

internal sealed class ThiefActionResultScreenViewModel : AbstractScreenViewModel
{
    private ThiefActionResultScreenViewModel(
        TextSpans title,
        string text,
        WorldThiefActionType type,
        string actionName,
        bool isSuccess,
        ModId? modId)
    {
        IsSuccess = isSuccess;
        Title = title;
        Text = text;
        ActionName = actionName;
        ActionIcon = ThiefActionIconResolver.Resolve(type);
        ImageKey = new AssetSpriteKey.ThiefActionImage(GetImageType(type), IsLarge: true) { ModId = modId };
    }

    public bool IsSuccess { get; }
    public TextSpans Title { get; }
    public string Text { get; }
    public string ActionName { get; }
    public IconMoniker ActionIcon { get; }
    public AssetSpriteKey.ThiefActionImage ImageKey { get; }

    public override bool CanContinue => true;

    public static ThiefActionResultScreenViewModel CreateMineResult(
        WorldThiefActionType type,
        string actionName,
        bool isSuccess,
        ModId? modId)
    {
        TextSpans title = FormatMineTitle(isSuccess);
        string text = FormatMineText(type, isSuccess);

        return new ThiefActionResultScreenViewModel(title, text, type, actionName, isSuccess, modId);
    }

    public static ThiefActionResultScreenViewModel CreateTheirResult(
        WorldThiefActionType type,
        string actionName,
        WorldUnitGroup target,
        bool isSuccess,
        string theirLordName,
        ModId? modId)
    {
        TextSpans title = TrSpans("Thief actions");
        string text = FormatTheirText(type, target, isSuccess, theirLordName);

        return new ThiefActionResultScreenViewModel(title, text, type, actionName, isSuccess, modId);
    }

    public static ThiefActionResultScreenViewModel CreateMineSpyDiscovery(
        string actionName,
        string theirLordName,
        string theirRaceName,
        ModId? modId)
    {
        TextSpans title = TrSpans("Thief actions");
        string text = Tr("{0}, Lord of the {1}, has discovered the spy you infiltrated in their army. The spy has been captured and executed!", theirLordName, theirRaceName);

        return new ThiefActionResultScreenViewModel(title, text, WorldThiefActionType.Spy, actionName, isSuccess: false, modId);
    }

    public static ThiefActionResultScreenViewModel CreateTheirSpyDiscovery(
        string actionName,
        string theirLordName,
        string theirRaceName,
        ModId? modId)
    {
        TextSpans title = TrSpans("Thief actions");
        string text = Tr("{0}, Lord of the {1}, had infiltrated a spy in your army. The spy has been captured and executed!", theirLordName, theirRaceName);

        return new ThiefActionResultScreenViewModel(title, text, WorldThiefActionType.Spy, actionName, isSuccess: false, modId);
    }

    protected override bool TryClose()
    {
        CloseSelf();

        return true;
    }

    private static WorldThiefActionType GetImageType(WorldThiefActionType type)
    {
        return type switch
        {
            WorldThiefActionType.PoisonStack => WorldThiefActionType.PoisonStack,
            WorldThiefActionType.Spy => WorldThiefActionType.Spy,
            WorldThiefActionType.StealItem => WorldThiefActionType.StealItem,
            WorldThiefActionType.Assassinate => WorldThiefActionType.Assassinate,
            WorldThiefActionType.CounterfeitOrders => WorldThiefActionType.CounterfeitOrders,
            WorldThiefActionType.Duel => WorldThiefActionType.Duel,
            WorldThiefActionType.PoisonCity => WorldThiefActionType.PoisonCity,
            WorldThiefActionType.StealSpell => WorldThiefActionType.StealSpell,
            WorldThiefActionType.Bribe => WorldThiefActionType.Bribe,
            WorldThiefActionType.StealGold => WorldThiefActionType.StealGold,
            WorldThiefActionType.StealMerchant => WorldThiefActionType.StealMerchant,
            WorldThiefActionType.StealMage => WorldThiefActionType.StealMage,
            WorldThiefActionType.SpyRuin => WorldThiefActionType.SpyRuin,
            WorldThiefActionType.RiotCity => WorldThiefActionType.RiotCity,
            WorldThiefActionType.StealMarket => WorldThiefActionType.StealGold,
            WorldThiefActionType.SabotageMarket => WorldThiefActionType.RiotCity
        };
    }

    private static TextSpans FormatMineTitle(bool isSuccess)
    {
        if (isSuccess)
        {
            return TrSpans("Success!");
        }
        else
        {
            return TrSpans("Failure!");
        }
    }

    private static string FormatMineText(WorldThiefActionType type, bool isSuccess)
    {
        if (isSuccess)
        {
            return FormatMineSuccess(type);
        }
        else
        {
            return Tr("Your thief has been captured and executed!");
        }
    }

    private static string FormatMineSuccess(WorldThiefActionType type)
    {
        return type switch
        {
            WorldThiefActionType.PoisonStack => Tr("The enemy party has been poisoned!"),
            WorldThiefActionType.Spy => Tr("Your spy has infiltrated the enemy ranks. Right-click enemy parties and cities to reveal information about them!"),
            WorldThiefActionType.StealItem => Tr("An item has been stolen from the enemy party!"),
            WorldThiefActionType.Assassinate => Tr("An enemy unit has been assassinated!"),
            WorldThiefActionType.CounterfeitOrders => Tr("The false message worked, throwing the enemy troops into disarray!"),
            WorldThiefActionType.Duel => Tr("The enemy leader has been provoked into a duel!"),
            WorldThiefActionType.PoisonCity => Tr("The city has been poisoned!"),
            WorldThiefActionType.StealSpell => Tr("A spell has been stolen from the enemy!"),
            WorldThiefActionType.Bribe => Tr("The city has proclaimed its allegiance to you!"),
            WorldThiefActionType.StealGold => Tr("Gold coins have been stolen from the enemy!"),
            WorldThiefActionType.StealMerchant => Tr("An item has been stolen from the merchant!"),
            WorldThiefActionType.StealMage => Tr("A spell has been stolen from the mage tower!"),
            WorldThiefActionType.SpyRuin => Tr("Your thief has scouted the ruin. Right-click it to reveal information about it!"),
            WorldThiefActionType.RiotCity => Tr("Your thief has incited a riot in the city!"),
            WorldThiefActionType.StealMarket => Tr("Resources have been stolen from the market!"),
            WorldThiefActionType.SabotageMarket => Tr("Sabotage was carried out at the market!")
        };
    }

    private static string FormatTheirText(
        WorldThiefActionType type,
        WorldUnitGroup target,
        bool isSuccess,
        string theirLordName)
    {
        if (isSuccess)
        {
            return FormatTheirSuccess(type, target, theirLordName);
        }
        else
        {
            return Tr("{0}'s thief has been captured and executed!", theirLordName);
        }
    }

    private static string FormatTheirSuccess(WorldThiefActionType type, WorldUnitGroup target, string theirLordName)
    {
        return type switch
        {
            WorldThiefActionType.PoisonStack => Tr("{0} has poisoned your party.", theirLordName),
            WorldThiefActionType.Spy => FormatTheirSpy(target, theirLordName),
            WorldThiefActionType.StealItem => Tr("{0} has stolen an item from you.", theirLordName),
            WorldThiefActionType.Assassinate => Tr("{0} has assassinated one of your soldiers.", theirLordName),
            WorldThiefActionType.CounterfeitOrders => Tr("{0} has disorganized your troops.", theirLordName),
            WorldThiefActionType.Duel => Tr("{0} has provoked your leader into a duel.", theirLordName),
            WorldThiefActionType.PoisonCity => Tr("{0} has poisoned your city.", theirLordName),
            WorldThiefActionType.StealSpell => Tr("{0} has stolen a spell from you.", theirLordName),
            WorldThiefActionType.Bribe => Tr("{0} has bribed your city.", theirLordName),
            WorldThiefActionType.StealGold => Tr("{0} has stolen gold from you.", theirLordName),
            WorldThiefActionType.RiotCity => Tr("A riot has been provoked inside the city!"),
            WorldThiefActionType.StealMerchant or WorldThiefActionType.StealMage or WorldThiefActionType.SpyRuin or WorldThiefActionType.StealMarket or WorldThiefActionType.SabotageMarket =>
                throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };
    }

    private static string FormatTheirSpy(WorldUnitGroup target, string theirLordName)
    {
        if (target is WorldUnitGroup.Fortification)
        {
            return Tr("{0} has placed a spy in your city.", theirLordName);
        }
        else
        {
            return Tr("{0} has placed a spy in your army.", theirLordName);
        }
    }
}
