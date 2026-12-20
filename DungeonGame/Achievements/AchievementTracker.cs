using DungeonGame.Game;
using DungeonGame.Game.Events;
using DungeonGame.Messages;
using DungeonGame.Profile;

namespace DungeonGame.Achievements;

/// <summary>The state of one achievement, as the achievements screen shows it.</summary>
public sealed record AchievementStatus(string Name, string Condition, bool Unlocked);

/// <summary>Published once an unlocked achievement has been announced (for the log and analytics).</summary>
public sealed record AchievementEarned(string Name) : GameEvent;

/// <summary>
/// Connects the achievements to the games and to the player's profile. It follows which game is being played
/// (<see cref="GameCreated"/>, <see cref="GameRestored"/>), records unlocks in the profile at once, and
/// announces them in the game's log when the player's action is over (<see cref="ActionFinished"/>), so the
/// announcement comes after the action's own messages, also on the result screen.
/// </summary>
public sealed class AchievementTracker(PlayerProfile profile, IReadOnlyList<Achievement> achievements)
{
    private readonly List<Achievement> unannounced = new();

    /// <summary>The game being played; <c>null</c> before the first game.</summary>
    public GameSession? Session { get; private set; }

    /// <summary>
    /// While a replay is watched: nothing is unlocked in the profile (progress in the game is still counted, as it
    /// is part of the game's state). Off once the replay is taken over.
    /// </summary>
    public bool ReadOnly { get; set; }

    public IReadOnlyList<AchievementStatus> Statuses() =>
        achievements.Select(a => new AchievementStatus(a.Name, a.Condition, profile.IsUnlocked(a.Name))).ToList();

    /// <summary>Subscribes the tracker and every achievement to <paramref name="events"/>. Called once.</summary>
    public void Subscribe(GameEvents events)
    {
        events.Subscribe<GameCreated>(e => Follow(e.Session));
        events.Subscribe<GameRestored>(e => Follow(e.Session));
        foreach (var achievement in achievements)
            achievement.Connect(this, events);
        // After the achievements' own subscriptions, so an achievement may still unlock on ActionFinished.
        events.Subscribe<ActionFinished>(_ => Announce(events));
    }

    /// <summary>Unlocks <paramref name="achievement"/> in the profile, unless the game is a developer game.</summary>
    internal void Unlock(Achievement achievement)
    {
        if (Session is null || ReadOnly || Session.IsDeveloperGame || !profile.Unlock(achievement.Name))
            return;
        unannounced.Add(achievement);
    }

    private void Follow(GameSession session)
    {
        Session = session;
        unannounced.Clear();
    }

    private void Announce(GameEvents events)
    {
        if (Session is null)
            return;
        foreach (var achievement in unannounced.ToList())
        {
            Session.Messages.Add(new AchievementUnlocked(achievement.Name));
            events.Publish(new AchievementEarned(achievement.Name));
        }
        unannounced.Clear();
    }
}
