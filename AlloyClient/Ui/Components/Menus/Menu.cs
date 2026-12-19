using AlloyClient.Display;
using AlloyClient.Ui.Components.Elements;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Ui.Components.Menus;

public abstract class Menu : UiElement {

    protected const int Padding = 8;
    private const int CloseDistance = 40;

    protected readonly Container Content = new();

    private readonly CutEdgePanel _background;

    protected Menu() {
        _background = AddChild(new CutEdgePanel(0x363636, 0x9B9B9B, 1, 4));

        Content.X = Content.Y = Padding;
        AddChild(Content);
    }
    
    protected void Layout(int width, int height) {
        _background.Resize(width + Padding * 2, height + Padding * 2);
    }

    protected override void OnAddedToStage() {
        Scale = Stage.ScreenScale;
        var mouse = Stage.Mouse.GetMousePosition();
        var x = mouse.X < Stage.StageWidth / 2 ? mouse.X + 12 : mouse.X - Width - 1;
        var y = mouse.Y < Stage.StageHeight / 3 ? mouse.Y + 12 : mouse.Y - Height - 1;
        X = Math.Clamp(x, 0, Math.Max(0, Stage.StageWidth - Width));
        Y = Math.Clamp(y, 0, Math.Max(0, Stage.StageHeight - Height));

        AddEventListener(Event.EnterFrame, OnEnterFrame);
    }

    protected override void OnRemovedFromStage() {
        RemoveEventListener(Event.EnterFrame, OnEnterFrame);
    }

    private void OnEnterFrame() {
        var mouse = Stage.Mouse.GetMousePosition() - new Vector2i(X, Y); // not GetRelativeMousePosition, that's 0,0 until the first update
        var dx = Math.Max(Math.Max(-mouse.X, mouse.X - Width), 0);
        var dy = Math.Max(Math.Max(-mouse.Y, mouse.Y - Height), 0);
        var distance = CloseDistance * Scale.X;
        if (dx * dx + dy * dy > distance * distance) {
            MenuManager.Close();
        }
    }
}
