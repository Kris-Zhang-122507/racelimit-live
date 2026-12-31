// The land beyond the circuit, for the Unity version: the hill a town climbs (Monaco, the hill over Baku's bay), and hills or
// mountains round the horizon where the real place has them. Heights in metres, bearings in degrees from north, `rise` the angle
// the tops stand above the horizon. The shapes are made up; where they stand and how high they look is as it really is, roughly.
const LAND = {
  "monte-carlo": { up: [318, 0.44, 640], ring: [[330, 75, 11.5], [55, 45, 7.5], [262, 36, 7]], col: "med" },
  spielberg: { ring: [[350, 70, 6.5], [70, 60, 5.6], [180, 70, 5.2], [265, 50, 6]], col: "forest" },
  "las-vegas": { ring: [[275, 62, 4.6], [70, 48, 3.8], [165, 40, 2.4], [15, 30, 2.6]], col: "desert" },
  suzuka: { ring: [[275, 62, 4.2], [335, 40, 3]], col: "forest" }, monza: { ring: [[345, 62, 2.6], [30, 40, 2.4]], col: "blue" },
  catalunya: { ring: [[40, 45, 3.4], [300, 40, 2.6], [190, 48, 2.3]], col: "med" }, "mexico-city": { ring: [[208, 45, 3.6], [120, 14, 5.4], [104, 11, 4.6], [345, 40, 2.2]], col: "blue" },
  interlagos: { ring: [[340, 60, 1.6], [150, 60, 1.4]], col: "forest" }, hungaroring: { ring: [[30, 70, 2.4], [250, 50, 1.8], [140, 40, 1.6]], col: "forest" },
  "kuala-lumpur": { ring: [[50, 60, 2.2]], col: "blue" }, montreal: { ring: [[297, 17, 3.1]], col: "forest" }, "spa-francorchamps": { ring: [[0, 90, 2.4], [120, 70, 2.6], [240, 70, 2.8]], col: "forest" },
  jeddah: { ring: [[85, 62, 1.5]], col: "desert" }, madring: { ring: [[325, 48, 2.6]], col: "blue" }, baku: { hill: [[40.3592, 49.8262, 720, 88], [40.3500, 49.8200, 1100, 120]], ring: [[245, 60, 2.6]], col: "desert" }, melbourne: { ring: [[85, 40, 1.1]], col: "blue" },
  austin: { ring: [[270, 60, 0.9]], col: "forest" }, silverstone: { ring: [[200, 80, 0.7]], col: "forest" },
};
const COL = { dune: [[0x9A9066, 0], [0x8A8558, 1]], forest: [[0x4C6638, 0], [0x3C5631, 0.35], [0x4F5F3E, 0.75], [0x7E7C6C, 1]], med: [[0x6D7549, 0], [0x5A6A3E, 0.3], [0x8C8769, 0.65], [0xB5AC97, 1]], desert: [[0x9A8565, 0], [0x8B7357, 0.4], [0x7A6350, 0.8], [0x8E7A66, 1]], blue: [[0x5F7450, 0], [0x5C6F5A, 0.4], [0x6B7A78, 1]] };
const hash = (i, j) => { const s = Math.sin(i * 127.1 + j * 311.7) * 43758.5453; return s - Math.floor(s); }, sm = (t) => t * t * (3 - 2 * t), S = (a, b, v) => sm(Math.max(0, Math.min(1, (v - a) / (b - a))));
const noise = (x, y) => { const i = Math.floor(x), j = Math.floor(y), u = sm(x - i), v = sm(y - j); return (hash(i, j) * (1 - u) + hash(i + 1, j) * u) * (1 - v) + (hash(i, j + 1) * (1 - u) + hash(i + 1, j + 1) * u) * v; };
const ridge = (x, y, n = 3) => { let a = 0.06, k = 0.5, f = 1; for (let o = 0; o < n; o++) { a += k * (1 - Math.abs(noise(x * f + o * 17, y * f - o * 9) * 2 - 1)); f *= 2.05; k *= 0.5; } return a; };
// → { relief(x, z): extra height of the land near the circuit, ring(box, base, under): positions, colours and triangles of the land beyond it }
export function farLand(tr, sky) {
  const L = LAND[tr.cfg.slug] ?? {}, [th, s, tx, tz] = sky.fit, [c0, c1] = sky.center, cs = Math.cos(th), sn = Math.sin(th), at = (la, lo) => { const e = (lo - c1) * Math.cos((c0 * Math.PI) / 180) * 111320, v = -(la - c0) * 110574; return [s * (cs * e - sn * v) + tx, s * (sn * e + cs * v) + tz]; };
  const dir = (deg) => { const e = Math.sin((deg * Math.PI) / 180), v = -Math.cos((deg * Math.PI) / 180); return [cs * e - sn * v, sn * e + cs * v]; }, P = []; let mx = 0, mz = 0; for (let i = 0; i < tr.N; i += 9) { P.push(tr.X[i], tr.Z[i]); mx += tr.X[i]; mz += tr.Z[i]; } mx /= P.length / 2; mz /= P.length / 2;
  const far = (x, z) => { let d = 1e18; for (let i = 0; i < P.length; i += 2) d = Math.min(d, (P[i] - x) ** 2 + (P[i + 1] - z) ** 2); return Math.sqrt(d); }, up = L.up ? dir(L.up[0]) : null, H = (L.hill ?? []).map(([la, lo, r, h]) => [...at(la, lo), r, h]), R = (L.ring ?? []).map(([b, w, e]) => [...dir(b), Math.cos((w * Math.PI) / 180), Math.tan((e * Math.PI) / 180), w < 15 ? w : 0]);
  const relief = (x, z) => { let h = 0; if (up || H.length) { const d = far(x, z); if (up) { const q = Math.hypot(x - mx, z - mz) || 1, w = S(-0.12, 0.55, ((x - mx) * up[0] + (z - mz) * up[1]) / q), v = Math.max(0, d - 95) * L.up[1] * w; h += L.up[2] * (1 - Math.exp(-v / L.up[2])) * (0.82 + 0.36 * ridge(x / 520, z / 520, 4)); } for (const [a, b, r, t] of H) { const q = Math.hypot(x - a, z - b) / r; if (q < 1) h += t * (1 - S(0.35, 1, q)) * S(60, 260, d); } } return h; };
  // (a cone: a lone volcano)
  const mount = (x, z) => { const dx = x - mx, dz = z - mz, r = Math.hypot(dx, dz) || 1; let e = 0; let g = 1; for (const [a, b, c, t, cone] of R) { const q = (dx * a + dz * b) / r; if (q <= c) continue; if (cone) { const v = t * Math.max(0, 1 - ((Math.acos(Math.min(1, q)) * 57.3) / cone)) ** 1.25; if (v > e) { e = v; g = 0; } } else { const v = t * S(0, 0.55, (q - c) / (1 - c)); if (v > e) { e = v; g = 1; } } } return e * r * S(1700, 4700, r) * (g ? 0.42 + 0.82 * ridge(x / 1500 + 3, z / 1500 + 8) : 0.93 + 0.12 * ridge(x / 700, z / 700)); };
  const ring = ([x0, z0, x1, z1], base, under) => {
    const n = 220, m = 20, pos = [], col = [], idx = [], C = (COL[L.col ?? (tr.cfg.scenery === "desert" ? "desert" : tr.cfg.scenery === "dunes" ? "dune" : "forest")]).map(([c, t]) => [[(c >> 16) / 255, ((c >> 8) & 255) / 255, (c & 255) / 255].map((v) => v ** 2.2 * 0.62), t]), top = Math.max(60, ...R.map((q) => q[3] * 5200)), px = (x0 + x1) / 2, pz = (z0 + z1) / 2;
    const W = [], X = [], w1 = m + 1; // (first which points are in the water, and how far the others are from it: hills come down to the shore gently)
    for (let i = 0; i <= n; i++) { const a = (i / n) * 2 * Math.PI, ca = Math.cos(a), sa = Math.sin(a), r0 = Math.min((x1 - px - 24) / Math.max(1e-6, Math.abs(ca)), (z1 - pz - 24) / Math.max(1e-6, Math.abs(sa)));
      for (let j = 0; j <= m; j++) { const r = r0 + (5700 - r0) * (j / m) ** 1.35, x = px + ca * r, z = pz + sa * r, w = under(x, z); X.push([x, z, j]); W.push(w); } }
    const D = W.map((w) => (w != null ? 0 : 1e6)), see = (k, q) => { const d = D[q] + Math.hypot(X[k][0] - X[q][0], X[k][1] - X[q][1]); if (d < D[k]) D[k] = d; };
    for (let o = 0; o < 2; o++) { for (let k = 0; k < D.length; k++) { if (k >= w1) see(k, k - w1); if (k % w1) see(k, k - 1); } for (let k = D.length - 1; k >= 0; k--) { if (k + w1 < D.length) see(k, k + w1); if ((k + 1) % w1) see(k, k + 1); } }
    { for (let k = 0; k < X.length; k++) { const [x, z, j] = X[k], w = W[k], near = S(0, 900, D[k]), e = (relief(x, z) + mount(x, z)) * (j ? near : 1), h = w != null ? w - 4 : base(x, z) - relief(x, z) + e - (j ? 0 : 1.2 + mount(x, z)); pos.push(x, h, z);
        const t = Math.max(0, Math.min(1, e / top)), c0 = Math.max(1, C.findIndex((q) => q[1] >= t)), [A, ta] = C[c0 - 1], [B, tb] = C[c0], u = (t - ta) / (tb - ta), g = 0.8 + 0.4 * noise(x / 700, z / 700); for (let c = 0; c < 3; c++) col.push((A[c] + (B[c] - A[c]) * u) * g); } }
    for (let i = 0; i < n; i++) for (let j = 0; j < m; j++) { const q = i * (m + 1) + j, p = q + m + 1; idx.push(q, p, q + 1, q + 1, p, p + 1); } return { pos, col, idx };
  };
  return { relief, ring };
}
