using DungeonGame.Controller.Actions;
using DungeonGame.Core;
using DungeonGame.Messages;
using DungeonGame.Quests;
using DungeonGame.Replays;
using DungeonGame.Views;
using DungeonGame.Views.State;

namespace DungeonGame.Controller.Screens;

/// <summary>
/// A watched replay: its own screen over the menu. Only its keys work: ← one step back, → one step forward, G the
/// prompt for a step to jump to, R takes over the game at this step, H lists these keys (as on every screen). Every
/// other key is refused with a note on the screen.
/// </summary>
public sealed class ReplayOverlayScreen(IScreens views, NavigationHandler navigation, HelpScreen help, IActionObserver actions, Func<IReadOnlyList<QuestInfo>> quests)
{
    private const int StepDigits = 6;

    /// <param name="takeOver">What R does once the navigator handed the game over (the composition root's).</param>
    public ILayer Create(ReplayNavigator navigator, Action<TakeOverResult> takeOver)
    {
        var keys = new KeyBindings("Replay", actions)
            .Bind(Key.ArrowLeft, new ReplayStepAction(navigator, forward: false), "Step back")
            .Bind(Key.ArrowRight, new ReplayStepAction(navigator, forward: true), "Step forward")
            .Bind(Key.G, new OpenLayerAction(navigation, StepPrompt(navigator)), "Go to step")
            .Bind(Key.R, new TakeOverAction(navigator, takeOver), "Take over");
        help.AddTo(keys);
        var error = new MessageSlot();
        return new ScreenLayer(new ReplayController(keys, error),
            views.ReplayOverlay(() => navigator.Session, quests, () => navigator.Position, keys.Hints, error));
    }

    private ILayer StepPrompt(ReplayNavigator navigator)
    {
        var input = new TextInput(StepDigits);
        var keys = new KeyBindings("Go to step prompt", actions)
            .Bind(Key.Enter, new SeekStepAction(navigation, navigator, input), "Go")
            .Bind(Key.Backspace, new EraseAction(input), "Erase")
            .Bind(Key.Escape, new CloseLayerAction(navigation), "Cancel");
        var error = new MessageSlot();
        return new ScreenLayer(new TextInputController(keys, input, error, new MessageLog(1)),
            views.StepPrompt(() => navigator.Position, input, keys.Hints, error));
    }

    /// <summary>A key runs its action; a refusal, or a key that is not the replay's, is shown under the replay.</summary>
    private sealed class ReplayController(KeyBindings bindings, MessageSlot error) : IScreenController
    {
        public void OnAttach() => error.Clear();

        public void OnKey(KeyEvent key) =>
            error.Set(bindings.Execute(key.Key) is { } result ? (result.Success ? null : result.Message) : new ReplayKeysOnly());
    }
}
