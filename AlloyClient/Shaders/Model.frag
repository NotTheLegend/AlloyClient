#version 460 core

uniform sampler2DArray GameTexture;

in MODEL_OUT {
    vec2 BaseUV;
    vec4 UV;
    float Zed;
    float FaceShade;
    flat int UVLayer;
} input1;

out vec4 FragColor;

vec2 map(vec2 base, vec2 uvMin, vec2 uvMax) {
    return vec2(base.x * (uvMax.x - uvMin.x) + uvMin.x, base.y * (uvMax.y - uvMin.y) + uvMin.y);
}

void main() {
    vec2 uv = map(fract(input1.BaseUV), input1.UV.xy, input1.UV.xy + input1.UV.zw);
    vec4 color = texture(GameTexture, vec3(uv, input1.UVLayer));
    
    if (color.a < 0.5) { // transparent pixels can't hide what's behind them
        discard;
    }

    color.rgb *= input1.FaceShade;
    color.rgb -= 0.241 * clamp(0.6 - input1.Zed, 0.0 , 0.6);
    
    FragColor = vec4(color.rgb, 1.0);
}