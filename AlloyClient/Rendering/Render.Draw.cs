using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using Alloy.Engine.Graphics.Buffers;
using AlloyClient.AssetLibraries;
using AlloyClient.Assets;
using AlloyClient.Game;
using AlloyClient.Rendering.VertexData;
using AlloyClient.Utils;
using OpenTK.Graphics.OpenGL;

namespace AlloyClient.Rendering;

public static partial class Render {
    public static int LastDrawCountTiles;
    public static int LastDrawCountShadows;
    public static int LastDrawCountEntities;
    
    private static int _shadowCount;
    private static int _modelCount;
    private static ModelType _entityModel;

    #region Render Tile

    // first and count are in vertices, 6 per tile
    public static void DrawTileChunks(StorageBuffer<TileData> tiles, ReadOnlySpan<int> first, ReadOnlySpan<int> count, int tileCount) {
        LastDrawCountTiles = tileCount;
        if (first.Length == 0) {
            return;
        }

        _defaultVao.Bind();
        _shaderGround.Apply();
        tiles.BindToIndex(0);
        _shaderGround.SetValue("Height", 0f);

        GL.MultiDrawArrays(PrimitiveType.Triangles, first, count, first.Length);
    }

    /// <summary> Same as <see cref="DrawTileChunks"/>, at the height of the walls </summary>
    public static void DrawTopChunks(StorageBuffer<TileData> tiles, ReadOnlySpan<int> first, ReadOnlySpan<int> count) {
        if (first.Length == 0) {
            return;
        }

        _defaultVao.Bind();
        _shaderGround.Apply();
        tiles.BindToIndex(0);
        _shaderGround.SetValue("Height", 1f);

        GL.MultiDrawArrays(PrimitiveType.Triangles, first, count, first.Length);
    }

    #endregion

    #region Render Shadow

    public static void StartDrawShadow() {
        LastDrawCountShadows = _shadowCount = 0;

        _defaultVao.Bind();
        _shaderShadow.SetValue("ShadowData", _shadowBuffer);
        _shaderShadow.Apply();
    }

    public static void DrawShadow(ShadowData shadow) {
        _shadowData[_shadowCount] = shadow;
        _shadowCount++;

        if (_shadowCount == _shadowData.Length) {
            FlushBufferShadow();
        }
    }

    private static void FlushBufferShadow() {
        _shadowBuffer.SetData(_shadowData.AsSpan(0, _shadowCount), 0);
        
        GL.DrawArrays(PrimitiveType.Triangles, 0, _shadowCount * 6);
        
        LastDrawCountShadows += _shadowCount;
        _shadowCount = 0;
    }

    public static void EndShadowDraw() {
        if (_shadowCount == 0) {
            return;
        }
        
        FlushBufferShadow();
    }

    #endregion

    #region Render Model

    public static void StartDrawModel() {
        LastDrawCountEntities = 0;
        _modelCount = 0;
        
        _shaderModel.Apply();
        _modelVao.Bind();
    }

    /// <summary> See through, so they have to be drawn over everything else and can't hide anything behind them </summary>
    public static bool IsTranslucent(ModelType model) => model is ModelType.LightShaft or ModelType.LightShaftQuad;

    public static void StartDrawTranslucentModel() {
        GL.Enable(EnableCap.CullFace);
        GL.DepthMask(false);
        GL.BlendFunc(BlendingFactor.One, BlendingFactor.OneMinusSrcAlpha);

        _shaderModel.SetValue("Translucent", 1);
        _shaderModel.Apply();
        _modelVao.Bind();
    }

    public static void EndDrawTranslucentModel() {
        _shaderModel.SetValue("Translucent", 0);

        GL.BlendFuncSeparate(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha, BlendingFactor.One, BlendingFactor.OneMinusSrcAlpha); // same as in Main
        GL.DepthMask(true);
        GL.Disable(EnableCap.CullFace);
    }

    public static void SetEntityModel(ModelType model) => _entityModel = model;

    public static void DrawModel(VertexModel vertexModel) {
        _modelData[_modelCount] = vertexModel;
        _modelCount++;

        if (_modelCount == _modelData.Length) {
            FlushBufferModel();
        }
    }

    public static void FlushBufferModel() {
        if (_modelCount < 1) {
            return;
        }
        
        _modelDataBuffer.SetData(_modelData.AsSpan(0, _modelCount));

        var info = ModelLibrary.ModelRenderInfo[_entityModel];
        GL.DrawElementsInstanced(PrimitiveType.Triangles, info.PrimitiveCount * 3, DrawElementsType.UnsignedShort, info.IndexOffset * 2, _modelCount);
        _modelCount = 0;
    }

    #endregion

    #region Render Connected

    /// <summary> Stays on the GPU, only needed again when a connected object changed </summary>
    public static void SetConnectedData(List<VertexConnected> vertices) {
        _connectedCount = vertices.Count;

        if (_connectedCount > _connectedBuffer.Length) {
            _connectedBuffer.Delete();
            _connectedBuffer = new VertexBuffer<VertexConnected>(VertexConnected.VertexStride, _connectedCount * 2);
            _connectedBuffer.BindTo(_connectedVao);
        }

        _connectedBuffer.SetData(vertices.AsReadOnlySpan());
    }

    public static void DrawConnected() {
        if (_connectedCount < 1) {
            return;
        }

        _shaderConnected.Apply();
        _connectedVao.Bind();
        GL.DrawArrays(PrimitiveType.Triangles, 0, _connectedCount);
    }

    #endregion
    
    #region Render Entity

    public static void StartDrawEntity() {
        LastDrawCountEntities = 0;
        
        _defaultVao.Bind();
        _shaderObject.Apply();
        _entityDataBuffer.BindToIndex(0);
    }

    /// <summary> They're opaque, so they don't have to be sorted. Has to be after <see cref="StartDrawEntity"/> </summary>
    public static void StartDrawWalls() {
        GL.DepthMask(true);
        GL.DepthFunc(DepthFunction.Less);
        GL.Disable(EnableCap.Blend);
        GL.ColorMask(true, true, true, false); // same as the opaque pass of the other entities
        _shaderObject.SetValue("RenderPass", 0);
    }

    public static void DrawWalls(StorageBuffer<EntityVertexData> walls, int count) {
        walls.BindToIndex(0);
        GL.DrawArrays(PrimitiveType.Triangles, 0, count * 6);
        LastDrawCountEntities += count;
    }

    public static void EndDrawWalls() {
        GL.DepthFunc(DepthFunction.Lequal);
        GL.Enable(EnableCap.Blend);
        GL.ColorMask(true, true, true, true);
        _entityDataBuffer.BindToIndex(0);
    }

    private static ulong[] _depthKeys = [];
    private static ulong[] _depthKeysTemp = [];

    // <claude-generated/>
    /// <summary>
    /// Sorts far to near (same order as VertexObject.CompareTo) with an LSD radix sort, O(n) instead of O(n log n).
    /// Keys are packed <c>ulong</c>s: high 32 bits the depth, low 32 bits the index. Only the depth bytes are sorted on,
    /// the index just rides along (depth jitter already separates equal depths).
    /// </summary>
    private static ReadOnlySpan<ulong> SortDepthKeys(ReadOnlySpan<EntityVertexData> targets) {
        using var _ = AlloyTrace.Measure(ClientEvents.SortSprites);
        var n = targets.Length;
        if (_depthKeys.Length < n) {
            var size = Math.Max(n, _depthKeys.Length * 2);
            _depthKeys = new ulong[size];
            _depthKeysTemp = new ulong[size];
        }

        var keys = _depthKeys.AsSpan(0, n);
        var temp = _depthKeysTemp.AsSpan(0, n);

        Span<int> counts = stackalloc int[4 * 256]; // one histogram per depth byte
        counts.Clear();

        for (var i = 0; i < n; i++) {
            // + 0f turns -0 into +0 so both zeros compare equal
            var bits = BitConverter.SingleToUInt32Bits(targets[i].SortId + 0f);
            // flip so unsigned order matches float order, then invert for descending
            var depth = ~((bits & 0x8000_0000u) != 0 ? ~bits : bits | 0x8000_0000u);
            keys[i] = ((ulong)depth << 32) | (uint)i;

            counts[(int)(depth & 0xFF)]++;
            counts[256 + (int)((depth >> 8) & 0xFF)]++;
            counts[512 + (int)((depth >> 16) & 0xFF)]++;
            counts[768 + (int)(depth >> 24)]++;
        }

        for (var pass = 0; pass < 4; pass++) {
            var count = counts.Slice(pass * 256, 256);
            var shift = 32 + pass * 8;

            // every key has the same byte here, nothing to reorder
            if (count[(int)((keys[0] >> shift) & 0xFF)] == n) {
                continue;
            }

            var offset = 0;
            for (var b = 0; b < 256; b++) {
                var c = count[b];
                count[b] = offset;
                offset += c;
            }

            foreach (var key in keys) {
                temp[count[(int)((key >> shift) & 0xFF)]++] = key;
            }

            var swap = keys;
            keys = temp;
            temp = swap;
        }

        return keys;
    }

    public static void FlushBufferEntity(List<EntityVertexData> targets) {
        if (targets.Count < 1) return;

        var span = CollectionsMarshal.AsSpan(targets);
        var keys = SortDepthKeys(span);

        using var _ = AlloyTrace.Measure(ClientEvents.FlushSprites);
        var chunkSize = _entityData.Length;
        var chunks = (span.Length + chunkSize - 1) / chunkSize;

        for (var i = 0; i < chunks; i++) {
            var start = i * chunkSize;
            var len = Math.Min(chunkSize, span.Length - start);

            // Gather this chunk in depth order, one copy per object instead of moving them during the sort
            for (var j = 0; j < len; j++) {
                _entityData[j] = span[(int)(uint)keys[start + j]]; // low 32 bits are the index
            }
            _entityDataBuffer.SetData(_entityData.AsSpan(0, len));

            // Pass 1: opaque pixels only — depth writes ON, no blend

            GL.DepthMask(true);
            GL.DepthFunc(DepthFunction.Less);
            GL.Disable(EnableCap.Blend);
            GL.ColorMask(true, true, true, false); // without blending, soft edges would make the window transparent
            _shaderObject.SetValue("RenderPass", 0);
            GL.DrawArrays(PrimitiveType.Triangles, 0, len * 6);

            // Pass 2: glow/outline pixels only — depth writes OFF, test still rejects hidden glows
            GL.DepthMask(false);
            GL.DepthFunc(DepthFunction.Lequal);
            GL.Enable(EnableCap.Blend);
            GL.ColorMask(true, true, true, true);
            _shaderObject.SetValue("RenderPass", 1);
            GL.DrawArrays(PrimitiveType.Triangles, 0, len * 6);

            // Restore
            GL.DepthMask(true);
        }
    }

    #endregion
}