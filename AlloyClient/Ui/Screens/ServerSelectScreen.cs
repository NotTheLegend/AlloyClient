using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.AppEngine;
using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Dialogs;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Ui.Components.Graphics;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Screens;

public class ServerSelectScreen : ScreenBase {

    private const int LineY = 100;
    private const int LineHeight = 3;
    private const int ContentY = LineY + LineHeight;
    private const int FooterHeight = 95;
    private const int Gap = 5;
    private const int GridWidth = ServerRect.RectWidth * 2 + Gap;
    private const double RefreshCooldown = 10000;

    private readonly ScrollableContainerV _servers;
    private ServerRect _selected;
    private readonly ColorRect _divider;
    private readonly SimpleText _title;
    private readonly IconButton _refreshButton;
    private readonly Timer _refreshTimer = new(RefreshCooldown, 1);
    private readonly MenuBarButton _doneButton;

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

        _doneButton = new MenuBarButton("done", 55, OnCancel);
        _doneButton.Anchor = UiAnchor.Middle;
        _doneButton.X = Settings.DefaultScreenWidth / 2;
        _doneButton.Y = Settings.DefaultScreenHeight - MenuBar.CenterY;
        AddChild(_doneButton);

        _servers = new ScrollableContainerV(new ScrollableContainerConfig {
            Y = ContentY,
            Width = Settings.DefaultScreenWidth,
            Height = Settings.DefaultScreenHeight - ContentY - FooterHeight,
            Padding = 10,
        });
        AddChild(_servers);

        LoadServers();
    }

    public override DisplayObject MainTarget => _doneButton;

    public override void OnCancel() => ScreenManager.FadeToScreen(new TitleScreen(), Easing.SineInOut, 1000);

    private void LoadServers() {
        _servers.Content.RemoveChildren();
        _selected = null;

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
        _servers.SetPosition(0);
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
        return _servers.Content.AddChild(rect);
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
        _doneButton.Y = Stage.StageHeight - (int)(MenuBar.CenterY * scale.Y);

        _servers.Scale = scale;
        _servers.Y = _divider.Y + _divider.Height;
        _servers.Resize((int)(args.Width / scale.X), (int)(args.Height / scale.Y) - ContentY - FooterHeight);
        _servers.Content.X = (_servers.ViewWidth - GridWidth) / 2;

        base.OnResize(args);
    }

    private class ServerRect : Sprite {

        public const int RectWidth = 512;
        public const int RectHeight = 69;
        private const int FontSize = 24;
        private const int OutlineSize = 3;

        private const uint BackgroundColor = 0x5C5C5C;
        private const uint BackgroundHoverColor = 0x6B6B6B;
        private const uint SelectedColor = 0xFFFF8F;
        private const uint AvailableColor = 0x00FF00;
        private const uint CrowdedColor = 0xFC8642;
        private const uint FullColor = 0xFF0000;

        public readonly ushort Port; // 0 = best server

        private bool _selected;
        private bool _over;

        public ServerRect() : this("Best Server", 0) {
        }

        public ServerRect(ServerItem server) : this(server.Name, (ushort)server.Port) {
            var status = new SimpleText(new TextConfig {
                Text = $"{server.Players}/{server.MaxPlayers}",
                FontSize = FontSize,
                FontType = FontType.Bold,
                GlowStyle = new GlowStyle(Color.Black, 3),
                Color = Color.RGB(server.IsFull ? FullColor : server.IsCrowded ? CrowdedColor : AvailableColor),
                Anchor = UiAnchor.Middle,
                X = RectWidth * 3 / 4,
                Y = RectHeight / 2,
            });
            AddChild(status);
        }

        private ServerRect(string name, ushort port) {
            Port = port;

            Draw();

            var nameText = new SimpleText(new TextConfig {
                Text = name,
                FontSize = FontSize,
                FontType = FontType.Bold,
                GlowStyle = new GlowStyle(Color.Black, 3),
                Color = Color.RGB(0xFFFFFF),
                Anchor = UiAnchor.MiddleLeft,
                X = 24,
                Y = RectHeight / 2,
            });
            AddChild(nameText);

            MouseEnabled = true;
            MouseChildren = false;
            TabEnabled = true;
            AddEventListener(MouseEvent.MouseOver, () => {
                _over = true;
                Draw();
            });
            AddEventListener(MouseEvent.MouseOut, () => {
                _over = false;
                Draw();
            });
        }

        public void SetSelected(bool selected) {
            _selected = selected;
            Draw();
        }

        private void Draw() {
            var fill = _over ? BackgroundHoverColor : BackgroundColor;
            var g = Graphics;
            g.Clear();
            g.SetOutline(OutlineSize, _selected ? SelectedColor : fill);
            g.BeginFill(fill);
            g.DrawRect(0, 0, RectWidth, RectHeight);
            g.EndFill();
        }
    }
}
