using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Ui.MapEditor.Panels;

/// <summary> What's on the tile that the mouse is over </summary>
public sealed class TileInfoPanel : Container {

    private const int IconSize = 20;
    private const int Gap = 5;

    private static readonly DrawType[] Types = [DrawType.Ground, DrawType.Objects, DrawType.Regions];

    private readonly PanelBox _box = new();
    private readonly Container _content = new();
    private (Vector2i Position, MapTileData Data)? _shown;

    public int PanelWidth { get; private set; }
    public int PanelHeight { get; private set; }

    public TileInfoPanel() {
        AddChild(_box);
        AddChild(_content);
    }

    public void Update(MapModel map, Vector2i? tile) {
        Visible = map != null && _shown != null; // still shows the last one after the mouse leaves
        if (map == null || tile is not { } position || _shown == (position, map[position])) {
            return;
        }

        var data = map[position];
        _shown = (position, data);
        Visible = true;

        _content.RemoveChildren();
        var text = _content.AddChild(EditorStyle.CreateText($"X: {position.X} Y: {position.Y}", 12));
        PanelWidth = text.Width;
        PanelHeight = text.Height;

        foreach (var type in Types) {
            if (data.Has(type)) {
                AddRow(ElementTextures.CreateIcon(type, data.Get(type), IconSize), ElementTextures.GetName(type, data.Get(type)));
            }
        }

        if (ObjectConfig.GetName(data.Config) is { } name) {
            AddRow(null, $"Name: {name}");
        }

        _box.Resize(PanelWidth, PanelHeight);
    }

    private void AddRow(DisplayObject icon, string text) {
        var y = PanelHeight + Gap;
        var label = _content.AddChild(EditorStyle.CreateText(text, 13, EditorStyle.TextColor, true));
        label.X = icon == null ? 0 : IconSize + Gap;
        label.Y = y + (IconSize - label.Height) / 2;
        if (icon != null) {
            icon.Y = y;
            _content.AddChild(icon);
        }

        PanelWidth = Math.Max(PanelWidth, label.X + label.Width);
        PanelHeight = y + IconSize;
    }
}

public sealed class SelectionInfoPanel : Container {

    private readonly PanelBox _box = new();
    private readonly SimpleText _text = EditorStyle.CreateText("", 12);
    private TileRect? _shown;

    public int PanelWidth => _text.Width;
    public int PanelHeight => _text.Height;

    public SelectionInfoPanel() {
        AddChild(_box);
        AddChild(_text);
    }

    public void Update(TileRect? selection) {
        Visible = selection != null;
        if (selection is { } area && _shown != area) {
            _shown = area;
            _text.SetText($"Selection: \nW: {area.Width} H: {area.Height}");
            _box.Resize(PanelWidth, PanelHeight);
        }
    }
}

/// <summary> The size of the map, clicking it changes it </summary>
public sealed class MapInfoPanel : Container {

    private const int IconSize = 20;
    private const int Gap = 4;

    private readonly PanelBox _box = new();
    private readonly SimpleText _text = EditorStyle.CreateText("", 12);
    private readonly ObjectRect _icon = EditorStyle.CreateIcon("MapEditor/ToolPencil", IconSize, IconSize);
    private Vector2i _shown;

    public const int PanelHeight = IconSize;

    public MapInfoPanel(Action onClick) {
        MouseChildren = false;
        AddChild(_box);
        AddChild(_text);
        AddChild(_icon);
        EditorStyle.AddHover(this, _text, _icon);
        AddEventListener(MouseEvent.LeftClick, onClick);
    }

    public void Update(MapModel map) {
        Visible = map != null;
        if (map == null || _shown == new Vector2i(map.Width, map.Height)) {
            return;
        }

        _shown = new Vector2i(map.Width, map.Height);
        _text.SetText($"W: {map.Width} H: {map.Height}");
        _text.Y = (IconSize - _text.Height) / 2;
        _icon.X = _text.Width + Gap;
        _box.Resize(_icon.X + IconSize, IconSize);
    }
}
