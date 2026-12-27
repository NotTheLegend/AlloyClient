namespace AlloyClient.Rendering;

public enum EntityVertexType {
    GameObject = 0,
    Model = 1,
    Wall = 2,
    Text = 3,
    Bar = 4,
    Effect = 5,
    Projectile = 6, // same as GameObject, but its glow isn't cut at the bottom
    Ground = 7 // flat on the floor, fills its tile
}

public struct EntityVertexInfo {

    private Vector4 _data;
    
    public float SortId {
        get => _data.Z;
        set => _data.Z = value;
    }
    
    public float Alpha {
        get => _data.W;
        set => _data.W = value;
    }

    public Vector2 SortIdAlpha => _data.Zw;

    public EntityVertexInfo(EntityVertexType type, bool shade) {
        _data = new Vector4((float)type, shade.GetHashCode(), 0f, 1f);
    }
    
    public EntityVertexInfo(EntityVertexType type, bool shade, float sortId, float alpha) {
        _data = new Vector4((float)type, shade.GetHashCode(), sortId, alpha);
    }

    public static explicit operator Vector4(EntityVertexInfo info) => info._data;
    
    public static explicit operator Vector2(EntityVertexInfo info) => info._data.Zw;
}