using Alloy.UiLib;
using Alloy.UiLib.Core;
using Alloy.UiLib.Input;
using Alloy.Engine;
using OpenTK.Graphics.OpenGL;

namespace AlloyClient.Display;

public static class DisplayManager {

    private static Stage _stage;

    public static ControllerState Controller => _stage.GetControllerState();

    public static void Init(Stage stage) {
        if (_stage != null)
            return;
        
        _stage = stage;
        _stage.AddChild(ScreenManager.FadeScreen);
        _stage.AddChild(new ScreenManager());
        _stage.AddChild(new OverlayManager());
        _stage.AddChild(new DialogManager());
        _stage.AddChild(new MenuManager());
        _stage.AddChild(new TooltipManager());
    }
    
    public static void Update(GameTime gameTime) {
        ScreenManager.Update(gameTime);
        _stage.Update(gameTime);
    }

    public static void Draw(GameTime gameTime) {
        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
        UiRender.LastRenderCount = 0;
        ScreenManager.Draw(gameTime);
        _stage.Draw();
    }
    
}