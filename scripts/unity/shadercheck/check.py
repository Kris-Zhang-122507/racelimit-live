"""Compiles the game's own shaders (Resources/RL_*/*.shader) outside Unity, as the HLSL they are, to catch mistakes in them: the
Slang compiler (pip install slangpy) with a small stand-in for UnityCG.cginc.   python3 check.py [name …]"""
import ctypes, glob, os, re, sys, slangpy
D = os.path.dirname(slangpy.__file__); L = ctypes.CDLL(sorted(glob.glob(D + "/libslang-compiler.so*"))[-1]); P, S, I = ctypes.c_void_p, ctypes.c_char_p, ctypes.c_int
for n, r, a in [("spCreateSession", P, [S]), ("spCreateCompileRequest", P, [P]), ("spSetCodeGenTarget", None, [P, I]), ("spFindProfile", I, [P, S]), ("spSetTargetProfile", None, [P, I, I]), ("spAddTranslationUnit", I, [P, I, S]), ("spAddTranslationUnitSourceString", None, [P, I, S, S]), ("spAddEntryPoint", I, [P, I, S, I]), ("spCompile", I, [P]), ("spGetDiagnosticOutput", S, [P]), ("spDestroyCompileRequest", None, [P])]: f = getattr(L, n); f.restype, f.argtypes = r, a
CG = """struct sampler2D_f { Texture2D<float4> t; SamplerState s; };
#define sampler2D sampler2D_f
struct sampler3D_f { Texture3D<float4> t; SamplerState s; };
#define sampler3D sampler3D_f
float4 tex3Dlod(sampler3D_f s, float4 u) { return s.t.SampleLevel(s.s, u.xyz, u.w); }
float4 tex2D(sampler2D_f s, float2 u) { return s.t.Sample(s.s, u); } float4 tex2Dlod(sampler2D_f s, float4 u) { return s.t.SampleLevel(s.s, u.xy, u.w); } float4 tex2Dbias(sampler2D_f s, float4 u) { return s.t.SampleBias(s.s, u.xy, u.w); }
float4x4 unity_ObjectToWorld, unity_WorldToObject, unity_MatrixVP, unity_MatrixV, glstate_matrix_projection, unity_CameraProjection; float3 _WorldSpaceCameraPos; float4 _Time, _ScreenParams, _ProjectionParams, unity_FogParams, unity_FogColor, _WorldSpaceLightPos0, _ZBufferParams;
#define UNITY_MATRIX_VP unity_MatrixVP
#define UNITY_MATRIX_V unity_MatrixV
#define UNITY_MATRIX_P glstate_matrix_projection
#define UNITY_PI 3.14159265
#define UNITY_VERTEX_INPUT_INSTANCE_ID
#define UNITY_VERTEX_OUTPUT_STEREO
#define UNITY_SETUP_INSTANCE_ID(v)
#define UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o)
#define UNITY_FOG_COORDS(n) float1 fogCoord : TEXCOORD##n;
#define UNITY_TRANSFER_FOG(o, p) o.fogCoord.x = exp2(-(unity_FogParams.x * p.z) * (unity_FogParams.x * p.z))
#define UNITY_APPLY_FOG(c, k) k.rgb = lerp(unity_FogColor.rgb, k.rgb, saturate(c.x))
float4 UnityObjectToClipPos(float4 v) { return mul(unity_MatrixVP, mul(unity_ObjectToWorld, float4(v.xyz, 1))); } float4 UnityObjectToClipPos(float3 v) { return UnityObjectToClipPos(float4(v, 1)); } float3 UnityObjectToWorldNormal(float3 n) { return normalize(mul(n, (float3x3)unity_WorldToObject)); } float3 UnityWorldSpaceViewDir(float3 p) { return _WorldSpaceCameraPos - p; } float Linear01Depth(float z) { return z; } float LinearEyeDepth(float z) { return z; }
#define FOG_EXP2 1
#define fixed float
#define fixed4 float4
#define fixed3 float3
"""
def text(path, seen):
    o = []
    for ln in open(path, encoding="utf-8-sig").read().splitlines():
        m = re.match(r'\s*#include\s+"([^"]+)"', ln)
        if not m: o.append(ln)
        elif m[1].endswith("UnityCG.cginc"): o.append(CG if m[1] not in seen else ""); seen.add(m[1])
        else: o.append(text(os.path.join(os.path.dirname(path), m[1]), seen))
    return "\n".join(o)
ses = L.spCreateSession(b""); R = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../../unity/com.racelimit.game/Runtime/Resources/"); bad = 0
for f in sorted(glob.glob(R + "RL_*/*.shader")):
    if sys.argv[1:] and not any(a in f for a in sys.argv[1:]): continue
    full = text(f, set()); parts = re.findall(r"(?:CGPROGRAM|HLSLPROGRAM)(.*?)(?:ENDCG|ENDHLSL)", full, re.S)
    inc = "\n".join(re.findall(r"(?:CGINCLUDE|HLSLINCLUDE)(.*?)(?:ENDCG|ENDHLSL)", full, re.S))
    for k, src in enumerate(parts):
        src = inc + src
        v, g = (re.search(r"#pragma " + w + r"\s+(\w+)", src)[1] for w in ("vertex", "fragment")); rq = L.spCreateCompileRequest(ses); L.spSetCodeGenTarget(rq, 6); L.spSetTargetProfile(rq, 0, L.spFindProfile(ses, b"sm_5_0")); t = L.spAddTranslationUnit(rq, 2, b"x"); L.spAddTranslationUnitSourceString(rq, t, os.path.basename(f).encode(), src.encode()); L.spAddEntryPoint(rq, t, v.encode(), 1); L.spAddEntryPoint(rq, t, g.encode(), 5)
        r = L.spCompile(rq); out = (L.spGetDiagnosticOutput(rq) or b"").decode(); L.spDestroyCompileRequest(rq); print("ok  " if r >= 0 else "BAD ", os.path.basename(f), f"pass {k}" if len(parts) > 1 else ""); bad += r < 0
        if r < 0: print("\n".join(l for l in out.splitlines() if "warning" not in l)[:2500])
sys.exit(bad > 0)
