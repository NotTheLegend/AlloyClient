using System.Collections.Generic;
using AlloyClient.Assets;
using AlloyClient.Rendering;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.Game.Objects;

public sealed class GroundObject : Entity {

    public override ModelType ModelType => ModelType.PbTile;
    
    protected override void InitRenderState() {
        RenderInfo = new EntityVertexInfo(EntityVertexType.Model, false);
        RenderInfo.SortId = 1f;
        
        SetTexture(CurrentTexture, false);
    }

    public override void SetTexture(AtlasData texture, bool attackFrame) => RenderState.SetTexture(texture);

    public override void UpdateVisibility(in Matrix4 matrix) {
        Visible = true;
    }

    public override void Draw(List<EntityVertexData> targets, double time) {
        RenderState.SetPosition(new Vector3((int)X, (int)Y, 0f));
        RenderState.SetInfo(RenderInfo);
        targets.Add(RenderState);
    }

    public override void DrawShadow() { }
}
