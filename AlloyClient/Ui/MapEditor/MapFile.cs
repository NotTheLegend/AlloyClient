using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using AlloyClient.Assets.Libraries;

namespace AlloyClient.Ui.MapEditor;

/// <summary> Reads and writes .wmap and .jm files, the server uses the same ones </summary>
public static class MapFile {

    public const string WMapExtension = "wmap";
    public const string JsonExtension = "jm";
    public const string OldJsonExtension = "jmap"; // same as .jm

    private const byte ElevationInTiles = 1; // the versions of .wmap
    private const byte ElevationInCells = 2; // for maps where too many tiles would only be different because of it
    private const int MaxTiles = short.MaxValue; // the server reads signed ones
    private const int MaxTextLength = 127; // the length has to fit in a single byte for the server
    private const int BufferSize = 1 << 16;
    private const ushort OldEmptyGround = 0xFFFF; // what realm-studio used

    /// <param name="unknown"> The ids of everything that doesn't exist, those aren't on the map </param>
    public static MapModel Load(string path, out HashSet<string> unknown) {
        unknown = [];
        var name = Path.GetFileNameWithoutExtension(path);
        var data = File.ReadAllBytes(path);
        var map = path.EndsWith("." + WMapExtension, StringComparison.OrdinalIgnoreCase) ? ReadWMap(name, data, unknown) : ReadJson(name, data, unknown);
        map.Path = path;
        return map;
    }

    private static void CheckSize(int width, int height) {
        if (MapModel.GetSizeError(width, height) is { } error) {
            throw new InvalidDataException(error);
        }
    }

    private static ushort GetObjectType(string id, HashSet<string> unknown) {
        if (string.IsNullOrEmpty(id)) {
            return 0;
        }

        if (!ObjectLibrary.IdToObjectType.TryGetValue(id, out var type)) {
            unknown.Add(id);
        }

        return type;
    }

    #region WMap

    private static MapModel ReadWMap(string name, byte[] file, HashSet<string> unknown) {
        var version = file[0];
        if (version > ElevationInCells) {
            throw new InvalidDataException($"Unknown version: {version}");
        }

        using var reader = new BinaryReader(new BufferedStream(new ZLibStream(new MemoryStream(file, 1, file.Length - 1), CompressionMode.Decompress), BufferSize), Encoding.UTF8);

        var tiles = new MapTileData[reader.ReadUInt16()];
        for (var i = 0; i < tiles.Length; i++) {
            var ground = reader.ReadUInt16();
            var objectType = GetObjectType(reader.ReadString(), unknown);
            var config = reader.ReadString();
            var terrain = reader.ReadByte();
            var region = reader.ReadByte();
            var elevation = version == ElevationInTiles ? reader.ReadByte() : (byte)0;
            tiles[i] = new MapTileData(ground == OldEmptyGround ? Const.DefaultTile : ground, objectType, config == "" ? null : config, region, terrain, elevation);
        }

        var width = reader.ReadInt32();
        var height = reader.ReadInt32();
        CheckSize(width, height);

        var grid = new TileGrid(width, height);
        var ids = Array.ConvertAll(tiles, tile => grid.Palette.GetId(tile));
        for (var y = 0; y < height; y++) {
            for (var x = 0; x < width; x++) {
                var index = reader.ReadUInt16();
                grid.SetId(x, y, version == ElevationInCells ? grid.Palette.GetId(tiles[index] with { Elevation = reader.ReadByte() }) : ids[index]);
            }
        }

        return new MapModel(name, grid);
    }

    public static byte[] WriteWMap(TileGrid map) {
        var version = ElevationInTiles;
        var indices = GetIndices(map, tile => tile, out var tiles);
        if (tiles.Count > MaxTiles) {
            version = ElevationInCells;
            indices = GetIndices(map, tile => tile with { Elevation = 0 }, out tiles);
        }

        CheckTileCount(tiles);

        var file = new MemoryStream();
        file.WriteByte(version);
        using (var writer = new BinaryWriter(new BufferedStream(new ZLibStream(file, CompressionLevel.Optimal, true), BufferSize), Encoding.UTF8)) {
            writer.Write((ushort)tiles.Count);
            foreach (var tile in tiles) {
                writer.Write(tile.Ground);
                WriteText(writer, tile.Object == 0 ? "" : ObjectLibrary.TypeToObjectProps[tile.Object].ObjectId);
                WriteText(writer, tile.Config ?? "");
                writer.Write(tile.Terrain);
                writer.Write(tile.Region);
                if (version == ElevationInTiles) {
                    writer.Write(tile.Elevation);
                }
            }

            writer.Write(map.Width);
            writer.Write(map.Height);
            for (var y = 0; y < map.Height; y++) {
                for (var x = 0; x < map.Width; x++) {
                    var id = map.GetId(x, y);
                    writer.Write((ushort)indices[id]);
                    if (version == ElevationInCells) {
                        writer.Write(map.Palette[id].Elevation);
                    }
                }
            }
        }

        return file.ToArray();
    }

    private static void WriteText(BinaryWriter writer, string text) {
        if (Encoding.UTF8.GetByteCount(text) > MaxTextLength) {
            throw new InvalidDataException($"Too long: {text}");
        }

        writer.Write(text);
    }

    #endregion

    #region Json

    private static MapModel ReadJson(string name, byte[] file, HashSet<string> unknown) {
        using var json = JsonDocument.Parse(file);
        var root = json.RootElement;
        var width = root.GetProperty("width").GetInt32();
        var height = root.GetProperty("height").GetInt32();
        CheckSize(width, height);

        var tiles = root.GetProperty("dict").EnumerateArray().Select(tile => ReadTile(tile, unknown)).ToArray();

        var grid = new TileGrid(width, height);
        var ids = Array.ConvertAll(tiles, tile => grid.Palette.GetId(tile));
        using var reader = new BinaryReader(new BufferedStream(new ZLibStream(new MemoryStream(root.GetProperty("data").GetBytesFromBase64()), CompressionMode.Decompress), BufferSize));
        for (var y = 0; y < height; y++) {
            for (var x = 0; x < width; x++) {
                grid.SetId(x, y, ids[BinaryPrimitives.ReverseEndianness(reader.ReadUInt16())]);
            }
        }

        return new MapModel(name, grid);
    }

    private static MapTileData ReadTile(JsonElement json, HashSet<string> unknown) {
        var tile = MapTileData.Empty;
        if (GetText(json, "ground") is { } ground) {
            if (GroundLibrary.IdToTileType.TryGetValue(ground, out var type)) {
                tile = tile with { Ground = type };
            } else {
                unknown.Add(ground);
            }
        }

        if (GetFirst(json, "objs") is { } entity) {
            var config = GetText(entity, "name");
            tile = tile with { Object = GetObjectType(GetText(entity, "id"), unknown), Config = config == "" ? null : config };
        }

        if (GetFirst(json, "regions") is { } region) {
            tile = tile with { Region = GetRegionType(GetText(region, "id"), unknown) };
        }

        if (json.TryGetProperty("terrain", out var terrain) && terrain.ValueKind == JsonValueKind.Number && terrain.TryGetByte(out var terrainType)) {
            tile = tile with { Terrain = terrainType };
        }

        return tile;
    }

    private static string GetText(JsonElement json, string property) => json.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static JsonElement? GetFirst(JsonElement json, string property) => json.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Array && value.GetArrayLength() > 0 ? value[0] : null;

    private static byte GetRegionType(string id, HashSet<string> unknown) {
        if (string.IsNullOrEmpty(id)) {
            return 0;
        }

        foreach (var region in RegionLibrary.TypeToRegion.Values) {
            if (region.Id.Replace(' ', '_') == id.Replace(' ', '_')) { // some have the names from the server
                return region.Type;
            }
        }

        unknown.Add(id);
        return 0;
    }

    /// <summary> Doesn't have the elevation </summary>
    public static byte[] WriteJson(TileGrid map) {
        var indices = GetIndices(map, tile => tile with { Elevation = 0 }, out var tiles);
        CheckTileCount(tiles);

        var data = new MemoryStream();
        using (var writer = new BinaryWriter(new BufferedStream(new ZLibStream(data, CompressionLevel.Optimal, true), BufferSize))) {
            for (var y = 0; y < map.Height; y++) {
                for (var x = 0; x < map.Width; x++) {
                    writer.Write(BinaryPrimitives.ReverseEndianness((ushort)indices[map.GetId(x, y)]));
                }
            }
        }

        var file = new MemoryStream();
        using (var writer = new Utf8JsonWriter(file)) {
            writer.WriteStartObject();
            writer.WriteNumber("width", map.Width);
            writer.WriteNumber("height", map.Height);
            writer.WriteStartArray("dict");
            foreach (var tile in tiles) {
                WriteTile(writer, tile);
            }

            writer.WriteEndArray();
            writer.WriteBase64String("data", data.GetBuffer().AsSpan(0, (int)data.Length));
            writer.WriteEndObject();
        }

        return file.ToArray();
    }

    private static void WriteTile(Utf8JsonWriter writer, in MapTileData tile) {
        writer.WriteStartObject();
        if (tile.Has(DrawType.Ground) && GroundLibrary.TypeToGroundProps.TryGetValue(tile.Ground, out var ground)) {
            writer.WriteString("ground", ground.ObjectId);
        }

        if (tile.Has(DrawType.Objects)) {
            writer.WriteStartArray("objs");
            writer.WriteStartObject();
            writer.WriteString("id", ObjectLibrary.TypeToObjectProps[tile.Object].ObjectId);
            if (tile.Config != null) {
                writer.WriteString("name", tile.Config);
            }

            writer.WriteEndObject();
            writer.WriteEndArray();
        }

        if (tile.Has(DrawType.Regions) && RegionLibrary.TypeToRegion.TryGetValue(tile.Region, out var region)) {
            writer.WriteStartArray("regions");
            writer.WriteStartObject();
            writer.WriteString("id", region.Id);
            writer.WriteEndObject();
            writer.WriteEndArray();
        }

        if (tile.Terrain != 0) {
            writer.WriteNumber("terrain", tile.Terrain);
        }

        writer.WriteEndObject();
    }

    #endregion

    /// <summary> Most tiles are the same as many others, the files only have each of them once </summary>
    /// <param name="convert"> What the file can't have is left out, otherwise there'd be more of them than needed </param>
    /// <param name="tiles"> Every different one </param>
    /// <returns> Which of them each id of the palette is. Not every id is still on the map, the others are -1 </returns>
    private static int[] GetIndices(TileGrid map, Func<MapTileData, MapTileData> convert, out List<MapTileData> tiles) {
        var indices = new int[map.Palette.Count];
        Array.Fill(indices, -1);
        var known = new Dictionary<MapTileData, int>();
        tiles = [];
        for (var y = 0; y < map.Height; y++) {
            for (var x = 0; x < map.Width; x++) {
                ref var index = ref indices[map.GetId(x, y)];
                if (index != -1) {
                    continue;
                }

                var tile = convert(map[x, y]);
                if (!known.TryGetValue(tile, out index)) {
                    known[tile] = index = tiles.Count;
                    tiles.Add(tile);
                }
            }
        }

        return indices;
    }

    private static void CheckTileCount(List<MapTileData> tiles) {
        if (tiles.Count > MaxTiles) {
            throw new InvalidDataException($"The map has too many different tiles: {tiles.Count}/{MaxTiles}");
        }
    }
}
