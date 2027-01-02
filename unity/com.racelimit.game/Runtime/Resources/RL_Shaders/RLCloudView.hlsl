// The sums of RL_CloudView.shader: the clouds as the camera sees them, a few points of the picture each frame. Valid as HLSL and GLSL (RLStorm.hlsl).
// A camera is its right, up and forward; w of the first two: how wide and how high it sees. Where direction d is in its picture (0 … 1):
float2 rlInView(float3 d, float4 X, float4 Y, float4 Z) { float z = dot(d, Z.xyz); if (z < 0.01) return float2(-9.0, -9.0); return float2(0.5, 0.5) + 0.5 * float2(dot(d, X.xyz) / (z * X.w), dot(d, Y.xyz) / (z * Y.w)); }
#ifdef RL_VIEW
float4 rlNowX, rlNowY, rlNowZ, rlWasX, rlWasY, rlWasZ, rlGrid; // (the camera now, and a frame ago; the picture's width and height, points to a block's side, a random turn)
float4 rlPick, rlMoved; // (which point of each block this time; x, z: how far the camera has come through the air since the last frame, km; w: 1 = nothing kept from before)
sampler2D rlNew, rlNewFar, rlKept;
float3 rlRay(float2 uv) { uv = uv * 2.0 - 1.0; return normalize(rlNowZ.xyz + rlNowX.xyz * (uv.x * rlNowX.w) + rlNowY.xyz * (uv.y * rlNowY.w)); }
// first: the cloud at this frame's point of each block
float4 rlSome(float2 uv, out float off)
{
    float2 cell = floor(uv * ceil(rlGrid.xy / rlGrid.z)), at = cell * rlGrid.z + rlPick.xy; float3 d = rlRay((at + 0.5) / rlGrid.xy); off = 2.0; if (d.y < -0.02) return float4(0.0, 0.0, 0.0, 0.0);
    return rlStorm(d, frac(52.9829189 * frac(dot(at, float2(0.06711056, 0.00583715))) + rlGrid.w), off);
}
// what was there before, without going softer each time it's moved (Catmull-Rom)
float4 rlOld(float2 uv)
{
    float2 p = uv * rlGrid.xy, c = floor(p - 0.5) + 0.5, f = p - c, w0 = f * (-0.5 + f * (1.0 - 0.5 * f)), w1 = 1.0 + f * f * (-2.5 + 1.5 * f), w2 = f * (0.5 + f * (2.0 - 1.5 * f)), w3 = f * f * (-0.5 + 0.5 * f), m = w1 + w2, a = (c - 1.0) / rlGrid.xy, b = (c + w2 / m) / rlGrid.xy, e = (c + 2.0) / rlGrid.xy;
    float4 s = RL_TEX(rlKept, b) * (m.x * m.y) + RL_TEX(rlKept, float2(b.x, a.y)) * (m.x * w0.y) + RL_TEX(rlKept, float2(b.x, e.y)) * (m.x * w3.y) + RL_TEX(rlKept, float2(a.x, b.y)) * (w0.x * m.y) + RL_TEX(rlKept, float2(e.x, b.y)) * (w3.x * m.y);
    return max(float4(0.0, 0.0, 0.0, 0.0), s / (m.x * m.y + m.x * (w0.y + w3.y) + m.y * (w0.x + w3.x)));
}
// then: those put in with what was kept, which has moved on with the camera and the wind
float4 rlAll(float2 uv)
{
    float2 px = floor(uv * rlGrid.xy), n = ceil(rlGrid.xy / rlGrid.z), cell = floor(px / rlGrid.z), sub = px - cell * rlGrid.z; float3 d = rlRay(uv); if (d.y < -0.02) return float4(0.0, 0.0, 0.0, 0.0);
    float2 near_ = ((px - rlPick.xy) / rlGrid.z + 0.5) / n; float off = RL_TEX(rlNewFar, near_).x; // (this frame's points, and where this one lies between them)
    float3 was = d * off + float3(rlMoved.x, 0.0, rlMoved.z); float2 q = rlInView(was, rlWasX, rlWasY, rlWasZ), e = min(q, 1.0 - q); bool lost = rlMoved.w > 0.5 || min(e.x, e.y) < 0.0, mine = abs(sub.x - rlPick.x) < 0.5 && abs(sub.y - rlPick.y) < 0.5;
    float4 now = RL_TEX(rlNew, mine ? (cell + 0.5) / n : near_);
    // (and not too far from what's round it now, so nothing trails behind)
    float4 old = rlOld(q), lo = now, hi = now, all_ = now * 4.0; for (int k = 0; k < 4; k++) { float4 t = RL_TEX(rlNew, (cell + 0.5 + float2(k == 0 || k == 2 ? -1.0 : 1.0, k < 2 ? -1.0 : 1.0)) / n); lo = min(lo, t); hi = max(hi, t); all_ += t; } if (lost) return all_ / 8.0; float4 room = (hi - lo) * 0.5 + 0.06; old = clamp(old, lo - room, hi + room);
    return mine ? lerp(old, all_ / 8.0, 0.2) : old;
}
#endif
