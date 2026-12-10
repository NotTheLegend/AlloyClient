using System;
using System.Runtime.InteropServices;
using Alloy.Common;
using Alloy.Engine.Graphics.Buffers;
using Alloy.UiLib.Extra;
using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;

namespace Alloy.UiLib.Rendering;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct SpriteInstanceData(SpriteVertexMatrix data, Vector2 info, Vector4 scissor, Vector4 extra1, Vector4 extra2, ColorTransform colorTransform) : IBufferData<SpriteInstanceData> {

    // Vertex Changes
    public Vector2 VertexScale = data.Scale;
    public Vector2 VertexRotation = new(MathF.Cos(data.Rotation), MathF.Sin(data.Rotation));
    public Vector2 VertexOffset = data.Offset;
    public Vector2 VertexAnchor = data.Anchor;
    
    // Sprite Data
    public uint Padding;
    public uint Padding1;
    public Vector2 Info = info;
    public Vector4 Scissor = scissor;
    public Vector4 Extra1 = extra1;
    public Vector4 Extra2 = extra2;
    public Vector4 ColorMult = colorTransform.Mult;
    public Vector4i ColorAdd = colorTransform.Add; // 0-255 per channel

    public bool Equals(SpriteInstanceData other) =>
        Info.Equals(other.Info) && 
        Scissor.Equals(other.Scissor) && 
        Extra1.Equals(other.Extra1) && 
        Extra2.Equals(other.Extra2) && 
        ColorMult.Equals(other.ColorMult) &&
        ColorAdd.Equals(other.ColorAdd);

    public override bool Equals(object obj) => obj is SpriteInstanceData other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(Info, Scissor, Extra1, Extra2, ColorMult, ColorAdd);
}

internal readonly record struct SpriteVertexMatrix(Vector2 Scale, float Rotation, Vector2 Offset, Vector2 Anchor);

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct VertexUi : IVertexData<VertexUi> {
    
    internal static VertexStride VertexStride { get; } = new([
        new ElementFormat(0, VertexAttribType.Float, FormatType.Vector2),
        new ElementFormat(1, VertexAttribType.Float, FormatType.Vector2),
        new ElementFormat(5, VertexAttribType.Float, FormatType.Vector2), // Extra, offsets follow this order so it matches the field order
        new ElementFormat(2, VertexAttribType.UnsignedInt, FormatType.Default),
        new ElementFormat(3, VertexAttribType.UnsignedInt, FormatType.Default),
        new ElementFormat(6, VertexAttribType.UnsignedInt, FormatType.Default), // ColorChannel3
        new ElementFormat(4, VertexAttribType.UnsignedInt, FormatType.Default),
    ]);
    
    public Vector2 Position;
    public Vector2 Uv;
    /// <summary>
    /// Per vertex data for texture types that need more than a uv (e.g. Vector: x = edge distance, y = curve mode)
    /// </summary>
    public Vector2 Extra;
    public Color ColorChannel1 = Color.White;
    public Color ColorChannel2 = Color.Transparent;
    /// <summary>
    /// Third per vertex colour for texture types that need it (e.g. Vector: glow colour)
    /// </summary>
    public Color ColorChannel3 = Color.Transparent;
    internal uint InstanceId;
    
    public (Vector2, Vector2) PositionUv { set { Position = value.Item1; Uv = value.Item2; } }

    public VertexUi() {
        Position = Vector2.Zero;
        Uv = Vector2.Zero;
        Extra = Vector2.Zero;
        ColorChannel1 = Color.White;
        ColorChannel2 = Color.Transparent;
        ColorChannel3 = Color.Transparent;
        InstanceId = 0;
    }
    
    public VertexUi(Vector2 pos) : this(pos, Vector2.Zero, Color.White, Color.Transparent) {}
    
    public VertexUi(Vector2 pos, Vector2 uv) : this(pos, uv, Color.White, Color.Transparent) {}
    
    public VertexUi(Vector2 pos, Color colorChannel1) : this(pos, Vector2.Zero, colorChannel1, Color.Transparent) {}
    
    public VertexUi(Vector2 pos, Color colorChannel1, Color colorChannel2) : this(pos, Vector2.Zero, colorChannel1, colorChannel2) {}
    
    public VertexUi(Vector2 pos, Vector2 uv, Color colorChannel1) : this(pos, uv, colorChannel1, Color.Transparent) {}

    public VertexUi(Vector2 pos, Vector2 uv, Color colorChannel1, Color colorChannel2) {
        Position = pos;
        Uv = uv;
        ColorChannel1 = colorChannel1;
        ColorChannel2 = colorChannel2;
    }
    
    public bool Equals(VertexUi other) =>
        Position.Equals(other.Position) && 
        Uv.Equals(other.Uv) && 
        Extra.Equals(other.Extra) && 
        ColorChannel1.Equals(other.ColorChannel1) && 
        ColorChannel2.Equals(other.ColorChannel2) && 
        ColorChannel3.Equals(other.ColorChannel3) && 
        InstanceId == other.InstanceId;

    public override bool Equals(object obj) => obj is VertexUi other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(Position, Uv, Extra, ColorChannel1, ColorChannel2, ColorChannel3, InstanceId);

    public static bool operator ==(VertexUi left, VertexUi right) => left.Equals(right);

    public static bool operator !=(VertexUi left, VertexUi right) => !(left == right);
}