namespace DungeonGame.Game.Objects;

/// <summary>Whether a map object can share its tile with others.</summary>
public enum Rigidity
{
    /// <summary>Entities: at most one hard object per tile.</summary>
    Hard,

    /// <summary>Items: can lie together with entities and other items.</summary>
    Soft,
}
