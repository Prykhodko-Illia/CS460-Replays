namespace DungeonGame.Core;

/// <summary>
/// Keyboard keys the game distinguishes. Independent of <see cref="ConsoleKey"/>:
/// <see cref="Window"/> maps console input onto it.
/// </summary>
public enum Key
{
    Unknown,
    A, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
    D0, D1, D2, D3, D4, D5, D6, D7, D8, D9,
    Space,
    Enter,
    Backspace,
    Escape,
    ArrowUp,
    ArrowDown,
    ArrowLeft,
    ArrowRight,
}
