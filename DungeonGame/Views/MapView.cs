using DungeonGame.Core;
using DungeonGame.Game;

namespace DungeonGame.Views;

/// <summary>
/// The visible game screen: map, hidden objects, legend, status, messages, active items, key hints, and the
/// <paramref name="notes"/> under them, if any (a watched replay's step).
/// </summary>
public sealed class MapView(ITextScreen screen, GameSession session, IReadOnlyList<KeyHint> keys, Func<IReadOnlyList<string>>? notes = null) : IView
{
    public void Render()
    {
        var player = session.Player;
        var turns = session.Turns;
        var inventory = session.Inventory;

        screen.Clear();
        foreach (var line in MapText.Lines(session.Map))
            screen.WriteLine(line);
        screen.WriteLine();

        var hidden = MapText.Hidden(session.Map);
        foreach (var line in hidden)
            screen.WriteLine(line);
        if (hidden.Count > 0)
            screen.WriteLine();

        screen.WriteLine("@ You       · Floor     ~ Pit");
        screen.WriteLine("p Potion    s Sword     r Scroll    c Chest    d Shield    x Bomb");
        screen.WriteLine("g Goblin    b Bat       G Golem    w Wisp");
        screen.WriteLine("a Skeleton archer       S Slime    o Small slime    M Mimic");
        screen.WriteLine();

        screen.WriteLine(
            $"Health: {player.Health}/{player.MaxHealth}     " +
            $"AP: {turns.ActionPoints}/{turns.MaxActionPoints}     " +
            $"Weapon: {player.Weapon?.FullName ?? "Fists"}     " +
            $"Shield: {player.Shield?.FullName ?? "none"}     " +
            $"Direction: {player.DirectionFacing.Arrow()}     " +
            $"Turn: {turns.TurnNumber}     {session.Difficulty.Name}" +
            (session.IsDeveloperGame ? "     [developer game]" : ""));
        screen.WriteLine();

        var messages = session.Messages;
        for (var i = 0; i < messages.Capacity; i++)
            screen.WriteLine(i < messages.Lines.Count ? $"> {MessageText.Format(messages.Lines[i])}" : ">");
        screen.WriteLine();

        screen.WriteLine(
            $"Potion: {inventory.ActivePotion?.FullName ?? "none"}  " +
            $"Scroll: {inventory.ActiveScroll?.FullName ?? "none"}  " +
            $"Bombs: {inventory.Bombs.Count}");
        screen.WriteLine(KeyHint.Line(keys));
        foreach (var line in notes?.Invoke() ?? [])
            screen.WriteLine(line);
    }
}
