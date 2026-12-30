using System.Collections.Generic;

namespace AlloyClient.Ui.MapEditor;

/// <summary> What the tools put on the map </summary>
public sealed class Brush {

    public const int MaxSize = 99;
    public const int MaxChance = 100;

    /// <summary> The only thing that's painted, erased or filled. The rest of the tile stays the same </summary>
    public DrawType DrawType;

    public int Size { get; private set; } // how many tiles it goes in every direction, 0 for a single one
    public int Chance { get; private set; } = 50; // how much of the shape is filled, in percent
    public bool Replace = true; // tiles that already have something of this type

    private readonly ushort[] _elements = [MapTileData.GetEmpty(DrawType.Ground), MapTileData.GetEmpty(DrawType.Objects), MapTileData.GetEmpty(DrawType.Regions)];

    public ushort Element => GetElement(DrawType);
    public bool HasElement => Element != MapTileData.GetEmpty(DrawType);

    public ushort GetElement(DrawType type) => _elements[(int)type];

    public void SetElement(DrawType type, ushort element) => _elements[(int)type] = element;

    public void SetSize(int size) => Size = Math.Clamp(size, 0, MaxSize);

    public void SetChance(int chance) => Chance = Math.Clamp(chance, 1, MaxChance);

    public MapTileData Paint(in MapTileData tile) => !HasElement || !Replace && tile.Has(DrawType) ? tile : tile.With(DrawType, Element);

    /// <summary> Every tile it covers, some of them can be outside of the map </summary>
    public void AddTiles(Vector2i center, List<Vector2i> tiles) {
        for (var y = -Size; y <= Size; y++) {
            for (var x = -Size; x <= Size; x++) {
                if (x * x + y * y <= Size * Size) {
                    tiles.Add(center + new Vector2i(x, y));
                }
            }
        }
    }
}
