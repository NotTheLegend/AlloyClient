#version 460 core

uniform int Type;        // same as in MapInfo, 1 = stars, 2 = the water of the nexus
uniform vec2 Center;     // px, from the bottom left
uniform float Scale;     // px on the screen for each one of the Flash client
uniform float Angle;     // of the camera
uniform float Time;      // in seconds

out vec4 FragColor;

const float StarCell = 100.0; // one star in each
const float StarSize = 5.0;   // in its own pixels
const float WaterSpeed = 10.0;
const float WaterCell = 1024.0;
const int WaterOctaves = 8;

float GetRandom(vec2 p) {
    vec3 q = fract(p.xyx * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return fract((q.x + q.y) * q.z);
}

// The same pixels as in the sprites
vec3 GetStar(vec2 p) {
    vec2 cell = floor(p / StarCell);
    float pixel = 4.0 * (0.5 + 0.5 * GetRandom(cell + 7.7));
    vec2 corner = vec2(GetRandom(cell), GetRandom(cell + 3.3)) * (StarCell - StarSize * pixel);
    vec2 inside = floor((p - cell * StarCell - corner) / pixel) - 2.0;
    vec2 offset = abs(inside);
    if (max(offset.x, offset.y) > 2.0) {
        return vec3(0.0);
    }

    float ring = offset.x + offset.y;
    if (ring == 0.0) {
        return vec3(0.95);
    }

    float kind = GetRandom(cell + 5.1) * 4.0;
    if (kind < 1.0) {
        return ring == 1.0 ? vec3(0.72) : ring == 2.0 ? vec3(0.63) : vec3(0.0);
    }

    if (kind < 2.0) {
        return ring == 1.0 ? vec3(0.72) : vec3(0.0);
    }

    if (kind < 3.0) {
        return min(offset.x, offset.y) == 0.0 ? vec3(0.63) : vec3(0.0);
    }

    return vec3(0.0);
}

float GetNoise(vec2 p) {
    vec2 cell = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    float top = mix(GetRandom(cell), GetRandom(cell + vec2(1.0, 0.0)), f.x);
    float bottom = mix(GetRandom(cell + vec2(0.0, 1.0)), GetRandom(cell + vec2(1.0, 1.0)), f.x);
    return mix(top, bottom, f.y);
}

float GetWater(vec2 p) {
    p = (p - Time * WaterSpeed) / WaterCell;
    float sum = 0.0;
    float strength = 0.5;
    for (int i = 0; i < WaterOctaves; i++) {
        sum += GetNoise(p + float(i) * 17.0) * strength;
        p *= 2.0;
        strength *= 0.5;
    }
    return sum;
}

void main() {
    // It turns with the camera, but doesn't move with the player
    vec2 px = (gl_FragCoord.xy - Center) * vec2(1.0, -1.0) / Scale;
    float s = sin(Angle);
    float c = cos(Angle);
    vec2 p = vec2(px.x * c - px.y * s, px.x * s + px.y * c);

    vec3 color = Type == 1 ? GetStar(p) : vec3(0.0, 0.0, GetWater(p));
    FragColor = vec4(color, 1.0);
}
