using DungeonGame.Core;
using DungeonGame.Game;
using DungeonGame.Views.State;

namespace DungeonGame.Views;

/// <summary>The difficulties of a new game, each with what it changes, and the keys that choose them.</summary>
public sealed class DifficultyView(ITextScreen screen, IReadOnlyList<Difficulty> difficulties, IReadOnlyList<KeyHint> keys, MessageSlot error)
    : IView
{
    public void Render()
    {
        screen.Clear();
        screen.WriteLine("New game: choose the difficulty");
        screen.WriteLine();
        screen.WriteLine($"     {"",-8}{"Enemy health",-15}{"Enemy attack",-15}{"Potions",-20}Your AP");
        for (var i = 0; i < difficulties.Count; i++)
        {
            var d = difficulties[i];
            screen.WriteLine($"  {i + 1}  {d.Name,-8}{Percent(d.EnemyHealth),-15}{Percent(d.EnemyAttack),-15}{Potions(d.PotionsPerRoom),-20}{d.PlayerActionPoints}");
        }
        screen.WriteLine();
        if (error.Current is { } message)
            screen.WriteLine($"> {MessageText.Format(message)}");
        screen.WriteLine(KeyHint.Line(keys));
    }

    private static string Percent(double factor) => $"{factor * 100:0}%";

    private static string Potions(double perRoom) => perRoom >= 1 ? $"{perRoom:0.#} per room" : $"1 per {1 / perRoom:0.#} rooms";
}
