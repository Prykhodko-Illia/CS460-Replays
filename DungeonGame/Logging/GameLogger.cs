using DungeonGame.Achievements;
using DungeonGame.Game;
using DungeonGame.Game.Events;
using DungeonGame.Game.Objects;
using DungeonGame.Quests;
using DungeonGame.Views;

namespace DungeonGame.Logging;

/// <summary>
/// Writes every game event to the application's <see cref="Log"/>. Like the achievements and quests, it is
/// subscribed once, in the composition root, and follows the game being played (<see cref="GameCreated"/>,
/// <see cref="GameRestored"/>); the game's <see cref="GameSession.Id"/> is saved with it, so the lines of a
/// loaded game carry the id it was started with. It is subscribed first, so it writes an event before anyone
/// reacts to it (e.g. an enemy's defeat before the quest reward it brings). Events it has no words for (e.g.
/// from a mod) are still written, at debug level.
/// </summary>
public sealed class GameLogger(Log log)
{
    private GameSession? session;

    public void Subscribe(GameEvents events) => events.Subscribe<GameEvent>(Write);

    private void Write(GameEvent e)
    {
        switch (e)
        {
            case GameCreated created:
                session = created.Session;
                log.Info($"game {created.Session.Id} started (seed {created.Session.Seed}, {created.Session.Difficulty.Name})");
                break;
            case GameRestored restored:
                session = restored.Session;
                log.Info($"game {restored.Session.Id} loaded (seed {restored.Session.Seed}, turn {restored.Session.Turns.TurnNumber})");
                break;
            case GameEnded ended:
                log.Info($"game {session?.Id} ended: {ended.Result.ToString().ToLowerInvariant()} in turn {session?.Turns.TurnNumber}");
                break;

            case PlayerStepped m:
                log.Debug($"player steps to {Where(m.To)}");
                break;
            case ItemsCollected m:
                log.Info($"player picks up {string.Join(", ", m.Items.Select(Name))}");
                break;
            case PotionUsed m:
                log.Info($"player drinks {Name(m.Potion)} (+{m.Healed} health)");
                break;
            case ScrollUsed m:
                log.Info($"player reads {Name(m.Scroll)} at {Name(m.Target)}");
                break;
            case BombUsed m:
                log.Info($"{Name(m.Bomb)} explodes ({m.Targets.Count} enemies around)");
                break;
            case FreezeApplied m:
                log.Info($"{Name(m.Enemy)} frozen");
                break;
            case ItemActivated m:
                log.Debug($"{Name(m.Item)} made active");
                break;
            case ItemDropped m:
                log.Info($"player drops {Name(m.Item)}");
                break;
            case PlayerWaited:
                log.Debug("player waits");
                break;
            case ActionFinished:
                break; // the controller writes the action itself, with its result and time
            case RewardGranted m:
                log.Info($"reward given: {RewardText.Format(m.Reward)}");
                break;

            case EnemyDamaged m:
                log.Info($"{Name(m.Enemy)} takes {m.Damage} {Type(m.Type)} damage ({m.Enemy.Health}/{m.Enemy.MaxHealth})");
                break;
            case EnemyDefeated m:
                log.Info($"{Name(m.Enemy)} defeated by player ({Type(m.Type)}{(m.AbovePit ? ", above a pit" : "")})");
                break;
            case MimicExposed m:
                log.Info($"{Name(m.Mimic)} revealed ({Exposed(m.By)})");
                break;
            case SlimeDivided m:
                log.Info(m.Children.Count == 0
                    ? $"{Name(m.Slime)} has no room to split"
                    : $"{Name(m.Slime)} splits into {string.Join(", ", m.Children.Select(Name))}");
                break;
            case PlayerDamaged m:
                log.Info($"player takes {m.Damage} {Type(m.Type)} damage from {Name(m.Attacker)}" +
                         (session is null ? "" : $" ({session.Player.Health}/{session.Player.MaxHealth})"));
                break;
            case TurnEnded m:
                log.Debug($"turn {m.Turn} ended");
                break;
            case TurnStarted m:
                log.Debug($"turn {m.Turn} started");
                break;

            case QuestsOffered m:
                log.Info($"quests offered: {(m.Names.Count == 0 ? "none" : string.Join(", ", m.Names))}");
                break;
            case QuestEnded m:
                log.Info($"quest \"{m.Name}\" {(m.Outcome == QuestStatus.Completed ? "completed" : "failed")}");
                break;
            case DeveloperCommandUsed m:
                log.Info($"developer command \"{m.Name}\" in game {session?.Id}: a developer game, no achievements");
                break;
            case AchievementEarned m:
                log.Info($"achievement \"{m.Name}\" unlocked");
                break;

            default:
                log.Debug($"event {e}");
                break;
        }
    }

    private static string Name(Item item) => item.FullName.ToLowerInvariant();

    private static string Name(Enemy enemy) => $"{enemy.FullName.ToLowerInvariant()} #{enemy.Id}";

    private static string Type(DamageType type) => type.ToString().ToLowerInvariant();

    private static string Where(DungeonMapStarter.Position position) => $"({position.X}, {position.Y})";

    private static string Exposed(Exposure by) => by switch
    {
        Exposure.Attacked => "attacked",
        Exposure.PickUpTried => "the player tried to pick it up",
        _ => "the player came next to it",
    };
}
