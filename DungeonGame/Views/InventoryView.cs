using DungeonGame.Core;
using DungeonGame.Game;
using DungeonGame.Game.Objects;
using DungeonGame.Views.State;

namespace DungeonGame.Views;

/// <summary>
/// The inventory screen, opened over the map: a table with one column per category,
/// the active items in the first row, the cursor in brackets; then status, messages and key hints.
/// </summary>
public sealed class InventoryView(ITextScreen screen, GameSession session, InventoryCursor cursor, IReadOnlyList<KeyHint> keys) : IView
{
    private const int CellWidth = 18;

    public void Render()
    {
        var player = session.Player;
        var turns = session.Turns;

        screen.Clear();
        screen.WriteLine("Inventory");
        screen.WriteLine();

        // A column with no active item (shields, none equipped) shows "—" in the Active row, its items below.
        var columns = Enumerable.Range(0, InventoryCursor.ColumnCount)
            .Select(column => (cursor.ActiveIn(column) is null ? [null] : Array.Empty<Item?>()).Concat(cursor.ItemsIn(column)).ToList())
            .ToList();
        var selected = cursor.Selected;
        screen.WriteLine((Cell("") + Cell("Weapon") + Cell("Shield") + Cell("Potion") + Cell("Scroll") + Cell("Bomb")).TrimEnd());
        var rows = Math.Max(1, columns.Max(items => items.Count));
        for (var row = 0; row < rows; row++)
        {
            var line = Cell(row == 0 ? "Active" : "");
            for (var column = 0; column < columns.Count; column++)
            {
                var items = columns[column];
                if (row >= items.Count || items[row] is null)
                    line += Cell(row == 0 ? "—" : "");
                else if (column == cursor.Column && items[row] == selected)
                    line += Cell($"[{items[row]!.FullName}]");
                else
                    line += Cell($" {items[row]!.FullName}");
            }
            screen.WriteLine(line.TrimEnd());
        }
        screen.WriteLine();

        screen.WriteLine(
            $"Health: {player.Health}/{player.MaxHealth}     " +
            $"AP: {turns.ActionPoints}/{turns.MaxActionPoints}     " +
            $"Turn: {turns.TurnNumber}");
        screen.WriteLine();

        var messages = session.Messages;
        for (var i = 0; i < messages.Capacity; i++)
            screen.WriteLine(i < messages.Lines.Count ? $"> {MessageText.Format(messages.Lines[i])}" : ">");
        screen.WriteLine();

        screen.WriteLine(KeyHint.Line(keys));
    }

    private static string Cell(string text) => text.PadRight(CellWidth);
}
