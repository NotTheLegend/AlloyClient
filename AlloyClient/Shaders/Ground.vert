#version 460 core

uniform mat4 FullMatrix;
uniform float GameTime;
uniform float Height; // tops are as high as the walls

const vec2 tilePos[6] = vec2[6](
    vec2(0, 1),
    vec2(1, 1),
    vec2(0, 0),
    vec2(0, 0),
    vec2(1, 1),
    vec2(1, 0)
);

const vec2 tileUV[6] = vec2[6](
    vec2(0.0, 1.0),
    vec2(1.0, 1.0),
    vec2(0.0, 0.0),
    vec2(0.0, 0.0),
    vec2(1.0, 1.0),
    vec2(1.0, 0.0)
);

// Matches TileData
struct InstanceData {
    vec4 Position;
    vec4 UV;
    vec4 Animate;
    vec4 Mask;
    float Swizzle;
    int UVLayer;
    int MaskLayer;
    int Walls;
};

layout(std140, binding = 0) readonly buffer InstanceBuffer {
    // No size here, drivers can take very long to link big arrays. The buffer already has one
    InstanceData data[];
} instanceBuffer;

out GROUND_OUTPUT {
    vec2 baseUV;
    vec2 coreUV;
    vec4 UV;
    vec4 Mask;
    float Swizzle;
    flat int UVLayer;
    flat int MaskLayer;
    flat int Walls;
} vsOutput;

void main() {
    int instanceId = gl_VertexID / 6;
    int verId = gl_VertexID % 6;
    
    InstanceData data = instanceBuffer.data[instanceId];

    vec4 inputPosition = vec4(tilePos[verId], Height, 1);
    inputPosition.xy = (inputPosition.xy - 0.5) * 1.002 + 0.5;
    inputPosition.xy += data.Position.xy;
    gl_Position = inputPosition * FullMatrix;

    vsOutput.baseUV = tileUV[verId];
    vsOutput.coreUV.x = tileUV[verId].x + data.Position.z + sin(GameTime * data.Animate.x) + GameTime * data.Animate.z;
    vsOutput.coreUV.y = tileUV[verId].y + data.Position.w + sin(GameTime * data.Animate.y) + GameTime * data.Animate.w;
    vsOutput.UV = data.UV;
    vsOutput.Mask = data.Mask;
    vsOutput.Swizzle = data.Swizzle;
    vsOutput.UVLayer = data.UVLayer;
    vsOutput.MaskLayer = data.MaskLayer;
    vsOutput.Walls = data.Walls;
}