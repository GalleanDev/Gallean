using Gallean.Engine;

namespace Gallean.Client;

internal static class LeaderEquipmentSlotFormatter
{
    public static string FormatName(LeaderEquipmentSlot slot, IGameTextProvider texts)
    {
        return slot switch
        {
            LeaderEquipmentSlot.Banner => FormatCustomName(texts, "X100TA1004") ?? Tr("Banner"),
            LeaderEquipmentSlot.Tome => FormatCustomName(texts, "X100TA1000") ?? Tr("Tome"),
            LeaderEquipmentSlot.Battle1 => FormatCustomName(texts, "X100TA1002") ?? Tr("Battle item I"),
            LeaderEquipmentSlot.Battle2 => FormatCustomName(texts, "X100TA1003") ?? Tr("Battle item II"),
            LeaderEquipmentSlot.Artifact1 => FormatCustomName(texts, "X100TA1005") ?? Tr("Artifact I"),
            LeaderEquipmentSlot.Artifact2 => FormatCustomName(texts, "X100TA1006") ?? Tr("Artifact II"),
            LeaderEquipmentSlot.Boots => FormatCustomName(texts, "X100TA1007") ?? Tr("Boots")
        };
    }

    private static string? FormatCustomName(IGameTextProvider texts, string id)
    {
        GlobalText? text = texts.TryGetGlobalText(new GlobalTextId(id));

        return text?.Text;
    }
}
