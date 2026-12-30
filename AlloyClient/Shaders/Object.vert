#version 460 core

#define SpritePaddingSize

uniform mat4 FullMatrix;
uniform mat4 BillMatrix;
uniform vec3 LightDirection;
uniform vec2 ScreenSize; // px
uniform float Zoom;
uniform int RenderPass;

const int OutlineGlowPass = 1; // 0 = opaque

const float TypeGameObject = 0.0;
const float TypeWall = 2.0;
const float TypeText = 3.0;
const float TypeBar = 4.0;
const float TypeEffect = 5.0;
const float TypeProjectile = 6.0;
const float TypeGround = 7.0;

// Matches EntityVertexData
struct InstanceData {
    vec4 Position;     // w = 1 if the sort id is only an offset, for walls that stay on the GPU while the camera moves
    vec4 Scale;        // xy = size, zw = offset of the center. Walls: x = face, y = 1 if blacked out, z = scale
    vec4 Rotation;     // x = sin, y = cos, z = scale of the whole quad, w = 1 if flipped, otherwise -1
    vec4 Info;         // EntityVertexInfo: x = type, y = shade, z = sort id, w = alpha
    vec4 UV;           // Bars: x = how full, 0 to 1
    uvec4 TextureInfo; // x = UV's atlas layer, y = color, z = flash color (packed RGBA, R in the low byte), w = sink cut as float bits (how much to cut sprite bottom (includes padding)):
    vec4 Mask;         // UV of the mask, same frame and size as UV. zw = 0 if there's none
    vec4 MaskFill1;    // fill where the mask is red: UV of a textile without its padding, or the rgb of a plain color. w = 0 if there's none
    vec4 MaskFill2;    // green
    vec4 MaskFill3;    // blue
    ivec4 MaskLayers;  // atlas layer of Mask and each fill, -1 = the fill is a plain color
};

layout(std140, binding = 0) readonly buffer InstanceBuffer {
    // No size here, drivers can take very long to link big arrays. The buffer already has one
    InstanceData data[];
} instanceBuffer;

out OBJECT_OUT {
    vec2 BaseUV;
    vec4 UV;
    flat vec4 Info;  // x = type, y = shade, z = sort id, w = alpha
    flat vec4 Color;
    flat vec4 Flash; // rgb = flash color, a = how far towards it. Bars: background color
    flat int UVLayer;
    float Zed;       // world z, walls shade their lower half with it
    flat float FaceShade; // walls only, 0 = blacked out
    flat vec4 Mask;       // dyes, see InstanceData
    flat vec4 MaskFills[3];
    flat ivec4 MaskLayers;
} vsOutput;

const vec4 Discarded = vec4(2, 0, 0, 0); // outside the screen, a triangle with all its corners here isn't drawn

bool IsSprite(float type) {
    return type == TypeGameObject || type == TypeEffect || type == TypeProjectile;
}

// Sprites and effect icons have pixels in both passes. Text is only in the blended one so its edges are smooth, and ground
// objects because they can be see-through. Walls and bars only in the opaque one
bool IsInPass(float type) {
    if (IsSprite(type)) {
        return true;
    }
    return (type == TypeText || type == TypeGround) == (RenderPass == OutlineGlowPass);
}

// ---- Walls ----

// Corners TL TR BR BL of each face in a unit cube
const vec3 WallFaces[20] = vec3[20](
    vec3(0, 1, 1), vec3(1, 1, 1), vec3(1, 1, 0), vec3(0, 1, 0), // Front
    vec3(1, 0, 1), vec3(0, 0, 1), vec3(0, 0, 0), vec3(1, 0, 0), // Back
    vec3(0, 0, 1), vec3(0, 1, 1), vec3(0, 1, 0), vec3(0, 0, 0), // Left
    vec3(1, 1, 1), vec3(1, 0, 1), vec3(1, 0, 0), vec3(1, 1, 0), // Right
    vec3(0, 0, 0), vec3(1, 0, 0), vec3(1, 1, 0), vec3(0, 1, 0)  // Top, flat at the instance's z
);

const vec3 WallNormals[5] = vec3[5](vec3(0, 1, 0), vec3(0, -1, 0), vec3(-1, 0, 0), vec3(1, 0, 0), vec3(0, 0, 1));

const vec2 WallUVs[4] = vec2[4](vec2(0, 0), vec2(1, 0), vec2(1, 1), vec2(0, 1));

const int WallCorners[6] = int[6](0, 1, 2, 0, 2, 3);

vec4 WallToClip(int face, int corner, vec3 origin, float scale) {
    vec3 p = WallFaces[face * 4 + corner];
    p.xy = (p.xy - 0.5) * 1.005 * scale + 0.5; // slight overlap to hide the seams between walls
    p.z *= scale;
    return vec4(p + origin, 1) * FullMatrix;
}

// Faces share the wall's sort depth, so faces turned away have to be culled here.
// Main culls GL front faces, so a face we can see is clockwise on screen
bool IsWallFaceVisible(int face, vec3 origin, float scale) {
    vec2 a = WallToClip(face, 0, origin, scale).xy; // the camera is orthographic, w is always 1
    vec2 ab = WallToClip(face, 1, origin, scale).xy - a;
    vec2 ac = WallToClip(face, 2, origin, scale).xy - a;
    return ab.x * ac.y - ab.y * ac.x < 0.0;
}

void DrawWall(int vertex, int face, bool isBlackedOut, vec3 origin, float scale, float sortId) {
    if (!IsWallFaceVisible(face, origin, scale)) {
        return;
    }

    int corner = WallCorners[vertex];
    gl_Position = WallToClip(face, corner, origin, scale);
    gl_Position.z = sortId;

    vsOutput.BaseUV = WallUVs[corner];
    vsOutput.Zed = WallFaces[face * 4 + corner].z * scale + origin.z;
    vsOutput.FaceShade = isBlackedOut ? 0.0 : 0.75 + 0.25 * max(dot(WallNormals[face], LightDirection), 0.0); // same as Model.vert and Connected.vert
}

// ---- Ground objects ----

void DrawGround(int vertex, vec3 origin) {
    vec2 corner = WallUVs[WallCorners[vertex]];

    gl_Position = vec4(vec3(corner, 0) + origin, 1) * FullMatrix;
    gl_Position.z = 0.0; // there's no depth test for these

    vsOutput.BaseUV = corner;
    vsOutput.Zed = origin.z;
}

// ---- Quads facing the camera: everything else ----

const float GlowRadius = 6.0; // px, half of GlowBlur in Object.frag

const vec2 QuadCorners[6] = vec2[6](vec2(0, 1), vec2(1, 1), vec2(0, 0), vec2(0, 0), vec2(1, 1), vec2(1, 0));

// corner is 0 to 1 on both axes
vec4 QuadToClip(vec2 corner, vec3 origin, vec4 scale, vec4 rotation) {
    float s = rotation.x * rotation.z;
    float c = rotation.y * rotation.z;
    vec2 p = (corner - 0.5) * scale.xy;
    vec2 rotated = vec2(p.x * c + p.y * s, p.y * c - p.x * s);
    vec2 offset = scale.zw * rotation.z * vec2(-rotation.w, 1.0); // mirrored with the sprite

    vec4 world = vec4(rotated + offset, 0, 1) * BillMatrix;
    world.xyz += origin;
    return world * FullMatrix;
}

// Puts a level quad on whole pixels and rounds its size (px). Every pixel then shows the same part of it wherever it is,
// so sprites' texels and bars' outlines don't change size while they move
vec2 SnapToPixels(vec2 clip, vec3 origin, vec4 scale, vec4 rotation, float minSize, out vec2 size) {
    const float bias = 0.55; // a bit over half, so sizes and positions right between two pixels don't flicker
    vec2 toPx = ScreenSize * 0.5;
    vec2 a = QuadToClip(vec2(0), origin, scale, rotation).xy * toPx;
    vec2 b = QuadToClip(vec2(1), origin, scale, rotation).xy * toPx;

    // Pixel edges are whole numbers from the corner of the screen, clip space starts in the middle
    vec2 low = floor(min(a, b) + toPx + bias) - toPx;
    size = max(floor(abs(b - a) + bias), vec2(minSize));

    vec2 isHighSide = step((a + b) * 0.5, clip * toPx);
    return (low + isHighSide * size) / toPx;
}

void DrawQuad(int vertex, float type, vec3 origin, vec4 scale, vec4 rotation, float sortId, float cut) {
    vec2 corner = QuadCorners[vertex];
    vec2 uv = rotation.w > 0.0 ? vec2(1.0 - corner.x, corner.y) : corner;

    if (cut > 0.0) {
        float sink = cut - SpritePaddingSize / scale.y;
        uv.y *= 1.0 - cut;
        scale.w += (2.0 * sink - cut) * scale.y * 0.5;
        scale.y *= 1.0 - cut;
    }
    vec4 position = QuadToClip(corner, origin, scale, rotation);

    // Rotated sprites have no edges to line up with the pixels, they keep moving smoothly. Text has its own AA
    bool isLevel = abs(rotation.x) < 1e-5;
    vec2 sizePx = vec2(0.0);
    if (isLevel && type != TypeText) {
        float minSize = type == TypeBar ? 3.0 : 0.0; // bars need room for an outline and some fill
        position.xy = SnapToPixels(position.xy, origin, scale, rotation, minSize, sizePx);
        // Texel edges can be exactly on a pixel's center now, 1/100 px to one side so rounding errors don't pick the texel
        uv += 0.01 / max(sizePx, vec2(1.0));
    }

    // The glow goes further than the padding of the sprite, the quad has to be bigger for it.
    // Not at the bottom of characters and objects, it's cut there
    if (RenderPass == OutlineGlowPass && IsSprite(type)) {
        vec2 toPx = ScreenSize * 0.5;
        vec2 topLeft = QuadToClip(vec2(0), origin, scale, rotation).xy;
        vec2 right = (QuadToClip(vec2(1, 0), origin, scale, rotation).xy - topLeft) * toPx;
        vec2 down = (QuadToClip(vec2(0, 1), origin, scale, rotation).xy - topLeft) * toPx;
        vec2 lengths = isLevel ? sizePx : vec2(length(right), length(down));
        if (min(lengths.x, lengths.y) >= 1.0) {
            float margin = ceil(GlowRadius * Zoom + max(1.0, Zoom));
            vec2 grow = (corner * 2.0 - 1.0) * margin;
            if (type == TypeGameObject) {
                grow.y = min(grow.y, 0.0);
            }
            position.xy += (normalize(right) * grow.x + normalize(down) * grow.y) / toPx;

            vec2 uvGrow = grow / lengths * vec2(1.0, 1.0 - cut);
            uv += rotation.w > 0.0 ? vec2(-uvGrow.x, uvGrow.y) : uvGrow;
        }
    }

    gl_Position = position;
    gl_Position.z = sortId;

    vsOutput.BaseUV = uv;
    vsOutput.Zed = origin.z;
}

void main() {
    InstanceData data = instanceBuffer.data[gl_VertexID / 6];
    int vertex = gl_VertexID % 6;
    float type = data.Info.x;
    float sortId = data.Info.z;

    gl_Position = Discarded;
    if (!IsInPass(type)) {
        return;
    }

    vsOutput.UV = data.UV;
    vsOutput.Info = data.Info;
    vsOutput.Color = unpackUnorm4x8(data.TextureInfo.y);
    vsOutput.Flash = unpackUnorm4x8(data.TextureInfo.z);
    vsOutput.UVLayer = int(data.TextureInfo.x);
    vsOutput.Mask = data.Mask;
    vsOutput.MaskFills = vec4[3](data.MaskFill1, data.MaskFill2, data.MaskFill3);
    vsOutput.MaskLayers = data.MaskLayers;

    if (type == TypeWall) {
        if (data.Position.w > 0.5) { // same as Wall.UpdateDepth
            sortId += 0.5 + 0.4 * (vec4(data.Position.xy + 0.5, 0, 1) * FullMatrix).y;
        }

        DrawWall(vertex, int(data.Scale.x), data.Scale.y > 0.5, data.Position.xyz, data.Scale.z, sortId);
    } else if (type == TypeGround) {
        DrawGround(vertex, data.Position.xyz);
    } else {
        DrawQuad(vertex, type, data.Position.xyz, data.Scale, data.Rotation, sortId, uintBitsToFloat(data.TextureInfo.w));
    }
}