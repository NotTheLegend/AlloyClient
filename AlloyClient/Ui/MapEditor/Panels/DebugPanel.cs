using Alloy.Engine;
using Alloy.UiLib.BuiltIn;
using AlloyClient.Rendering;

namespace AlloyClient.Ui.MapEditor.Panels;

public sealed class DebugPanel : Container {

    private const double UpdateInterval = 500;
    private const int Padding = 3;

    private readonly ColorRect _background = new(new ColorRectConfig { Color = Color.RGB(0x888888), Alpha = 0.6f });
    private readonly SimpleText _text = EditorStyle.CreateText("", 16, 0xFFFFFF);

    private int _frames;
    private double _elapsed;

    public int PanelHeight => _text.Height + Padding * 2;

    public DebugPanel() {
        Visible = false;
        _text.X = _text.Y = Padding;
        AddChild(_background);
        AddChild(_text);
    }

    public void Update(GameTime gameTime, EditorTileRenderer renderer) {
        _frames++;
        _elapsed += gameTime.ElapsedMs;
        if (_elapsed < UpdateInterval) {
            return;
        }

        if (Visible) {
            _text.SetText($"FPS: {_frames * 1000 / _elapsed:0}\nMemory: {Environment.WorkingSet / 1_000_000} MB\nChunks: {renderer.LoadedChunks}");
            _background.Resize(_text.Width + Padding * 2, PanelHeight);
        }

        _frames = 0;
        _elapsed = 0;
    }
}
