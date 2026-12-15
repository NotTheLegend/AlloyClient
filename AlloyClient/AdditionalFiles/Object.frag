#version 460 core
precision highp float;

in OBJECT_OUT {
    vec2 BaseUV;
    vec4 UV;
    flat vec4 Info; // x = type, y = shade, z = sort id, w = alpha
    flat vec4 Color;
    flat vec4 Flash;
    flat int UVLayer;
    float Zed;
    flat float FaceShade;
    flat vec4 Mask; // UV, zw = 0 if there's none
    flat vec4 MaskFills[3]; // what to put where the mask is red, green and blue: UV of a textile or a plain color, w = 0 if there's none
    flat ivec4 MaskLayers; // atlas layer of Mask and each fill, -1 = plain color
} vsInput;

out vec4 FragColor;

uniform sampler2DArray GameTexture;
uniform float PixelRange;
uniform float EmSize;
uniform vec2 TextTextureSize;
uniform sampler2DArray TextTexture;
uniform float Zoom;
uniform int RenderPass; // 0 = opaque, 1 = transparent

const int OpaquePass = 0;
const int OutlineGlowPass = 1;

const float TypeGameObject = 0.0;
const float TypeWall = 2.0;
const float TypeText = 3.0;
const float TypeBar = 4.0;
const float TypeEffect = 5.0;

vec2 map(vec2 base, vec2 uvMin, vec2 uvMax) {
    return vec2(base.x * (uvMax.x - uvMin.x) + uvMin.x, base.y * (uvMax.y - uvMin.y) + uvMin.y);
}

float median(float a, float b, float c) {
    return max(min(a, b), min(max(a, b), c));
}

bool inBounds(vec2 uv, vec2 minUV, vec2 maxUV){
    if (uv.x < minUV.x ||
    uv.x > maxUV.x ||
    uv.y < minUV.y ||
    uv.y > maxUV.y)
    {
        return false;
    }
    return true;
}

const float TextileScale = 5.0; // textile pixels per sprite pixel

vec3 ApplyDyes(vec3 color, vec2 texSize) {
    if (vsInput.Mask.z == 0.0) {
        return color;
    }

    vec2 pos = vsInput.BaseUV * vsInput.Mask.zw * texSize; // in sprite pixels
    vec4 mask = texelFetch(GameTexture, ivec3(vsInput.Mask.xy * texSize + pos, vsInput.MaskLayers.x), 0);

    for (int i = 0; i < 3; i++) {
        vec4 fill = vsInput.MaskFills[i];
        if (mask[i] == 0.0 || fill.w == 0.0) {
            continue;
        }

        vec3 dye = fill.rgb;
        int layer = vsInput.MaskLayers[i + 1];
        if (layer >= 0) {
            vec2 textilePos = mod((pos - 1.0) * TextileScale, fill.zw * texSize); // repeats, -1 is the sprite's padding
            dye = texelFetch(GameTexture, ivec3(fill.xy * texSize + textilePos, layer), 0).rgb;
        }
        color = dye * mask[i]; // the mask has the shading
    }
    return color;
}

vec4 GetGameObject() {
    vec2 texSize = vec2(textureSize(GameTexture, 0).xy);
    vec2 invTexSize = 1.0 / texSize;
    int layer = vsInput.UVLayer;

    // uvMax precomputed once, reused in map() and as loop bounds
    vec2 uvMax = vsInput.UV.xy + vsInput.UV.zw;
    vec2 uv = map(vsInput.BaseUV, vsInput.UV.xy, uvMax);
    vec2 dx = dFdx(uv);
    vec2 dy = dFdy(uv);
    vec4 color = textureGrad(GameTexture, vec3(uv, layer), dx, dy);
    color.rgb = ApplyDyes(color.rgb, texSize);
    color.rgb -= vsInput.Info.y * 0.241 * clamp(vsInput.BaseUV.y - 0.4, 0.0, 0.4);
    color.rgb = mix(color.rgb, vsInput.Flash.rgb, vsInput.Flash.a);
    if (RenderPass == OpaquePass){
        if (color.a < 1.0 || vsInput.Info.w < 1.0){
            discard;
        }
        return color;
    }

    if (color.a >= 1.0){
        if (vsInput.Info.w < 1.0){
            return color;
        }
        discard;
    }

    // Screen px per uv along the sprite's own u and v axes, so the outline keeps its shape when the sprite is rotated.
    // Columns of the inverse uv Jacobian are the screen vectors of a unit uv step, axis aligned this is (1 / dx.x, 1 / dy.y)
    mat2 screenPerUv = inverse(mat2(dx, dy));
    vec2 invPx = vec2(length(screenPerUv[0]), length(screenPerUv[1]));
    float pxH = 1.0 / invPx.y; // uv per screen px along v
    vec2 stepU = vec2(1.0 / invPx.x, 0.0); // one screen px along u
    vec2 stepV = vec2(0.0, pxH); // one screen px along v

    // Reuses invPx instead of recomputing length(dx * texSize) from scratch
    float pixelsInOneTexel = max(invPx.x * invTexSize.x, invPx.y * invTexSize.y);
    float outlineSize = floor(max(1.0, Zoom));
    float glowSize = max(6.0, pixelsInOneTexel);

    ivec2 currentTexel = ivec2(uv * texSize);
    vec2  minUV = vsInput.UV.xy;

    // One screen px along the sprite's axes, scaled by i in the loop
    vec2 dirs[8] = vec2[](
    -stepU - stepV, -stepV, stepU - stepV,  stepU,
    stepU + stepV,  stepV, -stepU + stepV, -stepU
    );

    bool belowTexel = ((uvMax.y - uv.y + outlineSize * pxH) * texSize.y) < 1.0;

    bool foundOutline = false;
    float nearestDist = 999.0;
    int glowSizeInt = int(glowSize);
    int outlineSizeInt = int(outlineSize);

    int stepSize = int(ceil(Zoom * 2));
    for (int i = 1; i <= glowSizeInt && !foundOutline; i += stepSize) {
        if (i > outlineSizeInt && belowTexel) {
            discard;
        }

        float fi = float(i);
        for (int j = 0; j < 8; j++) {
            vec2 sampleUV = uv + dirs[j] * fi;
            if (!inBounds(sampleUV, minUV, uvMax)){
                continue;
            }

            ivec2 neighborTexel = ivec2(sampleUV * texSize);
            if (neighborTexel == currentTexel){
                continue;
            }
            
            if (texelFetch(GameTexture, ivec3(neighborTexel, layer), 0).a == 0.0){
                continue;
            }

            vec2 nearestPoint = clamp(uv,
            vec2(neighborTexel)            * invTexSize,
            vec2(neighborTexel + ivec2(1)) * invTexSize);
            vec2 distPx = abs(uv - nearestPoint) * invPx;

            if (max(distPx.x, distPx.y) <= outlineSize) {
                foundOutline = true;
                break;
            }

            nearestDist = min(nearestDist, length(distPx));
        }
    }

    if (foundOutline){
        return vec4(vsInput.Color.rgb, 1.0);
    }

    if (nearestDist < 999.0) {
        float normalized = nearestDist / glowSize;
        float glowAlpha  = 0.8 * exp(-normalized * 4.0) * (1.0 - smoothstep(0.8, 1.0, normalized));
        if (glowAlpha > 0.0){
            return vec4(vsInput.Color.rgb, glowAlpha);
        }
    }

    discard;
}

vec4 GetWall() {
    vec2 uv = map(vsInput.BaseUV, vsInput.UV.xy, vsInput.UV.xy + vsInput.UV.zw);
    vec4 color = texture(GameTexture, vec3(uv, vsInput.UVLayer));

    color /= color.a;
    color.rgb *= vsInput.FaceShade;
    color.rgb -= vsInput.Info.y * 0.241 * clamp(0.6 - vsInput.Zed, 0.0, 0.6);
    return color;
}

// On-screen font size (px) where text switches from the small text AA to the regular one, same as Ui.frag
const float SmallTextSizeLo = 14.0;
const float SmallTextSizeHi = 18.0;

vec2 SafeNormalize(vec2 v) {
    float vLength = length(v);
    return vLength > 0.0 ? v / vLength : vec2(0.0);
}

float GetOpacityFromDistance(float signedDistance, vec2 Jdx, vec2 Jdy) {
    const float distanceLimit = sqrt(2.0) / 2.0;
    float thickness = 1.0 / (PixelRange / 2.0);

    vec2 gradientDistance = SafeNormalize(vec2(dFdx(signedDistance), dFdy(signedDistance)));
    vec2 gradient = vec2(gradientDistance.x * Jdx.x + gradientDistance.y * Jdy.x, gradientDistance.x * Jdx.y + gradientDistance.y * Jdy.y);
    float scaledDistanceLimit = min(thickness * distanceLimit * length(gradient), 0.5);

    return smoothstep(-scaledDistanceLimit, scaledDistanceLimit, signedDistance);
}

// Coverage of the area where distance > 0, distance in atlas texels.
// Small text uses the anisotropic AA, regular text a ~1px ramp, blended between by on-screen size (t)
float TextCoverage(float distance, float screenPerTexel, vec2 Jdx, vec2 Jdy, float t) {
    float screenDist = distance * screenPerTexel;
    float small = GetOpacityFromDistance(screenDist, Jdx, Jdy);
    float normal = clamp(screenDist + 0.5, 0.0, 1.0);
    return mix(small, normal, t);
}

// Text with a black glow, same as RenderText in UiLib's Ui.frag without the outline
vec4 GetText() {
    vec2 uv = map(vsInput.BaseUV, vsInput.UV.xy, vsInput.UV.xy + vsInput.UV.zw);
    vec2 uvDx = dFdx(uv);
    vec2 uvDy = dFdy(uv);
    vec4 mtsdf = textureGrad(TextTexture, vec3(uv, vsInput.UVLayer), uvDx, uvDy);

    // Distances in font atlas texels, the median keeps the fill's corners sharp and alpha is the true distance
    float sharpDist = (median(mtsdf.r, mtsdf.g, mtsdf.b) - 0.5) * PixelRange;
    float trueDist = (mtsdf.a - 0.5) * PixelRange;

    float texelScale = dot(vec2(0.5) / TextTextureSize, 1.0 / (abs(uvDx) + abs(uvDy))); // screen px per atlas texel
    float screenPerTexel = max(texelScale, 1.0 / PixelRange); // never squeeze the AA ramp below the atlas range
    vec2 Jdx = uvDx * TextTextureSize; // atlas texels per screen px
    vec2 Jdy = uvDy * TextTextureSize;
    float t = smoothstep(SmallTextSizeLo, SmallTextSizeHi, texelScale * EmSize);
    float fillCover = TextCoverage(sharpDist, screenPerTexel, Jdx, Jdy, t);

    float glowWidth = PixelRange * 0.5 - 1.0; // as far as the atlas stores distances
    float falloff = clamp(1.0 + trueDist / glowWidth, 0.0, 1.0);

    // Mixed premultiplied so the edges don't darken twice, the glow is black so it only adds alpha
    vec4 glow = vec4(0.0, 0.0, 0.0, falloff * falloff);
    vec4 fill = vec4(vsInput.Color.rgb * vsInput.Color.a, vsInput.Color.a);
    vec4 color = mix(glow, fill, fillCover);
    return vec4(color.rgb / max(color.a, 1e-5), color.a);
}

// Color is the fill, Flash the outline and the empty part.
// Outline is a whole number of pixels, same thickness as the sprites' outline. Object.vert puts bars on whole pixels
vec4 GetBar() {
    vec2 sizePx = 1.0 / fwidth(vsInput.BaseUV);
    vec2 px = vsInput.BaseUV * sizePx;
    float outline = floor(max(1.0, Zoom));

    vec2 edge = min(px, sizePx - px);
    if (min(edge.x, edge.y) < outline) {
        return vec4(vsInput.Flash.rgb, 1.0);
    }

    // The last pixel of the fill is blended, so it grows smoothly
    float fillEnd = outline + (sizePx.x - outline * 2.0) * vsInput.UV.x;
    float filled = clamp(fillEnd - px.x + 0.5, 0.0, 1.0);
    return vec4(mix(vsInput.Flash.rgb, vsInput.Color.rgb, filled), 1.0);
}

void main() {
    vec4 outputColor;
    float id = vsInput.Info.x;

    if (id == TypeGameObject || id == TypeEffect) {
        outputColor = GetGameObject();
    } else if (id == TypeWall) {
        outputColor = GetWall();
    } else if (id == TypeText) {
        outputColor = GetText();
    } else if (id == TypeBar) {
        outputColor = GetBar();
    } else {
        outputColor = vec4(0, 0, 0, 0);
    }

    outputColor.a *= vsInput.Info.w;
    if (outputColor.a == 0) {
        discard;
    }

    FragColor = outputColor;
}