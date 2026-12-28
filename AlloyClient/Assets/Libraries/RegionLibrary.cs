using System.Collections.Generic;
using AlloyClient.Assets.XmlStructs;

namespace AlloyClient.Assets.Libraries;

/// <summary> Only the map editor needs these, the server never says where they are </summary>
public static class RegionLibrary {
    public static readonly SortedDictionary<byte, RegionProperties> TypeToRegion = [];
}
