namespace DungeonGame.Messages;

// Messages the controllers write: input on a screen, the inventory cursor, menu and saves.

public sealed record UnknownKey : Message;

/// <summary>An unbound key on the help screen, whose only key is Esc.</summary>
public sealed record UnknownKeyInHelp : Message;

public sealed record NothingSelected : Message;

public enum ItemEffect
{
    Weapon,
    Potion,
    Scroll,
    FrostScroll,
    Shield,
    Bomb,
    Other,
}

/// <summary>What the selected inventory item does.</summary>
/// <param name="Amount">Damage, healing or damage reduction, by <paramref name="Effect"/>.</param>
/// <param name="Minimum">For a shield: the least damage the player still takes.</param>
public sealed record ItemInspected(string Item, ItemEffect Effect, int Amount = 0, int Minimum = 0) : Message;

public sealed record NoGameToSave : Message;

public sealed record GameOverNothingToSave : Message;

public sealed record NoGameToResume : Message;

public sealed record GameOverStartNew : Message;

public sealed record InvalidSaveName(int MaxLength) : Message;

public sealed record SaveFailed(string Reason) : Message;

public sealed record GameSaved(string Name, bool Replaced) : Message;

public sealed record NoSuchSave(string Name) : Message;

public sealed record LoadFailed(string Name, string Reason) : Message;

/// <summary>A replay was played back to its end and reached the recorded state.</summary>
public sealed record ReplayMatched(int Commands) : Message;

/// <summary>A replay was played back, but the state differs from the recorded one in <paramref name="Fields"/>.</summary>
public sealed record ReplayDiffered(int Commands, IReadOnlyList<string> Fields) : Message;

/// <summary>A replay stopped at command <paramref name="Command"/> (1-based): it could not be run on this game.</summary>
public sealed record ReplayBroken(int Command, string Reason) : Message;

/// <summary>A replay that was not finished was played back: it has no final state to compare.</summary>
public sealed record ReplayUnfinished(int Commands) : Message;

/// <summary>The game at step <paramref name="Step"/> of a watched replay is over: it cannot be taken over.</summary>
public sealed record ReplayCannotBeTakenOver(int Step) : Message;

/// <summary>A key other than the replay's while a replay is watched.</summary>
public sealed record ReplayKeysOnly : Message;

/// <summary>The step asked for is not in the replay: it has steps 0 to <paramref name="LastStep"/>.</summary>
public sealed record ReplayStepOutOfRange(int Step, int LastStep) : Message;

/// <summary>What was typed in the step prompt is not a whole number.</summary>
public sealed record NotAStepNumber(string Text) : Message;

/// <summary>A developer command (--dev) that does not exist.</summary>
public sealed record UnknownDeveloperCommand(string Name) : Message;

/// <summary>A developer command typed with wrong arguments; <paramref name="Usage"/> shows how it is typed.</summary>
public sealed record DeveloperCommandUsage(string Usage) : Message;
