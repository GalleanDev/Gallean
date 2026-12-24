using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class PurchaseCalculator
{
    public static WorldResourceSet GetPurchaseCost(WorldResourceSet listPrice, WorldStack stack, IEngineContext context)
    {
        (WorldUnit leader, GridPosition _, UnitDefinition definition) = stack.GetLeader(context.Definitions);

        ImmutableArray<UnitModifierEffects> effects = UnitModifierCalculator.GetEffectsAtAnyHitpoints(leader.Modifiers, definition, leader.Level, context.Definitions);
        ImmutableArray<int>.Builder discountModifiers = ImmutableArray.CreateBuilder<int>(effects.Length);

        foreach (UnitModifierEffects modifierEffects in effects)
        {
            discountModifiers.Add(modifierEffects.PurchaseDiscountPercent);
        }

        int discountPercent = UnitStatModifierCalculator.ApplyRate(discountModifiers.MoveToImmutable(), 0, context.Globals.ModifierStacking.PurchaseDiscountPercent);
        discountPercent = Math.Clamp(discountPercent, 0, context.Globals.MaxPurchaseDiscountPercent);

        return new WorldResourceSet(
            Discount(listPrice.Gold, discountPercent),
            Discount(listPrice.DeathMana, discountPercent),
            Discount(listPrice.RuneMana, discountPercent),
            Discount(listPrice.LifeMana, discountPercent),
            Discount(listPrice.InfernalMana, discountPercent),
            Discount(listPrice.GroveMana, discountPercent));
    }

    private static int Discount(int amount, int discountPercent)
    {
        return amount * (100 - discountPercent) / 100;
    }
}
