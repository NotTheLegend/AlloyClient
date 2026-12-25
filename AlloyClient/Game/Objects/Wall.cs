using System.Collections.Generic;
using AlloyClient.Assets;
using AlloyClient.Rendering;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.Game.Objects;

public sealed class Wall(int height) : Entity {

    private const int FaceFront = 0;
    private const int FaceRight = 3;
    private const int FaceTop = 4;

    private AtlasData _topTexture;

    // Spawned ones can be anywhere on their tile, walls always fill the whole tile
    private Vector2 TileCorner => new((int)X, (int)Y);
    
    public override void SetTexture(AtlasData texture, bool attackFrame) {
        texture.RemovePadding();
        RenderState.SetTexture(texture);
    }
    
    public override Color GetDominateColor() => TextureData.TopTexture.DominantColor;
    
    protected override void InitRenderState() {
        RenderInfo = new EntityVertexInfo(EntityVertexType.Wall, true);
        HeightOffset = -height; // text shows up on top
        
        SetTexture(CurrentTexture, false);

        _topTexture = TextureData.GetTopTexture();
        _topTexture.RemovePadding();
    }

    public override void UpdateDepth(in Matrix4 matrix) {
        Vector3.TransformPerspective(new Vector3(TileCorner + new Vector2(0.5f), 0), matrix, out var pos);
        RenderInfo.SortId = 0.5f + 0.4f * pos.Y + DepthOffset;
    }

    public override void Draw(List<EntityVertexData> targets, double time) {
        var corner = new Vector3(TileCorner, Z); // the shader builds the faces from the tile's corner

        RenderState.SetInfo(RenderInfo);
        
        for (var level = 0; level < height; level++) {
            RenderState.SetPosition(corner + new Vector3(0, 0, level));
            for (var face = FaceFront; face <= FaceRight; face++) {
                RenderState.SetScale(new Vector4(face, 0, 0, 0));
                targets.Add(RenderState);
            }
        }

        var topInfo = new EntityVertexInfo(EntityVertexType.Wall, false, RenderInfo.SortId, RenderInfo.Alpha);
        targets.Add(new EntityVertexData(corner + new Vector3(0, 0, height), _topTexture, new Vector4(FaceTop, 0, 0, 0), Vector4.Zero, topInfo));
    }

    public override void DrawShadow() { }
}
