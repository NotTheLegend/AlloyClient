using System.Collections.Generic;
using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Ui.Components;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Ui.Components.Graphics;
using AlloyClient.Ui.Options.OptionTypes;
using OpenTK.Platform;

namespace AlloyClient.Ui.Options;

/// <summary> Everything in the options, for the overlay in the game and the screen in the menus </summary>
public sealed class OptionsPanel : UiContainer {

    public static readonly EventType<Event> CloseEvent = "optionsClose";

    private const int ContentWidth = 1067;
    private const int LineY = 100;
    private const int LineSize = 2;
    private const int ListY = LineY + LineSize;
    private const int FooterHeight = 95;
    private const int TabX = 19;
    private const int TabGap = 66;
    private const int LeftX = 27;
    private const int RightX = 553;
    private const int RowHeight = 54;
    private const int Columns = 2;
    private const int ButtonSize = 35;

    private readonly ColorRect _line = new(new ColorRectConfig { Y = LineY, Height = LineSize, Color = Color.RGB(0x5E5E5E) });
    private readonly Container _content = new();
    private readonly Container _buttons = new();
    private readonly TextButton[] _tabs = new TextButton[OptionTabs.All.Length];
    private readonly ScrollableContainerV _list;
    private Option[] _options = [];
    private int _openTab;

    public OptionsPanel(string closeText) {
        AddChild(_line);
        AddChild(_content);
        _content.AddChild(new SimpleText(new TextConfig { Text = "Options", X = ContentWidth / 2, Y = 40, FontSize = 48, FontType = FontType.Bold, GlowStyle = new GlowStyle(Color.Black, 3), Anchor = UiAnchor.Middle }));
        for (var i = 0; i < _tabs.Length; i++) {
            var index = i;
            var x = i == 0 ? TabX : _tabs[i - 1].X + _tabs[i - 1].Width + TabGap;
            _tabs[i] = _content.AddChild(new TextButton(new TextButtonConfig {
                Text = OptionTabs.All[i].Name, X = x, Y = LineY - 29, FontSize = 21, ActiveColor = 0xB3B3B3, HoverColor = 0xFFFFFF, InactiveColor = 0xFFC800, GlowStyle = new GlowStyle(Color.Black, 3), OnClicked = () => OpenTab(index)
            }));
        }

        _list = _content.AddChild(new ScrollableContainerV(new ScrollableContainerConfig { Y = ListY, Width = ContentWidth, Padding = 22 }));

        AddChild(_buttons);
        AddButton(closeText, 55, ContentWidth / 2, UiAnchor.Middle, Close);
        AddButton("reset to defaults", ButtonSize, LeftX, UiAnchor.MiddleLeft, ResetTab);

        OpenTab(0);
    }

    public void AddHomeButton(Action onClicked) => AddButton("back to home", ButtonSize, ContentWidth - LeftX, UiAnchor.MiddleRight, onClicked);

    private void AddButton(string text, int fontSize, int x, UiAnchor anchor, Action onClicked) {
        var button = _buttons.AddChild(new MenuBarButton(text, fontSize, onClicked));
        button.X = x;
        button.Y = -MenuBar.CenterY;
        button.Anchor = anchor;
    }

    // The open one can't be clicked
    private void OpenTab(int index) {
        _openTab = index;
        for (var i = 0; i < _tabs.Length; i++) {
            _tabs[i].SetState(i != index);
        }

        var rows = OptionTabs.All[index].Create().SelectMany(row => row.Chunk(Columns)).ToArray(); // what doesn't fit in a row goes below it
        _options = rows.SelectMany(row => row).ToArray();

        _list.Content.RemoveChildren();
        for (var y = 0; y < rows.Length; y++) {
            for (var x = 0; x < rows[y].Length; x++) {
                var option = _list.Content.AddChild(rows[y][x]);
                option.X = x == 0 ? LeftX : RightX;
                option.Y = y * RowHeight;
                option.AddEventListener(Event.Changed, Refresh);
            }
        }

        Refresh();
        _list.SetPosition(0);
    }

    private void Refresh() {
        foreach (var option in _options) {
            option.Refresh();
        }
    }

    private void ResetTab() {
        foreach (var option in _options) {
            option.Reset();
        }

        Refresh();
    }

    public void Close() {
        RemoveListeners();
        Settings.SaveSettings();
        DispatchEvent(new Event(CloseEvent));
    }

    protected override void OnAddedToStage() {
        Stage.AddEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        Stage.AddEventListener(ControllerEvent.ButtonDown, OnControllerDown);
        Stage.AddEventListener(ControllerEvent.DeviceChanged, OnControllerChange);
    }

    protected override void OnRemovedFromStage() => RemoveListeners();

    private void RemoveListeners() {
        Stage.RemoveEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        Stage.RemoveEventListener(ControllerEvent.ButtonDown, OnControllerDown);
        Stage.RemoveEventListener(ControllerEvent.DeviceChanged, OnControllerChange);
    }

    private void OnControllerChange() => OpenTab(_openTab);

    private void OnControllerDown(ControllerEvent args) {
        if (args.Button == ControllerButton.Start) {
            args.StopImmediatePropagation(); // the same button opens the menu
            Close();
        }
    }

    private void OnKeyDown(KeyboardEvent args) {
        var closesList = args.Code == Scancode.Escape && DropDownList.IsOpen;
        if (KeyOption.IsListening || closesList || (args.Code != Scancode.Escape && !Settings.Options.Equals(args.Code))) {
            return;
        }

        args.StopImmediatePropagation(); // the same key opens the menu
        Close();
    }

    protected override void OnResize(ResizeEvent args) {
        var scale = Stage.ScreenScale;
        var x = (args.Width - (int)(ContentWidth * scale.X)) / 2;

        _line.Resize(args.Width, (int)(LineSize * scale.Y));
        _line.Y = (int)(LineY * scale.Y);

        _content.Scale = scale;
        _content.X = x;
        _list.Resize(ContentWidth, (int)(args.Height / scale.Y) - ListY - FooterHeight);

        _buttons.Scale = scale;
        _buttons.X = x;
        _buttons.Y = args.Height;
    }
}
