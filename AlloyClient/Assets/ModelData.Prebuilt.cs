namespace AlloyClient.Assets;

public static partial class ModelData {
    private static void LoadPrebuilt() {
        ParseModel(FlatSquare());
        ParseModel(GameObject());
        
        // TODO: Add all models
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
}