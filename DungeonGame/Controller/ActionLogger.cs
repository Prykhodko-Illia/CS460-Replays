using DungeonGame.Controller.Actions;
using DungeonGame.Logging;
using DungeonGame.Messages;
using DungeonGame.Views;

namespace DungeonGame.Controller;

/// <summary>Told about every action a key ran: the one place where handled actions are observed.</summary>
public interface IActionObserver
{
    /// <param name="screen">The screen whose key it was.</param>
    void Handled(string screen, KeyBinding binding, ActionResult result, TimeSpan took);
}

/// <summary>
/// Writes every handled action to the log, with its result and how long it took (the game events it caused
/// are written by <see cref="GameLogger"/> before it). A failed save or load is a warning; no action handler
/// knows about the log.
/// </summary>
public sealed class ActionLogger(Log log) : IActionObserver
{
    public void Handled(string screen, KeyBinding binding, ActionResult result, TimeSpan took)
    {
        var outcome = result.Success ? "ok" : "refused";
        var said = result.Message is { } message ? $": {MessageText.Format(message)}" : "";
        var level = result.Message is SaveFailed or LoadFailed ? LogLevel.Warning : LogLevel.Info;
        log.Write(level, $"action \"{binding.Description}\" ({screen}) -> {(level == LogLevel.Warning ? "failed" : outcome)}{said} ({(int)took.TotalMilliseconds} ms)");
    }
}
