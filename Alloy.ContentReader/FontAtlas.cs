using Alloy.Common;
using Alloy.Engine.Graphics;
using Alloy.UiLib.Data;
using ReFuel.Stb;

namespace Alloy.ContentReader;

public class FontAtlas {

    public static readonly int Padding = 1;
    public static readonly int AtlasSize = 2048;
    
    public readonly TextureArray Textures;
    private readonly Dictionary<string, FontFamily> _families;
    
    public IReadOnlyDictionary<string, FontFamily> Families => _families;

    private FontAtlas(TextureArray textures, Dictionary<string, FontFamily> families) {
        Textures = textures;
        _families = families;
    }

    public FontFamily GetFont(string name) => _families.TryGetValue(name, out var family) ? family : throw new KeyNotFoundException($"No font family '{name}' in the font atlas, it has: {string.Join(", ", _families.Keys)}");

    public bool TryGetFont(string name, out FontFamily family) => _families.TryGetValue(name, out family);
    
    internal static FontAtlas Read(BinaryReader reader) {
        var size = reader.ReadInt32();
        var sheetCount = reader.ReadInt32();
        var textures = new TextureArray(size, size, sheetCount);
        for (var i = 0; i < sheetCount; i++) {
            var png = reader.ReadBytes(reader.ReadInt32());
            using var image = StbImage.Load(png, StbiImageFormat.Rgba);
            if (image.Width != size || image.Height != size) {
                throw new InvalidDataException($"Font sheet {i} is {image.Width}x{image.Height}, expected {size}");
            }

            textures.SetLayer(i, image.AsSpan<Color>());
        }

        var familyCount = reader.ReadInt32();
        var families = new Dictionary<string, FontFamily>(familyCount, StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < familyCount; i++) {
            var family = FontFamily.Read(reader);
            families[family.Name] = family;
        }

        return new FontAtlas(textures, families);
    }
}