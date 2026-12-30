#version 460 core

uniform mat4 FullMatrix;
uniform vec3 LightDirection;

layout (location = 0) in vec3 Position;
layout (location = 1) in vec2 BaseUV;

layout (location = 2) in vec3 iPosition;
layout (location = 3) in vec4 iUV;
layout (location = 4) in vec3 iExtra; // x = rotation, y = sort id, z = scale
layout (location = 5) in int iUVLayer;

layout (location = 6) in vec3 Normal;

out MODEL_OUT {
    vec2 BaseUV;
    vec4 UV;
    float Zed;
    float FaceShade;
    flat int UVLayer;
} output1;

void main() {
    float s = sin(iExtra.x);
    float c = cos(iExtra.x);
    mat2 rotation = mat2(c, -s, s, c);

    vec4 pos = vec4(Position.xy * rotation, Position.z, 1);
    pos = vec4((pos.xy - 0.5) * 1.005 + 0.5, pos.zw);
    pos.xyz = pos.xyz * iExtra.z + iPosition;
    
    output1.BaseUV = BaseUV;
    output1.UV = iUV;
    output1.Zed = pos.z;
    output1.FaceShade = 0.75 + 0.25 * max(dot(vec3(Normal.xy * rotation, Normal.z), LightDirection), 0.0);
    output1.UVLayer = iUVLayer;

    // Sorted by where each point is on the ground, so the parts of a model cover each other. The sort id is from its center
    float ground = ((vec4(pos.xy - iPosition.xy, 0, 0)) * FullMatrix).y;

    pos = pos * FullMatrix;
    pos.z = iExtra.y + 0.4 * ground;
    
    gl_Position = pos;
}