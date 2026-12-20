using System.Reflection;

namespace DungeonGame.Core;

/// <summary>
/// The mods: every <c>*.dll</c> in a folder, loaded at start-up so that the classes in it can be found (e.g. by
/// <see cref="ClassFactory{T}"/>). The game never references a mod. No folder means no mods; a file that cannot
/// be loaded is reported and skipped.
/// </summary>
public static class ModFolder
{
    /// <returns>The loaded assemblies, in file name order.</returns>
    public static IReadOnlyList<Assembly> Load(string directory, Action<string> report)
    {
        if (!Directory.Exists(directory))
            return [];
        var loaded = new List<Assembly>();
        foreach (var file in Directory.GetFiles(directory, "*.dll").Order(StringComparer.Ordinal))
        {
            try
            {
                var assembly = Assembly.LoadFrom(file);
                if (assembly == typeof(ModFolder).Assembly)
                {
                    report($"{Path.GetFileName(file)}: this is the game itself, not a mod.");
                    continue;
                }
                loaded.Add(assembly);
            }
            catch (Exception e) when (e is BadImageFormatException or FileLoadException or FileNotFoundException or IOException or UnauthorizedAccessException)
            {
                report($"{Path.GetFileName(file)}: cannot be loaded: {e.Message}");
            }
        }
        return loaded;
    }
}
