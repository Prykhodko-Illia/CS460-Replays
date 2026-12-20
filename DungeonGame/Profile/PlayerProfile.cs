using System.Text.Json;

namespace DungeonGame.Profile;

/// <summary>
/// The player's profile: which achievements are unlocked. It belongs to the application, not to a game: every
/// new or loaded game uses the same profile, and game saves never contain it, so loading an older save can
/// neither lock nor unlock anything. It is written to its own file at the moment something is unlocked, so an
/// unlock survives quitting without saving, closing the window or a crash.
/// </summary>
public sealed class PlayerProfile
{
    private const int Version = 1;
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    private readonly SortedSet<string> unlocked;
    private readonly string? path;

    private PlayerProfile(string? path, IEnumerable<string> unlocked)
    {
        this.path = path;
        this.unlocked = new SortedSet<string>(unlocked, StringComparer.Ordinal);
    }

    /// <summary>Names of the unlocked achievements.</summary>
    public IReadOnlySet<string> Unlocked => unlocked;

    /// <summary>Why the profile could not be read or written last time, or <c>null</c>. The game goes on either way.</summary>
    public string? Problem { get; private set; }

    /// <summary>
    /// The profile stored in <paramref name="file"/>; an empty one if there is no such file yet. A damaged file
    /// gives an empty profile and a <see cref="Problem"/>; it is overwritten at the next unlock.
    /// </summary>
    public static PlayerProfile Load(string file)
    {
        ArgumentException.ThrowIfNullOrEmpty(file);
        if (!File.Exists(file))
            return new PlayerProfile(file, []);
        try
        {
            var data = JsonSerializer.Deserialize<ProfileData>(File.ReadAllText(file), Options);
            return new PlayerProfile(file, data?.Unlocked ?? []);
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            return new PlayerProfile(file, []) { Problem = $"Can't read the profile: {e.Message}" };
        }
    }

    /// <summary>A profile kept only in memory, never written (e.g. for a replay).</summary>
    public static PlayerProfile InMemory() => new(null, []);

    public bool IsUnlocked(string achievement) => unlocked.Contains(achievement);

    /// <summary>Unlocks <paramref name="achievement"/> and writes the profile at once.</summary>
    /// <returns>Whether it was newly unlocked.</returns>
    public bool Unlock(string achievement)
    {
        if (!unlocked.Add(achievement))
            return false;
        Write();
        return true;
    }

    private void Write()
    {
        if (path is null)
            return;
        try
        {
            if (Path.GetDirectoryName(Path.GetFullPath(path)) is { } directory)
                Directory.CreateDirectory(directory);
            var temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(new ProfileData(Version, unlocked.ToList()), Options));
            File.Move(temporary, path, overwrite: true);
            Problem = null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Problem = $"Can't write the profile: {e.Message}"; // kept in memory; written again at the next unlock
        }
    }

    private sealed record ProfileData(int Version, IReadOnlyList<string>? Unlocked);
}
