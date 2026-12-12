namespace Gallean.Engine;

public sealed record UnitGroupModifier(UnitGroupModifierType Type, UnitModifierDefinitionId ModifierId, bool OnDeath);
