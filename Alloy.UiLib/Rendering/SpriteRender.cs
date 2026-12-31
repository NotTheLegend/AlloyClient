using System;
using Alloy.Common;
using Alloy.Engine.Graphics;
using Alloy.Engine.Graphics.Buffers;
using OpenTK.Graphics.OpenGL;

namespace Alloy.UiLib.Rendering;

public static class SpriteRender {

    private const int InstanceBufferSize = 1000;
    private const int VertexBufferSize = InstanceBufferSize * 6; // Most sprites are a quad which has 6 vertices

    private static ushort _instanceCount;
    private static SpriteInstanceData[] _instanceData; 
    private static StorageBuffer<SpriteInstanceData> _instanceBuffer;
    
    private static int _vertexCount;
    private static VertexUi[] _vertices;
    private static VertexBuffer<VertexUi> _vertexBuffer;
    
    private static VertexArrayObject _vao;

    internal static void Init() {
        _instanceData = new SpriteInstanceData[InstanceBufferSize];
        _instanceBuffer = new StorageBuffer<SpriteInstanceData>(InstanceBufferSize);

        _vertices = new VertexUi[VertexBufferSize];
        _vertexBuffer = new VertexBuffer<VertexUi>(VertexUi.VertexStride, VertexBufferSize);

        _vao = new VertexArrayObject();
        
        _vertexBuffer.BindTo(_vao);
        
        GL.BindVertexArray(0);
    }

    internal static void StartDraw() {
        _vao.Bind();
        _instanceBuffer.BindToIndex(0);
        
        UiRender.UiShader.Apply();
        
        GL.Disable(EnableCap.DepthTest);
        GL.Disable(EnableCap.StencilTest);

        // Ui.vert writes the scissor rect into 4 clip distances
        GL.Enable(EnableCap.ClipDistance0);
        GL.Enable(EnableCap.ClipDistance1);
        GL.Enable(EnableCap.ClipDistance2);
        GL.Enable(EnableCap.ClipDistance3);

        _instanceCount = 0;
        _vertexCount = 0;
    }

    internal static void Draw(in SpriteInstanceData data, ReadOnlySpan<VertexUi> vertices) {
        while (vertices.Length > VertexBufferSize) { // very long texts don't fit in one batch
            Draw(data, vertices[..VertexBufferSize]);
            vertices = vertices[VertexBufferSize..];
        }

        if (_instanceCount + 1 > InstanceBufferSize ||  _vertexCount + vertices.Length > VertexBufferSize) {
            Flush();
        }
        
        _instanceData[_instanceCount] = data;
        var instanceId = _instanceCount++;

        // Copy first, then stamp the id into the batch copy (keeps the object's own buffer untouched)
        var dest = _vertices.AsSpan(_vertexCount, vertices.Length);
        vertices.CopyTo(dest);
        for (var i = 0; i < dest.Length; i++) {
            dest[i].InstanceId = instanceId;
        }
        
        _vertexCount += vertices.Length;
        
        UiRender.LastRenderCount++;
    }

    internal static void EndDraw() {
        Flush();

        GL.Disable(EnableCap.ClipDistance0);
        GL.Disable(EnableCap.ClipDistance1);
        GL.Disable(EnableCap.ClipDistance2);
        GL.Disable(EnableCap.ClipDistance3);

        GL.BindVertexArray(0);
    }

    private static void Flush() {
        if (_vertexCount == 0) {
            return;
        }

        using var _ = AlloyTrace.Measure(UiLibEvents.Flush);
        _instanceBuffer.SetData(_instanceData.AsSpan(0, _instanceCount));
        _vertexBuffer.SetData(_vertices.AsSpan(0, _vertexCount));
        
        GL.DrawArrays(PrimitiveType.Triangles, 0, _vertexCount);
        
        _instanceCount = 0;
        _vertexCount = 0;
    }
}