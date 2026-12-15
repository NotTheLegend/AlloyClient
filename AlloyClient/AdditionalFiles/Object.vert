#version 460 core

#define ObjectBuffer

uniform mat4 FullMatrix;
uniform mat4 BillMatrix;
uniform int RenderPass;

const int OpaquePass = 0;
const int OutlineGlowPass = 1;

const vec2 objPos[6] = vec2[6](
    vec2(-0.5, 0.5),
    vec2(0.5, 0.5),
    vec2(-0.5, -0.5),
    vec2(-0.5, -0.5),
    vec2(0.5, 0.5),
    vec2(0.5, -0.5)
);

const vec2 objUV[6] = vec2[6](
    vec2(0.0, 1.0),
    vec2(1.0, 1.0),
    vec2(0.0, 0.0),
    vec2(0.0, 0.0),
    vec2(1.0, 1.0),
    vec2(1.0, 0.0)
);

// Wall faces, corners TL TR BR BL in a unit cube
const vec3 wallFaces[20] = vec3[20](
    vec3(0, 1, 1), vec3(1, 1, 1), vec3(1, 1, 0), vec3(0, 1, 0), // Front
    vec3(1, 0, 1), vec3(0, 0, 1), vec3(0, 0, 0), vec3(1, 0, 0), // Back
    vec3(0, 0, 1), vec3(0, 1, 1), vec3(0, 1, 0), vec3(0, 0, 0), // Left
    vec3(1, 1, 1), vec3(1, 0, 1), vec3(1, 0, 0), vec3(1, 1, 0), // Right
    vec3(0, 0, 0), vec3(1, 0, 0), vec3(1, 1, 0), vec3(0, 1, 0)  // Top, flat at the instance's z
);

const vec2 wallUV[4] = vec2[4](vec2(0, 0), vec2(1, 0), vec2(1, 1), vec2(0, 1));

const int wallCorner[6] = int[6](0, 1, 2, 0, 2, 3);

// Matches EntityVertexData
struct InstanceData {
    vec4 Position;    // w is padding
    vec4 Scale;
    vec4 Rotation;
    vec4 Info;        // EntityVertexInfo: x = type, y = shade, z = sort id, w = alpha
    vec4 UV;
    uvec4 TextureInfo; // x = UV's atlas layer, y = color, z = flash color (packed RGBA, R in the low byte), w = padding
    vec4 Mask;        // not used yet
    vec4 MaskFill1;
    vec4 MaskFill2;
    vec4 MaskFill3;
    ivec4 MaskLayers; // atlas layer of Mask and each fill
};

layout(std140, binding = 0) readonly buffer InstanceBuffer {
    InstanceData data[ObjectBuffer];
} instanceBuffer;

out OBJECT_OUT {
    vec2 BaseUV;
    vec4 UV;
    flat vec4 Info; // x = type, y = shade, z = sort id, w = alpha
    flat vec4 Color;
    flat vec4 Flash; // rgb = flash color, a = how far towards it
    flat int UVLayer;
    float Zed; // world z, walls shade their lower half with it
} vsOutput;

const float TypeGameObject = 0.0;
const float TypeWall = 2.0;
const float TypeText = 3.0;
const float TypeBar = 4.0;
const float TypeEffect = 5.0;

vec4 GetPosition(vec3 position, vec3 dataPosition, vec4 dataScale, vec4 rot, vec4 dataExtra) {
    float id = dataExtra.x;
    if (id == TypeGameObject || id == TypeText || id == TypeBar || id == TypeEffect) {
        vec4 pos = vec4(0);
        
        position.xy *= dataScale.xy;
        
        mat4 rotate = mat4(
            rot.y * rot.z, rot.x * rot.z, 0, dataScale.z * rot.z * -rot.w,
            -rot.x * rot.z, rot.y * rot.z, 0, dataScale.w * rot.z,
            0, 0, 1, 0,
            0, 0, 0, 1
        );
        
        pos = vec4(position, 1) * rotate * BillMatrix;
        pos.xyz += dataPosition;

        return pos;
    } else {
        position.xyz += dataPosition.xyz;
        return vec4(position, 1);
    }
}

vec2 GetUV(vec2 uv, float flip) {
    uv.x = 0.5 + (0.5 - uv.x) * flip;
    return uv;
}

vec4 WallCorner(int face, int corner, vec3 origin) {
    vec3 p = wallFaces[face * 4 + corner];
    p.xy = (p.xy - 0.5) * 1.005 + 0.5; // slight overlap to hide the seams between walls
    return vec4(p + origin, 1) * FullMatrix;
}

// Faces share the wall's sort depth, so faces turned away have to be culled here.
// Main culls GL front faces, so a face we can see is clockwise on screen
bool WallFaceVisible(int face, vec3 origin) {
    vec4 a = WallCorner(face, 0, origin);
    vec4 b = WallCorner(face, 1, origin);
    vec4 c = WallCorner(face, 2, origin);
    vec2 ab = b.xy / b.w - a.xy / a.w;
    vec2 ac = c.xy / c.w - a.xy / a.w;
    return ab.x * ac.y - ab.y * ac.x < 0.0;
}

void main() {
    int instanceId = gl_VertexID / 6;
    int verId = gl_VertexID % 6;

    InstanceData data = instanceBuffer.data[instanceId];

    // Sprites and effect icons draw in both passes, text only in the blended one so its edges are smooth, the rest only in the opaque one
    float type = data.Info.x;
    bool skip = RenderPass == OutlineGlowPass
        ? type != TypeGameObject && type != TypeEffect && type != TypeText
        : type == TypeText;
    if (skip) {
        gl_Position = vec4(2, 0, 0, 0); // Discard vertex
        return;
    }

    vsOutput.UV = data.UV;
    vsOutput.Info = data.Info;
    vsOutput.Color = unpackUnorm4x8(data.TextureInfo.y);
    vsOutput.Flash = unpackUnorm4x8(data.TextureInfo.z);
    vsOutput.UVLayer = int(data.TextureInfo.x);

    if (data.Info.x == TypeWall) {
        int face = int(data.Scale.x); // Front, Back, Left, Right, Top
        if (!WallFaceVisible(face, data.Position.xyz)) {
            gl_Position = vec4(2, 0, 0, 0); // Discard vertex
            return;
        }

        int corner = wallCorner[verId];
        vec4 wallPos = WallCorner(face, corner, data.Position.xyz);
        wallPos.z = data.Info.z;
        gl_Position = wallPos;

        vsOutput.BaseUV = wallUV[corner];
        vsOutput.Zed = wallFaces[face * 4 + corner].z + data.Position.z;
        return;
    }

    vec4 position = vec4(objPos[verId], 0, 1);
    position.xy *= data.Scale.xy;

    mat4 rotate = mat4(
        data.Rotation.y * data.Rotation.z, data.Rotation.x * data.Rotation.z, 0, data.Scale.z * data.Rotation.z * -data.Rotation.w,
        -data.Rotation.x * data.Rotation.z, data.Rotation.y * data.Rotation.z, 0, data.Scale.w * data.Rotation.z,
        0, 0, 1, 0,
        0, 0, 0, 1
    );
    
    position = position * rotate * BillMatrix;
    position.xyz += data.Position.xyz;
    position = position * FullMatrix;
    position.z = data.Info.z;
    gl_Position = position;
    
    vsOutput.BaseUV = GetUV(objUV[verId], data.Rotation.w);
    vsOutput.Zed = data.Position.z;
}