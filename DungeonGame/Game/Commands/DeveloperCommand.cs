using System.Text.Json.Serialization;
using DungeonMapStarter;

namespace DungeonGame.Game.Commands;

/// <summary>
/// A developer command (<c>--dev</c>). It goes through <see cref="GameSession.Execute"/> like any other
/// command, so it is recorded, saved and replayed; the session sees that it is one and marks the game as a
/// developer game. Its rules are in <see cref="DeveloperHandler"/>, apart from the gameplay rules: it costs no
/// AP and does not end the turn. A new developer command is a new record here, with its operation in
/// <see cref="DeveloperHandler"/>; the gameplay commands do not change.
/// </summary>
public abstract record DeveloperCommand : GameCommand
{
    /// <summary>The command's name, as typed (<c>spawn</c>), for the log and analytics.</summary>
    [JsonIgnore]
    public abstract string Name { get; }
}

/// <summary><c>spawn &lt;enemy&gt; &lt;direction&gt;</c>: an enemy on the free tile next to the player.</summary>
public sealed record SpawnCommand(EnemyKind Enemy, Direction Direction) : DeveloperCommand
{
    [JsonIgnore]
    public override string Name => "spawn";

    public override bool Execute(GameSession session) => session.Developer.Spawn(Enemy, Direction);
}

/// <summary><c>give &lt;item&gt;</c>: an item into the inventory.</summary>
public sealed record GiveCommand(ItemKind Item) : DeveloperCommand
{
    [JsonIgnore]
    public override string Name => "give";

    public override bool Execute(GameSession session) => session.Developer.Give(Item);
}

/// <summary><c>heal</c>: full health.</summary>
public sealed record HealCommand : DeveloperCommand
{
    [JsonIgnore]
    public override string Name => "heal";

    public override bool Execute(GameSession session) => session.Developer.Heal();
}

/// <summary><c>reveal</c>: every hidden mimic is revealed.</summary>
public sealed record RevealCommand : DeveloperCommand
{
    [JsonIgnore]
    public override string Name => "reveal";

    public override bool Execute(GameSession session) => session.Developer.Reveal();
}

/// <summary><c>teleport &lt;x&gt; &lt;y&gt;</c>: the player to a free floor tile (map column and row, from 0).</summary>
public sealed record TeleportCommand(int X, int Y) : DeveloperCommand
{
    [JsonIgnore]
    public override string Name => "teleport";

    public override bool Execute(GameSession session) => session.Developer.Teleport(new Position(X, Y));
}
