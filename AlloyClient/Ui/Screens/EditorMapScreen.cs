using System.IO;
using System.Linq;
using System.Text;
using Alloy.Engine;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Assets.Libraries;
using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Game;
using AlloyClient.Rendering;
using AlloyClient.Ui.Components;
using AlloyClient.Ui.MapEditor;
using AlloyClient.Ui.MapEditor.Panels;

namespace AlloyClient.Ui.Screens;

/// <summary> The map tab of the editor. Has all of the panels, what they do is in <see cref="Editor"/> </summary>
public sealed class EditorMapScreen : UiContainer {

    private const int Margin = 15;
    private const int ButtonGap = 10;
    private const int PanelGap = 8;
    private const int NotificationY = 60;
    private const int MaxTestMapSize = 0xF00000; // a bit less than the biggest packet of the server
    private const int MaxNameLength = 60;

    private static readonly EventType<MouseEvent>[] MouseUses = [MouseEvent.LeftDown, MouseEvent.MiddleDown, MouseEvent.RightDown, MouseEvent.ScrollVertical];

    private readonly Screen _screen;
    private readonly Editor _editor = new();
    private readonly InputHandler _input;
    private EditorTileRenderer _renderer; // only while it's on the screen, it uses the game's map

    private readonly MapViewport _viewport;
    private readonly Container _panels = new() { MouseEnabled = false }; // the map can still be clicked between them

    // What the panels can use, before scaling
    private int _top;
    private int _width;
    private int _height;

    private readonly Container _buttons = new();
    private readonly EditorButton _back;
    private readonly MapList _maps;
    private readonly MapInfoPanel _mapInfo;
    private readonly SettingsPanel _settings;
    private readonly ElementsPanel _elements;
    private readonly FilterPanel _filter;
    private readonly Toolbar _toolbar;
    private readonly BrushPanel _brush;
    private readonly HotkeysPanel _hotkeys;
    private readonly TileInfoPanel _tileInfo = new();
    private readonly SelectionInfoPanel _selectionInfo = new();
    private readonly DebugPanel _debug = new();
    private readonly NotificationLabel _notification = new();

    private readonly ColorRect _windowBlocker = new(new ColorRectConfig { Color = Color.Black, Alpha = 0.3f });
    private EditorWindow _window;

    /// <param name="screen"> What it's on, to come back to after a test map </param>
    public EditorMapScreen(Screen screen) {
        _screen = screen;
        EditorLibrary.Load();

        _viewport = AddChild(new MapViewport(_editor));
        AddChild(_panels);

        AddButton("Load", OpenLoad);
        AddButton("New", () => OpenWindow(new NewMapWindow(_editor)));
        AddButton("Save JSON", () => OpenSave(MapFile.JsonExtension));
        AddButton("Save Wmap", () => OpenSave(MapFile.WMapExtension));
        AddButton("Test", TestMap);
        _buttons.X = _buttons.Y = Margin;
        _panels.AddChild(_buttons);
        _back = _panels.AddChild(new EditorButton("Back", OnBack));

        _maps = _panels.AddChild(new MapList(_editor, OnCloseMap));
        _mapInfo = _panels.AddChild(new MapInfoPanel(() => OpenWindow(new ResizeWindow(_editor))));
        _settings = _panels.AddChild(new SettingsPanel(_editor, _viewport));
        _elements = _panels.AddChild(new ElementsPanel(_editor));
        _toolbar = _panels.AddChild(new Toolbar(_editor));
        _filter = _panels.AddChild(new FilterPanel(_editor, _elements));
        _brush = _panels.AddChild(new BrushPanel(_editor));
        _hotkeys = _panels.AddChild(new HotkeysPanel(_editor));
        _panels.AddChild(_tileInfo);
        _panels.AddChild(_selectionInfo);
        _panels.AddChild(_debug);
        _panels.AddChild(_notification);

        _input = new InputHandler(_editor, _viewport, _elements, _hotkeys, _debug);

        _editor.MapChanged += OnMapChanged;
        _editor.ToolChanged += OnToolChanged;
        _editor.Notified += _notification.Show;
        _editor.NameEditRequested += OpenNameWindow;
    }

    private void AddButton(string text, Action onClick) {
        var x = _buttons.NumChildren == 0 ? 0 : _buttons.Width + ButtonGap;
        _buttons.AddChild(new EditorButton(text, onClick)).X = x;
    }

    protected override void OnAddedToStage() {
        _renderer = new EditorTileRenderer(_editor);
        _renderer.SetMap(_editor.Map);
        Stage.AddEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        Stage.AddEventListener(KeyboardEvent.KeyUp, _input.OnKeyUp);
        foreach (var type in MouseUses) {
            Stage.AddEventListener(type, _input.CancelRotation);
        }

        Main.OnScreenChange.Dispatch(ScreenType.Game); // for the framerate, the other screens don't need as much
    }

    protected override void OnRemovedFromStage() {
        Stage.RemoveEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        Stage.RemoveEventListener(KeyboardEvent.KeyUp, _input.OnKeyUp);
        foreach (var type in MouseUses) {
            Stage.RemoveEventListener(type, _input.CancelRotation);
        }

        StopRendering();
        _editor.FinishSaves();
    }

    /// <summary> The map belongs to the game again after this </summary>
    private void StopRendering() {
        _viewport.Release();
        _renderer?.Delete();
        _renderer = null;
    }

    #region Layout

    /// <param name="width"> Of the screen, before scaling </param>
    /// <param name="height"> Same </param>
    /// <param name="top"> Same, what's above already belongs to something else </param>
    public void Resize(int width, int height, int top, float scale) {
        _top = top;
        _width = width;
        _height = height - top;
        _panels.Y = (int)(top * scale);
        _panels.Scale = new Vector2(scale);
        UpdateLayout();
    }

    private void UpdateLayout() {
        _back.X = _width - _back.Width - ButtonGap;
        _back.Y = Margin;

        _maps.X = Margin;
        _maps.Y = Margin + _buttons.Height + ButtonGap;
        _mapInfo.X = Margin + 4;
        _mapInfo.Y = _height - MapInfoPanel.PanelHeight - Margin;
        _settings.X = Margin;
        _settings.Y = Math.Max((_height - _settings.PanelHeight) / 2, _maps.Y + MapList.PanelHeight + Margin);

        _elements.X = _width - ElementsPanel.PanelWidth - Margin;
        _elements.Y = _back.Y + _back.Height + Margin;
        _elements.Resize(_height - _elements.Y - Margin);
        _toolbar.X = _elements.X - Toolbar.BarWidth + 1;
        _toolbar.Y = _elements.Y + Math.Max(0, (_height - Margin - _elements.Y - _toolbar.BarHeight) / 2);
        _filter.X = _elements.X;
        _filter.Y = _elements.Y;
        _filter.Resize(_height - _filter.Y - Margin);

        _debug.X = ButtonGap;
        _windowBlocker.Y = -_top;
        _windowBlocker.Resize(_width + 1, _height + _top + 1);
        PlaceWindow();
        PlaceMovingPanels();
    }

    /// <summary> The size of these depends on what they show </summary>
    private void PlaceMovingPanels() {
        var right = _elements.X - _filter.UsedWidth;
        var bottomRight = _filter.IsOpen ? right : _elements.X; // the button isn't that far down
        _brush.X = right - _brush.PanelWidth - PanelGap;
        _brush.Y = Margin;
        _hotkeys.X = right - HotkeysPanel.PanelWidth - PanelGap;
        _hotkeys.Y = _toolbar.Y - _hotkeys.PanelHeight - PanelGap;
        _tileInfo.X = bottomRight - _tileInfo.PanelWidth - Margin;
        _tileInfo.Y = _height - _tileInfo.PanelHeight - Margin;
        _selectionInfo.X = (_tileInfo.Visible ? _tileInfo.X : bottomRight) - _selectionInfo.PanelWidth - Margin;
        _selectionInfo.Y = _height - _selectionInfo.PanelHeight - Margin;
        _notification.X = (_width - _notification.PanelWidth) / 2;
        _notification.Y = NotificationY;
        _debug.Y = _mapInfo.Y - _debug.PanelHeight - Margin;
    }

    #endregion

    #region Windows

    private void OpenWindow(EditorWindow window) {
        CloseWindow();
        _window = window;
        _window.Closed += CloseWindow;
        _panels.AddChild(_windowBlocker);
        _panels.AddChild(_window);
        PlaceWindow();
        _window.FocusFirst();
    }

    private void CloseWindow() {
        if (_window != null) {
            _panels.RemoveChild(_windowBlocker);
            _panels.RemoveChild(_window);
            _window = null;
        }
    }

    private void PlaceWindow() {
        if (_window != null) {
            _window.X = (_width - _window.WindowWidth) / 2;
            _window.Y = (_height - _window.WindowHeight) / 2;
        }
    }

    private void OpenNameWindow(Vector2i tile) {
        var map = _editor.Map;
        OpenWindow(new TextWindow("Name", "Name:", ObjectConfig.GetName(map[tile].Config) ?? "", MaxNameLength, name => _editor.SetName(tile, name)));
    }

    private void OpenPathWindow(string title, string path, Action<string> onConfirm) => OpenWindow(new TextWindow(title, "Path:", path, byte.MaxValue, onConfirm, 400));

    #endregion

    #region Buttons

    private void OpenLoad() {
        if (FileDialogs.TryOpen(out var paths)) {
            paths.ForEach(_editor.Load);
        } else {
            OpenPathWindow("Load map", FileDialogs.GetDefaultPath(""), _editor.Load);
        }
    }

    private void OpenSave(string extension) {
        if (_editor.Map is not { } map) {
            return;
        }

        if (!FileDialogs.TrySave(map, extension, out var path)) {
            OpenPathWindow("Save map", FileDialogs.GetDefaultPath($"{Editor.GetFileName(map.Name)}.{extension}"), typed => _editor.Save(map, FileDialogs.AddExtension(typed, extension)));
        } else if (path != null) {
            _editor.Save(map, path);
        }
    }

    private void OnCloseMap(MapModel map) => ConfirmUnsaved(map.IsUnsaved, () => {
        _editor.Close(map);
        _maps.Refresh(); // it doesn't have to be the one that's shown
    });

    private void OnBack() => ConfirmUnsaved(_editor.Maps.Any(map => map.IsUnsaved), () => ScreenManager.FadeTo(new TitleScreen()));

    private void ConfirmUnsaved(bool isUnsaved, Action action) {
        if (isUnsaved) {
            OpenWindow(new UnsavedWindow(action));
        } else {
            action();
        }
    }

    /// <summary> Enters the map with the last character. The server only allows it for admins </summary>
    private void TestMap() {
        if (_editor.Map == null) {
            return;
        }

        if (!GlobalData.Contains<LoginData>() || !GlobalData.TryGet<CharacterListData>(out var list)) {
            _editor.Notify("Log in before testing maps");
            return;
        }

        if (!AccountData.HasAdminRank) {
            _editor.Notify("Only admins can test maps");
            return;
        }

        var character = list.Characters.OrderByDescending(saved => saved.Id == Settings.LastCharacterId).ThenByDescending(saved => saved.Experience).FirstOrDefault();
        if (character == null) {
            _editor.Notify("Create a character before testing maps");
            return;
        }

        if (Math.Max(_editor.Map.Width, _editor.Map.Height) > short.MaxValue) { // the server sends the positions of tiles as shorts
            _editor.Notify("The map is too big to test it");
            return;
        }

        byte[] json;
        try {
            json = MapFile.WriteJson(_editor.Map.Tiles);
        } catch (InvalidDataException e) {
            _editor.Notify(e.Message);
            return;
        }

        if (json.Length > MaxTestMapSize) {
            _editor.Notify("The map is too big to test it");
            return;
        }

        StopRendering();
        GlobalData.SelectedCharacterId = character.Id;
        ScreenManager.FadeTo(new GameScreen(Encoding.UTF8.GetString(json), _screen));
    }

    #endregion

    #region Events

    private void OnMapChanged() {
        _renderer?.SetMap(_editor.Map);
        _maps.Refresh();
    }

    private void OnToolChanged() {
        _toolbar.Refresh();
        _brush.Refresh();
    }

    private void OnKeyDown(KeyboardEvent args) {
        if (_renderer == null || !Visible) { // leaving, or on another tab
            return;
        }

        if (_window != null) {
            _window.OnKey(args.Key);
        } else {
            _input.OnKeyDown(Stage, args);
        }
    }

    #endregion

    public void Update(GameTime gameTime) {
        if (_renderer == null) {
            return;
        }

        _editor.Update(gameTime.TotalMs);
        _input.Update(Stage);
        _viewport.Update();

        _maps.Update();
        _mapInfo.Update(_editor.Map);
        _settings.Update();
        _elements.Update();
        _filter.Update();
        _brush.Update();
        _tileInfo.Update(_editor.Map, _editor.HoveredTile);
        _selectionInfo.Update(_editor.Map?.Selection);
        _debug.Update(gameTime, _renderer);
        _notification.Update(gameTime.ElapsedMs);
        PlaceMovingPanels();
    }

    public void Draw(GameTime gameTime) => _renderer?.Draw(gameTime, _viewport.Camera);
}
