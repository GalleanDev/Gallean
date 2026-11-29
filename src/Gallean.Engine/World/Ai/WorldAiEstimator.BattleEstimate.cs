namespace Gallean.Engine;

internal sealed partial class WorldAiEstimator
{
    public sealed record BattleEstimate(
        BattleOutcome Outcome,
        int UnitCountBefore,
        int UnitCountAfter,
        int AttackerHitpointsBefore,
        int AttackerHitpointsAfter,
        int DefenderHitpointsBefore,
        int DefenderHitpointsAfter,
        int ExperienceBefore,
        int ExperienceLost,
        int ExperienceGained,
        bool IsLeaderAlive)
    {
        public bool IsWinner => Outcome.WinningSide == BattleSide.Attacker;
        public int UnitsLost => Math.Max(0, UnitCountBefore - UnitCountAfter);
        public int AttackerHitpointsLost => Math.Max(0, AttackerHitpointsBefore - AttackerHitpointsAfter);
        public int DefenderHitpointsLost => Math.Max(0, DefenderHitpointsBefore - DefenderHitpointsAfter);
    }
}
