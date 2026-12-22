using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using Alloy.UiLib.Utils;
using AlloyClient.AppEngine;
using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Screens;
using AlloyClient.Screens.Components;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Dialogs;
using AlloyClient.Ui.Components.Scrollbars;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Screens;

public class ServerSelectScreen : ScreenBase {

    private const int LineY = 100;
    private const int LineHeight = 3;
    private const int ContentY = LineY + LineHeight;
    private const int ContentHeight = Settings.DefaultScreenHeight - ContentY - 95;
    private const int ContentPadding = 10; // above and below the list
    private const int Gap = 5;
    private const int GridWidth = ServerRect.RectWidth * 2 + Gap;
    private const double RefreshCooldown = 10000;

    private readonly Container _container;
    private readonly Container _servers;
    private ServerRect _selected;
    private readonly Container _content;
    
    
    



    private readonly ColorRect _divider;
    private readonly SimpleText _title;
    private readonly IconButton _refreshButton;
    private readonly Timer _refreshTimer = new(RefreshCooldown, 1);
    private readonly MenuBarButton _doneButton;
    private readonly VerticalScrollbar _scrollBar;

    public ServerSelectScreen() {
        _divider = new ColorRect(new ColorRectConfig {
            Y = LineY,
            Width = Settings.DefaultScreenWidth,
            Height = LineHeight,
            Color = Color.RGB(0x545454),
        });
        AddChild(_divider);
        
        _title = new SimpleText(new TextConfig {
            Text = "Select Server",
            FontSize = 24,
            FontType = FontType.Bold,
            Color = Color.RGB(0xB3B3B3),
            GlowStyle = new GlowStyle(Color.Black, 3),
            Anchor = UiAnchor.BottomLeft,
            X = 15,
            Y = LineY - 8,
        });
        AddChild(_title);
        
        _refreshButton = new IconButton(new IconButtonConfig {
            Texture = TextureHelper.FromGameAtlas("lofiInterfaceBig", 44, false),
            X = Settings.DefaultScreenWidth - 15,
            Y = LineY - 6,
            Width = 32,
            Height = 32,
            Anchor = UiAnchor.BottomRight,
            OnClick = Refresh,
        });
        AddChild(_refreshButton);
        _refreshTimer.AddEventListener(TimerEvent.TimerComplete, () => SetRefreshEnabled(true));
        
        _doneButton = new MenuBarButton("done", 55, () => {
            ScreenManager.FadeToScreen(new TitleScreen(), Easing.SineInOut, 1000);
        });
        _doneButton.Anchor = UiAnchor.Middle;
        _doneButton.X = Settings.DefaultScreenWidth / 2;
        _doneButton.Y = Settings.DefaultScreenHeight - 50;
        AddChild(_doneButton);
        
        _scrollBar = new VerticalScrollbar(10, ContentHeight);
        _scrollBar.Anchor = UiAnchor.TopRight;
        _scrollBar.X = Settings.DefaultScreenWidth - 4;
        _scrollBar.Y = LineY + 2;
        _scrollBar.AddEventListener(Event.Changed, OnScrollChange);
        
        
        
        
        
        _container = new Container();
        AddChild(_container);
        
        _content = new Container(new ContainerConfig { Y = ContentY });
        _content.Scissor = new ScissorRect(0, 0, Settings.DefaultScreenWidth, ContentHeight);
        _container.AddChild(_content);

        _servers = new Container(new ContainerConfig { X = (Settings.DefaultScreenWidth - GridWidth) / 2 });
        _content.AddChild(_servers);

        LoadServers();
    }
    
    private void LoadServers() {
        _servers.RemoveChildren();
        _servers.Y = ContentPadding;
        _selected = null;
        RemoveChild(_scrollBar);

        var selected = AddRect(new ServerRect(), GridWidth / 2 - ServerRect.RectWidth / 2, 0); // best server, unless the saved one is listed
        var i = 2;

        var server = ServerListData.GetAvailable()[0];
        // fudged list
        for (var j = 0; j < 40; j++) {
            var rect = AddRect(new ServerRect(server), i % 2 * (ServerRect.RectWidth + Gap), i / 2 * (ServerRect.RectHeight + Gap));
            if (server.Port == Settings.SelectedGameServerPort) {
                selected = rect;
            }

            i++;
        }
        
        
        // og loop
        /*foreach (var server in ServerListData.GetAvailable()) {
            var rect = AddRect(new ServerRect(server), i % 2 * (ServerRect.RectWidth + Gap), i / 2 * (ServerRect.RectHeight + Gap));
            if (server.Port == Settings.SelectedGameServerPort) {
                selected = rect;
            }

            i++;
        }*/

        Select(selected);
        
        var contentHeight = _servers.Height + ContentPadding * 2;
        if (contentHeight > ContentHeight) {
            _scrollBar.SetIndicatorSize(ContentHeight, contentHeight);
            AddChild(_scrollBar);
        }
    }

    private void OnScrollChange() {
        _servers.Y = (int)(ContentPadding - (_servers.Height + ContentPadding * 2 - ContentHeight) * _scrollBar.Position);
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

    private void SetRefreshEnabled(bool enabled) {
        _refreshButton.SetState(enabled);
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
        
        _divider.Resize(args.Width, (int)(LineHeight * scale.Y));
        _divider.Y = (int)(LineY * scale.Y);

        _title.Scale = scale;
        _title.X = (int)(15 * scale.X);
        _title.Y = _divider.Y - (int)(8 * scale.Y);
        
        _refreshButton.Scale = scale;
        _refreshButton.X = Stage.StageWidth - (int)(15 * scale.X);
        _refreshButton.Y = _divider.Y - (int)(6 * scale.Y);

        _doneButton.Scale = scale;
        _doneButton.X = Stage.StageWidth / 2;
        _doneButton.Y = Stage.StageHeight - (int)(50 * scale.Y);

        _content.Scale = scale;
        _content.Y = (int)(ContentY * scale.Y);

        _scrollBar.Scale = scale;
        _scrollBar.X = Stage.StageWidth - (int)(4 * scale.X);
        _scrollBar.Y = _divider.Y + _divider.Height + (int)(2 * scale.Y);
        
        
        
        
        //_container.Scale = scale;
        //_container.X = (int)((args.Width - Settings.DefaultScreenWidth * scale.X) / 2);
        //_container.Y = (int)((args.Height - Settings.DefaultScreenHeight * scale.Y) / 2);
        base.OnResize(args);
    }
}
