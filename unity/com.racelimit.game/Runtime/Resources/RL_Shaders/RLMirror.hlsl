// What a wet road mirrors of the circuit: the picture that has just been drawn, looked up along the reflected ray ("screen-space
// reflection"). It can only find what's on the screen, and for the rest there's the sky. Valid as HLSL and GLSL (RLWetFilm.hlsl).
// RL_CLIP(p): a place to the screen (w: how far from the eye)   RL_DEPTH(uv): how far off what's drawn there is   RL_SCENE(uv): its colour
//   RL_OWN: whatever a shader's own variable needs before it   rlSee: how many steps (0: none of this), up or down, 1 / the picture's width and height
RL_OWN float4 rlSee;
float2 rlUv(float4 c) { return float2(0.5, 0.5) + 0.5 * float2(c.x, c.y * rlSee.y) / c.w; }
// from p on a road facing up, along d: the colour there in rgb; a: how sure. lost: 1 where the ray went off into the sky within the picture
float4 rlMirror(float3 p, float3 d, float3 up, float jit, float blur, out float lost)
{
    lost = 0.0; float n = rlSee.x; if (n < 1.0) return float4(0.0, 0.0, 0.0, 0.0);
    // (so close to the road that what's there is the road itself: on)
    float far = 140.0, t = 0.25, k = pow(far / t, 1.0 / n), was = 0.05; t *= lerp(1.0, k, jit); bool hit = false, beyond = false; float2 uv = float2(0.0, 0.0);
    RL_LOOP for (int i = 0; i < 40; i++)
    {
        if (float(i) >= n) break; float3 q = p + d * t; float4 c = RL_CLIP(q); if (c.w < 0.1) return float4(0.0, 0.0, 0.0, 0.0); uv = rlUv(c); if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0) return float4(0.0, 0.0, 0.0, 0.0);
        float z = RL_DEPTH(uv), in_ = c.w - z; if (in_ > 0.0 && in_ < max(0.6, (t - was) * 1.6) && dot(d, up) * t > 0.05) { hit = true; break; } lost = z > 900.0 ? 1.0 : 0.0; beyond = in_ < 0.0 && z <= 900.0; was = t; t *= k;
    }
    if (!hit && !beyond) return float4(0.0, 0.0, 0.0, 0.0); lost = 0.0;
    float a = was, b = t; if (hit) for (int m = 0; m < 4; m++) { float h = (a + b) * 0.5; float4 c = RL_CLIP(p + d * h); float2 u = rlUv(c); if (c.w > RL_DEPTH(u)) { b = h; uv = u; } else a = h; }
    // (further off than it went: what's there on the screen is near enough)
    // (the further what it mirrors, the more the rough road draws it out, up and down)
    float2 s = float2(0.0, blur * 0.035 * saturate(b / 14.0)); float3 c0 = RL_SCENE(uv) * 0.4 + (RL_SCENE(saturate(uv + s)) + RL_SCENE(saturate(uv - s))) * 0.3;
    float2 e = min(uv, 1.0 - uv); return float4(min(c0, float3(6.0, 6.0, 6.0)), (hit ? 1.0 : 0.9) * saturate(e.x * 12.0) * saturate(e.y * 12.0));
}
