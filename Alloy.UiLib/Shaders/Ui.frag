#version 450 core

in VS_OUT {
    vec2 UVCoords;
    vec4 Extra;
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

uniform sampler2D GameAtlasTexture;
uniform sampler2D UiAtlasTexture;
uniform sampler2D UiAtlasTextureLinear;
uniform sampler2D MinimapTexture;

// Font atlases, one per registered font family (FontCollection), picked per glyph by vertex Extra.w. Must match FontCollection.MaxFonts
const int MaxFonts = 8;
uniform sampler2D FontTextures[MaxFonts];
// Matches FontUniform
struct Font {
    float PixelRange; // msdf distance range, atlas texels
    vec2 TextureSize;
    float EmSize;     // atlas texels per em
};
uniform Font Fonts[MaxFonts];

uniform sampler2D TitleBackgroundTexture;
uniform sampler2D TitleGraphicTexture;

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
const int IdTitleBackground = 6;
const int IdTitleGraphic = 7;
const int IdMinimap = 8;
const int IdEllipse = 9;
const int IdVector = 10;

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

vec4 nineSlice(sampler2D tex) {
    vec2 uv;
    uv.x = scale(inp.UVCoords.x, inp.Extra1.xy, inp.Extra2.z, inp.Extra2.x);
    uv.y = scale(inp.UVCoords.y, inp.Extra1.zw, inp.Extra2.w, inp.Extra2.y);
    return texture(tex, uv);
}

float median(float a, float b, float c) {
    return max(min(a, b), min(max(a, b), c));
}

// Screen px per atlas texel
float screenTexelScale(vec2 uvDx, vec2 uvDy, vec2 textureSize) {
    vec2 screenSize = vec2(1.0) / (abs(uvDx) + abs(uvDy));
    return 0.5 * dot(vec2(1.0) / textureSize, screenSize);
}

// Sampler arrays may only be indexed with values that are the same across the whole draw, and one draw mixes fonts,
// so every font gets its own constant index branch. The derivatives come from outside the branch (textureGrad)
vec4 SampleFont(int font, vec2 uv, vec2 uvDx, vec2 uvDy) {
    switch (font) {
        case 1: return textureGrad(FontTextures[1], uv, uvDx, uvDy);
        case 2: return textureGrad(FontTextures[2], uv, uvDx, uvDy);
        case 3: return textureGrad(FontTextures[3], uv, uvDx, uvDy);
        case 4: return textureGrad(FontTextures[4], uv, uvDx, uvDy);
        case 5: return textureGrad(FontTextures[5], uv, uvDx, uvDy);
        case 6: return textureGrad(FontTextures[6], uv, uvDx, uvDy);
        case 7: return textureGrad(FontTextures[7], uv, uvDx, uvDy);
        default: return textureGrad(FontTextures[0], uv, uvDx, uvDy);
    }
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
// fontIndex picks the atlas sampler (sampler arrays can't sit in the struct), font is Fonts[fontIndex]
vec4 RenderText(int fontIndex, Font font) {
    float pixelRange = font.PixelRange;
    vec2 textureSize = font.TextureSize;

    vec2 uv = inp.UVCoords;
    vec2 uvDx = dFdx(uv);
    vec2 uvDy = dFdy(uv);
    vec4 mtsdf = SampleFont(fontIndex, uv, uvDx, uvDy);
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

float samp(vec2 uv, vec2 dx, vec2 dy) {
    return textureGrad(GameAtlasTexture, uv, dx, dy).a;
}

vec4 RenderOutline() {
    vec2 uv = inp.UVCoords;
    vec2 dx = dFdx(uv);
    vec2 dy = dFdy(uv);
    vec4 color = textureGrad(GameAtlasTexture, uv, dx, dy);

    if (inp.UVCoords.y > inp.Extra1.x) {
        color.rgb -= 0.241 * (((inp.UVCoords.y - inp.Extra1.y) / inp.Extra1.z) - 0.4);
    }

    if (color.a > 0) {
        return color;
    }

    if (inp.Extra1.w == -1 && inp.Extra2.z == -1){ // Outline and glow disabled
        discard;
    }

    vec4 outlineColor = inp.ColorChannel2;
    float scale = min(4, inp.Extra2.y / 60.0); // Extra2.y is the texture height 
    
    vec2 texSize = vec2(textureSize(GameAtlasTexture, 0));
    ivec2 currentTexel = ivec2(uv * texSize);

    float pxW = length(dx);
    float pxH = length(dy);
    float invPxW = 1.0 / pxW;
    float invPxH = 1.0 / pxH;
    vec2 invPx = vec2(1.0 / pxW, 1.0 / pxH);

    float outlineSize = floor(max(1, scale));
    float glowSize = max(6, 6.0 * scale);

    // Base directions (unit steps in screen space), scaled by i in the loop
    vec2 dirs[8] = vec2[](
    -dx - dy, -dy, dx - dy, dx,
    dx + dy,  dy, -dx + dy, -dx
    );

    float outlineAlpha = 0.0;
    float nearestDist = 999.0;

    for (float i = 1; i <= glowSize && outlineAlpha == 0.0; i++) {
        for (int j = 0; j < 8; j++) {
            vec2 sampleUV = uv + dirs[j] * i;
            ivec2 neighborTexel = ivec2(sampleUV * texSize);
            if (neighborTexel == currentTexel){
                continue;
            }

            if (texelFetch(GameAtlasTexture, neighborTexel, 0).a == 0){
                continue;
            }

            // Distance from fragment to nearest point on solid texel
            vec2 nearestPoint = clamp(uv, vec2(neighborTexel) / texSize, vec2(neighborTexel + ivec2(1)) / texSize);
            vec2 distPx = abs(uv - nearestPoint) * invPx;

            if (max(distPx.x, distPx.y) <= outlineSize) {
                outlineAlpha = 1.0;
                break;
            }

            nearestDist = min(nearestDist, length(distPx));
        }
    }

    if (inp.Extra1.w != -1 && outlineAlpha > 0.0){
        return vec4(outlineColor.rgb, 1.0);
    }

    if (inp.Extra2.z != -1 && nearestDist < 999.0) {
        float normalized = nearestDist / glowSize;
        float glowAlpha = 0.8 * exp(-normalized * 4) * (1.0 - smoothstep(0.8, 1.0, normalized));
        if (glowAlpha > 0.0){
            return vec4(outlineColor.rgb, glowAlpha);
        }
    }

    discard;
}

vec4 RenderNoOutline(sampler2D tex) {
    return texture(tex, inp.UVCoords);
}

vec4 RenderMinimap() {
    vec2 coords = inp.UVCoords;
    if (coords.x < 0 || coords.x > 1 || coords.y < 0 || coords.y > 1) {
        return vec4(0, 0, 0, 1);
    }

    return texture(MinimapTexture, coords);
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
        case IdText: {
            int font = clamp(int(inp.Extra.w + 0.5), 0, MaxFonts - 1); // per glyph family slot
            pixel = RenderText(font, Fonts[font]);
            break;
        }
        case IdTitleBackground: pixel = RenderNoOutline(TitleBackgroundTexture); break;
        case IdTitleGraphic:    pixel = RenderNoOutline(TitleGraphicTexture); break;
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
