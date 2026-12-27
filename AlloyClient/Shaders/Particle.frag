#version 460 core

out vec4 FragColor;

in vec2 BaseUV;
in vec4 Color;

const vec4 outline = vec4(0, 0, 0, 1);
const float outlineSize = 1.0 / 7.0; // has to match the size in the vertex shader

void main() {
    vec4 color = vec4(Color.xyz, 1);
    float val = float(BaseUV.x <= outlineSize || BaseUV.y <= outlineSize || BaseUV.x >= 1 - outlineSize || BaseUV.y >= 1 - outlineSize);
    color = mix(color, outline, val);
    FragColor = color;
}