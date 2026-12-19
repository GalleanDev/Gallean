using Gallean.Common;
using Gallean.Configuration;
using Gallean.Engine;
using Gallean.Entities.GameData;
using Gallean.Tests.Common;

namespace Gallean.Client.Tests;

public sealed class WorldMovementScenarioTests
{
    [TestCase(MovementSpeed.Normal)]
    [TestCase(MovementSpeed.VeryFast)]
    public async Task CampaignRouteAcrossAiTurnTest(MovementSpeed speed)
    {
        RandomProvider random = new(8143);
        GameLoader loader = new(random, GameDataCommon.Path, mod: null);
        (GameSession session, IGameTextProvider texts) = loader.LoadScenario("S107SC0000", customScenario: null, worldState: null, Language.English);
        using GameModel model = new(session, texts, NullLog.Instance, SynchronousTaskScheduler.Instance);
        using GameViewModel game = new TestGameViewModelBuilder()
            .WithSettings(new GameSettings(GameSettings.CurrentFormatVersion, Windowed: true, RenderResolution: 100,
                MovementSpeed: speed, AutoSaveInterval: 0, AllowPathBattles: false))
            .Build();
        WorldScreenViewModel world = new(model, game, random);
        WorldStackId id = new("S107KC0000");
        int aiTurns = 0;
        List<WorldPosition> trail = [];
        using IDisposable watch = model.World.Events.Subscribe(step =>
        {
            if (step.Event is WorldTurnStartedEvent turn && step.NewState.Players[turn.PlayerId].IsAi)
            {
                aiTurns++;
            }
            else if (step.Event is WorldStackMovingEvent movement && movement.StackId == id)
            {
                trail.Add(movement.TargetPosition);
            }
        });

        await model.World.DispatchCommandAsync(new WorldStartGameCommand());
        game.ShowScreen(world);
        world.CompleteGameStart();
        FinishEvents();
        await WalkAsync(new WorldPosition(7, 20), 6, 59);
        await world.EndTurnCommand.ExecuteAsync(null).WaitAsync(TimeSpan.FromSeconds(15));
        FinishEvents();
        Assert.That(aiTurns, Is.EqualTo(2));
        Assert.That(world.IsViewPlayerTurn, Is.True);
        await WalkAsync(new WorldPosition(12, 25), 5, 87);

        void FinishEvents()
        {
            for (int i = 0; i < 128 && !world.EndTurnCommand.CanExecute(null); i++)
            {
                if (game.TopScreen is { CanContinue: true } prompt && !ReferenceEquals(prompt, world))
                {
                    prompt.Close();
                }
                else
                {
                    world.CompleteAnimation();
                }
            }

            Assert.That(game.TopScreen, Is.SameAs(world));
            Assert.That(world.EndTurnCommand.CanExecute(null), Is.True);
        }

        int CountRevealed()
        {
            WorldState state = model.World.State;
            WorldVisibility visibility = WorldVisibility.Create(state, world.RenderRequest.ViewPlayerId, true);
            int count = 0;

            for (int y = 0; y < state.Map.Height; y++)
            {
                for (int x = 0; x < state.Map.Width; x++)
                {
                    if (visibility.IsRevealed(new WorldPosition(x, y)))
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        async Task WalkAsync(WorldPosition destination, int steps, int revealed)
        {
            trail.Clear();
            int before = CountRevealed();
            WorldStack start = model.World.State.Stacks[id];
            world.SelectStackItemCommand.Execute(id);
            await world.HandleMapClickAsync(destination, null, 1);
            WorldPathSelection selection = Assert.NotNull(world.RenderRequest.Cursor.Path);
            await world.HandleMapClickAsync(destination, null, 1);

            WorldAnimationState.StackMove move = Assert.IsOfType<WorldAnimationState.StackMove>(world.RenderRequest.Animation);
            TimeSpan elapsed = TimeSpan.Zero;
            TimeSpan delta = TimeSpan.FromSeconds(1.0 / 240);

            while (elapsed < move.Steps[^1].Start && elapsed < TimeSpan.FromSeconds(10))
            {
                elapsed += delta;
                world.Update(delta, elapsed);
                move = Assert.IsOfType<WorldAnimationState.StackMove>(world.RenderRequest.Animation);
            }

            Assert.That(move.Steps.Count, Is.EqualTo(steps + 1));
            world.CompleteAnimation();
            FinishEvents();
            WorldStack end = model.World.State.Stacks[id];
            Assert.That(trail, Is.EqualTo(selection.Path.Positions));
            Assert.That(end.Position, Is.EqualTo(destination));
            Assert.That(start.MovementPoints - end.MovementPoints, Is.EqualTo(selection.Path.Cost));
            Assert.That(selection.Path.Cost, Is.EqualTo(10));
            Assert.That(CountRevealed() - before, Is.EqualTo(revealed));
        }
    }
}
