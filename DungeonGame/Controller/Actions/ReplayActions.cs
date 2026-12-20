using DungeonGame.Messages;
using DungeonGame.Replays;
using DungeonGame.Views.State;

namespace DungeonGame.Controller.Actions;

/// <summary>← / → while a replay is watched: one step back or forward.</summary>
public sealed class ReplayStepAction(ReplayNavigator navigator, bool forward) : IAction
{
    public ActionResult Execute() => Answer(forward ? navigator.StepForward() : navigator.StepBackward());

    internal static ActionResult Answer(NavigatorResult result) =>
        result.Ok ? ActionResult.Ok() : ActionResult.Fail(new ReplayStepOutOfRange(result.Step, result.LastStep));
}

/// <summary>Enter in the step prompt (G): jumps to the typed step and closes the prompt.</summary>
public sealed class SeekStepAction(NavigationHandler navigation, ReplayNavigator navigator, TextInput input) : IAction
{
    public ActionResult Execute()
    {
        var typed = input.Text.Trim();
        if (!int.TryParse(typed, out var step))
            return ActionResult.Fail(new NotAStepNumber(typed));
        var result = navigator.Seek(step);
        if (!result.Ok)
            return ActionResult.Fail(new ReplayStepOutOfRange(step, result.LastStep));
        navigation.Close();
        return ActionResult.Ok();
    }
}

/// <summary>
/// R while a replay is watched: the player takes over the game at the current step. A game that is over is
/// refused; otherwise <paramref name="takeOver"/> (the composition root) turns the game into an ordinary one.
/// </summary>
public sealed class TakeOverAction(ReplayNavigator navigator, Action<TakeOverResult> takeOver) : IAction
{
    public ActionResult Execute()
    {
        var result = navigator.TakeOver();
        if (!result.Ok)
            return ActionResult.Fail(new ReplayCannotBeTakenOver(result.ForkAt));
        takeOver(result);
        return ActionResult.Ok();
    }
}
