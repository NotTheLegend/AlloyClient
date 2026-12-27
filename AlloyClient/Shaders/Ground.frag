#version 460 core

#define TileBuffer

uniform sampler2DArray GameTexture;
uniform vec4 AlphaBlends[8];

in GROUND_OUTPUT {
    vec2 baseUV;
    vec2 coreUV;
    vec4 UV;
    vec4 Mask;
    float Swizzle;
    flat int UVLayer;
    flat int MaskLayer;
} vsInput;

out vec4 FragColor;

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

    FragColor = ogColor;
}