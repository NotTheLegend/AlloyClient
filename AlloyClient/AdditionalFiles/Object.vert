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

struct extra {
    float Type;
    float SortId;
    float Shade;
    float Alpha;
};

struct InstanceExtra {
    float Type;
    float SortId;
    float Shade;
    float Alpha;
};

// Matches VertexObject
struct InstanceData {
    vec4 Position;
    vec4 Scale;
    vec4 Rotation;
    InstanceExtra Extra;
    vec4 UV;
    uvec4 Data;       // x = UV's atlas layer, y = color, z = flash color (packed RGBA, R in the low byte)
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
    extra Extra;
    flat vec4 Color;
    flat vec4 Flash; // rgb = flash color, a = how far towards it
    flat int UVLayer;
} vsOutput;

const float TypeGameObject = 0.0;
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

void main() {
    int instanceId = gl_VertexID / 6;
    int verId = gl_VertexID % 6;

    InstanceData data = instanceBuffer.data[instanceId];

    if (RenderPass == OutlineGlowPass && data.Extra.Type != TypeGameObject){
        gl_Position = vec4(2, 0, 0, 0); // Discard vertex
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
    position.z = data.Extra.SortId;
    gl_Position = position;
    
    vsOutput.BaseUV = GetUV(objUV[verId], data.Rotation.w);
    vsOutput.UV = data.UV;
    vsOutput.Extra = extra(data.Extra.Type, data.Extra.SortId, data.Extra.Shade, data.Extra.Alpha);
    vsOutput.Color = unpackUnorm4x8(data.Data.y);
    vsOutput.Flash = unpackUnorm4x8(data.Data.z);
    vsOutput.UVLayer = int(data.Data.x);
}