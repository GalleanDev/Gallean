using Gallean.Common;

namespace Gallean.Engine;

internal sealed partial class WorldAiPlanner
{
    private sealed record ResearchSpellAction(WorldAiContext Context, int Priority) : AbstractEconomyAction(Context, Priority)
    {
        private const int ResearchTurnInterval = 5;
        private const int MaxResearchLevel = 4;

        private static readonly WorldAiSpellEffectType[] ResearchTypes =
        [
            WorldAiSpellEffectType.Summon,
            WorldAiSpellEffectType.Attack,
            WorldAiSpellEffectType.Heal,
            WorldAiSpellEffectType.Boost,
            WorldAiSpellEffectType.Weaken,
            WorldAiSpellEffectType.RestoreMovement
        ];

        public override WorldAiActionPlan? Plan(WorldState state, WorldPlayerId playerId, WorldAiMemory memory)
        {
            if (state.TurnInfo.TurnNumber % ResearchTurnInterval != 0)
            {
                return null;
            }

            WorldPlayer player = state.Players[playerId];
            LordDefinition lord = Context.Engine.Definitions.GetLord(player.LordId);

            int maxKnownSpells = lord.Category switch
            {
                LordCategory.Warrior => Context.Engine.Globals.AiResearchMaxKnownSpells,
                LordCategory.Mage => Context.Engine.Globals.AiResearchMaxKnownSpellsMage,
                LordCategory.Guildmaster => Context.Engine.Globals.AiResearchMaxKnownSpells
            };

            if (player.Spellbook.Acquired.Count >= maxKnownSpells)
            {
                return null;
            }

            for (int level = 1; level <= MaxResearchLevel; level++)
            {
                foreach (WorldAiSpellEffectType type in ResearchTypes)
                {
                    foreach (WorldSpellDefinitionId spellId in player.Spellbook.Available)
                    {
                        WorldSpellDefinition spell = Context.Engine.Definitions.GetSpell(spellId);
                        WorldAiSpellEffectType? spellType = spell.Effect.Accept(WorldAiSpellEffectTypeVisitor.Instance, Empty.Value);

                        if (IsResearchable(spell.AiType) && spell.Level == level && spellType == type)
                        {
                            WorldResearchSpellCommand command = new(playerId, spellId);
                            WorldCommandResult commandResult = command.Execute(state, Context.Engine);

                            if (!commandResult.Failed)
                            {
                                return MakePlan(MaxScore, command, memory);
                            }
                        }
                    }
                }
            }

            return null;
        }

        private static bool IsResearchable(WorldAiSpellType type)
        {
            return type switch
            {
                WorldAiSpellType.All => true,
                WorldAiSpellType.None => false,
                WorldAiSpellType.Human => true,
                WorldAiSpellType.Undead => true,
                WorldAiSpellType.Heretic => true,
                WorldAiSpellType.Dwarf => true
            };
        }
    }
}
