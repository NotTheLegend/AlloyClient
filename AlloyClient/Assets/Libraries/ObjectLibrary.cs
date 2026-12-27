using System.Collections.Generic;
using AlloyClient.Assets.XmlStructs;

namespace AlloyClient.Assets.Libraries;

public static class ObjectLibrary {
    public static readonly Dictionary<ushort, ObjectProperties> TypeToObjectProps = new();
    public static readonly Dictionary<ushort, PlayerProperties> TypeToClassProps = new();
    public static readonly List<Tuple<ushort, ushort>> TypeToSkins = new();
    public static readonly Dictionary<ushort, TextureData> TypeToTextureData = new();

    public static readonly Dictionary<string, ushort> IdToObjectType = new();

    public static readonly List<ushort> HexableTypes = []; // what hexed players can look like

    public static readonly Dictionary<ushort, ItemDesc> TypeToItem = new();

    public static ItemDesc GetItem(ushort type) => TypeToItem.GetValueOrDefault(type); // null for no item, or one that isn't known

    // The top byte is the type, the rest is a color or the index of a textile
    public static AtlasData GetDye(int id) {
        var value = id & 0xFFFFFF;
        return (id >>> 24) switch {
            1 => AtlasData.FromColor(Color.RGB((uint)value)),
            4 => GetTextile("textile4x4", value),
            5 => GetTextile("textile5x5", value),
            9 => GetTextile("textile9x9", value),
            10 => GetTextile("textile10x10", value),
            _ => new AtlasData()
        };
    }

    private static AtlasData GetTextile(string sheet, int index) {
        var uv = Main.Atlas.GetAtlasData(sheet, index);
        if (uv.HasArea) {
            uv.RemovePadding(); // they repeat
        }
        return uv;
    }
}