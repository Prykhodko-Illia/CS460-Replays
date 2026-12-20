using DungeonGame.Game;
using DungeonGame.Game.Events;

namespace DungeonGame.Achievements;

/// <summary>
/// One achievement. Adding one means writing a class that derives from this one: <see cref="Core.ClassFactory{T}"/>
/// finds and creates it, nothing is registered anywhere. It subscribes to the game events it watches in
/// <see cref="Subscribe"/>, keeps its per-game state with <see cref="Count"/> / <see cref="Ids"/> (saved and
/// loaded with the game) and calls <see cref="Unlock"/> once its condition holds. The profile records it once.
/// </summary>
public abstract class Achievement
{
    private AchievementTracker? tracker;

    /// <summary>The name shown to the player; also the key in the profile, so it must not change.</summary>
    public abstract string Name { get; }

    /// <summary>What the player has to do, as shown on the achievements screen.</summary>
    public abstract string Condition { get; }

    /// <summary>Called once at start-up: subscribe to the events this achievement watches.</summary>
    protected abstract void Subscribe(GameEvents events);

    /// <summary>The game being played.</summary>
    protected GameSession Game => Tracker.Session ?? throw new InvalidOperationException("No game is being played.");

    private AchievementTracker Tracker => tracker ?? throw new InvalidOperationException($"{Name} is not connected.");

    /// <summary>A counter of this achievement in the current game.</summary>
    protected int Count(string key) => Game.Achievements.Count(Key(key));

    protected void SetCount(string key, int value) => Game.Achievements.SetCount(Key(key), value);

    /// <returns>The new value.</returns>
    protected int Increment(string key)
    {
        var value = Count(key) + 1;
        SetCount(key, value);
        return value;
    }

    /// <summary>A set of enemy ids of this achievement in the current game.</summary>
    protected ISet<int> Ids(string key) => Game.Achievements.Ids(Key(key));

    protected bool HasIds(string key) => Game.Achievements.HasIds(Key(key));

    /// <summary>The condition holds: unlocks it in the profile (once) and announces it after the current action.</summary>
    protected void Unlock() => Tracker.Unlock(this);

    internal void Connect(AchievementTracker owner, GameEvents events)
    {
        tracker = owner;
        Subscribe(events);
    }

    private string Key(string key) => $"{Name}/{key}";
}
