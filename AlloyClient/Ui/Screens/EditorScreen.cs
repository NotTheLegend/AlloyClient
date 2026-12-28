using Alloy.Engine;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Tooltips;
using AlloyClient.Ui.MapEditor;

namespace AlloyClient.Ui.Screens;

/// <summary> Only maps can be edited for now, the other tabs are for later </summary>
public sealed class EditorScreen : Screen {

    private const int BarHeight = 22;
    private const int TabWidth = 90;

    private readonly EditorMapScreen _map;
    private readonly Container _bar = new();
    private readonly Container _tabs = new();
    private readonly ColorRect _background = new(new ColorRectConfig { Color = Color.RGB(0x2B2B2B) });

    public EditorScreen() {
        AddChild(_map = new EditorMapScreen(this));

        _bar.AddChild(_background);
        _bar.AddChild(_tabs);
        AddChild(_bar);

        AddTab("Map", true);
        AddTab("GameData", false);
        AddTab("Behaviors", false);
    }

    private void AddTab(string text, bool isAvailable) {
        var tab = new Container { X = _tabs.NumChildren * TabWidth, MouseChildren = false };
        var label = EditorStyle.CreateText(text, 12, isAvailable ? EditorStyle.TitleColor : EditorStyle.PanelColor, true);
        label.X = (TabWidth - label.Width) / 2;
        label.Y = (BarHeight - label.Height) / 2;

        tab.AddChild(EditorStyle.CreateSlice(EditorStyle.ButtonBackground, TabWidth, BarHeight));
        tab.AddChild(label);
        if (!isAvailable) {
            var tooltip = new TextTooltip("Coming soon", 200);
            tab.AddEventListener(MouseEvent.MouseOver, () => TooltipManager.AddTooltip(tooltip));
            tab.AddEventListener(MouseEvent.MouseOut, () => TooltipManager.RemoveTooltip(tooltip));
            tab.AddEventListener(Event.RemovedFromStage, () => TooltipManager.RemoveTooltip(tooltip));
        }

        _tabs.AddChild(tab);
    }

    protected override void OnResize(ResizeEvent args) {
        var scale = MathF.Max(1, MathF.Round(Stage.ScreenScale.Y * 2) / 2); // small steps, the images are pixel art
        var width = (int)(args.Width / scale);

        _bar.Scale = new Vector2(scale);
        _background.Resize(width + 1, BarHeight);
        _tabs.X = (width - _tabs.NumChildren * TabWidth) / 2;
        _map.Resize(width, (int)(args.Height / scale), BarHeight, scale);
    }

    public override void Update(GameTime gameTime) => _map.Update(gameTime);

    public override void Draw(GameTime gameTime) => _map.Draw(gameTime);
}
