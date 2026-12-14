using Alloy.Common;
using Alloy.UiLib.Core;
using Alloy.UiLib.Data;
using OpenTK.Mathematics;

namespace Alloy.UiLib.BuiltIn;

public struct NineSliceConfig {
    public required string SliceData;
    public int CutX = 0;
    public int CutY = 0;
    public int X = 0;
    public int Y = 0;
    public int Width = 0;
    public int Height = 0;
    public float Alpha = 1.0f;
    public UiAnchor Anchor = UiAnchor.None;

    public bool MouseEnabled = false;

    public NineSliceConfig() { }
}

public sealed class NineSliceRect : Sprite {
    private SliceData _slice;
    private int _w;
    private int _h;
    
    private float _cutX;
    private float _cutY;

    public NineSliceRect(NineSliceConfig config) {
        _slice = SliceLookup.GetSlice(config.SliceData);
        X = config.X;
        Y = config.Y;
        _w = config.Width;
        _h = config.Height;
        Alpha = config.Alpha;
        Anchor = config.Anchor;
        _cutX = config.CutX;
        _cutY = config.CutY;
        MouseEnabled = config.MouseEnabled;
        
        TextureId = TextureType.UiSlice;
        Resize(_w, _h);
    }

    public void Resize(int w, int h) {
        _w = w; 
        _h = h;
        
        var data = GetGraphicsBuffer(6);
        var atlasData = _slice.AtlasData;

        data[0].SetPositionUv(new Vector2(0, 0), new Vector3(0, 0, atlasData.Layer));
        data[1].SetPositionUv(new Vector2(_w, 0), new Vector3(1, 0, atlasData.Layer));
        data[2].SetPositionUv(new Vector2(_w, _h), new Vector3(1, 1, atlasData.Layer));
        data[3].SetPositionUv(new Vector2(0, 0), new Vector3(0, 0, atlasData.Layer));
        data[4].SetPositionUv(new Vector2(_w, _h), new Vector3(1, 1, atlasData.Layer));
        data[5].SetPositionUv(new Vector2(0, _h), new Vector3(0, 1, atlasData.Layer));
        
        SetGraphicsBuffer();

        var scaleX = _w / (_cutX * 2f);
        if (scaleX > 1.0f)
            scaleX = 1.0f;

        var scaleY = _h / (_cutY * 2f);
        if (scaleY > 1.0f)
            scaleY = 1.0f;
        
        Extra1 = new Vector4(atlasData.U, atlasData.U + atlasData.W, atlasData.V, atlasData.V + atlasData.H);
        Extra2 = new Vector4(_slice.Cuts.X * scaleX, _slice.Cuts.Y * scaleY, _cutX / _w * scaleX, _cutY / _h * scaleY);
    }

    public void SetColor(Color color) => SetColorChannel1(color);
}