namespace AlloyClient.Ui.MapEditor;

public enum DrawType {
    Ground,
    Objects,
    Regions
}

/// <summary> One tile of a map that's being edited </summary>
/// <param name="Config"> The settings of the object, see <see cref="ObjectConfig"/>. Null without any </param>
/// <param name="Terrain"> Can't be edited, but the file has it </param>
/// <param name="Elevation"> Same </param>
public readonly record struct MapTileData(ushort Ground, ushort Object, string Config, byte Region, byte Terrain, byte Elevation) {

    public static readonly MapTileData Empty = new(Const.DefaultTile, 0, null, 0, 0, 0);

    /// <summary> What a tile has when there's nothing of that type </summary>
    public static ushort GetEmpty(DrawType type) => type == DrawType.Ground ? Const.DefaultTile : (ushort)0;

    public ushort Get(DrawType type) => type switch {
        DrawType.Ground => Ground,
        DrawType.Objects => Object,
        _ => Region
    };

    public bool Has(DrawType type) => Get(type) != GetEmpty(type);

    public MapTileData With(DrawType type, ushort element) => type switch {
        DrawType.Ground => this with { Ground = element },
        DrawType.Objects => this with { Object = element, Config = null }, // the settings belonged to the old one
        _ => this with { Region = (byte)element }
    };

    public MapTileData Without(DrawType type) => With(type, GetEmpty(type));
}
