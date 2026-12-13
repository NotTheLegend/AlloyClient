using System.Linq;
using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Screens.Components;
using AlloyClient.Ui.Components.Buttons;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using Alloy.UiLib.Utils;

namespace AlloyClient.Screens;

public class ServersTitleScreen : TitleScreenBase {

    #region Config

    /// <summary>
    /// Don't think it's of any use for now because CharacterList should already be loaded
    /// by the previous (title) screen but added it in case we need it for some reason
    /// </summary>
    private const bool RequestNewCharList = false;

    #endregion
    
    private readonly Container _container;
    private readonly Container _centerContainer;
    private readonly Container _mainBar;
    private readonly ColorRect _lineDivider;
    private readonly Container _selectedServerContainer;
    private readonly Container _serverListContainer;
    
    private ServerRect _selectedServerRect;

    public ServersTitleScreen() {
        _container = new Container();
        AddChild(_container);

        _centerContainer = new Container();
        _container.AddChild(_centerContainer);

        #region Title

        var serverTitle = new SimpleText(new TextConfig() {
            Text = "Server Selection",
            FontSize = 32,
            FontType = FontType.Bold,
            X = Settings.DefaultScreenWidth / 2,
            Y = 50,
            Anchor = UiAnchor.Middle,
        });
        _centerContainer.AddChild(serverTitle);

        _lineDivider = new ColorRect(new ColorRectConfig {
            Y = 100,
            Width = Settings.DefaultScreenWidth,
            Height = 5,
            Color = Color.RGB(0x404040),
        });
        _container.AddChild(_lineDivider);
        
        #endregion

        #region Selected Server
        
        var selectedServerText = new SimpleText(new TextConfig() {
            Anchor = UiAnchor.TopMiddle,
            Y = _lineDivider.Y + _lineDivider.Height + 10,
            X = Settings.DefaultScreenWidth / 2,
            Text = "Selected Server:",
            FontSize = 22,
        });
        _centerContainer.AddChild(selectedServerText);

        _selectedServerContainer = new Container(new ContainerConfig() {
            Anchor = UiAnchor.TopMiddle,
            X = Settings.DefaultScreenWidth / 2,
            Y = selectedServerText.Y + selectedServerText.Height,
        });
        _centerContainer.AddChild(_selectedServerContainer);
        
        #endregion

        #region Server List
        
        _serverListContainer = new Container(new ContainerConfig() {
            Anchor = UiAnchor.TopMiddle,
            X = Settings.DefaultScreenWidth / 2,
            Y = _selectedServerContainer.Y + _selectedServerContainer.Height,
        });
        _serverListContainer.Scissor = new ScissorRect(0, 0, Settings.DefaultScreenWidth / 2 + 20, Settings.DefaultScreenHeight 
                                                                                                   - 100 // Title
                                                                                                   - _lineDivider.Height
                                                                                                   - 22 // Selected Server Text
                                                                                                   - _selectedServerContainer.Height 
                                                                                                   - 100 // Bottom Menu Bar
            );
        _centerContainer.AddChild(_serverListContainer);

        #endregion

        #region Menu Bar

        _mainBar = new Container();
        _container.AddChild(_mainBar);

        var backButton = new MenuBarButton("back", TitleScreen.FontSize, () => {
            ScreenManager.FadeToScreen(new TitleScreen(), Easing.SineInOut, 1000);
        });
        backButton.Anchor = UiAnchor.Middle;
        backButton.X = Settings.DefaultScreenWidth / 2;
        backButton.Y = Settings.DefaultScreenHeight - 50;
        _mainBar.AddChild(backButton);

        #endregion

        BuildServerListUI(GlobalData.Get<ServerListData>());
    }

    protected override void OnResize(ResizeEvent args) {
        var screenWidth = (int) (args.Width / Stage.ScreenScale.X);
        var screenHeight = (int) (args.Height / Stage.ScreenScale.Y);

        _container.Scale = Stage.ScreenScale;
        _centerContainer.X = (screenWidth - Settings.DefaultScreenWidth) / 2;
        _mainBar.X = (screenWidth - Settings.DefaultScreenWidth) / 2;
        _mainBar.Y = screenHeight - Settings.DefaultScreenHeight;
        _lineDivider.Resize(screenWidth, _lineDivider.Height);

        base.OnResize(args);
    }

    private void BuildServerListUI(ServerListData data) {
        var selectedServer = data.ServerList.FirstOrDefault(s => s.Port == Settings.SelectedGameServerPort);
        SelectServer(selectedServer ?? data.ServerList[0]);

        int leftX = _serverListContainer.Width / 4;
        int rightX = _serverListContainer.Width * 3 / 4;
        int startY = 10;

        int i = 0;
        foreach (var server in data.ServerList) {
            var serverRect = new ServerRect(server);
            
            serverRect.X = i % 2 == 0 ? leftX : rightX;
            serverRect.Y = startY + (serverRect.Height + 10) * (i / 2);
            _serverListContainer.AddChild(serverRect);

            serverRect.Clicked += () => {
                SelectServer(server);
            };

            i++;
        }
    }
    
    private void SelectServer(ServerItem server) {
        // All GameServers would be hosted on the same IP because there's no
        // address property on ServerListItem(?) so only Port matters
        Settings.SelectedGameServerPort.Set((ushort)server.Port);

        if (_selectedServerRect is not null) {
            _selectedServerRect.SetServer(server);
            return;
        }
        
        var selectedRect = new ServerRect(server);
        selectedRect.Anchor = UiAnchor.Middle;
        selectedRect.X = _selectedServerContainer.Width / 2;
        selectedRect.Y = _selectedServerContainer.Height / 2;
        _selectedServerContainer.AddChild(selectedRect);
        
        _selectedServerRect = selectedRect;
    }
}