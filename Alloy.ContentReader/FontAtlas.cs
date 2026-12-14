using Alloy.Content;
using Alloy.Engine.Graphics;
using Alloy.UiLib.Data;

namespace Alloy.ContentReader;

public class FontAtlas {

    public readonly TextureArray Textures;
    private readonly Dictionary<string, FontFamily> _families;
    
    public IReadOnlyDictionary<string, FontFamily> Families => _families;

    private FontAtlas(TextureArray textures, Dictionary<string, FontFamily> families) {
        Textures = textures;
        _families = families;
    }

    public FontFamily GetFont(string name) => _families.TryGetValue(name, out var family) ? family : throw new KeyNotFoundException($"No font family '{name}' in the font atlas, it has: {string.Join(", ", _families.Keys)}");

    public bool TryGetFont(string name, out FontFamily family) => _families.TryGetValue(name, out family);
    
    internal static FontAtlas Read(BinaryReader reader, IFontAtlasLoader loader) {
        var file = FontAtlasData.Read(reader, loader);

        var families = new Dictionary<string, FontFamily>(file.Families.Length, StringComparer.OrdinalIgnoreCase);
        foreach (var data in file.Families) {
            families[data.Name] = FontFamily.FromData(data);
        }

        return new FontAtlas(loader.Textures, families);
    }
}
