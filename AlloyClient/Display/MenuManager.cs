using AlloyClient.Ui.Components;
using AlloyClient.Ui.Components.Menus;

namespace AlloyClient.Display;

// Holds the open popup menu, only one at a time
public sealed class MenuManager : UiContainer {

    private static MenuManager _instance;

    private static Menu _current;

    public static bool IsOpen => _current != null;

    public MenuManager() {
        _instance = this;
    }

    public static void Open(Menu menu) {
        Close();
        _current = _instance.AddChild(menu);
    }

    public static void Close() {
        if (_current == null) {
            return;
        }

        _instance.RemoveChild(_current);
        _current = null;
    }
}
