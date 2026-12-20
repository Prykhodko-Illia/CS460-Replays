namespace DungeonGame.Game.Commands;

/// <summary>
/// One player action on a game, as data: what to do, with its arguments (a rotation, an inventory position).
/// The controller makes one for every gameplay key and hands it to <see cref="GameSession.Execute"/>, which
/// records it in the game's <see cref="GameRecording"/> and then runs it. The rules stay in
/// <see cref="GameHandler"/>: a command only says which operation to call. Commands are saved with the game
/// and written to replays as JSON, by their type name, so a new command needs only its record.
/// </summary>
public abstract record GameCommand
{
    /// <summary>Runs the command on <paramref name="session"/>.</summary>
    /// <returns>Whether the action happened (a refused action changes nothing but the game's log).</returns>
    public abstract bool Execute(GameSession session);
}

/// <summary>Q / E.</summary>
public sealed record RotateCommand(Rotation Rotation) : GameCommand
{
    public override bool Execute(GameSession session) => session.Handler.Rotate(Rotation);
}

/// <summary>W on the map.</summary>
public sealed record StepCommand : GameCommand
{
    public override bool Execute(GameSession session) => session.Handler.StepForward();
}

/// <summary>A on the map.</summary>
public sealed record AttackCommand : GameCommand
{
    public override bool Execute(GameSession session) => session.Handler.Attack();
}

/// <summary>F.</summary>
public sealed record CastBoltCommand : GameCommand
{
    public override bool Execute(GameSession session) => session.Handler.CastBolt();
}

/// <summary>S on the map.</summary>
public sealed record ReadScrollCommand : GameCommand
{
    public override bool Execute(GameSession session) => session.Handler.ReadScroll();
}

/// <summary>C.</summary>
public sealed record PickUpCommand : GameCommand
{
    public override bool Execute(GameSession session) => session.Handler.PickUp();
}

/// <summary>P.</summary>
public sealed record DrinkPotionCommand : GameCommand
{
    public override bool Execute(GameSession session) => session.Handler.DrinkPotion();
}

/// <summary>B.</summary>
public sealed record UseBombCommand : GameCommand
{
    public override bool Execute(GameSession session) => session.Handler.UseBomb();
}

/// <summary>Space.</summary>
public sealed record WaitCommand : GameCommand
{
    public override bool Execute(GameSession session) => session.Handler.Wait();
}

/// <summary>Enter in the inventory: the item is named by its <see cref="ItemPosition"/>, since items have no ids.</summary>
public sealed record MakeActiveCommand(ItemPosition Item) : GameCommand
{
    public override bool Execute(GameSession session) => session.Handler.MakeActive(session.Inventory.ItemAt(Item));
}

/// <summary>X in the inventory: the item is named by its <see cref="ItemPosition"/>, since items have no ids.</summary>
public sealed record DropCommand(ItemPosition Item) : GameCommand
{
    public override bool Execute(GameSession session) => session.Handler.Drop(session.Inventory.ItemAt(Item));
}
