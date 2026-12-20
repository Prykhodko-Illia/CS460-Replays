using DungeonGame.Game;
using DungeonGame.Views.State;

namespace DungeonGame.Controller.Actions;

/// <summary>
/// Enter on the developer prompt: reads the typed command and plays it on the session like any other command
/// (recorded, saved, replayed), then closes the prompt. A command that cannot be read keeps the prompt open
/// and says why.
/// </summary>
public sealed class DeveloperCommandAction(NavigationHandler navigation, GameSession session, TextInput input, DeveloperCommandParser parser) : IAction
{
    public ActionResult Execute()
    {
        if (parser.Parse(input.Text, out var error) is not { } command)
            return ActionResult.Fail(error!);
        var done = session.Execute(command);
        navigation.Close();
        return ActionResult.Of(done);
    }
}
