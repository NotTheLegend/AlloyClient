#version 460 core

uniform mat4 FullMatrix;

layout (location = 0) in vec3 Position;
layout (location = 1) in vec2 BaseUV;

layout (location = 2) in vec3 iPosition;
layout (location = 3) in vec4 iUV;
layout (location = 4) in vec3 iExtra;
layout (location = 5) in int iUVLayer;

layout (location = 6) in vec3 Normal;

out MODEL_OUT {
    vec2 BaseUV;
    vec4 UV;
    vec3 Extra;
    float Zed;
    float FaceShade;
    flat int UVLayer;
} output1;

// Same light as ConnectedObject and the walls in Object.vert
const vec3 LightDirection = normalize(vec3(1, 3, 2));

void main() {
    float s = sin(iExtra.x);
    float c = cos(iExtra.x);
    mat2 rotation = mat2(c, -s, s, c);

    vec4 pos = vec4(Position.xy * rotation, Position.z, 1);
    pos = vec4((pos.xy - 0.5) * 1.005 + 0.5, pos.zw);
    pos.xyz += iPosition;
    
    output1.BaseUV = BaseUV;
    output1.UV = iUV;
    output1.Extra = iExtra;
    output1.Zed = pos.z;
    output1.FaceShade = 0.75 + 0.25 * max(dot(vec3(Normal.xy * rotation, Normal.z), LightDirection), 0.0);
    output1.UVLayer = iUVLayer;

    pos = pos * FullMatrix;
    pos.z = iExtra.y;
    
    gl_Position = pos;
}