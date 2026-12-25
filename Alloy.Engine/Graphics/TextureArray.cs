using Alloy.Common;

namespace Alloy.Engine.Graphics;

public sealed class TextureArray {

    public readonly int Width;

    public readonly int Height;

    public readonly int Layers;

    internal readonly int Handle;

    public TextureArray(int width, int height, int layers) {
        Width = width;
        Height = height;
        Layers = layers;
        Handle = GL.CreateTexture(TextureTarget.Texture2DArray);

        GL.TextureStorage3D(Handle, 1, SizedInternalFormat.Rgba8, width, height, layers);
    }

    public void SetLayer(int layer, ReadOnlySpan<Color> data) {
        ArgumentOutOfRangeException.ThrowIfNegative(layer);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(layer, Layers);
        if (data.Length < Width * Height) {
            throw new ArgumentException($"Layer data has {data.Length} texels, needs {Width * Height}", nameof(data));
        }

        GL.TextureSubImage3D(Handle, 0, 0, 0, layer, Width, Height, 1, PixelFormat.Rgba, PixelType.UnsignedByte, data);
    }

    // Reads them back from the gpu, not for every frame
    public Color[] GetPixels(int layer, int x, int y, int width, int height) {
        var pixels = new Color[width * height];
        GL.GetTextureSubImage(Handle, 0, x, y, layer, width, height, 1, PixelFormat.Rgba, PixelType.UnsignedByte, pixels.Length * 4, pixels);
        return pixels;
    }

    public void Delete() => GL.DeleteTexture(Handle);
}
