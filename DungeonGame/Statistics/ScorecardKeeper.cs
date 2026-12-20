using DungeonGame.Game;
using DungeonGame.Game.Events;
using DungeonGame.Game.Objects;
using DungeonGame.Quests;

namespace DungeonGame.Statistics;

/// <summary>The names of the counts on a <see cref="Scorecard"/>.</summary>
public static class Stat
{
    public const string EnemiesDefeated = "enemies defeated";
    public const string DamageDealt = "damage dealt";
    public const string DamageTaken = "damage taken";
    public const string PotionsDrunk = "potions drunk";
    public const string HealthHealed = "health healed";
    public const string ScrollsRead = "scrolls read";
    public const string BombsUsed = "bombs used";
    public const string ItemsPickedUp = "items picked up";
    public const string Steps = "steps";
    public const string QuestsCompleted = "quests completed";

    /// <summary>Enemies of one kind defeated, e.g. <c>defeated: Goblin</c>.</summary>
    public static string Defeated(EnemyType type) => $"defeated: {type.Name}";
}

/// <summary>
/// Keeps the scorecard of the game being played up to date from the game's events. Like the quests and the
/// log, it is subscribed once in the composition root and follows the current game (<see cref="GameCreated"/>,
/// <see cref="GameRestored"/>); the counts themselves are in the game's <see cref="Scorecard"/>, so they are
/// saved and loaded with it. It is one of the services a mod may ask for (the player's statistics).
/// </summary>
public sealed class ScorecardKeeper
{
    /// <summary>The scorecard of the game being played; <c>null</c> before the first game.</summary>
    public Scorecard? Current { get; private set; }

    public void Subscribe(GameEvents events)
    {
        events.Subscribe<GameCreated>(e => Current = e.Session.Scorecard);
        events.Subscribe<GameRestored>(e => Current = e.Session.Scorecard);
        events.Subscribe<GameEvent>(Count);
    }

    private void Count(GameEvent e)
    {
        if (Current is not { } card)
            return;
        switch (e)
        {
            case EnemyDefeated m:
                card.Add(Stat.EnemiesDefeated);
                card.Add(Stat.Defeated(m.Enemy.Type));
                break;
            case EnemyDamaged m:
                card.Add(Stat.DamageDealt, m.Damage);
                break;
            case PlayerDamaged m:
                card.Add(Stat.DamageTaken, m.Damage);
                break;
            case PotionUsed m:
                card.Add(Stat.PotionsDrunk);
                card.Add(Stat.HealthHealed, m.Healed);
                break;
            case ScrollUsed:
                card.Add(Stat.ScrollsRead);
                break;
            case BombUsed:
                card.Add(Stat.BombsUsed);
                break;
            case ItemsCollected m:
                card.Add(Stat.ItemsPickedUp, m.Items.Count);
                break;
            case PlayerStepped:
                card.Add(Stat.Steps);
                break;
            case QuestEnded { Outcome: QuestStatus.Completed }:
                card.Add(Stat.QuestsCompleted);
                break;
        }
    }
}
