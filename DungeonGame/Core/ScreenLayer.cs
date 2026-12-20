namespace DungeonGame.Core;

/// <summary>
/// One screen on the layer stack: a <see cref="IView"/> and the <see cref="IScreenController"/> for its keys.
/// Every key goes to the controller and stops here, so it never reaches the screens below; the view is drawn
/// when the loop renders. The view and the controller do not know each other.
/// </summary>
public sealed class ScreenLayer(IScreenController controller, IView view) : ILayer
{
    public void OnAttach() => controller.OnAttach();

    public void OnDetach() { }

    public void OnEvent(Event e) => new EventDispatcher(e).Dispatch<KeyEvent>(key =>
    {
        controller.OnKey(key);
        return true;
    });

    public void OnUpdate() { }

    public void OnRender() => view.Render();
}
