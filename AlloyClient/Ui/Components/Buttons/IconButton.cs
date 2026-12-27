using Alloy.UiLib.Core;
using Alloy.UiLib.Data;
using Alloy.UiLib.Rendering;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Tooltips;
using AlloyClient.Ui.Options.Components;

namespace AlloyClient.Ui.Components.Buttons;

public struct IconButtonConfig {

    public TextureInfo Texture;
    public int X = 0;
    public int Y = 0;
    public int Width = 0;
    public int Height = 0;
    public float Alpha = 1.0f;
    public uint ActiveColor = 0xFFFFFF;
    public uint HoverColor = 0xFFDC85;
    public uint InactiveColor = 0x363636;
    public bool GameObjectShade = false;
    public UiAnchor Anchor = UiAnchor.None;
    public Action OnClick = null;
    public string Tooltip = "";
    public InputSetting Hotkey = null; // shown in the tooltip
    
    public IconButtonConfig() { }
}

public class IconButton : Sprite {

    private const int TooltipWidth = 240;

    private TextureInfo _texture;

    private readonly uint _activeColor;
    private readonly uint _onHoverColor;
    private readonly uint _inactive;

    private int _width;
    private int _height;
    
    private bool _leftDown;

    private readonly Action _onClicked;

    private readonly bool _gameObjectShade;

    private TextTooltip _tooltip;

    public IconButton(IconButtonConfig config) {
        _activeColor = config.ActiveColor;
        _onHoverColor = config.HoverColor;
        _inactive = config.InactiveColor;
        
        _texture = config.Texture;
        TextureId = config.Texture.TextureType;
        X = config.X;
        Y = config.Y;
        _width = config.Width;
        _height = config.Height;
        Alpha = config.Alpha;
        Anchor = config.Anchor;
        _onClicked = config.OnClick;
        _gameObjectShade = config.GameObjectShade;

        MouseEnabled = true;

        if (config.Tooltip != "") {
            AddEventListener(MouseEvent.MouseOver, () => TooltipManager.AddTooltip(_tooltip = CreateTooltip(config)));
            AddEventListener(MouseEvent.MouseOut, HideTooltip);
            AddEventListener(MouseEvent.LeftClick, HideTooltip);
            AddEventListener(Event.RemovedFromStage, HideTooltip);
        }

        FillData();
        Activate();
    }

    private static TextTooltip CreateTooltip(IconButtonConfig config) => config.Hotkey == null
        ? new TextTooltip(config.Tooltip, TooltipWidth)
        : new TextTooltip(config.Tooltip, $"Hotkey: {KeyNames.Get(config.Hotkey.Key)}", TooltipWidth);

    private void FillData() {
        var data = GetGraphicsBuffer(6);
        
        data[0].SetPositionUv(new Vector2(0, 0), _texture.TopLeft);
        data[1].SetPositionUv(new Vector2(_width, 0), _texture.TopRight);
        data[2].SetPositionUv(new Vector2(_width, _height), _texture.BottomRight);
        data[3].SetPositionUv(new Vector2(0, 0), _texture.TopLeft);
        data[4].SetPositionUv(new Vector2(_width, _height), _texture.BottomRight);
        data[5].SetPositionUv(new Vector2(0, _height), _texture.BottomLeft);

        // Same as ObjectRect: (V, H, outline, glow)
        var pos = _texture.AtlasPosition;
        Extra1 = _gameObjectShade ? new Vector4(pos.V, pos.H, 0f, 1f) : new Vector4(1f, 1f, 0f, 1f);
        
        SetGraphicsBuffer();
    }
    
    public void Activate() {
        TabEnabled = true;
        SetColor(Color.RGB(_activeColor));
        AddEventListener(MouseEvent.MouseOver, OnMouseOver);
        AddEventListener(MouseEvent.MouseOut, OnMouseOut);
        AddEventListener(MouseEvent.LeftClick, OnLeftClick);
    }

    public void Deactivate() {
        TabEnabled = false;
        SetColor(Color.RGB(_inactive));
        RemoveEventListener(MouseEvent.MouseOver, OnMouseOver);
        RemoveEventListener(MouseEvent.MouseOut, OnMouseOut);
        RemoveEventListener(MouseEvent.LeftClick, OnLeftClick);
    }
    
    public void SetState(bool state) {
        if (state) {
            Activate();
        } else {
            Deactivate();
        }
    }

    private void HideTooltip() => TooltipManager.RemoveTooltip(_tooltip);

    private void OnMouseOver() {
        SetColor(Color.RGB(_onHoverColor));
    }

    private void OnMouseOut() {
        SetColor(Color.RGB(_activeColor));
    }

    protected virtual void OnLeftClick() {
        _onClicked?.Invoke();
    }

    public void ChangeTexture(TextureInfo info) {
        _texture = info;
        TextureId = info.TextureType;
        FillData();
    }

    public void SetColor(Color color) => SetColorChannel1(color);
}