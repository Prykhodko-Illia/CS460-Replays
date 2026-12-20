using DungeonGame.Game.Commands;
using DungeonGame.Game.Events;
using DungeonGame.Game.Objects;
using DungeonGame.Messages;

namespace DungeonGame.Game;

/// <summary>One game in progress: everything a new game creates and a load would replace.</summary>
public sealed class GameSession
{
    public GameSession(string id, int seed, Difficulty difficulty, GameRandom random, Map map, Player player, Inventory inventory, TurnManager turns, MessageLog messages, GameState state, Combat combat, GameEvents events)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Id = id;
        Seed = seed;
        Difficulty = difficulty;
        Random = random;
        Map = map;
        Player = player;
        Inventory = inventory;
        Turns = turns;
        Messages = messages;
        State = state;
        Combat = combat;
        Events = events;
        Achievements = new Progress();
        Quests = new QuestBook();
        Scorecard = new Scorecard();
        Recording = new GameRecording();
        Handler = new GameHandler(this);
        Developer = new DeveloperHandler(this);
    }

    /// <summary>
    /// Which game this is: made when the game is created and saved with it, so a loaded game is the same game
    /// (its log lines carry the same id). Not part of the rules, so not drawn from <see cref="Random"/>.
    /// </summary>
    public string Id { get; }

    /// <summary>The generator seed this game was created from.</summary>
    public int Seed { get; }

    /// <summary>How hard this game is: chosen for a new game, saved with it.</summary>
    public Difficulty Difficulty { get; }

    /// <summary>The game's random numbers, seeded by <see cref="Seed"/> and saved with the game.</summary>
    public GameRandom Random { get; }

    public Map Map { get; }

    public Player Player { get; }

    public Inventory Inventory { get; }

    public TurnManager Turns { get; }

    /// <summary>Messages for the player, as records: the game's log. Views read it; it is saved with the game.</summary>
    public MessageLog Messages { get; }

    /// <summary>Running, victory or defeat; updated by <see cref="TurnManager.AfterAction"/>.</summary>
    public GameState State { get; }

    /// <summary>Applies damage to enemies; every action that hurts an enemy goes through it.</summary>
    public Combat Combat { get; }

    /// <summary>The application's event bus, which this game publishes on (subscriptions are made in the composition root).</summary>
    public GameEvents Events { get; }

    /// <summary>This game's progress towards achievements; saved with the game, never read by the rules.</summary>
    public Progress Achievements { get; }

    /// <summary>The quests this game offers and how they stand; saved with the game, never read by the rules.</summary>
    public QuestBook Quests { get; }

    /// <summary>This game's statistics; saved with the game, never read by the rules.</summary>
    public Scorecard Scorecard { get; }

    /// <summary>The game rules as operations: every player action on this game goes through it.</summary>
    public GameHandler Handler { get; }

    /// <summary>The rules of the developer commands (<c>--dev</c>), apart from the gameplay rules.</summary>
    public DeveloperHandler Developer { get; }

    /// <summary>Every command played in this game, in order; saved with the game, never read by the rules.</summary>
    public GameRecording Recording { get; }

    /// <summary>
    /// Whether a developer command was used in this game: then no achievement can be unlocked in it (quests
    /// still work). Set by <see cref="Execute"/>, never cleared; saved with the game, and a replay sets it
    /// again by running the same developer command.
    /// </summary>
    public bool IsDeveloperGame { get; private set; }

    /// <summary>
    /// Plays one player action: records <paramref name="command"/>, then runs it. Every gameplay key goes
    /// through here, so the recording holds the whole game and a replay runs the same way. A
    /// <see cref="DeveloperCommand"/> also marks the game as a developer game, before it runs, and is announced
    /// (<see cref="DeveloperCommandUsed"/>).
    /// </summary>
    /// <returns>Whether the action happened.</returns>
    public bool Execute(GameCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        Recording.Add(command);
        if (command is DeveloperCommand developer)
        {
            IsDeveloperGame = true;
            Events.Publish(new DeveloperCommandUsed(developer.Name));
        }
        return command.Execute(this);
    }

    /// <summary>A loaded developer game stays one.</summary>
    public void RestoreDeveloperGame(bool developerGame) => IsDeveloperGame |= developerGame;
}
