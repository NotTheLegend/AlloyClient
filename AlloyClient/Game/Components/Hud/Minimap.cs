using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using Alloy.UiLib.Rendering;
using Alloy.UiLib.Signals;
using AlloyClient.Utils;
using Alloy.UiLib.Utils;
using AlloyClient.Ui;
using AlloyClient.Ui.Components;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Menus;
using AlloyClient.Ui.Components.Tooltips;
using AlloyClient.Display;
using AlloyClient.Game.Objects;
using System.Collections.Generic;

namespace AlloyClient.Game.Components.Hud;

public sealed class Minimap : UiElement {

    public static readonly SingleSignal<int> OnZoom = new();
    public static readonly SingleSignal<int, int> OnNewMap = new();

    private static readonly ColorTransform DefaultCt = new (1f, 1f, 1f, 1f);
    private static readonly ColorTransform FadeCt = new (0.5f, 0.5f, 0.5f, 1f);
    
    public const int MapSize = 230;
    private const float MouseDistance = 5; // how close to a player dot the mouse has to be
    
    private float _zoom = 4.0f;
    private float _maxZoom;
    private float _zoomStep;
    private float _size;

    private bool _mouseOver;

    private readonly MinimapLayer _layer;

    private readonly IconButton _zoomIn;
    private readonly IconButton _zoomOut;
    private readonly ObjectRect _arrow;

    private readonly List<Player> _hovered = [];
    private PlayerGroupTooltip _tooltip;

    public Minimap() {
        TextureId = TextureType.Minimap;
        Scissor = new ScissorRect(0, 0, MapSize, MapSize);
        
        FillData();
        
        OnZoom.Set(ZoomHandle);
        OnNewMap.Set(OnMapEnter);

        _layer = new MinimapLayer();
        AddChild(_layer);

        _zoomIn = new IconButton(new IconButtonConfig {
            Texture = TextureHelper.FromGameAtlas("lofiInterface", 54, false),
            X = MapSize,
            Y = 0,
            Width = 24,
            Height = 24,
            Anchor = UiAnchor.TopRight,
            OnClick = () => ZoomHandle(1)
        });
        AddChild(_zoomIn);
        
        _zoomOut = new IconButton(new IconButtonConfig {
            Texture = TextureHelper.FromGameAtlas("lofiInterface", 55, false),
            X = MapSize,
            Y = _zoomIn.Height + 4,
            Width = 24,
            Height = 24,
            Anchor = UiAnchor.TopRight,
            OnClick = () => ZoomHandle(-1)
        });
        AddChild(_zoomOut);

        _arrow = new ObjectRect(new ObjectRectConfig {
            Texture = TextureHelper.FromGameAtlas("lofiInterface", 54, false),
            X = MapSize / 2,
            Y = MapSize / 2,
            Width = 9,
            Height = 36,
            Anchor = UiAnchor.Middle
        });
        _arrow.ColorTransformation = new ColorTransform(0f, 0f, 1f, 1f);
        AddChild(_arrow);

        AddEventListener(MouseEvent.MouseOver, OnMouseOver);
        AddEventListener(MouseEvent.MouseOut, OnMouseOut);
        AddEventListener(MouseEvent.LeftClick, OnClick);
    }

    protected override void OnAddedToStage() {
        AddEventListener(Event.EnterFrame, OnFrameEnter);
    }

    protected override void OnRemovedFromStage() {
        RemoveEventListener(Event.EnterFrame, OnFrameEnter);
        RemoveTooltip();
    }

    private void OnMouseOver() => _mouseOver = true;

    private void OnMouseOut() => _mouseOver = false;
    
    private void OnClick() {
        if (_tooltip == null) {
            return;
        }

        var players = _tooltip.Players;
        MenuManager.Open(new PlayerGroupMenu(players));
        RemoveTooltip();
    }

    private void UpdateTooltip() {
        _hovered.Clear();
        if (_mouseOver && !MenuManager.IsOpen) {
            var mouse = GetRelativeMousePosition();
            _layer.GetPlayersNear(new Vector2(mouse.X, mouse.Y), MouseDistance, _hovered);
        }

        if (_hovered.Count == 0) {
            RemoveTooltip();
        } else if (_tooltip == null) {
            _tooltip = new PlayerGroupTooltip(_hovered);
            TooltipManager.AddTooltip(_tooltip);
        } else if (!_tooltip.HasSamePlayers(_hovered)) {
            _tooltip.SetPlayers(_hovered);
        }
    }

    private void RemoveTooltip() {
        if (_tooltip == null) {
            return;
        }

        TooltipManager.RemoveTooltip(_tooltip);
        _tooltip = null;
    }

    private void UpdateButtons() {
        if (_zoom <= 1f) {
            _zoomIn.ColorTransformation = Transforms.Default;
            _zoomOut.ColorTransformation = Transforms.Dark;
        } else if (_zoom >= _maxZoom) {
            _zoomIn.ColorTransformation = Transforms.Dark;
            _zoomOut.ColorTransformation = Transforms.Default;
        } else {
            _zoomIn.ColorTransformation = Transforms.Default;
            _zoomOut.ColorTransformation = Transforms.Default;
        }
    }

    private void FillData() {
        var data = GetGraphicsBuffer(6);
        
        data[0] = new VertexUi(new Vector2(0, 0)); //Top Left
        data[1] = new VertexUi(new Vector2(MapSize, 0)); //Top Right
        data[2] = new VertexUi(new Vector2(MapSize, MapSize)); //Bottom Right
        data[3] = new VertexUi(new Vector2(0, 0)); //Top Left
        data[4] = new VertexUi(new Vector2(MapSize, MapSize)); //Bottom Right
        data[5] = new VertexUi(new Vector2(0, MapSize)); //Bottom Left
        
        SetGraphicsBuffer();
    }
    
    private void ZoomHandle(int zoom) {
        _zoom += _zoomStep * zoom;
        _zoom = Math.Max(1, Math.Min(_maxZoom, _zoom));
        UpdateButtons();
    }
    
    private void OnMapEnter(int w, int h) {
        var size = (float)Math.Min(Math.Max(w, h), MinimapTexture.MaxView);
        _maxZoom = Math.Max(1, size / 32);
        _zoomStep = size / Settings.DefaultScreenWidth ;
        _size = size;
        ZoomHandle(0); // clamp zoom to the new map
        MinimapTexture.ClearData();
        MenuManager.Close();
    }
    
    private void OnFrameEnter() {
        if (Map.LocalPlayer == null) {
            _layer.Clear();
            RemoveTooltip();
            return;
        }

        using var _ = AlloyTrace.Measure(ClientEvents.Minimap);
        _arrow.Rotation = Settings.CameraAngle * MathHelper.RadToDeg;

        var pos = CameraTarget.Entity.Position;
        var size = _size / _zoom / 2.0f;

        var x1 = pos.X - size;
        var x2 = pos.X + size;
        var y1 = pos.Y - size;
        var y2 = pos.Y + size;
        const float tex = MinimapTexture.Size;
        var data = GetGraphicsBuffer(6);
        
        data[0].Uv = new Vector2(x1 / tex, y1 / tex);
        data[1].Uv = new Vector2(x2 / tex, y1 / tex);
        data[2].Uv = new Vector2(x2 / tex, y2 / tex);
        data[3].Uv = new Vector2(x1 / tex, y1 / tex);
        data[4].Uv = new Vector2(x2 / tex, y2 / tex);
        data[5].Uv = new Vector2(x1 / tex, y2 / tex);
        
        MinimapTexture.SetView(pos, size);
        _layer.Draw(pos, size);
        UpdateTooltip();
    }
}