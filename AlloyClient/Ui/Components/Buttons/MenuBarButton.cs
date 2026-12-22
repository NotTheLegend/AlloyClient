using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Ui.Components.Buttons;

public sealed class MenuBarButton : TextButton {

    public MenuBarButton(string text, float size, Action callback, bool pulse = false) : base (new TextButtonConfig { Text = text, FontSize = size, OnClicked = callback, GlowStyle = new GlowStyle(Color.Black, 4)}) {
        AddPulse(pulse);
    }

    public MenuBarButton(TextButtonConfig config, bool pulse = false) : base(config) {
        AddPulse(pulse);
    }

    private void AddPulse(bool pulse) {
        if (!pulse) {
            return;
        }
        
        AddEventListener(Event.AddedToStage, () => AddEventListener(Event.EnterFrame, OnFrameEnter));
        AddEventListener(Event.RemovedFromStage, () => RemoveEventListener(Event.EnterFrame, OnFrameEnter));
    }

    private void OnFrameEnter() {
        var gameTime = Stage.GameTime;
        var scale = 1.05f + 0.05f * (float)Math.Sin(gameTime.TotalMs / 200);
        Scale = new Vector2(scale);
    }
}