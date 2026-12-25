using System.Collections.Generic;
using AlloyClient.Assets;
using AlloyClient.Logging;
using AlloyClient.Rendering;
using AlloyClient.Rendering.VertexData;
using Microsoft.Extensions.Logging;

namespace AlloyClient.Game.Objects;

public sealed class ModelObject : Entity {
    private static readonly ILogger Logger = ILogger.CreateLogger(nameof(ModelObject));

    private ModelType _modelType;
    public override ModelType ModelType => _modelType;

    private float _modelRotation;
    
    protected override void InitRenderState() {
        if (!Enum.TryParse(Properties.Model.Replace(" ", ""), out _modelType)) {
            Logger.Error( $"Failed to parse model type: {Properties.Model}");
            _modelType = ModelType.Null;
            return;
        }
        
        
        RenderInfo = new EntityVertexInfo(EntityVertexType.Model, true);
        
        HeightOffset = ModelData.ModelRenderInfo.TryGetValue(_modelType, out var model) ? -model.Height : 0; // text shows up on top
        _modelRotation = MathHelper.DegreesToRadians(Properties.Rotation);
        
        SetTexture(CurrentTexture, false);
        
    }

    public override void SetTexture(AtlasData texture, bool attackFrame) {
        texture.RemovePadding();
        RenderState.SetTexture(texture);
    }

    public override void Draw(List<EntityVertexData> targets, double time) {
        RenderState.SetPosition(new Vector3(Position, Z));
        Render.DrawModel(new VertexModel(RenderState.Position, RenderState.Texture, new Vector2(_modelRotation, RenderInfo.SortId)));
    }

    public override void DrawShadow() { }
}
