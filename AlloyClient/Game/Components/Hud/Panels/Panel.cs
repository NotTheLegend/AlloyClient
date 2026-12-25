using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Signals;
using AlloyClient.Ui.Components.Buttons;

namespace AlloyClient.Game.Components.Hud.Panels;

public abstract class Panel : Sprite {

    public static readonly Signal OnInteract = new(); 
    
    protected Panel() {
        AddEventListener(Event.AddedToStage, () => { OnInteract.Add(OnInteractKey); });
        AddEventListener(Event.RemovedFromStage, () => { OnInteract.Remove(OnInteractKey); });
    }

    // called every frame while it's shown
    public virtual void Update() { }

    protected virtual void OnInteractKey() {
        
    }

    protected static SimpleText CreateText(string text, int y, Color color) => new(new TextConfig {
        Text = text, Y = y, FontSize = 22, FontType = FontType.Bold, Color = color, GlowStyle = new GlowStyle(Color.Black, 3), MaxWidth = InteractPanel.PanelWidth, Layout = new TextLayout(TextAlign.Center)
    });

    // does the same as the interact key
    protected CutEdgeButton CreateButton(string text, int width) {
        var button = new CutEdgeButton(text, width, 32, 19);
        button.X = (InteractPanel.PanelWidth - width) / 2;
        button.Y = 68;
        button.AddEventListener(MouseEvent.LeftClick, OnInteractKey);
        return button;
    }
}