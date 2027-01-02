using System.Collections.Generic;
using System.IO;
using System.Linq;
using AlloyClient.Logging;
using AlloyClient.Rendering.VertexData;
using Microsoft.Extensions.Logging;

namespace AlloyClient.AssetLibraries;

public enum ModelType {
    Null,
    BigCube,
    BrokenPillar,
    CandyColBroken,
    CandyColWhole,
    CandyDoughnut1,
    CandyDoughnut2,
    CandyDoughnut3,
    CandyDoughnut4,
    CloningVat,
    Column,
    ColumnOneandaHalf,
    Crate,
    Cube,
    Dodecahedron,
    FourHighWall,
    GasEmitter,
    Gate,
    GateEnd1,
    GateEnd2,
    GateEntry,
    GateEntry2,
    Icosahedron,
    Jacko,
    LabTank,
    LargeMonument1,
    LargeMonument2,
    LargeMonument3,
    LightShaft,
    LightShaftQuad,
    MonsterTank1,
    MonsterTank2,
    MonsterTank3,
    MonsterTank4,
    Monument1,
    Monument2,
    Monument3,
    Obelisk,
    Octahedron,
    OryxCage,
    OryxDoor,
    OryxHungCage,
    OryxWall,
    PetUpgraderObj,
    Pillar,
    Pyramid,
    Sign,
    Squatty3Side,
    Table,
    TableEdge,
    Tesla,
    Tetrahedron,
    ThreeSideCube,
    Tower,
    TwoHighWall,
    Web,
    PbTile,
    PbObject,
    PbWall,
    PbDoubleWall,
    PbDoubleWall2,
    PbTripleWall,
    Connected,
    
    Count
}

public readonly struct ModelInfo(int index, int count, float height) {
    public readonly int IndexOffset = index;
    public readonly int PrimitiveCount = count;
    public readonly float Height = height;
}

public static class ModelLibrary {
    private static readonly ILogger Logger = ILogger.CreateLogger(nameof(ModelLibrary));
    
    public static readonly Dictionary<ModelType, ModelInfo> ModelRenderInfo = [];

    public static ReadOnlySpan<VertexBase> Vertices => _vertices;
    public static ReadOnlySpan<ushort> Indices => _indices;

    private static VertexBase[] _vertices;
    private static ushort[] _indices;

    private static readonly List<VertexBase> TempVertices = [];
    private static readonly List<ushort> TempIndices = [];

    public static void Load() {
        LoadPrebuilt();
        
        var models = Directory.GetFiles("Content/Objects", "*.bin");

        foreach (var file in models) {
            var name = Path.GetFileNameWithoutExtension(file);
            
            ModelType type;
            try {
                type = Enum.Parse<ModelType>(name);
            } catch {
                Logger.Error($"Failed to parse model type: {name}");
                continue;
            }

            var mesh = MeshData.Read(File.ReadAllBytes(file), type);
            if (type == ModelType.Web) { // it's only a triangle, and has to be visible from both sides
                mesh.IndexBuffer = [..mesh.IndexBuffer, ..mesh.IndexBuffer.Reverse()];
            }

            ParseModel(mesh, true);
        }

        _vertices = TempVertices.ToArray();
        _indices = TempIndices.ToArray();
    }

    private static void ParseModel(MeshData mesh, bool fbx = false) {
        var count = mesh.IndexBuffer.Length / 3;
        var indexOffset = TempIndices.Count;
        var vertexOffset = TempVertices.Count;
        
        foreach (var index in mesh.IndexBuffer) {
            TempIndices.Add((ushort)(vertexOffset + index));
        }
        
        var height = 0f;
        foreach (var vertex in mesh.VertexBuffer) {
            height = Math.Max(height, vertex.Position.Z);
            TempVertices.Add(vertex.ToBaseVertex(fbx));
        }
        
        ModelRenderInfo[mesh.ModelType] = new ModelInfo(indexOffset, count, height);
    }
    
    private struct MeshData(VertexData[] vertexBuffer, ushort[] indexBuffer, ModelType modelType, bool hasUV) {
        public VertexData[] VertexBuffer = vertexBuffer;
        public ushort[] IndexBuffer = indexBuffer;
        public ModelType ModelType = modelType;
        public readonly bool HasUV = hasUV;

        public static MeshData Read(byte[] fileData, ModelType modelType) {
            using var reader = new BinaryReader(new MemoryStream(fileData));

            var len = reader.ReadInt32();
            var indices = new ushort[len];

            for (var i = 0; i < len; i++) {
                indices[i] = (ushort)reader.ReadInt32();
            }

            len = reader.ReadInt32();
            var vertices = new VertexData[len];

            for (var i = 0; i < len; i++) {
                vertices[i] = VertexData.Read(reader);
            }

            var hasUV = reader.ReadBoolean();

            return new MeshData(vertices, indices, modelType, hasUV);
        }
    }
    
    private readonly struct VertexData(Vector3 position, Vector3 normal, Vector2 uv) {
        public readonly Vector3 Position = position;
        public readonly Vector3 Normal = normal;
        public readonly Vector2 UV = uv;

        public VertexData(Vector3 position, Vector2 uv) : this(position, Vector3.Zero, uv) { }

        public static VertexData Read(BinaryReader reader) => new(reader.ReadVector3(), reader.ReadVector3(), reader.ReadVector2());
    }

    private static VertexBase ToBaseVertex(this VertexData vertex, bool fbx) {
        if (fbx) { // fbx uv is mirrored on Y and normals point inwards, cbf to re-export models to fix
            return new VertexBase(vertex.Position, new Vector2(vertex.UV.X, 1 - vertex.UV.Y), -vertex.Normal);
        }
        
        return new VertexBase(vertex.Position, vertex.UV, vertex.Normal);
    }

    #region PrebuiltModels

    private static void LoadPrebuilt() {
        ParseModel(FlatSquare());
        ParseModel(GameObject());
    }

    private static MeshData FlatSquare() {
        var mesh = new MeshData {
            VertexBuffer = [
                new VertexData(new Vector3(0, 0, 0), new Vector2(0, 0)), // TL
                new VertexData(new Vector3(1, 0, 0), new Vector2(1, 0)), // TR
                new VertexData(new Vector3(1, 1, 0), new Vector2(1, 1)), // BL
                new VertexData(new Vector3(0, 1, 0), new Vector2(0, 1)) // BR
            ],
            IndexBuffer = [0, 1, 2, 0, 2, 3],
            ModelType = ModelType.PbTile
        };
        return mesh;
    }
    
    private static MeshData GameObject() {
        var mesh = new MeshData {
            VertexBuffer = [
                new VertexData(new Vector3(-0.5f, -0.5f, 0), new Vector2(0, 0)), // TL
                new VertexData(new Vector3(0.5f, -0.5f, 0), new Vector2(1, 0)), // TR
                new VertexData(new Vector3(0.5f, 0.5f, 0), new Vector2(1, 1)), // BL
                new VertexData(new Vector3(-0.5f, 0.5f, 0), new Vector2(0, 1)) // BR
            ],
            IndexBuffer = [0, 1, 2, 0, 2, 3],
            ModelType = ModelType.PbObject
        };
        return mesh;
    }

    #endregion
}