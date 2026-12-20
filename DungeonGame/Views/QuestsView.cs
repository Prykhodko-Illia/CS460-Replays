using DungeonGame.Core;
using DungeonGame.Game;
using DungeonGame.Quests;

namespace DungeonGame.Views;

/// <summary>The quests of the game being played with their progress, goal and reward; read on every render.</summary>
public sealed class QuestsView(ITextScreen screen, Func<IReadOnlyList<QuestInfo>> quests, IReadOnlyList<KeyHint> keys) : IView
{
    public void Render()
    {
        var list = quests();
        var width = list.Select(q => q.Name.Length).DefaultIfEmpty(0).Max() + 3;

        screen.Clear();
        screen.WriteLine("Quests");
        screen.WriteLine();
        if (list.Count == 0)
            screen.WriteLine("This game has no quests.");
        foreach (var quest in list)
        {
            screen.WriteLine($"{quest.Name.PadRight(width)}{State(quest)}");
            screen.WriteLine($"{"".PadRight(width)}{quest.Goal}. Reward: {RewardText.Format(quest.Reward)}");
        }
        screen.WriteLine();
        screen.WriteLine(KeyHint.Line(keys));
    }

    /// <summary>The progress of an active quest; how an ended one ended.</summary>
    public static string State(QuestInfo quest) => quest.Status switch
    {
        QuestStatus.Completed => "completed",
        QuestStatus.Failed => "failed",
        _ => quest.Progress,
    };
}
