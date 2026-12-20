using DungeonGame.Game.Objects;

namespace DungeonGame.Game;

/// <summary>
/// The player's items in five columns: weapons, shields, potions, scrolls, bombs. Each column has one active
/// item; a new item becomes active only in an empty column, except a shield: picking one up never equips it.
/// Unlimited size.
/// </summary>
public sealed class Inventory
{
    private readonly Column<Weapon> weapons = new();
    private readonly Column<Potion> potions = new();
    private readonly Column<Scroll> scrolls = new();
    private readonly Column<Bomb> bombs = new();
    private readonly Column<Shield> shields = new(activateFirst: false);

    public IReadOnlyList<Weapon> Weapons => weapons.Items;

    public IReadOnlyList<Potion> Potions => potions.Items;

    public IReadOnlyList<Scroll> Scrolls => scrolls.Items;

    public IReadOnlyList<Bomb> Bombs => bombs.Items;

    public IReadOnlyList<Shield> Shields => shields.Items;

    public Weapon? ActiveWeapon => weapons.Active;

    public Potion? ActivePotion => potions.Active;

    public Scroll? ActiveScroll => scrolls.Active;

    public Bomb? ActiveBomb => bombs.Active;

    /// <summary>The equipped shield, or <c>null</c>.</summary>
    public Shield? ActiveShield => shields.Active;

    /// <summary>Appends <paramref name="item"/> to the end of its column. Becomes active only if the column was empty (not a shield).</summary>
    public void Add(Item item)
    {
        switch (item)
        {
            case Weapon weapon: weapons.Add(weapon); break;
            case Potion potion: potions.Add(potion); break;
            case Scroll scroll: scrolls.Add(scroll); break;
            case Bomb bomb: bombs.Add(bomb); break;
            case Shield shield: shields.Add(shield); break;
            default: throw new ArgumentException($"Unknown item type {item?.GetType().Name}.", nameof(item));
        }
    }

    /// <summary>
    /// Removes a used-up or dropped item. If it was active, the next one in its column becomes active.
    /// Whether it may be removed (e.g. not the equipped sword) is the caller's rule.
    /// </summary>
    public void Remove(Item item)
    {
        switch (item)
        {
            case Weapon weapon: weapons.Remove(weapon); break;
            case Potion potion: potions.Remove(potion); break;
            case Scroll scroll: scrolls.Remove(scroll); break;
            case Bomb bomb: bombs.Remove(bomb); break;
            case Shield shield: shields.Remove(shield); break;
            default: throw new ArgumentException($"Unknown item type {item?.GetType().Name}.", nameof(item));
        }
    }

    /// <summary>Makes <paramref name="item"/> the active item of its column.</summary>
    public void SetActive(Item item)
    {
        switch (item)
        {
            case Weapon weapon: weapons.SetActive(weapon); break;
            case Potion potion: potions.SetActive(potion); break;
            case Scroll scroll: scrolls.SetActive(scroll); break;
            case Bomb bomb: bombs.SetActive(bomb); break;
            case Shield shield: shields.SetActive(shield); break;
            default: throw new ArgumentException($"Unknown item type {item?.GetType().Name}.", nameof(item));
        }
    }

    /// <summary>
    /// Where <paramref name="item"/> is: its column and its index in it, in the order of the column's list.
    /// Items have no ids, so a recorded command names an item by its position: the same game played again
    /// has the same items in the same places (<see cref="Commands.GameCommand"/>).
    /// </summary>
    public ItemPosition PositionOf(Item item)
    {
        var position = item switch
        {
            Weapon weapon => new ItemPosition(ItemSlot.Weapon, weapons.Items.ToList().IndexOf(weapon)),
            Shield shield => new ItemPosition(ItemSlot.Shield, shields.Items.ToList().IndexOf(shield)),
            Potion potion => new ItemPosition(ItemSlot.Potion, potions.Items.ToList().IndexOf(potion)),
            Scroll scroll => new ItemPosition(ItemSlot.Scroll, scrolls.Items.ToList().IndexOf(scroll)),
            Bomb bomb => new ItemPosition(ItemSlot.Bomb, bombs.Items.ToList().IndexOf(bomb)),
            _ => throw new ArgumentException($"Unknown item type {item?.GetType().Name}.", nameof(item)),
        };
        return position.Index >= 0 ? position : throw new InvalidOperationException($"{item.FullName} is not in the inventory.");
    }

    /// <summary>The item at <paramref name="position"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">There is no item there.</exception>
    public Item ItemAt(ItemPosition position)
    {
        ArgumentNullException.ThrowIfNull(position);
        IReadOnlyList<Item> column = position.Slot switch
        {
            ItemSlot.Weapon => weapons.Items,
            ItemSlot.Shield => shields.Items,
            ItemSlot.Potion => potions.Items,
            ItemSlot.Scroll => scrolls.Items,
            ItemSlot.Bomb => bombs.Items,
            _ => throw new ArgumentOutOfRangeException(nameof(position), position.Slot, "Unknown item slot."),
        };
        if (position.Index < 0 || position.Index >= column.Count)
            throw new ArgumentOutOfRangeException(nameof(position), $"There is no {position.Slot.ToString().ToLowerInvariant()} number {position.Index} in the inventory.");
        return column[position.Index];
    }

    /// <param name="activateFirst">Whether an item added to the empty column becomes active.</param>
    private sealed class Column<T>(bool activateFirst = true) where T : Item
    {
        private readonly List<T> items = new();

        public IReadOnlyList<T> Items => items;

        public T? Active { get; private set; }

        public void Add(T item)
        {
            ArgumentNullException.ThrowIfNull(item);
            items.Add(item);
            if (activateFirst)
                Active ??= item;
        }

        public void Remove(T item)
        {
            var index = items.IndexOf(item);
            if (index < 0)
                throw new InvalidOperationException($"{item.FullName} is not in the inventory.");
            items.RemoveAt(index);
            if (ReferenceEquals(Active, item))
                Active = items.Count == 0 ? null : items[Math.Min(index, items.Count - 1)];
        }

        public void SetActive(T item)
        {
            if (!items.Contains(item))
                throw new InvalidOperationException($"{item.FullName} is not in the inventory.");
            Active = item;
        }
    }
}

/// <summary>The columns of the <see cref="Inventory"/>.</summary>
public enum ItemSlot
{
    Weapon,
    Shield,
    Potion,
    Scroll,
    Bomb,
}

/// <summary>An item of the inventory by place: its column and its index in <see cref="Inventory"/>'s list of that column.</summary>
public sealed record ItemPosition(ItemSlot Slot, int Index);
