namespace DungeonGame.Core;

/// <summary>
/// The drawing half of a screen: reads what it shows and draws it. It never handles input and never
/// changes anything.
/// </summary>
public interface IView
{
    void Render();
}
