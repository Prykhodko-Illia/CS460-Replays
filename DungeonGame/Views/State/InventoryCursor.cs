using DungeonGame.Game;
using DungeonGame.Game.Objects;

namespace DungeonGame.Views.State;

/// <summary>
/// The selected cell of the inventory screen. Columns are weapons, shields, potions, scrolls, bombs;
/// in each the active item comes first. Shared by the inventory screen and its actions.
/// </summary>
public sealed class InventoryCursor(Inventory inventory)
{
    public const int ColumnCount = 5;

    public int Column { get; private set; }

    public int Row { get; private set; }

    /// <summary>The item under the cursor, or <c>null</c> on an empty column.</summary>
    public Item? Selected
    {
        get
        {
            var items = ItemsIn(Column);
            // The row may point past the end after an item was dropped or used up.
            return items.Count == 0 ? null : items[Math.Min(Row, items.Count - 1)];
        }
    }

    /// <summary>The items of <paramref name="column"/>, the active one first.</summary>
    public IReadOnlyList<Item> ItemsIn(int column)
    {
        var entry = Entry(column);
        return entry.Active is null
            ? entry.Items.ToList()
            : entry.Items.Where(item => item != entry.Active).Prepend(entry.Active).ToList();
    }

    /// <summary>The active item of <paramref name="column"/>; <c>null</c> if it is empty or, for shields, none is equipped.</summary>
    public Item? ActiveIn(int column) => Entry(column).Active;

    private (IEnumerable<Item> Items, Item? Active) Entry(int column)
    {
        return column switch
        {
            0 => (inventory.Weapons, inventory.ActiveWeapon),
            1 => (inventory.Shields, inventory.ActiveShield),
            2 => (inventory.Potions, inventory.ActivePotion),
            3 => (inventory.Scrolls, inventory.ActiveScroll),
            4 => (inventory.Bombs, inventory.ActiveBomb),
            _ => throw new ArgumentOutOfRangeException(nameof(column)),
        };
    }

    /// <summary>Moves by the given number of columns and rows, staying inside the table.</summary>
    public void Move(int columns, int rows)
    {
        Column = Math.Clamp(Column + columns, 0, ColumnCount - 1);
        Row = Math.Clamp(Math.Min(Row, ItemsIn(Column).Count - 1) + rows, 0, Math.Max(0, ItemsIn(Column).Count - 1));
    }
}
