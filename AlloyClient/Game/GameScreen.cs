using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Game.Components;
using AlloyClient.Networking;
using Alloy.Engine;
using Alloy.UiLib.Core;
using Alloy.UiLib.Signals;
using AlloyClient.Game.Components.Hud;
using AlloyClient.Game.Components.Hud.Chat;
using AlloyClient.Rendering;
using AlloyClient.Ui.Character;
using AlloyClient.Ui.Chat;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Ui.Screens;

namespace AlloyClient.Game;

public sealed class GameScreen : Screen {

    public const double FixedUpdateStep = 1000d / 60;

    public static GameScreen GameSprite;

    public static readonly SingleSignal<int, int> PlayerDied = new(); // account id, character id
    
    private readonly UserInput _userInput;
    private readonly ChatLayer _chatLayer;
    private readonly NotificationLayer _notificationLayer;
    private readonly HudView _hud;
    private readonly ChatBox _chat;
    private readonly DebugStats _debugStats;

    private double _fixedUpdateElapsed;
    private Camera _camera;
    private bool _isLeaving;
    private Screen _deathScreen;

    public GameScreen() {
        Map.Reset(); // the last player is still there after dying, but this screen has nothing to show it with yet
        Client.Connect(Settings.GameServerAddress, ServerListData.GetSelectedPort());
        
        AddChild(_userInput = new UserInput()); // add map as param
        AddChild(_chatLayer = new ChatLayer());
        AddChild(_notificationLayer = new NotificationLayer());
        AddChild(_hud = new HudView());
        AddChild(_chat= new ChatBox());
        AddChild(_debugStats = new DebugStats());
        
        GameSprite = this; // TODO: remove this ;-;
    }

    protected override void OnAddedToStage() => PlayerDied.Set(OnPlayerDied);

    protected override void OnRemovedFromStage() => PlayerDied.Remove();

    private void OnPlayerDied(int accountId, int charId) {
        if (_deathScreen != null) {
            return;
        }

        _deathScreen = new FameScreen(accountId, charId);
        Audio.PlayEffect(Map.LocalPlayer?.Properties.DeathSound);
    }

    public void CreatePlayerDependentAssets() => _hud.CreatePlayerDependentAssets(); // TODO: remove this ;-;

    public override void Update(GameTime gameTime) {
        if (_isLeaving) { // already fading out
            return;
        }

        var isDisconnected = Client.IsDisconnected; // checked first, so the packets before it still get handled
        Client.HandleIncomingPackets();

        if (isDisconnected || _deathScreen != null) {
            Leave();
            return;
        }

        if (Map.LocalPlayer is not null) {
            UpdateGame(gameTime);
        }

        Client.SendPendingPackets();
    }

    private void Leave() {
        _isLeaving = true;
        Client.Disconnect();
        Map.Reset();
        OverlayManager.Clear();
        ScreenManager.FadeTo(_deathScreen ?? new CharacterListScreen());
    }

    private void UpdateGame(GameTime gameTime) {
        var player = Map.LocalPlayer; // player needs ticked before camera update
        player.Update(gameTime.TotalMs, gameTime.ElapsedMs);
        
        var shake = Camera.GetShake();
        _camera = Camera.Update(player.Position + shake, new Vector3i(Stage.StageWidth, Stage.StageHeight, _hud.ScaledHudWidth), Settings.CameraAngle, Settings.CameraZoom, player.Rotate == 0);
        player.LocalPositionOffset = _camera.Position - shake - player.Position;
        
        _userInput.Update(gameTime, _camera);
        _chatLayer.Update(gameTime, _camera);
        _notificationLayer.Update(gameTime, _camera);
        _hud.Update();
        _debugStats.Update(gameTime);

        _fixedUpdateElapsed += gameTime.ElapsedMs;

        while (_fixedUpdateElapsed > FixedUpdateStep) {
            _fixedUpdateElapsed -= FixedUpdateStep;
            Map.FixedUpdate(new GameTime(gameTime.TotalMs, FixedUpdateStep));
        }
        
        Map.Update(gameTime, _camera);
        PartyData.Update(gameTime.TotalMs);
    }

    public override void Draw(GameTime gameTime) {
        Render.SetShaderParams(gameTime, _camera);
        Map.Draw(gameTime, _camera);
        MinimapTexture.PreDrawUpdate();
    }

    protected override void OnResize(ResizeEvent args) {
        var width = args.Width;
        var height = args.Height;
        
        _hud.X = width;
        _hud.Y = height / 2;
        _hud.Scale = Stage.ScreenScale;

        _chat.X = 0;
        _chat.Y = height - 0;
        _chat.Scale = Stage.ScreenScale;

        _debugStats.Scale = Stage.ScreenScale;
    }
}