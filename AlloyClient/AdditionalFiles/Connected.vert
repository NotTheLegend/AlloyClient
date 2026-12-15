#version 460 core

uniform mat4 FullMatrix;

layout (location = 0) in vec3 Position; // already in world space
layout (location = 1) in vec2 BaseUV;
layout (location = 2) in vec4 UV;
layout (location = 3) in vec2 Extra; // x = shade, y = texture repeats
layout (location = 4) in int UVLayer;

out CONNECTED_OUT {
    vec2 BaseUV;
    flat vec4 UV;
    flat vec2 Extra;
    flat int UVLayer;
    float Zed; // world z, the lower half gets darker with it
} vsOutput;

void main() {
    vsOutput.BaseUV = BaseUV;
    vsOutput.UV = UV;
    vsOutput.Extra = Extra;
    vsOutput.UVLayer = UVLayer;
    vsOutput.Zed = Position.z;

    gl_Position = vec4(Position, 1) * FullMatrix;

    // Same depth as an entity's sort id, taken from the ground below each vertex. So entities sort against the part they
    // are next to, and the object's own faces against each other
    float ground = (vec4(Position.xy, 0, 1) * FullMatrix).y;
    gl_Position.z = 0.5 + 0.4 * ground;
}