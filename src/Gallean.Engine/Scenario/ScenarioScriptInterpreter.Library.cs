using System.Collections.Immutable;

namespace Gallean.Engine;

internal static partial class ScenarioScriptInterpreter
{
    private sealed class Library(ScenarioEventConditionContext context)
    {
        private const int ScenarioIdLength = 10;
        private const int ScenarioNumberLength = 4;
        private const int SlotCount = 6;

        public Value GetGlobal(string name)
        {
            return name switch
            {
                "scenario" or "math" or "Id" or "package" => new Value.Object(name),
                "Race" or "Subrace" or "Terrain" or "Ground" or "Unit" or "Leader" => new Value.Object(name),
                "Lord" or "Source" or "Difficulty" or "Equipment" => new Value.Object(name),
                "pairs" or "ipairs" => new Value.Function(arguments => GetOrNil(arguments, 0)),
                _ => new Value.Nil()
            };
        }

        public Value GetMember(Value target, string name)
        {
            return target switch
            {
                Value.Object reference => GetMember(reference.Target, name),
                Value.Id id => GetIdMember(id, name),
                Value.Nil or Value.Boolean or Value.Number or Value.Text or Value.List or Value.Function =>
                    throw new ScriptException($"No member '{name}'.")
            };
        }

        public void SetMember(Value target, Value key)
        {
            bool isModulePath = target is Value.Object { Target: "package" } && key is Value.Text { Content: "path" };

            if (!isModulePath)
            {
                throw new ScriptException("Read-only.");
            }
        }

        public string GetModuleCode(ImmutableArray<Value> arguments)
        {
            if (GetOrNil(arguments, 0) is not Value.Text name)
            {
                throw new ScriptException("Not a string.");
            }

            ScenarioScriptModuleDefinition? module = context.Definitions.TryGetScenarioScriptModule(name.Content);

            if (module is null)
            {
                throw new ScriptException($"No module '{name.Content}'.");
            }

            return module.Code;
        }

        private static string Normalize(string id)
        {
            string upper = id.ToUpperInvariant();

            if (upper.Length == ScenarioIdLength && upper[0] == 'S')
            {
                return string.Concat("S000", upper.AsSpan(ScenarioNumberLength));
            }
            else
            {
                return upper;
            }
        }

        private static Value MakeId(string id)
        {
            return new Value.Id(Normalize(id));
        }

        private static Value MakeNumber(double number)
        {
            return new Value.Number(number);
        }

        private static Value MakeList<TItem>(IEnumerable<TItem> items)
            where TItem : notnull
        {
            ImmutableArray<Value>.Builder values = ImmutableArray.CreateBuilder<Value>();

            foreach (TItem item in items)
            {
                values.Add(new Value.Object(item));
            }

            return new Value.List(values.ToImmutable());
        }

        private static Value Wrap(object? target)
        {
            if (target is not null)
            {
                return new Value.Object(target);
            }
            else
            {
                return new Value.Nil();
            }
        }

        private static double ReadNumber(ImmutableArray<Value> arguments, int index)
        {
            if (GetOrNil(arguments, index) is Value.Number number)
            {
                return number.Amount;
            }
            else
            {
                throw new ScriptException("Not a number.");
            }
        }

        private static string ReadId(ImmutableArray<Value> arguments, int index)
        {
            return GetOrNil(arguments, index) switch
            {
                Value.Text text => Normalize(text.Content),
                Value.Id id => id.Code,
                Value.Nil or Value.Boolean or Value.Number or Value.List or Value.Function or Value.Object =>
                    throw new ScriptException("Not an id.")
            };
        }

        private static WorldPosition ReadPosition(ImmutableArray<Value> arguments)
        {
            double x = ReadNumber(arguments, 0);
            double y = ReadNumber(arguments, 1);

            return new WorldPosition((int)x, (int)y);
        }

        private static Value MakeNewId(ImmutableArray<Value> arguments)
        {
            if (GetOrNil(arguments, 0) is Value.Text text)
            {
                return MakeId(text.Content);
            }
            else
            {
                throw new ScriptException("Not a string.");
            }
        }

        private static Value GetIdMember(Value.Id id, string name)
        {
            if (name == "value")
            {
                return id;
            }
            else
            {
                return new Value.Nil();
            }
        }

        private static Value GetGround(WorldMapCell cell)
        {
            if (cell.Terrain == WorldMapTerrain.Water)
            {
                return GetConstant("Ground", "Water");
            }
            else
            {
                return cell.Feature switch
                {
                    WorldMapFeature.Forest => GetConstant("Ground", "Forest"),
                    WorldMapFeature.Mountain => GetConstant("Ground", "Mountain"),
                    WorldMapFeature.None or WorldMapFeature.Road => GetConstant("Ground", "Plain")
                };
            }
        }

        private static Value GetSlots(UnitGrid<WorldUnit> group)
        {
            ImmutableArray<Value>.Builder slots = ImmutableArray.CreateBuilder<Value>(SlotCount);

            for (int position = 0; position < SlotCount; position++)
            {
                WorldUnit? unit = group[new GridPosition(position % 2, position / 2)];
                slots.Add(new Value.Object(new Slot(unit)));
            }

            return new Value.List(slots.MoveToImmutable());
        }

        private static Value GetUnits(UnitGrid<WorldUnit> group)
        {
            ImmutableArray<Value>.Builder units = ImmutableArray.CreateBuilder<Value>();

            foreach ((WorldUnit unit, GridPosition _) in group.GetUnits())
            {
                units.Add(new Value.Object(unit));
            }

            return new Value.List(units.ToImmutable());
        }

        private static Value HasUnit(UnitGrid<WorldUnit> group, ImmutableArray<Value> arguments)
        {
            string id;

            if (GetOrNil(arguments, 0) is Value.Object { Target: WorldUnit unit })
            {
                id = Normalize(unit.Id.Value);
            }
            else
            {
                id = ReadId(arguments, 0);
            }

            foreach ((WorldUnit member, GridPosition _) in group.GetUnits())
            {
                if (Normalize(member.Id.Value) == id)
                {
                    return new Value.Boolean(true);
                }
            }

            return new Value.Boolean(false);
        }

        private static Value HasModifier(WorldUnit unit, ImmutableArray<Value> arguments)
        {
            string id = ReadId(arguments, 0);

            foreach (UnitModifier modifier in unit.Modifiers)
            {
                if (Normalize(modifier.DefinitionId.Value) == id)
                {
                    return new Value.Boolean(true);
                }
            }

            return new Value.Boolean(false);
        }

        private static Value GetEquippedItem(WorldStack stack, ImmutableArray<Value> arguments)
        {
            if (GetOrNil(arguments, 0) is Value.Object { Target: LeaderEquipmentSlot slot })
            {
                return Wrap(stack.Equipment[slot]);
            }
            else
            {
                throw new ScriptException("Not a slot.");
            }
        }

        private static Value GetImplementationId(Implementation implementation)
        {
            string id = implementation.Definition.Id.Value;

            if (implementation.Unit.Level > implementation.Definition.Level)
            {
                return MakeId(string.Concat("G", implementation.Unit.Level.ToString("000"), "UG", id.AsSpan(id.Length - ScenarioNumberLength)));
            }
            else
            {
                return MakeId(id);
            }
        }

        private static Value GetLeaderType(UnitDefinition definition)
        {
            if (definition.LeaderCategory is not null)
            {
                return new Value.Object(definition.LeaderCategory);
            }
            else
            {
                return MakeNumber(-1);
            }
        }

        private static Value GetConstant(string library, string name)
        {
            return (library, name) switch
            {
                ("Race", "Human") => new Value.Object(WorldRace.Human),
                ("Race", "Undead") => new Value.Object(WorldRace.Undead),
                ("Race", "Heretic") => new Value.Object(WorldRace.Heretic),
                ("Race", "Dwarf") => new Value.Object(WorldRace.Dwarf),
                ("Race", "Neutral") => new Value.Object(WorldRace.Neutral),
                ("Race", "Elf") => new Value.Object(WorldRace.Elf),
                ("Subrace", "Custom") => new Value.Object(WorldSubraceType.Custom),
                ("Subrace", "Human") => new Value.Object(WorldSubraceType.Human),
                ("Subrace", "Undead") => new Value.Object(WorldSubraceType.Undead),
                ("Subrace", "Heretic") => new Value.Object(WorldSubraceType.Heretic),
                ("Subrace", "Dwarf") => new Value.Object(WorldSubraceType.Dwarf),
                ("Subrace", "Neutral") => new Value.Object(WorldSubraceType.Neutral),
                ("Subrace", "NeutralHuman") => new Value.Object(WorldSubraceType.NeutralHuman),
                ("Subrace", "NeutralElf") => new Value.Object(WorldSubraceType.NeutralElf),
                ("Subrace", "NeutralGreenSkin") => new Value.Object(WorldSubraceType.NeutralGreenSkin),
                ("Subrace", "NeutralDragon") => new Value.Object(WorldSubraceType.NeutralDragon),
                ("Subrace", "NeutralMarsh") => new Value.Object(WorldSubraceType.NeutralMarsh),
                ("Subrace", "NeutralWater") => new Value.Object(WorldSubraceType.NeutralWater),
                ("Subrace", "NeutralBarbarian") => new Value.Object(WorldSubraceType.NeutralBarbarian),
                ("Subrace", "NeutralWolf") => new Value.Object(WorldSubraceType.NeutralWolf),
                ("Subrace", "Elf") => new Value.Object(WorldSubraceType.Elf),
                ("Terrain", "Human") => new Value.Object(WorldMapTerrain.Human),
                ("Terrain", "Dwarf") => new Value.Object(WorldMapTerrain.Dwarf),
                ("Terrain", "Heretic") => new Value.Object(WorldMapTerrain.Heretic),
                ("Terrain", "Undead") => new Value.Object(WorldMapTerrain.Undead),
                ("Terrain", "Neutral") => new Value.Object(WorldMapTerrain.Neutral),
                ("Terrain", "Elf") => new Value.Object(WorldMapTerrain.Elf),
                ("Ground", "Plain") => MakeNumber(0),
                ("Ground", "Forest") => MakeNumber(1),
                ("Ground", "Water") => MakeNumber(3),
                ("Ground", "Mountain") => MakeNumber(4),
                ("Unit", "Soldier") => new Value.Object(UnitCategory.Soldier),
                ("Unit", "Noble") => new Value.Object(UnitCategory.Thief),
                ("Unit", "Leader") => new Value.Object(UnitCategory.Leader),
                ("Unit", "Summon") => new Value.Object(UnitCategory.Summon),
                ("Unit", "Illusion") => new Value.Object(UnitCategory.Illusion),
                ("Unit", "Guardian") => new Value.Object(UnitCategory.Guardian),
                ("Leader", "Fighter") => new Value.Object(UnitLeaderCategory.Fighter),
                ("Leader", "Explorer") => new Value.Object(UnitLeaderCategory.Explorer),
                ("Leader", "Mage") => new Value.Object(UnitLeaderCategory.Mage),
                ("Leader", "Rod") => new Value.Object(UnitLeaderCategory.Rod),
                ("Leader", "Noble") => new Value.Object(UnitLeaderCategory.Thief),
                ("Lord", "Mage") => new Value.Object(LordCategory.Mage),
                ("Lord", "Warrior") => new Value.Object(LordCategory.Warrior),
                ("Lord", "Diplomat") => new Value.Object(LordCategory.Guildmaster),
                ("Source", "Weapon") => new Value.Object(UnitAttackSource.Weapon),
                ("Source", "Mind") => new Value.Object(UnitAttackSource.Mind),
                ("Source", "Life") => new Value.Object(UnitAttackSource.Life),
                ("Source", "Death") => new Value.Object(UnitAttackSource.Death),
                ("Source", "Fire") => new Value.Object(UnitAttackSource.Fire),
                ("Source", "Water") => new Value.Object(UnitAttackSource.Water),
                ("Source", "Earth") => new Value.Object(UnitAttackSource.Earth),
                ("Source", "Air") => new Value.Object(UnitAttackSource.Air),
                ("Difficulty", "Easy") => new Value.Object(WorldDifficulty.Easy),
                ("Difficulty", "Average") => new Value.Object(WorldDifficulty.Average),
                ("Difficulty", "Hard") => new Value.Object(WorldDifficulty.Hard),
                ("Difficulty", "VeryHard") => new Value.Object(WorldDifficulty.VeryHard),
                ("Equipment", "Banner") => new Value.Object(LeaderEquipmentSlot.Banner),
                ("Equipment", "Tome") => new Value.Object(LeaderEquipmentSlot.Tome),
                ("Equipment", "Battle1") => new Value.Object(LeaderEquipmentSlot.Battle1),
                ("Equipment", "Battle2") => new Value.Object(LeaderEquipmentSlot.Battle2),
                ("Equipment", "Artifact1") => new Value.Object(LeaderEquipmentSlot.Artifact1),
                ("Equipment", "Artifact2") => new Value.Object(LeaderEquipmentSlot.Artifact2),
                ("Equipment", "Boots") => new Value.Object(LeaderEquipmentSlot.Boots),
                _ => new Value.Nil()
            };
        }

        private Value GetMember(object target, string name)
        {
            return (target, name) switch
            {
                ("scenario", "getLocation") => new Value.Function(GetLocation),
                ("scenario", "getPlayer") => new Value.Function(GetScenarioPlayer),
                ("scenario", "getStack") => new Value.Function(GetStack),
                ("scenario", "getFort") => new Value.Function(GetFortification),
                ("scenario", "getRod") => new Value.Function(GetRod),
                ("scenario", "getTile") => new Value.Function(GetTile),
                ("scenario", "size") => MakeNumber(context.State.Map.Width),
                ("scenario", "difficulty") => new Value.Object(context.State.Difficulty),
                ("math", "floor") => new Value.Function(arguments => MakeNumber(Math.Floor(ReadNumber(arguments, 0)))),
                ("math", "random") => new Value.Function(GetRandom),
                ("Id", "new") => new Value.Function(MakeNewId),
                (string library, _) => GetConstant(library, name),
                (ScenarioLocationDefinition location, "position") => new Value.Object(location.Position),
                (ScenarioLocationDefinition location, "radius") => MakeNumber((location.Radius * 2) + 1),
                (WorldPosition position, "x") => MakeNumber(position.X),
                (WorldPosition position, "y") => MakeNumber(position.Y),
                (WorldMapCell cell, "terrain") => new Value.Object(cell.Terrain),
                (WorldMapCell cell, "ground") => GetGround(cell),
                (WorldStack stack, "id") => MakeId(stack.Id.Value),
                (WorldStack stack, "position") => new Value.Object(stack.Position),
                (WorldStack stack, "owner") => GetPlayer(stack.OwnerId),
                (WorldStack stack, "leader") => GetLeader(stack),
                (WorldStack stack, "group") => new Value.Object(stack.Units),
                (WorldStack stack, "inventory") => MakeList(stack.Inventory.Items.Concat(stack.Equipment.Items.Values)),
                (WorldStack stack, "inside") => Wrap(FindEnclosing(stack)),
                (WorldStack stack, "movement") => MakeNumber(stack.MovementPoints),
                (WorldStack stack, "battlesWon") => MakeNumber(stack.BattlesWon),
                (WorldStack stack, "getEquippedItem") => new Value.Function(arguments => GetEquippedItem(stack, arguments)),
                (WorldFortification fortification, "id") => MakeId(fortification.Id.Value),
                (WorldFortification fortification, "owner") => GetPlayer(FortificationCalculator.GetOwner(fortification)),
                (WorldFortification fortification, "group") => new Value.Object(fortification.Garrison),
                (WorldFortification fortification, "visitor") => Wrap(FindVisitor(fortification)),
                (WorldFortification fortification, "inventory") => MakeList(fortification.Inventory.Items),
                (WorldRod rod, "owner") => GetPlayer(rod.OwnerId),
                (WorldPlayer player, "id") => GetPlayerId(player),
                (WorldPlayer player, "race") => new Value.Object(player.Race),
                (WorldPlayer player, "lord") => GetLord(player),
                (WorldPlayer player, "human") => new Value.Boolean(!player.IsAi),
                (WorldPlayer player, "bank") => new Value.Object(player.Resources),
                (WorldResourceSet bank, "gold") => MakeNumber(bank.Gold),
                (WorldResourceSet bank, "infernalMana") => MakeNumber(bank.InfernalMana),
                (WorldResourceSet bank, "lifeMana") => MakeNumber(bank.LifeMana),
                (WorldResourceSet bank, "deathMana") => MakeNumber(bank.DeathMana),
                (WorldResourceSet bank, "runicMana") => MakeNumber(bank.RuneMana),
                (WorldResourceSet bank, "groveMana") => MakeNumber(bank.GroveMana),
                (UnitGrid<WorldUnit> group, "slots") => GetSlots(group),
                (UnitGrid<WorldUnit> group, "units") => GetUnits(group),
                (UnitGrid<WorldUnit> group, "hasUnit") => new Value.Function(arguments => HasUnit(group, arguments)),
                (Slot slot, "unit") => Wrap(slot.Unit),
                (WorldUnit unit, _) => GetUnitMember(unit, name),
                (Implementation implementation, "id") => GetImplementationId(implementation),
                (Implementation implementation, "level") => MakeNumber(implementation.Unit.Level),
                (Implementation implementation, "type") => new Value.Object(implementation.Definition.Category),
                (Implementation implementation, "leaderType") => GetLeaderType(implementation.Definition),
                (Implementation implementation, "subrace") => new Value.Object(implementation.Definition.Subrace),
                (Implementation implementation, "race") => new Value.Object(implementation.Definition.Race),
                (Implementation implementation, "movement") => MakeNumber(implementation.Definition.MovementPoints ?? 0),
                (Implementation implementation, "attack1") => new Value.Object(implementation.Definition.Attack),
                (Implementation implementation, "hasModifier") => new Value.Function(arguments => HasModifier(implementation.Unit, arguments)),
                (UnitDefinition definition, "id") => MakeId(definition.Id.Value),
                (UnitAttackDefinition attack, "source") => new Value.Object(attack.Source),
                (UnitModifier modifier, "id") => MakeId(modifier.DefinitionId.Value),
                (WorldItem item, "id") => MakeId(item.Id.Value),
                (WorldItem item, "base") => new Value.Object(item.DefinitionId),
                (ItemDefinitionId item, "id") => MakeId(item.Value),
                _ => new Value.Nil()
            };
        }

        private Value GetUnitMember(WorldUnit unit, string name)
        {
            UnitDefinition definition = context.Definitions.GetUnit(unit.DefinitionId);

            return name switch
            {
                "id" => MakeId(unit.Id.Value),
                "hp" => MakeNumber(unit.Hitpoints),
                "impl" => new Value.Object(new Implementation(unit, definition)),
                "baseImpl" => new Value.Object(definition),
                "modifiers" => MakeList(unit.Modifiers),
                "type" => GetLeaderType(definition),
                "scout" => MakeNumber(definition.VisionRadius ?? 0),
                _ => new Value.Nil()
            };
        }

        private Value GetPlayer(WorldPlayerId? playerId)
        {
            if (playerId is not null && context.State.Players.TryGetValue(playerId.Value, out WorldPlayer? player))
            {
                return new Value.Object(player);
            }
            else
            {
                return new Value.Nil();
            }
        }

        private Value GetPlayerId(WorldPlayer player)
        {
            ScenarioPlayerDefinition definition = context.Scenario.GetPlayer(player.Id);

            return MakeId(definition.Id.Value);
        }

        private Value GetLord(WorldPlayer player)
        {
            LordDefinition lord = context.Definitions.GetLord(player.LordId);

            return new Value.Object(lord.Category);
        }

        private Value GetLeader(WorldStack stack)
        {
            (WorldUnit unit, GridPosition _, UnitDefinition _) = stack.GetLeader(context.Definitions);

            return new Value.Object(unit);
        }

        private Value GetRandom(ImmutableArray<Value> arguments)
        {
            if (arguments.Length == 0)
            {
                return MakeNumber(context.Random.NextDouble());
            }
            else
            {
                int first = (int)ReadNumber(arguments, 0);
                int lower = arguments.Length == 1 ? 1 : first;
                int upper = arguments.Length == 1 ? first : (int)ReadNumber(arguments, 1);

                if (upper < lower || upper == int.MaxValue)
                {
                    throw new ScriptException("Empty range.");
                }

                return MakeNumber(context.Random.Next(lower, upper + 1));
            }
        }

        private Value GetLocation(ImmutableArray<Value> arguments)
        {
            string id = ReadId(arguments, 0);

            return Wrap(context.Scenario.Locations.FirstOrDefault(location => Normalize(location.Id.Value) == id));
        }

        private Value GetScenarioPlayer(ImmutableArray<Value> arguments)
        {
            string id = ReadId(arguments, 0);
            ScenarioPlayerDefinition? definition =
                context.Scenario.Players.FirstOrDefault(player => Normalize(player.Id.Value) == id);

            return GetPlayer(definition?.PlayerId);
        }

        private Value GetTile(ImmutableArray<Value> arguments)
        {
            WorldPosition position = ReadPosition(arguments);

            if (context.State.Map.IsValidPosition(position))
            {
                return new Value.Object(context.State.Map.GetCellAt(position));
            }
            else
            {
                return new Value.Nil();
            }
        }

        private Value GetStack(ImmutableArray<Value> arguments)
        {
            if (arguments.Length > 1)
            {
                WorldPosition position = ReadPosition(arguments);

                return Wrap(FindStackAt(position));
            }
            else
            {
                string id = ReadId(arguments, 0);

                return Wrap(context.State.Stacks.Values.FirstOrDefault(stack => Normalize(stack.Id.Value) == id));
            }
        }

        private Value GetFortification(ImmutableArray<Value> arguments)
        {
            WorldFortification? fortification;

            if (arguments.Length > 1)
            {
                fortification = FindFortificationAt(ReadPosition(arguments));
            }
            else
            {
                string id = ReadId(arguments, 0);
                fortification = context.State.Fortifications.Values.FirstOrDefault(candidate => Normalize(candidate.Id.Value) == id);
            }

            if (fortification is WorldRuin)
            {
                return new Value.Nil();
            }
            else
            {
                return Wrap(fortification);
            }
        }

        private Value GetRod(ImmutableArray<Value> arguments)
        {
            WorldPosition position = ReadPosition(arguments);

            if (context.State.Map.IsValidPosition(position))
            {
                WorldPlan plan = WorldPlan.For(context.State);

                return Wrap(plan.GetRodAt(position));
            }
            else
            {
                return new Value.Nil();
            }
        }

        private WorldStack? FindStackAt(WorldPosition position)
        {
            if (context.State.Map.IsValidPosition(position))
            {
                WorldPlan plan = WorldPlan.For(context.State);
                WorldStack? stack = plan.GetStackAt(position);

                if (stack is not null && FindEnclosing(stack) is null)
                {
                    return stack;
                }
                else
                {
                    return null;
                }
            }
            else
            {
                return null;
            }
        }

        private WorldFortification? FindFortificationAt(WorldPosition position)
        {
            if (context.State.Map.IsValidPosition(position))
            {
                WorldPlan plan = WorldPlan.For(context.State);

                return plan.GetFortificationAt(position);
            }
            else
            {
                return null;
            }
        }

        private WorldFortification? FindEnclosing(WorldStack stack)
        {
            WorldPlan plan = WorldPlan.For(context.State);
            WorldFortification? fortification = plan.GetFortificationAt(stack.Position);

            return fortification switch
            {
                WorldCity => fortification,
                WorldCapital { CapturedById: null } => fortification,
                WorldCapital or WorldRuin or null => null
            };
        }

        private WorldStack? FindVisitor(WorldFortification fortification)
        {
            if (fortification is WorldRuin)
            {
                return null;
            }
            else
            {
                WorldPlan plan = WorldPlan.For(context.State);

                return plan.GetStackAt(fortification.Entrance);
            }
        }
    }
}
