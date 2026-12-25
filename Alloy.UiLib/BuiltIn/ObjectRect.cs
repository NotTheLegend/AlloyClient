using System;
using Alloy.Common;
using Alloy.UiLib.Core;
using Alloy.UiLib.Data;
using OpenTK.Mathematics;

namespace Alloy.UiLib.BuiltIn;

public struct ObjectRectConfig {
    public TextureInfo Texture;
    public int X = 0;
    public int Y = 0;
    public int Width = 0;
    public int Height = 0;
    public float Alpha = 1.0f;
    public Color OutlineColor = Color.Transparent;
    public bool OutlineEnabled = true;
    public bool GlowEnabled = true;
    
    public UiAnchor Anchor = UiAnchor.None;

    public bool MouseEnabled = false;

    public ObjectRectConfig() { }
}

// Extra1 = (V, H, outline, W or 0 without glow), Extra2 = (height, red dye, green dye, blue dye)
// Vertex Extra = (sprite x, mask x, mask y, mask layer) in atlas pixels, layer -1 = no mask
public class ObjectRect : Sprite {
    
    private bool _outline;
    private bool _glow;

    public ObjectRect(ObjectRectConfig config) {
        X = config.X;
        Y = config.Y;
        Alpha = config.Alpha;
        Anchor = config.Anchor;
        MouseEnabled = config.MouseEnabled;
        _outline = config.OutlineEnabled;
        _glow = config.GlowEnabled;
        
        BuildQuad(config.Width, config.Height);
        SetTexture(config.Texture);
        SetOutline(config.OutlineColor);
    }

    private void BuildQuad(int width, int height) {
        var data = GetGraphicsBuffer(6);
        data[0].Position = new Vector2(0, 0);
        data[1].Position = new Vector2(width, 0);
        data[2].Position = new Vector2(width, height);
        data[3].Position = new Vector2(0, 0);
        data[4].Position = new Vector2(width, height);
        data[5].Position = new Vector2(0, height);
        
        SetGraphicsBuffer();
        
        Extra2.X = height;
    }

    public void SetTexture(TextureInfo info) => SetTexture(info, new AtlasData());

    // The mask says where the dyes go, it has the same size and padding as the texture
    public void SetTexture(TextureInfo info, AtlasData mask) {
        TextureId = info.TextureType;
        
        var data = GetGraphicsBuffer(6);
        data[0].SetUv(info.TopLeft);
        data[1].SetUv(info.TopRight);
        data[2].SetUv(info.BottomRight);
        data[3].SetUv(info.TopLeft);
        data[4].SetUv(info.BottomRight);
        data[5].SetUv(info.BottomLeft);

        var maskInfo = new Vector4(info.AtlasPosition.RawU(), mask.RawU(), mask.RawV(), mask.HasArea ? mask.Index : -1);
        for (var i = 0; i < 6; i++) {
            data[i].Extra = maskInfo;
        }
        
        Extra1 = new Vector4(info.AtlasPosition.V, info.AtlasPosition.H, _outline ? 1f : 0f, _glow ? info.AtlasPosition.W : 0f);
    }

    // What to put where the mask is red, green and blue
    public void SetDyes(AtlasData red, AtlasData green, AtlasData blue) => Extra2.Yzw = new Vector3(PackDye(red), PackDye(green), PackDye(blue));

    // Color: 1 (4 bits), 0 (4), rgb (24). Textile: its size (4), atlas layer (4), x (12), y (12). 0 = no dye
    private static float PackDye(AtlasData dye) {
        uint packed = 0;
        if (dye.Index == AtlasData.SolidColor) {
            packed = 1u << 28 | new Color(dye.U, dye.V, dye.W).PackedValue & 0xFFFFFF;
        } else if (dye.HasArea) {
            packed = (uint)dye.RawW() << 28 | (uint)dye.Index << 24 | (uint)dye.RawU() << 12 | (uint)dye.RawV();
        }
        return BitConverter.UInt32BitsToSingle(packed);
    }

    public void SetOutline(Color color) => SetColorChannel2(color);

    public void Resize(int width, int height) => BuildQuad(width, height);
}