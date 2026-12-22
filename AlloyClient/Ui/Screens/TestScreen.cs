using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Scrollbars;

namespace AlloyClient.Ui.Screens;

public class TestScreen : Screen {

    public TestScreen() {
        var rect = new ColorRect(new ColorRectConfig {
            X = 0,
            Y = 0,
            Width = 1280,
            Height = 720,
            Color = Color.Gray,
            MouseEnabled = true
        });
        AddChild(rect);

        var scrollbar = new VerticalScrollbar(10, 200);
        scrollbar.X = 100;
        scrollbar.Y = 100;
        AddChild(scrollbar);
        
        
        scrollbar.SetIndicatorSize(200, 800);

    }

    protected override void OnResize(ResizeEvent args) {
        Scale = Stage.ScreenScale;
    }
}