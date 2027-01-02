// The face of a marshals' light panel: 48 x 48 LEDs. What it shows (PanelPlan.Show) flashes as the FIA's rules for these panels
// (standard 3504-2019, appendix 2) ask: twice a second, two yellows one after the other, and only the two for rain and a slippery road steady.
// The raindrops fall down the panel one behind the other. Valid as HLSL and, with names swapped, GLSL (scripts/unity/pbr/preview-page.js).
#define RL_LEDS 48.0
// how far inside a drop p is (below 0 inside): round at the bottom, drawn up to a point that leans to the left
float rlDrop1(float2 p)
{
    const float R = 0.155, H = 0.27; p.y -= 0.02; float2 ax = float2(-0.36, 0.933); float2 q = float2(abs(p.x * ax.y - p.y * ax.x), dot(p, ax)); // (along the drop, its round end at 0)
    float b = R / H, a = sqrt(1.0 - b * b), k = dot(q, float2(-b, a)); if (k < 0.0) return length(q) - R; if (k > a * H) return length(q - float2(0.0, H)); return dot(q, float2(a, b)) - R;
}
float rlDrops(float2 uv, float time)
{
    float d = 1.0, y = uv.y + time * 0.425; // (the whole pattern slides down and comes round again)
    for (int k = 0; k < 3; k++) for (int m = -1; m <= 1; m++) { float2 c = k == 0 ? float2(0.27, 0.30) : k == 1 ? float2(0.55, 0.66) : float2(0.79, 0.16); d = min(d, rlDrop1(float2(uv.x - c.x, frac(y) - c.y + float(m)))); }
    return d;
}
// 3 x 5 letters, each a number whose bits are its dots, from the top left
float rlLetter(float2 p, int a) { if (p.x < 0.0 || p.y < 0.0 || p.x >= 3.0 || p.y >= 5.0) return 0.0; float v = a == 0 ? 31183.0 : a == 1 ? 29263.0 : a == 2 ? 11117.0 : 23275.0; /* S, C, V, R */ return frac(floor(v / exp2((4.0 - floor(p.y)) * 3.0 + floor(p.x))) * 0.5) > 0.25 ? 1.0 : 0.0; }
float rlWord(float2 uv, int n, int a, int b, int c) { float w = float(n) * 4.0 - 1.0; float2 p = (uv - 0.5) * w * 1.34 + float2(w, 5.0) * 0.5; float k = floor(p.x / 4.0); return rlLetter(float2(p.x - k * 4.0, p.y), k < 0.5 ? a : k < 1.5 ? b : c) * (p.x < 0.0 || p.x >= w ? 0.0 : 1.0); }
// what the LED at uv (0..1, its middle) is lit in
float3 rlPanelLed(float2 uv, int show, float time)
{
    const float3 YEL = float3(1.0, 0.6, 0.0), RED = float3(1.0, 0.03, 0.02), GRN = float3(0.0, 0.72, 0.04), BLU = float3(0.02, 0.16, 1.0), WHT = float3(0.9, 0.95, 1.0), OFF = float3(0.0, 0.0, 0.0);
    if (show == 1) return YEL;
    if (show == 2) return abs(uv.x - uv.y) < 0.09 ? OFF : YEL; // (two yellows, one in each half)
    if (show == 3) return GRN;
    if (show == 4) return BLU;
    if (show == 5) return rlWord(uv, 2, 0, 1, 1) > 0.5 ? WHT : max(abs(uv.x - 0.5), abs(uv.y - 0.5)) > 0.435 ? YEL : OFF;
    if (show == 6) return rlWord(uv, 3, 2, 0, 1) > 0.5 ? WHT : max(abs(uv.x - 0.5), abs(uv.y - 0.5)) > 0.435 ? YEL : OFF;
    if (show == 7) return frac((floor(uv.x * 6.0) + floor(uv.y * 6.0)) * 0.5) < 0.25 ? WHT : OFF;
    if (show == 8) return frac(floor(uv.x * 7.0) * 0.5) < 0.25 ? YEL : RED;
    if (show == 10) return RED;
    if (show == 11) return rlWord(uv, 2, 0, 0, 0) > 0.5 ? WHT : OFF; // (SS: a standing start follows)
    if (show == 12) return rlWord(uv, 2, 3, 0, 0) > 0.5 ? WHT : OFF; // (RS: a rolling one)
    if (show == 9) { float d = rlDrops(uv, time); return d < -0.022 ? float3(0.06, 0.78, 1.0) : d < 0.006 ? float3(0.01, 0.1, 1.0) : OFF; }
    return OFF;
}
// how brightly it's lit just now: flash 0 keeps everything steady (Settings > Graphics)
float rlPanelLit(float2 uv, int show, float time, float flash) { if (flash < 0.5 || show == 0 || show == 8 || show == 9) return 1.0; float t = frac(time * 2.0); if (show == 2 && uv.x < uv.y) t = frac(t + 0.5); return t < 0.5 ? 1.0 : 0.0; }
// uv over the face, px: how much of the face one pixel of the screen covers
float3 rlPanelFace(float2 uv, int show, float time, float px, float flash)
{
    float2 cell = (floor(uv * RL_LEDS) + 0.5) / RL_LEDS, f = frac(uv * RL_LEDS) - 0.5; float dot_ = smoothstep(0.5, 0.36, length(f)) * 1.35, near_ = saturate(1.3 - px * RL_LEDS * 1.6); // (close up each LED shows; further off they run together)
    return rlPanelLed(cell, show, time) * rlPanelLit(cell, show, time, flash) * lerp(0.8, dot_, near_) + float3(0.012, 0.012, 0.014);
}
