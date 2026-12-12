using System.Collections.Immutable;

namespace Gallean.Engine;

internal static class PurchaseCalculator
{
    public static WorldResourceSet GetPurchaseCost(WorldResourceSet listPrice, WorldStack stack, IEngineContext context)
    {
        (WorldUnit leader, GridPosition _, UnitDefinition _) = stack.GetLeader(context.Definitions);

        ImmutableArray<UnitModifierDefinition> modifierDefinitions = [.. leader.Modifiers.Select(modifier => context.Definitions.GetUnitModifier(modifier.DefinitionId))];
        ImmutableArray<int> discountModifiers = [.. modifierDefinitions.Select(modifierDefinition => modifierDefinition.Effects.PurchaseDiscountPercent)];

        int discountPercent = UnitStatModifierCalculator.ApplyRate(discountModifiers, 0, context.Globals.ModifierStacking.PurchaseDiscountPercent);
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
