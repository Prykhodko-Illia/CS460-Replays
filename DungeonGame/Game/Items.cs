using DungeonGame.Game.Objects;
using DungeonMapStarter;

namespace DungeonGame.Game;

/// <summary>
/// The game's items by kind: what a new game places on the map and what a quest reward gives, made the
/// same way in both places.
/// </summary>
public static class Items
{
    public static Item Create(ItemKind kind, Position position) => kind switch
    {
        ItemKind.HealingPotion => new Potion(position, "Healing potion", healAmount: 20),
        ItemKind.IronSword => new Weapon(position, "Iron sword", attack: 15),
        ItemKind.FireScroll => new Scroll(position, "Fire scroll", damage: 20),
        ItemKind.FrostScroll => new FrostScroll(position, "Frost scroll", damage: 10),
        ItemKind.Bomb => new Bomb(position, "Bomb", damage: 15),
        ItemKind.WoodenShield => new Shield(position, "Wooden shield", reduction: 3),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown item kind."),
    };

    /// <summary>The name an item of <paramref name="kind"/> has.</summary>
    public static string NameOf(ItemKind kind) => Create(kind, new Position(0, 0)).FullName;
}
