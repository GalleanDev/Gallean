using Avalonia.Media;
using Gallean.Engine;

namespace Gallean.Client;

internal sealed record BattleHitHint(
    BattleUnitId UnitId,
    string Label,
    string Title,
    string Detail,
    IBrush Accent,
    bool Focused)
{
    internal static readonly IBrush Gold = Brush.Parse("#FFE39D");
    internal static readonly IBrush Green = Brush.Parse("#98FFBD");
    internal static readonly IBrush Red = Brush.Parse("#FFAA91");
    private static readonly IBrush Blue = Brush.Parse("#9DDCFF");

    public static IReadOnlyList<BattleHitHint> Create(
        IReadOnlyList<BattleHitChance> chances,
        BattleUnitId? focus,
        IGameDefinitionProvider definitions,
        IGameTextProvider texts)
    {
        List<BattleHitHint> result = [];
        foreach (IGrouping<BattleUnitId, BattleHitChance> group in chances.GroupBy(chance => chance.TargetId))
        {
            BattleHitChance first = group.First();
            bool focused = focus == first.TargetId || group.Count() == chances.Count;
            bool heals = first.Type is UnitAttackType.Heal or UnitAttackType.Revive;
            IBrush accent = heals ? Green : Gold;
            string label = first.UpperPercent is { } upper
                ? $"{FormatPercent(first.Percent).TrimEnd('%')}–{FormatPercent(upper)}"
                : FormatPercent(first.Percent);
            string title = label;
            List<string> lines = [];

            if (first.Block is { } ward)
            {
                bool permanent = ward.Category == UnitWardCategory.Always;
                accent = permanent ? Red : Blue;
                label = permanent ? Tr("Immune") : Tr("Ward");

                string reason = UnitWardFormatter.FormatName(ward, definitions, texts);
                if (first.Type == UnitAttackType.Paralyze && permanent)
                {
                    title = ward is UnitAttackSourceWard ? $"0% · {reason}" : "0%";
                    lines.Add(Tr("Immune to paralysis"));
                }
                else
                {
                    title = permanent ? label : Tr("One-use ward");
                    lines.Add(reason);
                }
            }
            else if (focused && group.Count() == 1)
            {
                lines.Add(first.Type == UnitAttackType.Damage ? Tr("Hit chance") : UnitAttackFormatter.FormatType(first.Type));
            }

            if (focused && first.Damage is { } damage)
            {
                string amount = damage.Minimum == damage.Maximum
                    ? damage.Minimum.ToString()
                    : $"{damage.Minimum}–{damage.Maximum}";

                lines.Add($"{Tr("Damage")} {amount}");
            }

            if (first.CoverPercent > 0)
            {
                string range = first.UpperPercent is null ? string.Empty : "0–";
                lines.Add($"{Tr("Cover")} {range}{first.CoverPercent}%");
            }

            foreach (BattleHitChance next in group.Skip(1))
            {
                string effect = UnitAttackFormatter.FormatType(next.Type);
                string chance = next.Block switch
                {
                    { Category: UnitWardCategory.Always } => Tr("Immune"),
                    { Category: UnitWardCategory.Once } => Tr("Ward"),
                    _ => FormatPercent(next.Percent)
                };
                lines.Add($"{Tr("On hit")} · {effect} {chance}");
            }

            result.Add(new BattleHitHint(group.Key, label, title, string.Join('\n', lines), accent, focused));
        }

        return result;
    }

    internal static string FormatPercent(decimal? percent)
    {
        return percent switch
        {
            null => "…",
            > 0 and < 0.01m => "<0.01%",
            > 99.99m and < 100 => ">99.99%",
            _ => $"{percent:0.##}%"
        };
    }
}
