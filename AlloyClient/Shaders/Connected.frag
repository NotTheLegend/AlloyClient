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

// Where in the texture to start, different for each time it repeats
vec2 randomOffset(vec2 cell) {
    uvec2 p = uvec2(ivec2(cell));
    uint hash = p.x * 374761393u + p.y * 668265263u;
    hash = (hash ^ (hash >> 13)) * 1274126177u;
    return vec2((hash >> 8) & 255u, (hash >> 20) & 255u) / 256.0;
}

void main() {
    if (vsInput.Extra.y > 2.5) { // against another wall or a tile we haven't seen, same as walls in Object.frag
        FragColor = vec4(0.0, 0.0, 0.0, 1.0);
        return;
    }

    vec2 base = clamp(vsInput.Extra.y > 0.5 ? fract(vsInput.BaseUV) : vsInput.BaseUV, 0.0, 0.999);

    if (vsInput.Extra.y > 1.5) { // in whole pixels, so none get cut off
        vec2 size = round(vsInput.UV.zw * textureSize(GameTexture, 0).xy);
        vec2 pixel = floor(base * size) + floor(randomOffset(floor(vsInput.BaseUV)) * size);
        base = (mod(pixel, size) + 0.5) / size;
    }

    vec4 color = texture(GameTexture, vec3(vsInput.UV.xy + base * vsInput.UV.zw, vsInput.UVLayer));

    if (color.a < 0.5) {
        discard;
    }

    // Same as walls in Object.frag
    color.rgb *= vsInput.Extra.x;
    color.rgb -= 0.241 * clamp(0.6 - vsInput.Zed, 0.0, 0.6);
    FragColor = vec4(color.rgb, 1.0);
}