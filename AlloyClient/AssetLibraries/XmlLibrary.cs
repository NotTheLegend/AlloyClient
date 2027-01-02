using System.Collections.Generic;
using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Assets;

namespace AlloyClient.AssetLibraries;

public static class GroundLibrary {
    public static readonly Dictionary<ushort, GroundProperties> TypeToGroundProps = new();
    public static readonly Dictionary<ushort, TextureData> TypeToTextureData = new();
    public static readonly Dictionary<string, ushort> IdToTileType = new();
}

public static class ItemLibrary {
    public static readonly Dictionary<int, DyeProperties> TypeToDye = new();
    public static readonly Dictionary<int, DyeProperties> IdToDyeTexture = new();
    
    public static AtlasData LookupDye(int id) => IdToDyeTexture.TryGetValue(id, out var dye) ? dye.Texture : new AtlasData();
}

public static class ObjectLibrary {
    public static readonly Dictionary<ushort, ObjectProperties> TypeToObjectProps = new();
    public static readonly Dictionary<ushort, PlayerProperties> TypeToClassProps = new();
    public static readonly List<Tuple<ushort, ushort>> TypeToSkins = new(); // ???
    public static readonly Dictionary<ushort, TextureData> TypeToTextureData = new();

    public static readonly Dictionary<string, ushort> IdToObjectType = new();

    public static readonly List<ushort> HexableTypes = []; // what hexed players can look like

    public static readonly Dictionary<ushort, ItemDesc> TypeToItem = new(); // move items to ItemLibrary, they shouldnt be in any object library lookups

    public static ItemDesc GetItem(ushort type) => TypeToItem.GetValueOrDefault(type); // null for no item, or one that isn't known
}

public static class EquipmentSetLibrary {
    public static readonly List<EquipmentSetProperties> Sets = []; // make dict, set items have a lookup id for sets, also move to item lib
}

public static class RegionLibrary {
    public static readonly SortedDictionary<byte, RegionProperties> TypeToRegion = []; // ??? why is it sorted
}