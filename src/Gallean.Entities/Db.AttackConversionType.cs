namespace Gallean.Entities;

public static partial class Db
{
    public enum AttackConversionType
    {
        Damage,
        DrainLife,
        DrainLifeOverflow,
        Heal,
        Curse
    }
}
