#version 460 core

uniform sampler2DArray GameTexture;
uniform sampler2D MapTexture; // one pixel for each tile of the rect
uniform float TileSize; // px

// Matches OverlayKind
const int KindColor = 0;
const int KindSprite = 1;
const int KindOutline = 2;
const int KindGrid = 3;
const int KindBackground = 4;
const int KindMap = 5;

const int MaxMapSamples = 8; // in each direction

// Matches OverlayData
struct InstanceData {
    vec4 Rect;
    vec4 Color;
    vec4 UV;
    int Kind;
    int UVLayer;
    float Border;
    float Padding;
};

layout(std140, binding = 0) readonly buffer InstanceBuffer {
    InstanceData data[];
} instanceBuffer;

in OVERLAY_OUTPUT {
    vec2 position;
    vec2 uv;
    flat int instance;
} vsInput;

out vec4 FragColor;

vec4 GetSprite(InstanceData data) {
    vec2 texSize = vec2(textureSize(GameTexture, 0).xy);
    vec2 size = data.UV.zw * texSize;
    vec2 texel = clamp(floor(vsInput.uv * size), vec2(0.0), size - 1.0);
    return texture(GameTexture, vec3((data.UV.xy * texSize + texel + 0.5) / texSize, data.UVLayer));
}

// Averages every tile that's in the pixel, otherwise they flicker when it moves
vec4 GetMap(vec2 position) {
    ivec2 last = textureSize(MapTexture, 0) - 1;
    float tilesPerPixel = 1.0 / TileSize;
    int samples = clamp(int(ceil(tilesPerPixel)), 1, MaxMapSamples);
    vec4 sum = vec4(0.0);
    for (int y = 0; y < samples; y++) {
        for (int x = 0; x < samples; x++) {
            vec2 offset = samples == 1 ? vec2(0.0) : ((vec2(x, y) + 0.5) / float(samples) - 0.5) * tilesPerPixel;
            vec4 color = texelFetch(MapTexture, clamp(ivec2(floor(position + offset)), ivec2(0), last), 0);
            sum += vec4(color.rgb * color.a, color.a);
        }
    }

    return sum.a == 0.0 ? vec4(0.0) : vec4(sum.rgb / sum.a, sum.a / float(samples * samples));
}

void main() {
    InstanceData data = instanceBuffer.data[vsInput.instance];
    vec4 color = data.Color;

    if (data.Kind == KindSprite) {
        color *= GetSprite(data);
    } else if (data.Kind == KindOutline) {
        vec2 inside = vsInput.position - data.Rect.xy;
        if (all(greaterThanEqual(inside, vec2(0.0))) && all(lessThan(inside, data.Rect.zw))) {
            discard;
        }
    } else if (data.Kind == KindGrid) {
        vec2 px = fract(vsInput.position) * TileSize;
        if (min(px.x, px.y) >= 1.0) {
            discard;
        }

        color.a *= clamp((TileSize - 2.0) / 4.0, 0.0, 1.0); // there'd be nothing but lines
    } else if (data.Kind == KindBackground) {
        ivec2 px = ivec2(gl_FragCoord.xy);
        color = (px.x + px.y) % 8 == 0 ? data.UV : color; // the color of the diagonal lines
    } else if (data.Kind == KindMap) {
        color *= GetMap(vsInput.position - data.Rect.xy);
    }

    if (color.a <= 0.0) {
        discard;
    }

    FragColor = color;
}
