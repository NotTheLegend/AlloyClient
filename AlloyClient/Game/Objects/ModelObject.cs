using System.Collections.Generic;
using AlloyClient.AssetLibraries;
using AlloyClient.Assets;
using AlloyClient.Logging;
using AlloyClient.Rendering;
using AlloyClient.Rendering.VertexData;
using Microsoft.Extensions.Logging;

namespace AlloyClient.Game.Objects;

public sealed class ModelObject : Entity {
    private static readonly ILogger Logger = ILogger.CreateLogger(nameof(ModelObject));

    // Models with another name in their file
    private static readonly Dictionary<string, ModelType> Aliases = new() {
        ["Ico"] = ModelType.Icosahedron,
        ["Octa"] = ModelType.Octahedron,
        ["Dodec"] = ModelType.Dodecahedron,
        ["Tetra"] = ModelType.Tetrahedron
    };

    // Where the wall can be, and how much a spider web has to turn for it
    private static readonly (int X, int Y, float Rotation)[] WebSides = [(-1, 0, 0f), (0, -1, 90f), (1, 0, 180f), (0, 1, 270f)];

    private ModelType _modelType;
    public override ModelType ModelType => _modelType;

    private float _modelRotation;
    private bool _needsWall; // spider webs aren't shown until there's one to hang from
    
    protected override void InitRenderState() {
        if (!Aliases.TryGetValue(Properties.Model, out _modelType) && !Enum.TryParse(Properties.Model.Replace(" ", ""), out _modelType)) {
            Logger.Error( $"Failed to parse model type: {Properties.Model}");
            _modelType = ModelType.Null;
            return;
        }
        
        
        RenderInfo = new EntityVertexInfo(EntityVertexType.Model, true);
        
        HeightOffset = ModelLibrary.ModelRenderInfo.TryGetValue(_modelType, out var model) ? -model.Height : 0; // text shows up on top
        _modelRotation = MathHelper.DegreesToRadians(Properties.Rotation);
        _needsWall = Properties.Class == "SpiderWeb";
        
        SetTexture(CurrentTexture, false);
        
    }

    public override void SetTexture(AtlasData texture, bool attackFrame) {
        texture.RemovePadding();
        RenderState.SetTexture(texture);
    }

    private void FindWall() {
        foreach (var (x, y, rotation) in WebSides) {
            if (Map.LookupTile((int)X + x, (int)Y + y, out var tile) && tile.OccupiedObject is Wall) {
                _modelRotation = MathHelper.DegreesToRadians(rotation);
                _needsWall = false;
                return;
            }
        }
    }

    public override void Draw(List<EntityVertexData> targets, double time) {
        if (_needsWall) {
            FindWall();
            if (_needsWall) {
                return;
            }
        }

        RenderState.SetPosition(new Vector3(Position, Z));
        Render.DrawModel(new VertexModel(RenderState.Position, RenderState.Texture, new Vector3(_modelRotation, RenderInfo.SortId, SizeRatio)));
    }

    public override void DrawShadow() { }
}
