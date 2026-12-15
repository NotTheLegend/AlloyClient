#version 460 core

uniform sampler2DArray GameTexture;

in CONNECTED_OUT {
    vec2 BaseUV;
    flat vec4 UV;
    flat vec2 Extra;
    flat int UVLayer;
    float Zed;
} vsInput;

out vec4 FragColor;

void main() {
    // Done by hand, the texture is only a part of the atlas
    vec2 base = vsInput.Extra.y > 0.5 ? fract(vsInput.BaseUV) : clamp(vsInput.BaseUV, 0.0, 0.999);
    vec4 color = texture(GameTexture, vec3(vsInput.UV.xy + base * vsInput.UV.zw, vsInput.UVLayer));

    if (color.a < 0.5) {
        discard;
    }

    // Same as walls in Object.frag
    color.rgb *= vsInput.Extra.x;
    color.rgb -= 0.241 * clamp(0.6 - vsInput.Zed, 0.0, 0.6);
    FragColor = vec4(color.rgb, 1.0);
}