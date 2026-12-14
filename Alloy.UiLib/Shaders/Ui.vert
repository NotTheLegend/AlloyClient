#version 450 core

uniform mat4 ViewMatrix;

struct InstanceData {
    // Vertex Changes
    vec2 VertexScale;
    vec2 VertexRotation; // (cos, sin)
    vec2 VertexOffset;
    vec2 VertexAnchor;

    // Sprite Data
    uint Padding;
    uint Padding1;
    vec2 Info; // x = texture type, y = alpha
    vec4 Scissor; // pixel space (left, top, right, bottom)
    vec4 Extra1;
    vec4 Extra2;
    vec4 ColorMult;
    ivec4 ColorAdd;
};

layout(std140, binding = 0) readonly buffer InstanceBuffer {
    InstanceData data[];
} instanceBuffer;

layout (location = 0) in vec2 Position;
layout (location = 1) in vec2 UVCoords;
layout (location = 2) in uint TextureSlot;
layout (location = 3) in vec4 Extra;
layout (location = 4) in uint ColorChannel1;
layout (location = 5) in uint ColorChannel2;
layout (location = 6) in uint ColorChannel3;
layout (location = 7) in uint InstanceId;


out VS_OUT {
    vec2 UVCoords;
    vec4 Extra;
    flat int TextureSlot;
    flat int Type;
    flat float PixelScale; // screen px per local px, for converting screen space derivatives back
    flat float Alpha;
    flat vec4 ColorChannel1;
    flat vec4 ColorChannel2;
    flat vec4 ColorChannel3;
    flat vec4 Extra1;
    flat vec4 Extra2;
    flat vec4 ColorMult;
    flat vec4 ColorAdd;
} vsOutput;

void main() {
    InstanceData data = instanceBuffer.data[InstanceId];

    vec2 cs = data.VertexRotation;
    vec2 pos = Position + data.VertexAnchor;
    pos = vec2(pos.x * cs.x - pos.y * cs.y, pos.x * cs.y + pos.y * cs.x);
    pos = (pos - data.VertexAnchor) * data.VertexScale + data.VertexOffset;

    gl_Position = vec4(pos, 0, 1) * ViewMatrix;
    
    gl_ClipDistance[0] = pos.x - data.Scissor.x;
    gl_ClipDistance[1] = data.Scissor.z - pos.x;
    gl_ClipDistance[2] = pos.y - data.Scissor.y;
    gl_ClipDistance[3] = data.Scissor.w - pos.y;

    vsOutput.UVCoords = UVCoords;
    vsOutput.Extra = Extra;
    vsOutput.TextureSlot = int(TextureSlot);
    vsOutput.PixelScale = max(0.5 * (abs(data.VertexScale.x) + abs(data.VertexScale.y)), 1e-4);
    vsOutput.Type = int(data.Info.x);
    vsOutput.Alpha = data.Info.y;
    vsOutput.ColorChannel1 = unpackUnorm4x8(ColorChannel1);
    vsOutput.ColorChannel2 = unpackUnorm4x8(ColorChannel2);
    vsOutput.ColorChannel3 = unpackUnorm4x8(ColorChannel3);
    vsOutput.Extra1 = data.Extra1;
    vsOutput.Extra2 = data.Extra2;
    vsOutput.ColorMult = data.ColorMult;
    vsOutput.ColorAdd = vec4(data.ColorAdd) / 255.0;
}