#version 460 core

uniform sampler2DArray GameTexture;
uniform vec4 AlphaBlends[8];
uniform float WallShade; // 0 = off

const float WallShadeStrength = 0.0625; // how much darker it is right next to a wall
const float WallShadeDistance = 1.0; // in tiles, it can't be more than 1

in GROUND_OUTPUT {
    vec2 baseUV;
    vec2 coreUV;
    vec4 UV;
    vec4 Mask;
    float Swizzle;
    flat int UVLayer;
    flat int MaskLayer;
    flat int Walls; // one bit for each of the 9 tiles around it, including itself
} vsInput;

out vec4 FragColor;

// In tiles, up to 1
float GetWallDistance() {
    float closest = 1.0;
    for (int i = 0; i < 9; i++) {
        if ((vsInput.Walls & (1 << i)) == 0) {
            continue;
        }

        vec2 low = vec2(i % 3, i / 3) - 1.0;
        vec2 gap = max(max(low - vsInput.baseUV, vsInput.baseUV - low - 1.0), 0.0);
        closest = min(closest, length(gap));
    }
    return closest;
}

void main() {
    vec2 texSize = vec2(textureSize(GameTexture, 0).xy);
    vec2 tileTexelSize = round(vsInput.UV.zw * texSize);
    vec2 tileTexelOrigin = round(vsInput.UV.xy * texSize);
    vec2 wrappedTexels = floor(fract(vsInput.coreUV) * tileTexelSize);
    vec2 uv = (tileTexelOrigin + wrappedTexels + 0.5) / texSize;
    uv = mix(uv.xy, uv.yx, vsInput.Swizzle);
    
    vec4 ogColor = texture(GameTexture, vec3(uv, vsInput.UVLayer));

    if (vsInput.Mask.x > -1.0) {
        vec2 maskTexelSize = round(vsInput.Mask.zw * texSize);
        vec2 maskTexelOrigin = round(vsInput.Mask.xy * texSize);
        vec2 maskTexels = floor(vsInput.baseUV * maskTexelSize);
        float alpha = texture(GameTexture, vec3((maskTexelOrigin + maskTexels + 0.5) / texSize, vsInput.MaskLayer)).a;
        ogColor.a = alpha;
    }

    if (vsInput.Walls != 0) { // like the bottom of the walls in Object.frag, but weaker and shorter
        ogColor.rgb -= WallShade * WallShadeStrength * clamp(1.0 - GetWallDistance() / WallShadeDistance, 0.0, 1.0);
    }

    FragColor = ogColor;
}