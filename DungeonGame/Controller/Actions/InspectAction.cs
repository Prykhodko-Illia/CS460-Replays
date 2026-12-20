using DungeonGame.Game.Objects;
using DungeonGame.Messages;
using DungeonGame.Views.State;

namespace DungeonGame.Controller.Actions;

/// <summary>E in the inventory: what the item under the cursor does. Browsing: free, changes nothing.</summary>
public sealed class InspectAction(InventoryCursor cursor) : IAction
{
    public ActionResult Execute() => cursor.Selected switch
    {
        null => ActionResult.Fail(new NothingSelected()),
        Weapon weapon => ActionResult.Ok(new ItemInspected(weapon.FullName, ItemEffect.Weapon, weapon.Attack)),
        Potion potion => ActionResult.Ok(new ItemInspected(potion.FullName, ItemEffect.Potion, potion.HealAmount)),
        FrostScroll scroll => ActionResult.Ok(new ItemInspected(scroll.FullName, ItemEffect.FrostScroll, scroll.Damage)),
        Scroll scroll => ActionResult.Ok(new ItemInspected(scroll.FullName, ItemEffect.Scroll, scroll.Damage)),
        Shield shield => ActionResult.Ok(new ItemInspected(shield.FullName, ItemEffect.Shield, shield.Reduction, Player.MinShieldedDamage)),
        Bomb bomb => ActionResult.Ok(new ItemInspected(bomb.FullName, ItemEffect.Bomb, bomb.Damage)),
        var item => ActionResult.Ok(new ItemInspected(item.FullName, ItemEffect.Other)),
    };
}
