using System.Collections.Generic;
using AlloyClient.Rendering;
using AlloyClient.Rendering.VertexData;
using AlloyClient.Ui;
using Alloy.UiLib;
using Alloy.UiLib.Core;

namespace AlloyClient.Game.Objects.Components;

public class NameTag : EntityPart {

    // The star to the left of the name
    private const float StarSize = 12 * Camera.EntityPixel;
    private const float StarGap = 3 * Camera.EntityPixel;
    private const float CapHeight = 0.7f; // of the font, in ems

    private float _height;
    public override float Height {
        get => _height * 1.75f;
    }

    public float LineHeight { get; private set; }

    private readonly float _size; // tiles per em
    private GlyphQuad[] _glyphs;

    private bool _hasStar; // only for players
    private uint _starColor;
    private float _width;

    public NameTag(string name, uint color = 0xFCDF00, float fontSize = 12.5f) {
        _size = fontSize * Camera.EntityPixel;
        Extra = new EntityVertexInfo(EntityVertexType.Text, false);
        Rotation = new Vector4(0, 1, 1, -1);
        Color = Color.RGB(color);
        SetName(name);
    }

    public void SetColor(uint color) => Color = Color.RGB(color);

    public void SetStars(int stars) {
        _hasStar = true;
        _starColor = Color.RGB(FameUtils.StarTierRgb[FameUtils.StarsToTier(stars)]).PackedValue;
    }

    public void SetName(string name) {
        if (string.IsNullOrEmpty(name))
            name = "Default";

        var font = UiRender.GetFont(FontType.Bold);
        _glyphs = new GlyphQuad[name.Length];

        _height = font.Ascender * _size;
        LineHeight = font.LineHeight * _size;
        
        var penX = 0f;
        for (var i = 0; i < name.Length; i++) {
            if (!font.Glyphs.TryGetValue(name[i], out var glyph)) {
                continue;
            }

            // y0 is the top of the glyph, glyph positions go up from the baseline but the offset goes down
            var pos = glyph.Position;
            _glyphs[i].Scale = new Vector4(
                (pos.X1 - pos.X0) * _size,
                (pos.Y0 - pos.Y1) * _size,
                penX + (pos.X0 + pos.X1) / 2f * _size,
                _height - (pos.Y0 + pos.Y1) / 2f * _size
            );

            var uv = glyph.UV;
            _glyphs[i].Texture = new AtlasData {
                U = uv.X0,
                V = uv.Y0,
                W = uv.X1 - uv.X0,
                H = uv.Y1 - uv.Y0,
                Index = glyph.TextureIndex
            };

            penX += font.GetCharWidth(_size, name[i], i + 1 < name.Length ? name[i + 1] : '\0');
        }

        _width = penX;
        for (var i = 0; i < _glyphs.Length; i++) {
            _glyphs[i].Scale.Z -= penX / 2f;
        }
    }
    
    public override void Draw(Vector3 position, Vector2 info, float yOffset, List<EntityVertexData> targets, double time) {
        Extra.SortId = info.X;
        Extra.Alpha = info.Y;

        var textOffset = 0f;
        if (_hasStar) {
            textOffset = (StarSize + StarGap) / 2; // both are centered together
            DrawStar(position, yOffset, targets);
        }

        foreach (var glyph in _glyphs) {
            var scale = glyph.Scale;
            scale.Z += textOffset;
            scale.W += yOffset;
            targets.Add(new EntityVertexData(position, glyph.Texture, scale, Rotation, Extra, Color));
        }
    }
    
    private void DrawStar(Vector3 position, float yOffset, List<EntityVertexData> targets) {
        var texture = Main.Atlas.GetAtlasData("rankStar", 0);
        var spriteWidth = texture.RawW() - SpriteAtlasData.Padding * 2;
        var size = StarSize * texture.RawW() / spriteWidth; // the quad has the padding too
        var x = -(_width + StarGap) / 2;
        var y = _height - CapHeight / 2 * _size + yOffset;

        var info = new EntityVertexInfo(EntityVertexType.Effect, false, Extra.SortId, Extra.Alpha);
        var star = new EntityVertexData(position, texture, new Vector4(size, size, x, y), Rotation, info, Color.Black);
        star.SetFlash(_starColor); // it's white, a full flash replaces it with the color
        targets.Add(star);
    }

    private struct GlyphQuad {
        public AtlasData Texture;
        public Vector4 Scale; // size, then the offset of its center
    }
}
