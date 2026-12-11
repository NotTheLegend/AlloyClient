using Alloy.UiLib.Core;
using AlloyClient.Display;

namespace AlloyClient.Screens;

public class TestScreen : Screen {

    public TestScreen() {
        
    }

    protected override void OnResize(ResizeEvent args) {
        Scale = Stage.ScreenScale;
    }
}