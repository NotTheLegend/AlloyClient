using System.Collections.Generic;
using AlloyClient.Rendering;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.Game.Objects.Components;

public abstract class EntityPart {
    public abstract float Height { get; }

    protected AtlasData UV;
    protected int UVLayer;
    protected Vector4 Scale = Vector4.Zero;
    protected Vector4 Rotation = Vector4.Zero;
    protected EntityVertexInfo Extra;
    protected Color Color = Color.Transparent;

    public void SetDepth(float depth) => Extra.SortId = depth;
    
    public abstract void Draw(Vector3 position, Vector2 info, float yOffset, List<EntityVertexData> targets, double time);
}
