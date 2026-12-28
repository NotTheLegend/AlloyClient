using Alloy.Common;

namespace Alloy.Engine.Graphics;

public sealed class Texture {
    
    public readonly int Width;
    
    public readonly int Height;
    
    internal readonly int Handle;
    
    public Texture(ReadOnlySpan<Color> data, int width, int height) {
        Width = width;
        Height = height;
        Handle = GL.CreateTexture(TextureTarget.Texture2D);
        
        GL.TextureStorage2D(Handle, 1, SizedInternalFormat.Rgba8, width, height);
        GL.TextureSubImage2D(Handle, 0, 0, 0, width, height, PixelFormat.Rgba, PixelType.UnsignedByte, data);
    }
    
    public Texture(int width, int height) {
        Width = width;
        Height = height;
        Handle = GL.CreateTexture(TextureTarget.Texture2D);
        GL.TextureStorage2D(Handle, 1, SizedInternalFormat.Rgba8, width, height);
    }

    public void SetData(ReadOnlySpan<Color> data, Vector4i rect) => GL.TextureSubImage2D(Handle, 0, rect.X, rect.Y, rect.Z, rect.W, PixelFormat.Rgba, PixelType.UnsignedByte, data);

    // What has been drawn so far, from the bottom left. It can't be bigger than the window
    public void CopyFromScreen() => GL.CopyTextureSubImage2D(Handle, 0, 0, 0, 0, 0, Width, Height);

    public void Delete() => GL.DeleteTexture(Handle);

    public void Clear(Color color) => GL.ClearTexImage(Handle, 0, PixelFormat.Rgba, PixelType.UnsignedByte, new ReadOnlySpan<Color>(in color));

    public void SetData(ReadOnlySpan<Color> data, int width, int height) => GL.TextureSubImage2D(Handle, 0, 0, 0, width, height, PixelFormat.Rgba, PixelType.UnsignedByte, data);
}