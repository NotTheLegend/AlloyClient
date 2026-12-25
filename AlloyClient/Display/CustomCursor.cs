using System.Linq;
using System.Runtime.InteropServices;
using Alloy.UiLib.Core;
using Alloy.UiLib.Data;
using AlloyClient.Utils;
using OpenTK.Platform;
using OpenTK.Platform.Native.X11;

namespace AlloyClient.Display;

public static class CustomCursor {

    private const int Hotspot = 15;

    public static int Count => _cursors.Length;

    private static CursorHandle _normal;
    private static CursorHandle[] _cursors;
    private static AtlasData[] _sprites;

    public static void Load() {
        _normal = Toolkit.Cursor.Create(SystemCursorType.Default);
        _sprites = GetSprites("cursors");
        _cursors = (Toolkit.Cursor is X11CursorComponent ? GetSprites("cursorsPreMult") : _sprites).Select(Create).ToArray();
    }

    public static TextureInfo GetTexture(int index) => TextureHelper.Create(_sprites[index], TextureType.GameAtlas, false);

    private static AtlasData[] GetSprites(string sheet) => Main.Atlas.GetAtlasData(sheet).Where(data => data.HasArea).ToArray();

    public static void Apply(WindowHandle window) {
        var index = Settings.Cursor.Value;
        Toolkit.Window.SetCursor(window, index >= 0 && index < Count ? _cursors[index] : _normal);
    }

    private static CursorHandle Create(AtlasData data) {
        data.RemovePadding();
        var (width, height) = (data.RawW(), data.RawH());
        var pixels = Main.Atlas.Textures.GetPixels(data.Index, data.RawU(), data.RawV(), width, height);
        return Toolkit.Cursor.Create(width, height, MemoryMarshal.AsBytes(pixels.AsSpan()), Hotspot, Hotspot);
    }
}
