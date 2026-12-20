namespace DungeonGame.Views.State;

/// <summary>The saves shown under a save or load prompt, or why they could not be read.</summary>
public sealed record SaveListing(IReadOnlyList<string> Names, string? Error = null);
