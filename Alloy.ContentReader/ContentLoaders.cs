using System.Runtime.InteropServices;
using Alloy.Common;
using Alloy.Content;
using Alloy.Engine.Graphics;
using Alloy.UiLib.Core;

namespace Alloy.ContentReader;

public interface ITextureLoader {
    TextureArray Textures { get; }
}

public interface IAtlasLoader : ILayerLoader, ITextureLoader;

public interface IFontAtlasLoader : IFontLoader, ITextureLoader;

public sealed class DefaultAtlasLoader : IAtlasLoader {

    public TextureArray Textures { get; private set; }

    public void Begin(int width, int height, int layerCount) => Textures = new TextureArray(width, height, layerCount);

    public void SetLayer(int index, ReadOnlySpan<byte> rgba) => Textures.SetLayer(index, MemoryMarshal.Cast<byte, Color>(rgba));
}

public class DefaultFontAtlasLoader : IFontAtlasLoader {

    public TextureArray Textures { get; private set; }

    public void Begin(int width, int height, int layerCount) => Textures = new TextureArray(width, height, layerCount);

    public void SetLayer(int index, ReadOnlySpan<byte> rgba) => Textures.SetLayer(index, MemoryMarshal.Cast<byte, Color>(rgba));

    public bool IsValidEnum(int value) => Enum.IsDefined((FontType) value);
}