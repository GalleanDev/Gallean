using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless.NUnit;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Gallean.Client.Tests;

[NonParallelizable]
public sealed class AnimatedFillTests
{
    private sealed record TestTarget(string Name) : AnimationTarget;

    private sealed class TestSource : ObservableObject
    {
        private double current;

        public double Current
        {
            get => current;
            set => SetProperty(ref current, value);
        }
    }

    [AvaloniaTest]
    public void CurrentTest()
    {
        AnimatedFill fill = new() { Fill = Brushes.Red, Maximum = 30 };
        Window window = new() { Content = fill };
        window.Show();

        Assert.DoesNotThrow(() => fill.Current = 0);
        Assert.DoesNotThrow(() => fill.Current = 15);
        Assert.DoesNotThrow(() => fill.Current = 30);
        Assert.DoesNotThrow(() => fill.Current = -2);
        Assert.DoesNotThrow(() => fill.Current = 70);
        Assert.DoesNotThrow(() => fill.Maximum = 0);
    }

    [AvaloniaTest]
    public void RemoveWhileAnimatedTest()
    {
        AnimatedFill fill = new()
        {
            Fill = Brushes.Red,
            Animation = new AnimationRange(
                [
                    new AnimationProperty(
                        new TestTarget("wound"),
                        TimeSpan.Zero,
                        TimeSpan.FromSeconds(10),
                        From: 0,
                        To: 1,
                        AnimationEasing.Linear)
                ],
                [])
        };

        Panel panel = new();
        Window window = new() { Content = panel };
        panel.Children.Add(fill);
        window.Show();

        Assert.DoesNotThrow(() => panel.Children.Clear());
    }

    [AvaloniaTest]
    public void BoundCurrentAfterAnimationTest()
    {
        TestSource source = new() { Current = 150.0 };

        AnimatedFill fill = new()
        {
            Fill = Brushes.Red,
            Maximum = 150.0,
            Animation = new AnimationRange(
                [
                    new AnimationProperty(
                        new TestTarget("wound"),
                        TimeSpan.Zero,
                        TimeSpan.FromSeconds(10),
                        From: 100.0,
                        To: 100.0,
                        AnimationEasing.Linear)
                ],
                [])
        };

        fill.Bind(AnimatedFill.CurrentProperty, CompiledBinding.Create<TestSource, double>(bound => bound.Current, source: source));

        Window window = new() { Content = fill };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.That(fill.Current, Is.EqualTo(100.0));

        fill.Animation = AnimationRange.None;

        Assert.That(fill.Current, Is.EqualTo(150.0));
    }
}
