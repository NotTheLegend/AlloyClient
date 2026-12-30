using Alloy.Engine.Graphics;
using Alloy.Engine.Graphics.Buffers;
using AlloyClient.Game;
using AlloyClient.Rendering.VertexData;
using OpenTK.Graphics.OpenGL;

namespace AlloyClient.Rendering;

/// <summary> What the map editor shows on the ground that isn't part of the map </summary>
public static partial class Render {

    private const int OverlayBufferSize = 4096;

    private static StorageBuffer<OverlayData> _overlayBuffer; // only made when the editor is opened

    /// <param name="tileSize"> In pixels </param>
    /// <param name="mapTexture"> For <see cref="OverlayKind.Map"/>. It has to be there even without any, two samplers can't use the same texture unit </param>
    public static void DrawOverlays(ReadOnlySpan<OverlayData> overlays, in Camera camera, float tileSize, Sampler mapTexture) {
        _overlayBuffer ??= new StorageBuffer<OverlayData>(OverlayBufferSize);

        GL.Disable(EnableCap.DepthTest);
        GL.Disable(EnableCap.CullFace);

        _shaderOverlay.SetValue("FullMatrix", camera.Matrix);
        _shaderOverlay.SetValue("TileSize", tileSize);
        _shaderOverlay.SetValue("MapTexture", mapTexture);
        _shaderOverlay.Apply();
        _defaultVao.Bind();
        _overlayBuffer.BindToIndex(0);

        while (overlays.Length > 0) {
            var count = Math.Min(overlays.Length, OverlayBufferSize);
            _overlayBuffer.SetData(overlays[..count], 0);
            GL.DrawArrays(PrimitiveType.Triangles, 0, count * 6);
            overlays = overlays[count..];
        }
    }
}
