using Alloy.Common;
using Alloy.Content;
using Alloy.Engine.Graphics;
using Alloy.UiLib.Data;

namespace Alloy.ContentReader;

public static class ContentLoader {

    private static string _folder;

    public static void Init(string folder) {
        _folder = folder;
    }

    public static SpriteAtlas LoadAtlas(string path, IAtlasLoader atlasLoader = null) {
        using var reader = new BinaryReader(new MemoryStream(File.ReadAllBytes(Path.CombineAlt(_folder, path))));
        return SpriteAtlas.Read(reader, atlasLoader ?? new DefaultAtlasLoader());
    }

    public static FontAtlas LoadFontAtlas(string path, IFontAtlasLoader fontLoader = null) {
        using var reader = new BinaryReader(new MemoryStream(File.ReadAllBytes(Path.CombineAlt(_folder, path))));
        return FontAtlas.Read(reader, fontLoader ?? new DefaultFontAtlasLoader());
    }
}