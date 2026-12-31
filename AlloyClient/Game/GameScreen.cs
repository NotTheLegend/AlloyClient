using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Game.Components;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Incoming;
using Alloy.Engine;
using Alloy.UiLib.Core;
using Alloy.UiLib.Signals;
using AlloyClient.Game.Components.Hud;
using AlloyClient.Game.Components.Hud.Chat;
using AlloyClient.Game.Objects;
using AlloyClient.Rendering;
using AlloyClient.Ui.Character;
using AlloyClient.Ui.Chat;
using AlloyClient.Ui.Components.Dialogs;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Ui.Screens;
using AlloyClient.Ui.Screens.Components;

namespace AlloyClient.Game;

public sealed class GameScreen : Screen {

    public const double FixedUpdateStep = 1000d / 60;
    private const int DisplayMargin = 7;

    public static GameScreen GameSprite;

    public static readonly SingleSignal<int, int> PlayerDied = new(); // account id, character id
    
    private readonly UserInput _userInput;
    private readonly ChatLayer _chatLayer;
    private readonly NotificationLayer _notificationLayer;
    private readonly PlayerArrows _playerArrows;
    private readonly QuestArrow _questArrow;
    private readonly HudView _hud;
    private readonly ChatBox _chat;
    private readonly DebugStats _debugStats;
    private readonly RankView _rank;
    private readonly CreditDisplay _credits;
    private readonly KeysView _keys;
    private readonly ProTipView _proTip;
    private readonly MapLoadingView _loading;
    private readonly IdleWatcher _idleWatcher = new();

    private double _fixedUpdateElapsed;
    private Camera _camera;
    private bool _isLeaving;
    private Screen _deathScreen;
    private readonly Screen _editor; // where the test map came from, null for the usual worlds
    private bool _isTestOver;

    /// <param name="testMap"> See <see cref="Client.Connect"/> </param>
    /// <param name="editor"> Where to go after leaving the test map </param>
    public GameScreen(string testMap = null, Screen editor = null) {
        _editor = editor;
        Map.Reset(); // the last player is still there after dying, but this screen has nothing to show it with yet
        Client.Connect(Settings.GameServerAddress, ServerListData.GetSelectedPort(), testMap);
        
        AddChild(_userInput = new UserInput()); // add map as param
        AddChild(_chatLayer = new ChatLayer());
        AddChild(_notificationLayer = new NotificationLayer());
        AddChild(_proTip = new ProTipView());
        AddChild(_playerArrows = new PlayerArrows());
        AddChild(_questArrow = new QuestArrow());
        AddChild(_hud = new HudView());
        AddChild(_chat= new ChatBox());
        AddChild(_debugStats = new DebugStats());
        AddChild(_rank = new RankView());
        AddChild(_credits = new CreditDisplay());
        AddChild(_keys = new KeysView());
        AddChild(_loading = new MapLoadingView());
        _rank.Visible = _credits.Visible = false; // until we're in a map that has them
        
        GameSprite = this; // TODO: remove this ;-;
    }

    protected override void OnAddedToStage() {
        PlayerDied.Set(OnPlayerDied);
        Stage.AddEventListener(MouseEvent.MouseMove, _idleWatcher.Reset);
        Stage.AddEventListener(KeyboardEvent.KeyDown, _idleWatcher.Reset);
    }

    protected override void OnRemovedFromStage() {
        PlayerDied.Remove();
        Stage.RemoveEventListener(MouseEvent.MouseMove, _idleWatcher.Reset);
        Stage.RemoveEventListener(KeyboardEvent.KeyDown, _idleWatcher.Reset);
    }

    private void OnPlayerDied(int accountId, int charId) {
        if (_deathScreen != null) {
            return;
        }

        _deathScreen = new FameScreen(accountId, charId);
        Audio.PlayEffect(Map.LocalPlayer?.Properties.DeathSound);
    }

    /// <summary> There's nowhere to go from a test map except back to the editor, has to be called instead of entering another world </summary>
    /// <returns> False when it isn't a test map </returns>
    public bool LeaveTestMap() {
        _isTestOver = _editor != null;
        return _isTestOver;
    }

    public void OnNewMap(MapInfo info) {
        _loading.Show(string.IsNullOrEmpty(info.DisplayName) ? info.Name : info.DisplayName, info.Difficulty);
        _keys.OnNewMap(info.Name);
        _proTip.Hide();
    }

    public void CreatePlayerDependentAssets() { // TODO: remove this ;-;
        _hud.CreatePlayerDependentAssets();
        _loading.Hide();
        if (Settings.ShowProTips && Map.Name is not (Const.NexusName or Const.VaultName or Const.GuildHallName or Const.ClothBazaarName)) {
            _proTip.ShowNext();
        }
    }

    public override void Update(GameTime gameTime) {
        if (_isLeaving) { // already fading out
            return;
        }

        var isDisconnected = Client.IsDisconnected; // checked first, so the packets before it still get handled
        Client.HandleIncomingPackets();

        if (isDisconnected || _isTestOver || _deathScreen != null) {
            Leave(Client.DisconnectReason);
            return;
        }

        if (_idleWatcher.Update(gameTime.ElapsedMs)) {
            Leave("You were idle for too long.");
            return;
        }

        if (Map.LocalPlayer is not null) {
            UpdateGame(gameTime);
        }

        Client.SendPendingPackets();
    }

    private void Leave(string reason) {
        _isLeaving = true;
        if (reason != null && _deathScreen == null && !_isTestOver) {
            DialogManager.Enqueue(new Dialog("Disconnected", reason, new DialogOption("Ok")));
        }

        Audio.PlayMusic();
        Client.Disconnect();
        Map.Reset();
        OverlayManager.Clear();
        ScreenManager.FadeTo(_deathScreen ?? _editor ?? new CharacterListScreen());
    }

    private void UpdateGame(GameTime gameTime) {
        var player = Map.LocalPlayer; // player needs ticked before camera update
        using (AlloyTrace.Measure(ClientEvents.Player)) {
            player.Update(gameTime.TotalMs, gameTime.ElapsedMs);
            PlayerTimeline.Update();
            CameraTarget.Update(gameTime.TotalMs, gameTime.ElapsedMs);
        }
        
        var target = CameraTarget.Entity;
        var shake = Camera.GetShake();
        _camera = Camera.Update(target.Position + shake, new Vector3i(Stage.StageWidth, Stage.StageHeight, _hud.ScaledHudWidth), Settings.CameraAngle, Settings.CameraZoom, player.Rotate == 0, Settings.CenterPlayer ? 0 : Camera.OffCenter);
        target.CameraOffset = _camera.Position - shake - target.Position;
        
        using (AlloyTrace.Measure(ClientEvents.Hud)) {
            _userInput.Update(gameTime, _camera);
            _chatLayer.Update(gameTime, _camera);
            _notificationLayer.Update(gameTime, _camera);
            _playerArrows.Update(_camera, _hud.ScaledHudWidth);
            _questArrow.Update(_camera, _hud.ScaledHudWidth);
            _hud.Update();
            UpdateDisplays(player);
            _debugStats.Update(gameTime);
        }

        _fixedUpdateElapsed += gameTime.ElapsedMs;

        while (_fixedUpdateElapsed > FixedUpdateStep) {
            _fixedUpdateElapsed -= FixedUpdateStep;
            Map.FixedUpdate(new GameTime(gameTime.TotalMs, FixedUpdateStep));
        }
        
        Map.Update(gameTime, _camera);
        PartyData.Update(gameTime.TotalMs);
    }

    private void UpdateDisplays(Player player) {
        UpdateChat();
        _debugStats.Visible = Settings.ShowPerformanceStats;
        _rank.Visible = Map.ShowDisplays;
        _rank.Update(player.Stars, player.Guild, player.GuildRank);
        _credits.Visible = Map.Name is Const.NexusName or Const.VaultName or Const.ClothBazaarName;
        _credits.Update(player.Credits, player.Fame);
        _debugStats.Y = _rank.Visible ? DisplayMargin + (int)((RankText.TextHeight + 4) * Stage.ScreenScale.Y)
            : _keys.Visible ? DisplayMargin + (int)((KeysView.ViewHeight + 4) * Stage.ScreenScale.Y) : 0;
    }

    private void UpdateChat() {
        _chat.Scale = Stage.ScreenScale * Settings.ChatScale.Value;
        _chat.SetShown(Settings.ChatVisible);
    }

    public override void Draw(GameTime gameTime) {
        Render.SetShaderParams(gameTime, _camera);
        Render.StartScreenEffects(Map.LocalPlayer);
        Render.DrawBackground(Map.Background, gameTime.TotalMs, _camera);
        Map.Draw(gameTime, _camera);
        Render.DrawScreenEffects(Map.LocalPlayer, gameTime.TotalMs, _camera);
        MinimapTexture.PreDrawUpdate();
    }

    protected override void OnResize(ResizeEvent args) {
        var width = args.Width;
        var height = args.Height;
        
        // Without an anchor, it would move whenever something doesn't fit inside of it, like long numbers in the bars
        _hud.X = width - _hud.ScaledHudWidth;
        _hud.Y = (int)(height - Settings.DefaultScreenHeight * Stage.ScreenScale.Y) / 2;
        _hud.Scale = Stage.ScreenScale;

        _chat.X = 0;
        _chat.Y = height - 0;
        UpdateChat();

        // Same place as in the menus
        _rank.X = _rank.Y = DisplayMargin;
        _rank.Scale = Stage.ScreenScale;

        _debugStats.Scale = Stage.ScreenScale;

        _keys.X = _keys.Y = DisplayMargin;
        _keys.Scale = Stage.ScreenScale;

        _proTip.X = (width - _hud.ScaledHudWidth) / 2;
        _proTip.Y = height / 5;
        _proTip.Scale = Stage.ScreenScale;

        _credits.X = width - (int)((HudView.HudWidth + DisplayMargin) * Stage.ScreenScale.X);
        _credits.Y = DisplayMargin + (int)((RankText.TextHeight - CreditDisplay.IconSize) / 2 * Stage.ScreenScale.Y);
        _credits.Scale = Stage.ScreenScale;
    }
}