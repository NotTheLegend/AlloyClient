#version 460 core

uniform sampler2D ScreenTexture;
uniform vec2 ScreenSize;   // px
uniform vec2 PlayerPos;    // px, from the bottom left
uniform float BlurRadius;  // px, 0 = off
uniform float Gray;        // 0 = off, otherwise how bright the gray is
uniform vec2 DarkRange;    // px from the player, where it starts to get dark and where nothing can be seen. y = 0 = off
uniform float Drowning;    // 0 = off, otherwise how red the edges are
uniform float Hurt;        // same, but only right at the edges
uniform float MapWidth;    // px, what isn't behind the HUD

out vec4 FragColor;

const int BlurSamples = 48;
const float GoldenAngle = 2.39996323;
const vec3 HurtColor = vec3(0.8, 0.0, 0.0);
const vec3 DrowningColor = vec3(1.0, 55.0 / 255.0, 0.0);

vec3 GetColor(vec2 px) {
    return texture(ScreenTexture, clamp(px, vec2(0.5), ScreenSize - 0.5) / ScreenSize).rgb;
}

// Samples in a spiral, all of them cover the same area
vec3 GetBlurred(vec2 px) {
    vec3 sum = vec3(0.0);
    for (int i = 0; i < BlurSamples; i++) {
        float radius = sqrt((float(i) + 0.5) / float(BlurSamples)) * BlurRadius;
        float angle = float(i) * GoldenAngle;
        sum += GetColor(px + vec2(cos(angle), sin(angle)) * radius);
    }
    return sum / float(BlurSamples);
}

void main() {
    vec2 px = gl_FragCoord.xy;
    vec3 color = BlurRadius > 0.0 ? GetBlurred(px) : GetColor(px);

    if (Gray > 0.0) {
        color = vec3(min((color.r + color.g + color.b) * Gray, 1.0));
    }

    if (DarkRange.y > 0.0) {
        color *= 1.0 - smoothstep(DarkRange.x, DarkRange.y, distance(px, PlayerPos));
    }

    // 1 in the corners, from the Flash client
    float edge = length(px / vec2(MapWidth, ScreenSize.y) * 2.0 - 1.0) / sqrt(2.0);
    if (Hurt > 0.0) {
        color = mix(color, HurtColor, smoothstep(0.5, 1.0, edge) * 0.8 * min(Hurt, 1.0));
    }

    if (Drowning > 0.0) {
        color = mix(color, DrowningColor, clamp((edge - 0.608) / 0.392, 0.0, 1.0) * 0.92 * Drowning);
    }

    FragColor = vec4(color, 1.0);
}
