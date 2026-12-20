using DungeonGame.Achievements;
using DungeonGame.Game;
using DungeonGame.Game.Events;
using DungeonGame.Quests;
using DungeonGame.Statistics;

namespace DungeonGame.Analytics;

/// <summary>
/// Turns game events into analytics events. Subscribed once in the composition root, like the log, and
/// follows the game being played. Sends <c>session_started</c> when subscribed (the application has started).
/// </summary>
public sealed class AnalyticsReporter(GameAnalytics analytics)
{
    private GameSession? session;

    public void Subscribe(GameEvents events)
    {
        analytics.Track("session_started");
        events.Subscribe<GameEvent>(Report);
    }

    private void Report(GameEvent e)
    {
        switch (e)
        {
            case GameCreated m:
                session = m.Session;
                analytics.Track("game_started", ("game_id", m.Session.Id), ("seed", m.Session.Seed), ("difficulty", m.Session.Difficulty.Name));
                break;
            case GameRestored m:
                session = m.Session;
                analytics.Track("game_loaded", ("game_id", m.Session.Id), ("turn", m.Session.Turns.TurnNumber));
                break;
            case GameEnded m when session is { } game:
                analytics.Track("game_finished",
                    ("game_id", game.Id),
                    ("result", m.Result.ToString().ToLowerInvariant()),
                    ("turns", game.Turns.TurnNumber),
                    ("enemies_defeated", game.Scorecard.Count(Stat.EnemiesDefeated)),
                    ("damage_taken", game.Scorecard.Count(Stat.DamageTaken)));
                break;
            case EnemyDefeated m:
                analytics.Track("enemy_defeated",
                    ("kind", m.Enemy.Type.Name), ("damage_type", m.Type.ToString().ToLowerInvariant()), ("above_pit", m.AbovePit));
                break;
            case DeveloperCommandUsed m:
                analytics.Track("developer_command_used", ("name", m.Name), ("game_id", session?.Id ?? ""));
                break;
            case AchievementEarned m:
                analytics.Track("achievement_unlocked", ("name", m.Name));
                break;
            case QuestEnded m:
                analytics.Track(m.Outcome == QuestStatus.Completed ? "quest_completed" : "quest_failed", ("name", m.Name));
                break;
        }
    }
}
