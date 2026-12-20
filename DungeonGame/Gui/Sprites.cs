using Raylib_cs;

namespace DungeonGame.Gui;

/// <summary>Every PNG in the <c>assets</c> folder next to the game, by file name without extension.</summary>
public sealed class Sprites : IDisposable
{
    private readonly Dictionary<string, Texture2D> textures = new();

    /// <summary>Loads the textures; the <see cref="RaylibWindow"/> must already be open.</summary>
    public Sprites(string directory)
    {
        foreach (var path in Directory.GetFiles(directory, "*.png"))
        {
            var texture = Raylib.LoadTexture(path);
            Raylib.SetTextureFilter(texture, TextureFilter.Bilinear);
            textures[Path.GetFileNameWithoutExtension(path)] = texture;
        }
    }

    /// <exception cref="KeyNotFoundException">There is no <c>assets/&lt;name&gt;.png</c>.</exception>
    public Texture2D this[string name] => textures[name];

    public void Dispose()
    {
        foreach (var texture in textures.Values)
            Raylib.UnloadTexture(texture);
        textures.Clear();
    }
}
