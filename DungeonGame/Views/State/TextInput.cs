using System.Text;

namespace DungeonGame.Views.State;

/// <summary>
/// The text typed on a text prompt (<c>TextInputView</c>), e.g. a save name. Kept apart from the view, like
/// <see cref="InventoryCursor"/>: its controller types into it and the action bound to Enter reads it.
/// </summary>
public sealed class TextInput(int maxLength)
{
    private readonly StringBuilder text = new();

    public int MaxLength { get; } = maxLength > 0 ? maxLength : throw new ArgumentOutOfRangeException(nameof(maxLength));

    public string Text => text.ToString();

    /// <summary>Adds <paramref name="character"/> at the end; ignored once <see cref="MaxLength"/> is reached.</summary>
    public void Append(char character)
    {
        if (text.Length < MaxLength)
            text.Append(character);
    }

    /// <summary>Removes the last character, if any.</summary>
    public void Erase()
    {
        if (text.Length > 0)
            text.Length--;
    }

    public void Clear() => text.Clear();
}
