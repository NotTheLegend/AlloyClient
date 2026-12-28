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
    flat float FaceShade; // walls only, 0 = blacked out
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
const float TypeProjectile = 6.0;
const float TypeGround = 7.0;

vec2 map(vec2 base, vec2 uvMin, vec2 uvMax) {
    return vec2(base.x * (uvMax.x - uvMin.x) + uvMin.x, base.y * (uvMax.y - uvMin.y) + uvMin.y);
}

float median(float a, float b, float c) {
    return max(min(a, b), min(max(a, b), c));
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

// Whole pixels, so it's as thick everywhere. Scrolling adds up small errors in the zoom, 1.4999 has to count as 1.5
float GetOutlineSize() {
    return max(1.0, floor(Zoom + 0.501));
}

// ---- Outline and glow, same as what the Flash client gets from its GlowFilters ----

// alpha, blur and strength of the filters. The outline's blur (1.4) and strength (255) always end up filling 1 px all around
const float OutlineAlpha = 0.8;
const float GlowAlpha = 0.3;
const float GlowBlur = 12.0;
const float GlowStrength = 2.0;

float IsSolid(ivec2 texel, ivec4 frame, int layer) {
    if (any(lessThan(texel, frame.xy)) || any(greaterThanEqual(texel, frame.zw))) {
        return 0.0;
    }
    return texelFetch(GameTexture, ivec3(texel, layer), 0).a > 0.0 ? 1.0 : 0.0;
}

// Flash blurs the outlined sprite with a box, which gives how much of the box is covered by the sprite. Sprites are made out of
// big squares, so it's exact to add up how much of the box each one covers instead of looking at every pixel.
// pos is in atlas texels, frame is where the sprite is (min, max), sizes are in screen px
vec4 GetOutlineGlow(vec2 pos, vec2 pxPerTexel, ivec4 frame, int layer, float outlineSize, float blur, vec3 outlineColor, vec3 glowColor) {
    vec2 radius = blur * 0.5 / pxPerTexel;
    vec2 outline = outlineSize * OutlineAlpha / pxPerTexel; // the outline is in the blur too, but it's not fully opaque
    vec2 reach = max(radius + outline, outlineSize / pxPerTexel);
    ivec2 from = max(ivec2(floor(pos - reach)), frame.xy);
    ivec2 to = min(ivec2(floor(pos + reach)), frame.zw - 1);

    bool isOutline = false;
    float covered = 0.0;
    for (int y = from.y; y <= to.y; y++) {
        for (int x = from.x; x <= to.x; x++) {
            ivec2 texel = ivec2(x, y);
            if (IsSolid(texel, frame, layer) == 0.0) {
                continue;
            }

            vec2 low = vec2(texel);
            vec2 high = low + 1.0;
            vec2 distPx = max(max(low - pos, pos - high), 0.0) * pxPerTexel;
            isOutline = isOutline || max(distPx.x, distPx.y) <= outlineSize;

            // Only the sides without another texel next to them have an outline
            low -= outline * (1.0 - vec2(IsSolid(texel - ivec2(1, 0), frame, layer), IsSolid(texel - ivec2(0, 1), frame, layer)));
            high += outline * (1.0 - vec2(IsSolid(texel + ivec2(1, 0), frame, layer), IsSolid(texel + ivec2(0, 1), frame, layer)));
            vec2 overlap = max(min(high, pos + radius) - max(low, pos - radius), 0.0);
            covered += overlap.x * overlap.y;
        }
    }

    float glow = blur > 0.0 ? min(covered / (4.0 * radius.x * radius.y) * GlowStrength, 1.0) * GlowAlpha : 0.0;
    float outlineAlpha = isOutline ? OutlineAlpha : 0.0;
    float alpha = outlineAlpha + glow * (1.0 - outlineAlpha);
    vec3 color = outlineColor * outlineAlpha + glowColor * glow * (1.0 - outlineAlpha);
    return vec4(color / max(alpha, 1e-5), alpha);
}

// Both have straight alpha
vec4 PutOver(vec4 top, vec4 bottom) {
    float bottomAlpha = bottom.a * (1.0 - top.a);
    float alpha = top.a + bottomAlpha;
    return vec4((top.rgb * top.a + bottom.rgb * bottomAlpha) / max(alpha, 1e-5), alpha);
}

const float EffectGlowBlur = 6.0; // icons are smaller

vec4 GetGameObject() {
    vec2 texSize = vec2(textureSize(GameTexture, 0).xy);
    vec2 invTexSize = 1.0 / texSize;
    int layer = vsInput.UVLayer;

    vec2 uvMax = vsInput.UV.xy + vsInput.UV.zw;
    vec2 uv = map(vsInput.BaseUV, vsInput.UV.xy, uvMax);
    vec2 dx = dFdx(uv);
    vec2 dy = dFdy(uv);
    vec4 color = textureGrad(GameTexture, vec3(uv, layer), dx, dy);
    if (any(lessThan(vsInput.BaseUV, vec2(0.0))) || any(greaterThan(vsInput.BaseUV, vec2(1.0)))) {
        color = vec4(0.0); // there's only glow here, the atlas has another sprite
    }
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
    vec2 pxPerTexel = vec2(length(screenPerUv[0]), length(screenPerUv[1])) * invTexSize;
    float outlineSize = GetOutlineSize();
    float blur = (vsInput.Info.x == TypeEffect ? EffectGlowBlur : GlowBlur) * Zoom;

    vec2 pos = uv * texSize;
    ivec4 frame = ivec4(round(vec4(min(vsInput.UV.xy, uvMax), max(vsInput.UV.xy, uvMax)) * texSize.xyxy));
    if (vsInput.Info.x == TypeGameObject && (1.0 - vsInput.BaseUV.y) * abs(vsInput.UV.w) * texSize.y + outlineSize / pxPerTexel.y < 1.0) {
        blur = 0.0; // Flash cuts the glow below characters and objects, there's only room for the outline
    }

    vec4 result = PutOver(color, GetOutlineGlow(pos, pxPerTexel, frame, layer, outlineSize, blur, vec3(0.0), vsInput.Color.rgb));
    if (result.a <= 0.0) {
        discard;
    }
    return result;
}

vec4 GetWall() {
    if (vsInput.FaceShade <= 0.0) { // before the texture, its holes are filled too
        return vec4(0.0, 0.0, 0.0, 1.0);
    }

    vec2 uv = map(vsInput.BaseUV, vsInput.UV.xy, vsInput.UV.xy + vsInput.UV.zw);
    vec4 color = texture(GameTexture, vec3(uv, vsInput.UVLayer));

    if (color.a < 0.5) { // like the holes in spider webs
        discard;
    }

    color.rgb *= vsInput.FaceShade;
    color.rgb -= vsInput.Info.y * 0.241 * clamp(0.6 - vsInput.Zed, 0.0, 0.6);
    return vec4(color.rgb, 1.0);
}

// Same way of picking texels as Ground.frag, so they line up with the tiles
vec4 GetGround() {
    vec2 texSize = vec2(textureSize(GameTexture, 0).xy);
    vec2 frameOrigin = round(vsInput.UV.xy * texSize);
    vec2 frameSize = round(vsInput.UV.zw * texSize);
    vec2 texel = clamp(floor(vsInput.BaseUV * frameSize), vec2(0.0), frameSize - 1.0);
    return texelFetch(GameTexture, ivec3(frameOrigin + texel, vsInput.UVLayer), 0);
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
    float outline = GetOutlineSize();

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

    if (id == TypeGameObject || id == TypeEffect || id == TypeProjectile) {
        outputColor = GetGameObject();
    } else if (id == TypeWall) {
        outputColor = GetWall();
    } else if (id == TypeGround) {
        outputColor = GetGround();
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