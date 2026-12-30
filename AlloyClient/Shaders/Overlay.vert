#version 460 core

uniform mat4 FullMatrix;
uniform float TileSize; // px

const vec2 corners[6] = vec2[6](
    vec2(0, 1),
    vec2(1, 1),
    vec2(0, 0),
    vec2(0, 0),
    vec2(1, 1),
    vec2(1, 0)
);

// Matches OverlayData
struct InstanceData {
    vec4 Rect; // in tiles: x, y, width, height
    vec4 Color;
    vec4 UV;
    int Kind;
    int UVLayer;
    float Border; // px
    float Padding;
};

layout(std140, binding = 0) readonly buffer InstanceBuffer {
    InstanceData data[];
} instanceBuffer;

out OVERLAY_OUTPUT {
    vec2 position; // in tiles
    vec2 uv;
    flat int instance;
} vsOutput;

void main() {
    int instanceId = gl_VertexID / 6;
    InstanceData data = instanceBuffer.data[instanceId];

    vec2 corner = corners[gl_VertexID % 6];
    vec2 border = vec2(data.Border / TileSize); // goes around it
    vec2 position = mix(data.Rect.xy - border, data.Rect.xy + data.Rect.zw + border, corner);
    gl_Position = vec4(position, 0, 1) * FullMatrix;

    vsOutput.position = position;
    vsOutput.uv = corner;
    vsOutput.instance = instanceId;
}
