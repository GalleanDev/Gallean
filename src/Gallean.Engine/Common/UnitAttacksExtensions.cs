namespace Gallean.Engine;

internal static class UnitAttacksExtensions
{
    extension(UnitAttacks attacks)
    {
        public bool HasAttackType(UnitAttackType type)
        {
            return attacks.Attack.Type == type || attacks.SecondaryAttack?.Type == type;
        }

        public bool HasAnyAttackType(params ReadOnlySpan<UnitAttackType> types)
        {
            foreach (UnitAttackType type in types)
            {
                if (attacks.HasAttackType(type))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
