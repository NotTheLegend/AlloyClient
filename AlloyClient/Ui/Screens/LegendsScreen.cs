using System.Collections.Generic;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.AppEngine;
using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Ui.Components.Graphics;
using AlloyClient.Ui.Screens.Components;

namespace AlloyClient.Ui.Screens;

public class LegendsScreen : ScreenBase {

    private const int ContentWidth = 1067;
    private const int LineY = 100;
    private const int LineSize = 3;
    private const int ContentY = LineY + LineSize;
    private const int FooterHeight = 95;
    private const int ListX = 13;
    private const int ScrollbarSpace = 22;
    private const int TabX = 27;
    private const int TabWidth = 120;
    private const uint TitleColor = 0xB3B3B3;

    private static readonly string[] TabNames = ["Week", "Month", "All Time"];

    private static LegendsTimespan _timespan; // stays when you come back

    private readonly ColorRect _line = new(new ColorRectConfig { Y = LineY, Height = LineSize, Color = Color.RGB(0x545454) });
    private readonly SimpleText _title;
    private readonly SimpleText _message;
    private readonly Container _content = new();
    private readonly TextButton[] _tabs = new TextButton[TabNames.Length];
    private readonly ScrollableContainerV _list;
    private readonly MenuBarButton _doneButton;
    private readonly Func<Screen> _createNext;
    private readonly Dictionary<LegendsTimespan, LegendsData> _legends = [];

    public LegendsScreen() : this(() => new TitleScreen()) { }

    public LegendsScreen(Func<Screen> createNext) {
        _createNext = createNext;
        AddChild(_line);
        _title = AddText("Legends", 43);
        _message = AddText("", 29);

        AddChild(_content);
        for (var i = 0; i < _tabs.Length; i++) {
            var timespan = (LegendsTimespan)i;
            _tabs[i] = _content.AddChild(new TextButton(new TextButtonConfig {
                Text = TabNames[i], X = TabX + i * TabWidth, Y = LineY - 30, FontSize = 27, ActiveColor = TitleColor, HoverColor = 0xFCCB19, InactiveColor = 0xFFFFFF, GlowStyle = new GlowStyle(Color.Black, 3), OnClicked = () => OpenTab(timespan)
            }));
        }

        _list = _content.AddChild(new ScrollableContainerV(new ScrollableContainerConfig { X = ListX, Y = ContentY, Width = LegendRow.RowWidth + ScrollbarSpace, Padding = 8 }));

        _doneButton = AddChild(new MenuBarButton("done", 55, OnCancel));
        _doneButton.Anchor = UiAnchor.Middle;

        OpenTab(_timespan);
    }

    public override DisplayObject MainTarget => _doneButton;

    public override void OnCancel() => ScreenManager.FadeTo(_createNext());

    private SimpleText AddText(string text, int fontSize) => AddChild(new SimpleText(new TextConfig {
        Text = text, FontSize = fontSize, FontType = FontType.Bold, Color = Color.RGB(TitleColor), GlowStyle = new GlowStyle(Color.Black, 3), Anchor = UiAnchor.Middle
    }));

    // The open one can't be clicked
    private void OpenTab(LegendsTimespan timespan) {
        _timespan = timespan;
        for (var i = 0; i < _tabs.Length; i++) {
            _tabs[i].SetState(i != (int)timespan);
        }

        if (_legends.TryGetValue(timespan, out var legends)) {
            ShowLegends(legends);
            return;
        }

        _list.Content.RemoveChildren();
        _message.SetText("Loading...");
        AddEventListener(AppRequests.GetLegends(timespan), response => {
            GlobalData.Remove<AppRequestFailedFlag>();
            if (response.Error == "") {
                _legends[timespan] = response;
            }

            if (timespan == _timespan) {
                ShowLegends(response);
            }
        });
    }

    private void ShowLegends(LegendsData legends) {
        _message.SetText(legends.Error != "" ? legends.Error : legends.Legends.Length == 0 ? "No legends yet" : "");

        _list.Content.RemoveChildren();
        for (var i = 0; i < legends.Legends.Length; i++) {
            var legend = legends.Legends[i];
            var row = _list.Content.AddChild(new LegendRow(legend, i + 1));
            row.Y = i * LegendRow.RowHeight;
            row.AddEventListener(MouseEvent.LeftClick, () => ScreenManager.FadeTo(new FameScreen(legend.AccountId, legend.CharId, this)));
        }

        _list.SetPosition(0);
    }

    protected override void OnResize(ResizeEvent args) {
        var scale = Stage.ScreenScale;

        _line.Resize(args.Width, (int)(LineSize * scale.Y));
        _line.Y = (int)(LineY * scale.Y);

        _title.Scale = scale;
        _title.X = args.Width / 2;
        _title.Y = (int)(48 * scale.Y);

        _message.Scale = scale;
        _message.X = args.Width / 2;
        _message.Y = args.Height / 2;

        _content.Scale = scale;
        _content.X = (args.Width - (int)(ContentWidth * scale.X)) / 2;
        _list.Resize(_list.ViewWidth, (int)(args.Height / scale.Y) - ContentY - FooterHeight);

        _doneButton.Scale = scale;
        _doneButton.X = args.Width / 2;
        _doneButton.Y = args.Height - (int)(MenuBar.CenterY * scale.Y);

        base.OnResize(args);
    }
}
