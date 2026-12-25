#version 460 core

uniform mat4 FullMatrix;
uniform mat4 BillMatrix;

// In tiles. As big as one pixel of a sprite (5/56, see Camera.EntityScale), plus an outline of 1/56 on each side
const float halfSize = 3.5 / 56.0;

const vec2 particlePos[6] = vec2[6](
    vec2(-halfSize, halfSize),
    vec2(halfSize, halfSize),
    vec2(-halfSize, -halfSize),
    vec2(-halfSize, -halfSize),
    vec2(halfSize, halfSize),
    vec2(halfSize, -halfSize)
);

const vec2 particleUV[6] = vec2[6](
    vec2(0.0, 1.0),
    vec2(1.0, 1.0),
    vec2(0.0, 0.0),
    vec2(0.0, 0.0),
    vec2(1.0, 1.0),
    vec2(1.0, 0.0)
);

struct InstanceData {
    vec4 Position;
    vec4 Color;
};

layout(std140, binding = 0) readonly buffer InstanceBuffer {
    InstanceData data[];
} instanceBuffer;

out vec2 BaseUV;
out vec4 Color;
out float Depth;

void main() {
    int instanceId = gl_VertexID / 6;
    int verId = gl_VertexID % 6;
    
    InstanceData data = instanceBuffer.data[instanceId];
    
    vec4 pos = vec4(particlePos[verId] * data.Position.w, 0, 1.0) * BillMatrix;
    
    
    BaseUV = particleUV[verId];
    Color = data.Color;
    
    vec4 depth = vec4(data.Position.xy, 0, 1) * FullMatrix;
    
    pos.xyz += data.Position.xyz;
    pos = pos * FullMatrix;
    pos.z = 0.5f + 0.4f * depth.y;
    
    gl_Position = pos;
}