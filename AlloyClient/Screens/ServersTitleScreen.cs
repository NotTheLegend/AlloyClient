using AlloyClient.AppEngine;
using AlloyClient.Utils;
using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Screens.Components;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Dialogs;
using AlloyClient.Ui.Components.Scrollbars;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using Alloy.UiLib.Utils;

namespace AlloyClient.Screens;

public class ServersTitleScreen : TitleScreenBase {

    private const int LineY = 100;
    private const int LineHeight = 3;
    private const int ContentY = LineY + LineHeight;
    private const int ContentHeight = Settings.DefaultScreenHeight - ContentY - 95;
    private const int Gap = 5;
    private const int GridWidth = ServerRect.RectWidth * 2 + Gap;
    private const double RefreshCooldown = 10000;

    private readonly Container _container;
    private readonly Container _servers;
    private ServerRect _selected;
    private readonly Container _content;
    private VerticalScrollBar _scrollBar;
    private readonly IconButton _refreshButton;
    private readonly Timer _refreshTimer = new(RefreshCooldown, 1); 

    public ServersTitleScreen() {
        _container = new Container();
        AddChild(_container);

        var title = new SimpleText(new TextConfig {
            Text = "Select Server",
            FontSize = 24,
            FontType = FontType.Bold,
            Color = Color.RGB(0xB3B3B3),
            GlowStyle = new GlowStyle(Color.Black, 3),
            Anchor = UiAnchor.BottomLeft,
            X = 15,
            Y = LineY - 8,
        });
        _container.AddChild(title);

        var lineDivider = new ColorRect(new ColorRectConfig {
            Y = LineY,
            Width = Settings.DefaultScreenWidth,
            Height = LineHeight,
            Color = Color.RGB(0x545454),
        });
        _container.AddChild(lineDivider);

        _refreshButton = new IconButton(new IconButtonConfig {
            Texture = TextureHelper.FromGameAtlas("lofiInterfaceBig", 44, false),
            X = Settings.DefaultScreenWidth - 15,
            Y = LineY - 6,
            Width = 32,
            Height = 32,
            Anchor = UiAnchor.BottomRight,
            OnClick = Refresh,
        });
        _container.AddChild(_refreshButton);
        _refreshTimer.AddEventListener(TimerEvent.TimerComplete, () => SetRefreshEnabled(true));

        _content = new Container(new ContainerConfig { Y = ContentY });
        _content.Scissor = new ScissorRect(0, 0, Settings.DefaultScreenWidth, ContentHeight);
        _container.AddChild(_content);

        _servers = new Container(new ContainerConfig { X = (Settings.DefaultScreenWidth - GridWidth) / 2 });
        _content.AddChild(_servers);

        LoadServers();

        var doneButton = new MenuBarButton("done", 55, () => {
            ScreenManager.FadeToScreen(new TitleScreen(), Easing.SineInOut, 1000);
        });
        doneButton.Anchor = UiAnchor.Middle;
        doneButton.X = Settings.DefaultScreenWidth / 2;
        doneButton.Y = Settings.DefaultScreenHeight - 50;
        _container.AddChild(doneButton);
    }
    
    private void LoadServers() {
        _servers.RemoveChildren();
        _servers.Y = 10;
        _selected = null;
        if (_scrollBar != null) {
            _content.RemoveChild(_scrollBar);
            _scrollBar = null;
        }

        var selected = AddRect(new ServerRect(), GridWidth / 2 - ServerRect.RectWidth / 2, 0); // best server, unless the saved one is listed
        var i = 2;
        foreach (var server in ServerListData.GetAvailable()) {
            var rect = AddRect(new ServerRect(server), i % 2 * (ServerRect.RectWidth + Gap), i / 2 * (ServerRect.RectHeight + Gap));
            if (server.Port == Settings.SelectedGameServerPort) {
                selected = rect;
            }

            i++;
        }

        Select(selected);

        var contentHeight = (i + 1) / 2 * (ServerRect.RectHeight + Gap) + 10;
        if (contentHeight > ContentHeight) {
            _scrollBar = new VerticalScrollBar(new VerticalScrollBarConfig {
                X = Settings.DefaultScreenWidth - 10,
                Width = 10,
                Height = ContentHeight,
                TotalContentHeight = contentHeight,
                VisibleContentHeight = ContentHeight,
                OnValueChanged = value => _servers.Y = 10 - value,
            });
            _content.AddChild(_scrollBar);
        }
    }
    
    private void Refresh() {
        SetRefreshEnabled(false);
        _refreshTimer.Reset();
        _refreshTimer.Start();
        AddEventListener(AppRequests.GetCharList(), response => {
            if (response.Success) {
                LoadServers();
                return;
            }

            GlobalData.Remove<AppRequestFailedFlag>();
            DialogManager.Enqueue(new Dialog("Refresh Error", response.Message, new DialogOption("Ok")));
        });
    }

    private void SetRefreshEnabled(bool enabled) { // TODO: give IconButton the same hover/enable/disable color stuff as TextButton
        _refreshButton.MouseEnabled = enabled;
        _refreshButton.Alpha = enabled ? 1f : 0.5f;
    }

    private ServerRect AddRect(ServerRect rect, int x, int y) {
        rect.X = x;
        rect.Y = y;
        rect.AddEventListener(MouseEvent.LeftClick, () => {
            Select(rect);
            Settings.SelectedGameServerPort.Set(rect.Port);
        });
        return _servers.AddChild(rect);
    }
    
    private void Select(ServerRect rect) {
        if (rect == _selected) {
            return;
        }

        _selected?.SetSelected(false);
        _selected = rect;
        rect.SetSelected(true);
    }

    protected override void OnResize(ResizeEvent args) {
        var scale = Stage.ScreenScale;
        _container.Scale = scale;
        _container.X = (int)((args.Width - Settings.DefaultScreenWidth * scale.X) / 2);
        _container.Y = (int)((args.Height - Settings.DefaultScreenHeight * scale.Y) / 2);
        base.OnResize(args);
    }
}
