using Alloy.UiLib.Core;
using Alloy.UiLib.Data;
using Alloy.UiLib.Rendering;

namespace AlloyClient.Ui.Components.Buttons;

public struct IconButtonConfig {

    public TextureInfo Texture;
    public int X = 0;
    public int Y = 0;
    public int Width = 0;
    public int Height = 0;
    public float Alpha = 1.0f;
    public bool GameObjectShade = true;
    public UiAnchor Anchor = UiAnchor.None;
    public Action OnClick = null;
    
    public IconButtonConfig() { }
}

public sealed class IconButton : Sprite {
    private TextureInfo _texture;

    private uint _activeColor;
    private uint _hoverColor;

    private int _width;
    private int _height;
    
    private bool _leftDown;

    private readonly Action _onClick;

    private readonly bool _gameObjectShade;

    public IconButton(IconButtonConfig config) {
        _texture = config.Texture;
        TextureId = config.Texture.TextureType;
        X = config.X;
        Y = config.Y;
        _width = config.Width;
        _height = config.Height;
        Alpha = config.Alpha;
        Anchor = config.Anchor;
        _onClick = config.OnClick;
        _gameObjectShade = config.GameObjectShade;

        MouseEnabled = true;
        AddEventListener(MouseEvent.LeftDown, OnLeftDown);
        AddEventListener(MouseEvent.LeftUp, OnLeftUp);
        
        FillData();
    }

    private void FillData() {
        var data = GetGraphicsBuffer(6);
        
        data[0].SetPositionUv(new Vector2(0, 0), _texture.TopLeft);
        data[1].SetPositionUv(new Vector2(_width, 0), _texture.TopRight);
        data[2].SetPositionUv(new Vector2(_width, _height), _texture.BottomRight);
        data[3].SetPositionUv(new Vector2(0, 0), _texture.TopLeft);
        data[4].SetPositionUv(new Vector2(_width, _height), _texture.BottomRight);
        data[5].SetPositionUv(new Vector2(0, _height), _texture.BottomLeft);

        if (_gameObjectShade) {
            var pos = _texture.AtlasPosition;
            Extra1 = new Vector4(pos.V + pos.H * 0.4f, pos.V + pos.H, -1f, -1f);
        } else {
            Extra1 = new Vector4(1f, -1f, -1f, -1f);
        }
        
        SetGraphicsBuffer();
    }

    private void OnLeftDown() {
        _leftDown = true;
    }
    
    private void OnLeftUp() {
        if (_leftDown) {
            _onClick?.Invoke();
        }
        _leftDown = false;
    }

    public void ChangeTexture(TextureInfo info) {
        _texture = info;
        TextureId = info.TextureType;
        FillData();
    }

    public void SetColor(Color color) => SetColorChannel1(color);
}