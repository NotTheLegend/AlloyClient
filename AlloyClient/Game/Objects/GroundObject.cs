using System.Collections.Generic;
using AlloyClient.AssetLibraries;
using AlloyClient.Assets;
using AlloyClient.Rendering;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.Game.Objects;

public sealed class GroundObject : Entity {

    public override ModelType ModelType => ModelType.PbTile;
    
    protected override void InitRenderState() {
        RenderInfo = new EntityVertexInfo(EntityVertexType.Ground, false);
        
        SetTexture(CurrentTexture, false);
    }

    public override void SetTexture(AtlasData texture, bool attackFrame) {
        texture.RemovePadding();
        RenderState.SetTexture(texture);
    }

    public override void UpdateDepth(in Matrix4 matrix) { }

    public override void Draw(List<EntityVertexData> targets, double time) {
        if (!CurrentTexture.HasArea) {
            return;
        }

        RenderState.SetPosition(new Vector3(TileCorner, 0f));
        RenderState.SetInfo(RenderInfo);
        targets.Add(RenderState);
    }

    public override void DrawShadow() { }
}
