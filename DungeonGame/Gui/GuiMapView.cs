using System.Numerics;
using DungeonGame.Core;
using DungeonGame.Game;
using DungeonGame.Game.Objects;
using DungeonGame.Quests;
using DungeonGame.Views;
using DungeonMapStarter;
using Raylib_cs;
using GameMap = DungeonGame.Game.Map;

namespace DungeonGame.Gui;

/// <summary>
/// The map screen of the window: the map as tiles with room outlines, the objects as sprites; a side panel
/// with status, hidden objects and the keys of this screen; the latest messages and the game's quests under the
/// map. Draws only; its keys are handled by the same controller as the console map.
/// </summary>
/// <param name="notes">Lines drawn under the keys, if any (a watched replay's step).</param>
public sealed class GuiMapView(GameSession session, Func<IReadOnlyList<QuestInfo>> quests, IReadOnlyList<KeyHint> keys, Sprites sprites, Func<IReadOnlyList<string>>? notes = null) : IView
{
    private const int Margin = 16;
    private const int PanelWidth = 300;
    private const int FontSize = 20;
    private const int SmallFontSize = 18;
    private const int LineHeight = 24;
    private const int SmallLineHeight = 21;

    public void Render()
    {
        var map = session.Map;
        var messagesHeight = session.Messages.Capacity * SmallLineHeight;
        var questsHeight = (QuestTracker.QuestsPerGame + 1) * SmallLineHeight;
        var tile = Math.Min(
            (RaylibWindow.Width - PanelWidth - 3 * Margin) / map.Width,
            (RaylibWindow.Height - messagesHeight - questsHeight - 4 * Margin) / map.Height);

        DrawTerrain(map, tile);
        DrawObjects(map, tile);
        DrawMessages(Margin, Margin * 2 + map.Height * tile);
        DrawQuests(Margin, Margin * 3 + map.Height * tile + messagesHeight);
        DrawPanel(Margin * 2 + map.Width * tile, Margin);
    }

    private void DrawTerrain(GameMap map, int tile)
    {
        for (var y = 0; y < map.Height; y++)
            for (var x = 0; x < map.Width; x++)
            {
                var position = new Position(x, y);
                var sprite = map.TileAt(position) switch
                {
                    Tile.Floor => "floor",
                    Tile.Pit => "pit",
                    _ => IsOutline(map, x, y) ? WallPiece(map, x, y) : null,
                };
                if (sprite is not null)
                    Draw(sprite, position, tile);
            }
    }

    /// <summary>A wall tile next to an open tile (also diagonally): part of a room or corridor outline.</summary>
    private static bool IsOutline(GameMap map, int x, int y) =>
        map.TileAt(new Position(x, y)) == Tile.Wall &&
        Enumerable.Range(-1, 3).Any(dy => Enumerable.Range(-1, 3).Any(dx => map.TileAt(new Position(x + dx, y + dy)) != Tile.Wall));

    /// <summary>The outline piece named after the directions the outline continues in.</summary>
    private static string WallPiece(GameMap map, int x, int y)
    {
        var up = IsOutline(map, x, y - 1);
        var right = IsOutline(map, x + 1, y);
        var down = IsOutline(map, x, y + 1);
        var left = IsOutline(map, x - 1, y);
        return (up, right, down, left) switch
        {
            (true, true, true, true) => "wall-cross",
            (true, false, true, true) => "wall-t-left",
            (true, true, true, false) => "wall-t-right",
            (true, true, false, true) => "wall-t-up",
            (false, true, true, true) => "wall-t-down",
            (false, true, true, false) => "wall-corner-topleft",
            (false, false, true, true) => "wall-corner-topright",
            (true, true, false, false) => "wall-corner-bottomleft",
            (true, false, false, true) => "wall-corner-bottomright",
            (_, false, _, false) when up || down => "wall-vertical",
            (false, _, false, _) when left || right => "wall-horizontal",
            _ => "wall",
        };
    }

    private void DrawObjects(GameMap map, int tile)
    {
        // Items under characters; on a shared tile the object added last is on top, as in the console.
        foreach (var mapObject in map.Objects.OrderBy(mapObject => mapObject.ZLayer))
        {
            Draw(SpriteOf(mapObject), mapObject.Position, tile);
            if (mapObject is Enemy { IsHidden: false } enemy)
            {
                if (enemy.IsFrozen)
                    Draw("frozen", enemy.Position, tile);
                if (enemy.Health < enemy.MaxHealth)
                    DrawHealthBar(enemy, tile);
            }
            else if (mapObject is Player player)
                DrawFacing(player, tile);
        }
    }

    private static string SpriteOf(MapObject mapObject) => mapObject switch
    {
        Player => "player",
        Enemy { IsHidden: true } => "chest",
        Enemy enemy => enemy.Type.Name.Replace(" ", "").ToLowerInvariant(), // "Skeleton archer" -> skeletonarcher
        Potion => "healingpotion",
        Weapon => "ironsword",
        FrostScroll => "frostscroll",
        Scroll => "firescroll",
        Bomb => "bomb",
        Shield => "woodenshield",
        _ => throw new ArgumentException($"No sprite for {mapObject.GetType().Name}.", nameof(mapObject)),
    };

    private static void DrawHealthBar(Enemy enemy, int tile)
    {
        var (x, y) = (Margin + enemy.Position.X * tile, Margin + enemy.Position.Y * tile);
        var height = Math.Max(3, tile / 12);
        Raylib.DrawRectangle(x + 2, y + 1, tile - 4, height, Color.DarkGray);
        Raylib.DrawRectangle(x + 2, y + 1, (tile - 4) * enemy.Health / enemy.MaxHealth, height, Color.Red);
    }

    /// <summary>A bar on the side of the player's tile it faces.</summary>
    private static void DrawFacing(Player player, int tile)
    {
        var (x, y) = (Margin + player.Position.X * tile, Margin + player.Position.Y * tile);
        var thick = Math.Max(3, tile / 10);
        var (barX, barY, width, height) = player.DirectionFacing switch
        {
            Direction.Up => (x, y, tile, thick),
            Direction.Down => (x, y + tile - thick, tile, thick),
            Direction.Left => (x, y, thick, tile),
            _ => (x + tile - thick, y, thick, tile),
        };
        Raylib.DrawRectangle(barX, barY, width, height, Color.Gold);
    }

    private void DrawMessages(int x, int y)
    {
        var lines = session.Messages.Lines;
        for (var i = 0; i < lines.Count; i++)
            Raylib.DrawText(GuiText.Ascii($"> {MessageText.Format(lines[i])}"), x, y + i * SmallLineHeight, SmallFontSize, i == 0 ? Color.RayWhite : Color.Gray);
    }

    /// <summary>One line per quest: its progress while active, then completed (green) or failed (red).</summary>
    private void DrawQuests(int x, int y)
    {
        var list = quests();
        Raylib.DrawText(list.Count == 0 ? "Quests: none in this game" : "Quests (J for goals and rewards)", x, y, SmallFontSize, Color.Gold);
        foreach (var quest in list)
        {
            y += SmallLineHeight;
            var color = quest.Status switch
            {
                QuestStatus.Completed => Color.Green,
                QuestStatus.Failed => Color.Red,
                _ => Color.RayWhite,
            };
            Raylib.DrawText(GuiText.Ascii($"{quest.Name}: {QuestsView.State(quest)}"), x, y, SmallFontSize, color);
        }
    }

    private void DrawPanel(int x, int y)
    {
        var player = session.Player;
        var turns = session.Turns;
        var inventory = session.Inventory;
        string[] status =
        [
            $"Health: {player.Health}/{player.MaxHealth}     {session.Difficulty.Name}",
            $"AP: {turns.ActionPoints}/{turns.MaxActionPoints}     Turn: {turns.TurnNumber}" +
                (session.IsDeveloperGame ? "   [developer game]" : ""),
            $"Facing: {player.DirectionFacing}",
            $"Sword: {player.Weapon?.FullName ?? "Fists"}",
            $"Shield: {player.Shield?.FullName ?? "none"}",
            $"Potion: {inventory.ActivePotion?.FullName ?? "none"}",
            $"Scroll: {inventory.ActiveScroll?.FullName ?? "none"}",
            $"Bombs: {inventory.Bombs.Count}",
        ];
        foreach (var line in status)
        {
            Raylib.DrawText(line, x, y, FontSize, Color.RayWhite);
            y += LineHeight;
        }

        var hidden = MapText.Hidden(session.Map);
        if (hidden.Count > 0)
        {
            y += LineHeight / 2;
            foreach (var line in hidden)
            {
                Raylib.DrawText(GuiText.Ascii(line), x, y, SmallFontSize, Color.SkyBlue);
                y += SmallLineHeight;
            }
        }

        y += LineHeight / 2;
        Raylib.DrawText("Keys", x, y, FontSize, Color.Gold);
        y += LineHeight;
        foreach (var key in keys)
        {
            Raylib.DrawText($"{key.KeyName,-6}{key.Description}", x, y, SmallFontSize, Color.LightGray);
            y += SmallLineHeight;
        }

        y += LineHeight / 2;
        foreach (var line in notes?.Invoke() ?? [])
        {
            Raylib.DrawText(GuiText.Ascii(line), x, y, SmallFontSize, Color.Gold);
            y += SmallLineHeight;
        }
    }

    private void Draw(string sprite, Position position, int tile)
    {
        var texture = sprites[sprite];
        Raylib.DrawTexturePro(
            texture,
            new Rectangle(0, 0, texture.Width, texture.Height),
            new Rectangle(Margin + position.X * tile, Margin + position.Y * tile, tile, tile),
            Vector2.Zero,
            0,
            Color.White);
    }
}
