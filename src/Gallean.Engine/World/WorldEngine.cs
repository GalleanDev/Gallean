namespace Gallean.Engine;

internal sealed partial class WorldEngine(IEngineContext context, WorldState initialState) :
    AbstractEngine<WorldState, WorldCommandError, WorldEvent>(context, initialState, CreateRules),
    IWorldEventVisitor<WorldState, WorldState>
{
    private static IReadOnlyList<IEventRule<WorldState, WorldEvent>> CreateRules(IEngineContext context)
    {
        return
        [
            new BattleEndingLootRuinRule(context),
            new BattleEndingRevealRuinRule(context),
            new BattleEndingDestroyStackRule(context),
            new BattleEndingRetreatStackRule(context),
            new UnitDamagedDestroyStackRule(context),
            new BattleEndedCaptureFortificationRule(context),
            new LeaderUpgradeGrantedRemovedStackRule(context),
            new FortificationCapturingCaptureResourcesRule(context),
            new FortificationCapturingReceiveSpellsRule(context),
            new FortificationCapturingRiotRule(context),
            new FortificationCapturingDefeatRule(context),
            new PlayerDefeatedChangeOrderRule(context),
            new PlayerDefeatedDestroyRodsRule(context),
            new PlayerDefeatedAddSpiesRule(context),
            new PlayerDefeatedEndScenarioRule(context),
            new FogConcealedRevealVisionRule(context),
            new StackMovingRevealFogRule(context),
            new StackMovingFortificationRule(context),
            new StackMovingCaptureFortificationRule(context),
            new StackMovedStepRule(context),
            new StackActionRevealRule(context),
            new StackLimitMovementRule(context),
            new DiplomacyProposalSentAiAnswerRule(context),
            new DiplomacyProposalAcceptedRule(context),
            new DiplomacyRelationRule(context),
            new AllianceStartedAddSpiesRule(context),
            new AllianceEndedRemoveSpiesRule(context),
            new SpellCastEffectRule(context),
            new SpellHitEffectRule(context),
            new ScenarioEventTriggeringEffectRule(context),
            new TurnEndedEndRoundRule(context),
            new RoundEndedStartRoundRule(context),
            new RoundStartedMarketSabotageRule(context),
            new TurnStartingUpdateSpiesRule(context),
            new TurnStartingUnitModifierDurationRule(context),
            new TurnStartingStackExpirationRule(context),
            new TurnStartedRestoreMovementRule(context),
            new TurnStartedCityRiotRule(context),
            new TurnStartedGenerateResourcesRule(context),
            new TurnStartedUpgradeAiLeadersRule(context),
            new TurnStartedGrantAiAutoExperienceRule(context),
            new TriggerScenarioEventsRule(context)
        ];
    }

    protected override WorldState ApplyEvent(WorldEvent ev, WorldState state)
    {
        return ev.Accept(this, state);
    }
}
