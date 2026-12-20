using DungeonGame.Messages;

namespace DungeonGame.Controller.Actions;

/// <summary>
/// Whether an action happened, and a message for the screen when the action itself has something to say
/// (menu, saves, inventory cursor). Game actions return no message: the Model logged it already.
/// </summary>
public sealed record ActionResult(bool Success, Message? Message = null)
{
    public static ActionResult Ok(Message? message = null) => new(true, message);

    public static ActionResult Fail(Message message) => new(false, message);

    /// <summary>The result of a <see cref="Game.GameHandler"/> operation, which logs its own message.</summary>
    public static ActionResult Of(bool done) => new(done);
}
