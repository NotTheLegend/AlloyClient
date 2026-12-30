#version 460 core

uniform mat4 FullMatrix;
uniform vec3 LightDirection;

layout (location = 0) in vec3 Position; // already in world space
layout (location = 1) in vec2 BaseUV;
layout (location = 2) in vec4 UV;
layout (location = 3) in vec2 Extra; // x = light contrast, y = texture repeats (1), with random offsets (2) or is blacked out (3)
layout (location = 4) in int UVLayer;
layout (location = 5) in vec3 Normal;

out CONNECTED_OUT {
    vec2 BaseUV;
    flat vec4 UV;
    flat vec2 Extra; // x = shade, y = same
    flat int UVLayer;
    float Zed; // world z, the lower half gets darker with it
} vsOutput;

void main() {
    vsOutput.BaseUV = BaseUV;
    vsOutput.UV = UV;
    
    float light = max(dot(Normal, LightDirection), 0.0);
    float shade = 0.75 + 0.25 * LightDirection.z + (light - LightDirection.z) * Extra.x;
    vsOutput.Extra = vec2(shade, Extra.y);

    vsOutput.UVLayer = UVLayer;
    vsOutput.Zed = Position.z;

    gl_Position = vec4(Position, 1) * FullMatrix;
    
    float ground = (vec4(Position.xy, 0, 1) * FullMatrix).y;
    gl_Position.z = 0.5 + 0.4 * ground;
}