namespace Alloy.Engine.Graphics;

/// <summary> Something to draw on instead of the window, what was drawn can be used as a texture afterwards </summary>
public sealed class RenderTarget {

    public readonly Texture Texture;

    private readonly int _handle;
    private readonly int _depthHandle;

    public RenderTarget(int width, int height) {
        Texture = new Texture(width, height);

        _depthHandle = GL.CreateRenderbuffer();
        GL.NamedRenderbufferStorage(_depthHandle, InternalFormat.DepthComponent24, width, height);

        _handle = GL.CreateFramebuffer();
        GL.NamedFramebufferTexture(_handle, FramebufferAttachment.ColorAttachment0, Texture.Handle, 0);
        GL.NamedFramebufferRenderbuffer(_handle, FramebufferAttachment.DepthAttachment, RenderbufferTarget.Renderbuffer, _depthHandle);
    }

    /// <summary> Everything is drawn here until <see cref="Unbind"/>. The viewport stays the same </summary>
    public void Bind() => GL.BindFramebuffer(FramebufferTarget.Framebuffer, _handle);

    /// <summary> Back to drawing on the window </summary>
    public static void Unbind() => GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);

    public void Delete() {
        GL.DeleteFramebuffer(_handle);
        GL.DeleteRenderbuffer(_depthHandle);
        Texture.Delete();
    }
}
