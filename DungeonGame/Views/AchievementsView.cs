using DungeonGame.Achievements;
using DungeonGame.Core;

namespace DungeonGame.Views;

/// <summary>Every achievement, unlocked ones marked with ★, and what to do for each; read from the profile on every render.</summary>
public sealed class AchievementsView(ITextScreen screen, Func<IReadOnlyList<AchievementStatus>> achievements, IReadOnlyList<KeyHint> keys)
    : IView
{
    public void Render()
    {
        var list = achievements();
        var width = list.Select(a => a.Name.Length).DefaultIfEmpty(0).Max() + 3;

        screen.Clear();
        screen.WriteLine($"Achievements: {list.Count(a => a.Unlocked)}/{list.Count} unlocked");
        screen.WriteLine();
        foreach (var achievement in list)
            screen.WriteLine($"{(achievement.Unlocked ? "★" : " ")} {achievement.Name.PadRight(width)}{achievement.Condition}");
        screen.WriteLine();
        screen.WriteLine(KeyHint.Line(keys));
    }
}
