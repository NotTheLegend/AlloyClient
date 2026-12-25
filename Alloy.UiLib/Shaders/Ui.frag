#version 450 core

#define MaxFonts
#define AtlasPadding // AtlasConfig.Padding, empty texels around each atlas sprite

in VS_OUT {
    vec2 UVCoords;
    vec4 Extra;
    flat int TextureSlot;
    flat int Type;
    flat float PixelScale;
    flat float Alpha;
    flat vec4 ColorChannel1;
    flat vec4 ColorChannel2;
    flat vec4 ColorChannel3;
    flat vec4 Extra1;
    flat vec4 Extra2;
    flat vec4 ColorMult;
    flat vec4 ColorAdd;
} inp;

out vec4 FragColor;

uniform sampler2DArray GameAtlasTexture;
uniform sampler2DArray UiAtlasTexture;
uniform sampler2DArray UiAtlasTextureLinear;
uniform sampler2D MinimapTexture;

uniform sampler2DArray FontAtlas;

struct Font {
    float PixelRange; // msdf distance range, atlas texels
    float EmSize;     // atlas texels per em
};
uniform Font Fonts[MaxFonts];

// On-screen font size (px) where text switches from the small text AA to the regular one, blended across the range
const float SmallTextSizeLo = 14.0;
const float SmallTextSizeHi = 18.0;

// Matches TextureType
const int IdSolidColor = 0;
const int IdGameAtlas = 1;
const int IdUiAtlas = 2;
const int IdUiAtlasLinear = 3;
const int IdUiSlice = 4;
const int IdText = 5;
const int IdMinimap = 6;
const int IdEllipse = 7;
const int IdVector = 8;

float map(float value, float originalMin, float originalMax, float newMin, float newMax) {
    return (value - originalMin) / (originalMax - originalMin) * (newMax - newMin) + newMin;
}

float scale(float val, vec2 rect, float border, float borderTex) {
    if (val <= border){
        return map(val, 0, border, rect.x, rect.x + borderTex);
    }
        
    if (val >= 1.0 - border) {
        return map(val, 1.0 - border, 1, rect.y - borderTex, rect.y);
    }
    
    return map(val, border, 1.0 - border, rect.x + borderTex, rect.y - borderTex);
}

vec4 nineSlice(sampler2DArray tex) {
    vec2 uv;
    uv.x = scale(inp.UVCoords.x, inp.Extra1.xy, inp.Extra2.z, inp.Extra2.x);
    uv.y = scale(inp.UVCoords.y, inp.Extra1.zw, inp.Extra2.w, inp.Extra2.y);
    return texture(tex, vec3(uv, inp.TextureSlot));
}

float median(float a, float b, float c) {
    return max(min(a, b), min(max(a, b), c));
}

// Screen px per atlas texel
float screenTexelScale(vec2 uvDx, vec2 uvDy, vec2 textureSize) {
    vec2 screenSize = vec2(1.0) / (abs(uvDx) + abs(uvDy));
    return 0.5 * dot(vec2(1.0) / textureSize, screenSize);
}

vec2 SafeNormalize(vec2 v) {
    float vLength = length(v);

    vLength = (vLength > 0.0) ?
    1.0 / vLength : 0.0;

    return v * vLength;
}

float GetOpacityFromDistance(float signedDistance, vec2 Jdx, vec2 Jdy, float pixelRange) {
    const float distanceLimit = sqrt(2.0f) / 2.0f;
    float thickness = 1.0f / (pixelRange / 2.0);

    vec2 gradientDistance = SafeNormalize(vec2(dFdx(signedDistance), dFdy(signedDistance)));
    vec2 gradient = vec2(gradientDistance.x * Jdx.x + gradientDistance.y * Jdy.x, gradientDistance.x * Jdx.y + gradientDistance.y * Jdy.y);
    float scaledDistanceLimit = min(thickness * distanceLimit * length(gradient), 0.5f);

    return smoothstep(-scaledDistanceLimit, scaledDistanceLimit, signedDistance);
}

vec4 Premultiply(vec4 color) {
    return vec4(color.rgb * color.a, color.a);
}

vec4 Unpremultiply(vec4 color) {
    return vec4(color.rgb / max(color.a, 1e-5), color.a);
}

// Coverage of the area where distance > 0, distance in atlas texels.
// Small text uses the anisotropic AA, regular text a ~1px ramp, blended between by on-screen size (t)
float TextCoverage(float distance, float screenPerTexel, vec2 Jdx, vec2 Jdy, float t, float pixelRange) {
    float screenDist = distance * screenPerTexel;
    float small = GetOpacityFromDistance(screenDist, Jdx, Jdy, pixelRange);
    float normal = clamp(screenDist + 0.5, 0.0, 1.0);
    return mix(small, normal, t);
}

// Text: C1 fill, C2 outline, C3 glow (per vertex, rich text can change them per character).
// Vertex Extra = (outline inner, outline outer, glow width, font index), sizes in atlas texels from the glyph edge,
// inner = into the glyph, per vertex so rich text can change them per glyph (constant across a glyph's quad).
// TextEffects already clamped them to the atlas range (the outline first, the glow gets what is left).
// The edge and anything inside it use the multi-channel median (sharp corners), anything outside uses the true
// distance in alpha (rounded corners, and stays valid across the whole range where the median does not)
// font is the glyph's family settings, its page comes from TextureSlot
vec4 RenderText(Font font) {
    float pixelRange = font.PixelRange;
    vec2 textureSize = vec2(textureSize(FontAtlas, 0).xy);

    vec2 uv = inp.UVCoords;
    vec2 uvDx = dFdx(uv);
    vec2 uvDy = dFdy(uv);
    vec4 mtsdf = textureGrad(FontAtlas, vec3(uv, inp.TextureSlot), uvDx, uvDy);
    float sharpDist = (median(mtsdf.r, mtsdf.g, mtsdf.b) - 0.5) * pixelRange;
    float trueDist = (mtsdf.a - 0.5) * pixelRange;

    float texelScale = screenTexelScale(uvDx, uvDy, textureSize);
    float screenPerTexel = max(texelScale, 1.0 / pixelRange); // never squeeze the AA ramp below the atlas range
    vec2 Jdx = uvDx * textureSize; // atlas texels per screen px
    vec2 Jdy = uvDy * textureSize;
    float t = smoothstep(SmallTextSizeLo, SmallTextSizeHi, texelScale * font.EmSize);

    float outlineInner = inp.Extra.x;
    float glowWidth = inp.Extra.z;
    // Past the stored range every pixel reads as the same distance, an outer edge there would fill the whole glyph box.
    // Keep its AA ramp (half a screen px, many texels on small text) inside the range, the glow keeps its end point
    float reach = pixelRange * 0.5 - 1.0;
    float outlineOuter = min(inp.Extra.y, max(reach - 0.75 / screenPerTexel, 0.0));
    glowWidth = glowWidth > 0.0 ? inp.Extra.y + glowWidth - outlineOuter : 0.0;

    // Fill inside the outline's inner edge, outline out to its outer edge (no outline: both are the glyph edge)
    float fillCover = TextCoverage(sharpDist - outlineInner, screenPerTexel, Jdx, Jdy, t, pixelRange);
    float edgeDist = outlineOuter > 0.0 ? trueDist + outlineOuter : sharpDist;
    float shapeCover = TextCoverage(edgeDist, screenPerTexel, Jdx, Jdy, t, pixelRange);

    // Glow fades out from the outer edge
    vec4 glow = vec4(0.0);
    if (glowWidth > 0.0) {
        float falloff = clamp(1.0 + (trueDist + outlineOuter) / glowWidth, 0.0, 1.0);
        glow = Premultiply(vec4(inp.ColorChannel3.rgb, inp.ColorChannel3.a * falloff * falloff));
    }

    // Premultiplied, so fading into a transparent colour lowers alpha instead of darkening the edge
    vec4 inside = mix(Premultiply(inp.ColorChannel2), Premultiply(inp.ColorChannel1), fillCover);
    return Unpremultiply(mix(glow, inside, shapeCover));
}


const float TextileScale = 5.0; // textile pixels per sprite pixel, same as Object.frag

// See ObjectRect for the layout of Extra and the dyes
vec3 ApplyDyes(vec3 color, vec2 atlasPos) {
    uvec3 dyes = floatBitsToUint(inp.Extra2.yzw);
    ivec4 maskInfo = ivec4(round(inp.Extra));
    if (dyes == uvec3(0) || maskInfo.w < 0) {
        return color;
    }

    vec2 pos = atlasPos - vec2(maskInfo.x, inp.Extra1.x * textureSize(GameAtlasTexture, 0).y); // in sprite pixels
    vec4 mask = texelFetch(GameAtlasTexture, ivec3(maskInfo.yz + ivec2(pos), maskInfo.w), 0);

    for (int i = 0; i < 3; i++) {
        uint dye = dyes[i];
        if (mask[i] == 0.0 || dye == 0u) {
            continue;
        }

        vec3 fill = unpackUnorm4x8(dye).rgb;
        uint size = dye >> 28;
        if (size > 1u) { // a textile, it repeats
            vec2 start = vec2(dye >> 12 & 0xFFFu, dye & 0xFFFu);
            vec2 textilePos = mod((pos - AtlasPadding) * TextileScale, float(size));
            fill = texelFetch(GameAtlasTexture, ivec3(start + textilePos, dye >> 24 & 0xFu), 0).rgb;
        }
        color = fill * mask[i]; // the mask has the shading
    }
    return color;
}

// ---- Outline and glow, same as in Object.frag: what the Flash client gets from its GlowFilters ----

// alpha, blur and strength of the filters. The outline's blur (1.4) and strength (255) always end up filling 1 px all around
const float OutlineAlpha = 0.8;
const float GlowAlpha = 0.3;
const float GlowBlur = 12.0;
const float GlowStrength = 2.0;

float IsSolid(ivec2 texel, ivec4 frame, int layer) {
    if (any(lessThan(texel, frame.xy)) || any(greaterThanEqual(texel, frame.zw))) {
        return 0.0;
    }
    return texelFetch(GameAtlasTexture, ivec3(texel, layer), 0).a > 0.0 ? 1.0 : 0.0;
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

// Extra1 = (V, H, outline, W or 0 without glow), Extra2 = (height, dyes). V, W and H are the sprite's place in the atlas
vec4 RenderOutline() {
    bool hasOutline = inp.Extra1.z > 0.0;
    bool hasGlow = inp.Extra1.w > 0.0;

    vec2 uv = inp.UVCoords;
    vec2 dx = dFdx(uv);
    vec2 dy = dFdy(uv);
    int layer = inp.TextureSlot;
    vec2 texSize = vec2(textureSize(GameAtlasTexture, 0).xy);
    vec4 color = textureGrad(GameAtlasTexture, vec3(uv, layer), dx, dy);
    color.rgb = ApplyDyes(color.rgb, uv * texSize);

    float shade = (uv.y - inp.Extra1.x) / inp.Extra1.y - 0.4; // gets darker below 40%
    if (shade > 0.0) {
        color.rgb -= 0.241 * shade;
    }

    if (color.a > 0) {
        return color;
    }

    if (!hasOutline && !hasGlow) {
        discard;
    }

    float scale = clamp(inp.Extra2.x / 60.0, 1.0, 4.0);
    mat2 screenPerUv = inverse(mat2(dx, dy));
    vec2 pxPerTexel = vec2(length(screenPerUv[0]), length(screenPerUv[1])) / texSize;

    // Without glow the width isn't known, but the outline never goes past the padding
    ivec2 frameMin = ivec2(round(vec2(inp.Extra.x, inp.Extra1.x * texSize.y)));
    ivec2 frameMax = ivec2(hasGlow ? round(inp.Extra.x + inp.Extra1.w * texSize.x) : texSize.x, round((inp.Extra1.x + inp.Extra1.y) * texSize.y));

    vec3 outlineColor = inp.ColorChannel2.rgb;
    vec4 under = GetOutlineGlow(uv * texSize, pxPerTexel, ivec4(frameMin, frameMax), layer, hasOutline ? floor(scale) : 0.0,
        hasGlow ? GlowBlur * scale : 0.0, outlineColor, outlineColor);
    if (under.a <= 0.0) {
        discard;
    }
    return under;
}

vec4 RenderNoOutline(sampler2DArray tex) {
    return texture(tex, vec3(inp.UVCoords, inp.TextureSlot));
}

vec4 RenderMinimap() {
    return texture(MinimapTexture, inp.UVCoords); // texture repeats, coords can go past 0-1
}

vec4 RenderEllipse() {
    vec2 p = inp.UVCoords;
    vec2 outer = inp.Extra1.xy;
    vec2 inner = inp.Extra1.xy - inp.Extra1.z; // Extra1.z is the outline thickness

    vec2 o = p / outer;
    if (dot(o, o) > 1.0) {
        discard;
    }

    vec2 n = p / inner;
    return dot(n, n) > 1.0 ? inp.ColorChannel2 : inp.ColorChannel1;
}

const float CurveNone = 0.0;

// Graphics fill, everything is driven by d = signed local px from the shape's edge (<0 = glow area outside it).
// Vertex Extra = (edge distance, mode): mode 0 = straight edge (or plain fill), d is interpolated exactly from Extra.x.
// Graphics splits shapes so each triangle's own edge is the nearest one to its pixels.
// Mode +-1 = quadratic curve triangle (Loop-Blinn): uv (0,0) start, (0.5,0) control, (1,1) end, the curve is u^2 - v = 0,
// +1 keeps the chord side (curve bulging out), -1 keeps the control side (curve dipping in).
// C1 = fill, C2 = outline, C3 = glow colour (all per vertex), Extra2 = (outline width, glow width)
vec4 RenderVector() {
    float d;
    float mode = inp.Extra.y;
    if (abs(mode) < 0.5) {
        d = inp.Extra.x;
    } else {
        vec2 uv = inp.UVCoords;
        float f = uv.x * uv.x - uv.y;
        vec2 grad = vec2(dFdx(f), dFdy(f));
        float screenDist = f / max(length(grad), 1e-6); // first order distance to the curve, accurate near it
        d = -inp.Extra.y * screenDist / inp.PixelScale;
    }

    float outlineWidth = inp.Extra2.x;
    float glowWidth = inp.Extra2.y;
    float aa = max(fwidth(d), 1e-4) * 0.5; // ~1px transition at each band edge

    // Inside: outline band [0, outlineWidth], fill beyond it
    // Mixed premultiplied, so blending towards a transparent colour fades alpha instead of darkening (no dark fringes)
    float fillMask = outlineWidth > 0.0 ? smoothstep(outlineWidth - aa, outlineWidth + aa, d) : 1.0;
    vec4 inside = mix(Premultiply(inp.ColorChannel2), Premultiply(inp.ColorChannel1), fillMask);

    // Outside: glow fading from the edge out to glowWidth
    vec4 glow = vec4(0.0);
    if (glowWidth > 0.0) {
        float falloff = clamp(1.0 + d / glowWidth, 0.0, 1.0);
        glow = Premultiply(vec4(inp.ColorChannel3.rgb, inp.ColorChannel3.a * falloff * falloff));
    }

    vec4 pixel = mix(glow, inside, smoothstep(-aa, aa, d));
    return Unpremultiply(pixel); // back to straight alpha for the rest of the pipeline
}

void main() {
    vec4 pixel;
    int type = inp.Type;

    switch (type) {
        case IdSolidColor:      pixel = inp.ColorChannel1; break;
        case IdGameAtlas:       pixel = RenderOutline(); break;
        case IdUiAtlas:         pixel = RenderNoOutline(UiAtlasTexture); break;
        case IdUiAtlasLinear:   pixel = RenderNoOutline(UiAtlasTextureLinear); break; // todo: msdfa sampling
        case IdUiSlice:         pixel = nineSlice(UiAtlasTexture); break;
        case IdText: pixel = RenderText(Fonts[clamp(int(inp.Extra.w + 0.5), 0, MaxFonts - 1)]); break;
        case IdMinimap:         pixel = RenderMinimap(); break;
        case IdEllipse:         pixel = RenderEllipse(); break;
        case IdVector:          pixel = RenderVector(); break;
        default:                pixel = vec4(0); break;
    }

    // C1 tints textured sprites (white by default), solid/text/ellipse already use it as their color
    switch (type) {
        case IdSolidColor:
        case IdText:
        case IdEllipse:
        case IdVector:
            break;
        default: pixel *= inp.ColorChannel1; break;
    }

    pixel = pixel * inp.ColorMult + inp.ColorAdd;
    pixel.a *= inp.Alpha;

    if (pixel.a <= 0.0) { // fully transparent texels don't need blending
        discard;
    }

    FragColor = pixel;
}
