// A grandstand on a given outline (from the map, or a plain rectangle): rows of people rising away from the road, stairs
// between the blocks, a rail along the front. The bigger ones have two tiers, a wall behind and a roof held from the back on
// steel beams; the smaller ones stand on scaffolding, as the ones put up for the race weekend do.
//   stand(K, P, near, ground, seed)   K a Kit (landmarks.js), P [[x, z], …], near(x, z) how far the road is, ground(x, z) its height
//   standMaterials(crowd)             the materials by the names used here
import * as THREE from "three";
import { Kit } from "./landmarks.js?v=mycy0kom";
const V = (x, y, z) => new THREE.Vector3(x, y, z), lerp = (a, b, t) => a + (b - a) * t;
function axis(P) { let cx = 0, cz = 0; for (const p of P) { cx += p[0] / P.length; cz += p[1] / P.length; } let best = null; for (let k = 0; k < 90; k++) { const a = (k * Math.PI) / 90, c = Math.cos(a), s = Math.sin(a); let u0 = 1e9, u1 = -1e9, v0 = 1e9, v1 = -1e9; for (const [x, z] of P) { const u = (x - cx) * c + (z - cz) * s, v = -(x - cx) * s + (z - cz) * c; u0 = Math.min(u0, u); u1 = Math.max(u1, u); v0 = Math.min(v0, v); v1 = Math.max(v1, v); } const A = (u1 - u0) * (v1 - v0); if (!best || A < best.A) best = { A, a, u0, u1, v0, v1 }; }
  let { a, u0, u1, v0, v1 } = best; if (v1 - v0 > u1 - u0) { a += Math.PI / 2; [u0, u1, v0, v1] = [v0, v1, -u1, -u0]; } return { cx, cz, c: Math.cos(a), s: Math.sin(a), u0, u1, v0, v1 }; }
export function stand(K, P, near, ground, seed = 0, opt = {}) {
  const A = axis(P), L = A.u1 - A.u0, at = (u, v) => [A.cx + u * A.c - v * A.s, A.cz + u * A.s + v * A.c]; if (L < 10 || A.v1 - A.v0 < 4.5) return false;
  const loc = P.map(([x, z]) => [(x - A.cx) * A.c + (z - A.cz) * A.s, -(x - A.cx) * A.s + (z - A.cz) * A.c]);
  // how far the outline reaches across at u
  const across = (u) => { let a = 1e9, b = -1e9; for (let i = 0; i < loc.length; i++) { const [p, q] = loc[i], [r, s] = loc[(i + 1) % loc.length]; if (p > u === r > u) continue; const v = q + ((s - q) * (u - p)) / (r - p); a = Math.min(a, v); b = Math.max(b, v); } return b > a ? [a, b] : null; };
  const n = Math.max(2, Math.round(L / 6)), S = []; for (let i = 0; i <= n; i++) { const u = lerp(A.u0 + 0.25, A.u1 - 0.25, i / n), r = across(u); if (r && r[1] - r[0] > 3) S.push([u, r[0], r[1]]); } if (S.length < 2) return false;
  let f = 0; for (const [u, a, b] of S) f += near(...at(u, a)) < near(...at(u, b)) ? -1 : 1; const fs = f < 0 ? 0 : 1; // (its front: the side by the road)
  const C = S.map(([u, a, b]) => ({ u, F: fs ? b : a, B: fs ? a : b })), m = C.length - 1, D = C.map((q) => Math.abs(q.F - q.B)).sort((a, b) => a - b)[m >> 1], big = D > 13 && L > 34 && (seed % 6 !== 5 || D > 18), two = D > 24;
  let y = 0; for (const q of C) y += ground(...at(q.u, q.F)) / (m + 1);
  const pt = (i, t, h) => { const x = Math.min(m, Math.max(0, i)), k = Math.min(m - 1, Math.floor(x)), g = x - k, a = C[k], b = C[k + 1], [X, Z] = at(lerp(a.u, b.u, g), lerp(lerp(a.F, a.B, t), lerp(b.F, b.B, t), g)); return V(X, y + h, Z); };
  const run = 0.85, tier = (t0, h0, t1, rise) => { // from t0 (0 the front, 1 the back) at height h0 up to t1
    const rows = Math.max(3, Math.round(((t1 - t0) * D) / run)), h1 = h0 + rows * rise; K.grid("crowd", m, 1, (i, j) => pt(i * m, lerp(t0, t1, j), lerp(h0, h1, j)), { two: true, smooth: false, uv: (i, j) => [(i * L) / 40 + seed * 0.13, (j * rows) / 8] });
    const st = Math.max(2, Math.round(L / 17)); for (let k = 0; k <= st; k++) { const c = lerp(0.12, m - 0.12, k / st), w = (0.6 * m) / L, q = [pt(c - w, t0, h0 + 0.1), pt(c + w, t0, h0 + 0.1), pt(c + w, t1, h1 + 0.1), pt(c - w, t1, h1 + 0.1)]; K.quad("grey", ...q); K.quad("grey", ...[...q].reverse()); }
    K.path("tube", Array.from({ length: m + 1 }, (_, i) => pt(i, t0 - 0.02, h0 + 1.15)), 0.045, 4); K.path("tube", Array.from({ length: m + 1 }, (_, i) => pt(i, t0 - 0.02, h0 + 0.6)), 0.03, 4); return h1; };
  const face = (mat, t0, h0, t1, h1) => K.grid(mat, m, 1, (i, j) => pt(i * m, lerp(t0, t1, j), lerp(h0, h1, j)), { two: true, smooth: false }), clad = ["white", "pale", "dark", "white", "blue"][seed % 5];
  const ends = (mat, p) => { for (const e of [0, m]) { const q = p.map(([t, h]) => pt(e, t, h)); for (let k = 1; k + 1 < q.length; k++) { K.tri(mat, q[0], q[k], q[k + 1]); K.tri(mat, q[0], q[k + 1], q[k]); } } };
  let top;
  if (opt.walk) { // two tiers with a walkway between them, open at the back, under roofs of their own (Shanghai's H and K)
    face("grey", 0, -4, 0, 2.2); face("board", 0.002, 0.7, 0.002, 1.9); const h1 = tier(0.01, 2.0, 0.44, 0.4); face("grey", 0.44, h1, 0.52, h1); face("grey", 0.52, h1, 0.52, h1 + 1.5); top = tier(0.52, h1 + 1.4, 0.97, 0.47);
    ends("grey", [[0, -4], [0, 2], [0.44, h1], [0.52, h1], [0.52, -4]]); ends("grey", [[0.52, -4], [0.52, h1 + 1.4], [0.97, top], [1, top], [1, -4]]); face("pale", 1, -4, 1, top + 1.1); for (let h = 3.6; h < top; h += 3.6) K.path("tube", Array.from({ length: m + 1 }, (_, i) => pt(i, 1.006, h)), 0.11, 4);
    for (let k = 0, c = Math.round(L / 12); k <= c; k++) { const i = lerp(0.05, m - 0.05, k / c); K.bar("grey", pt(i, 1.03, -4), pt(i, 1.03, top + 1.1), 0.36, 6); } face("glass", 1.008, 0.4, 1.008, 2.9);
  } else if (big) {
    face("grey", 0, -4, 0, 2.2); face("board", 0.002, 0.7, 0.002, 1.9);
    if (two) { const h1 = tier(0.01, 2.0, 0.46, 0.43); face("shade", 0.46, h1, 0.46, h1 + 3.2); face("grey", 0.38, h1 + 2.6, 0.38, h1 + 4.2); face("grey", 0.38, h1 + 2.6, 0.47, h1 + 2.6); top = tier(0.38, h1 + 3.9, 0.97, 0.52); ends("grey", [[0, -4], [0, 2], [0.46, h1], [0.46, -4]]); ends("grey", [[0.38, h1 + 2.6], [0.38, h1 + 3.9], [0.97, top], [1, top], [1, h1 + 1]]); ends("grey", [[0.46, -4], [0.46, h1 + 2.6], [1, h1 + 2.6], [1, -4]]); }
    else { top = tier(0.01, 2.0, 0.97, 0.47); ends("grey", [[0, -4], [0, 2], [0.97, top], [1, top], [1, -4]]); }
    // behind: a wall in panels with floors marked across it and windows of the lounges under the top rows
    face(clad, 1, -4, 1, top + 1.2); for (let h = 4; h < top - 1; h += 4) { K.path("tube", Array.from({ length: m + 1 }, (_, i) => pt(i, 1.004, h)), 0.09, 4); } if (top > 9) face("glass", 1.006, top - 3.4, 1.006, top - 1.2);
    // the roof, thin at its front edge, over the back three quarters
    const r0 = top + 4.2, fr = two ? 0.06 : 0.16, H = (t) => r0 + 2.1 * Math.sin(Math.min(1, (1.04 - t) / 0.75) * 1.3), rf = (o) => (i, j) => pt(i * m, lerp(1.05, fr, j), H(lerp(1.05, fr, j)) + o); K.grid(seed % 3 === 2 ? "grey" : "white", m, 5, rf(0.35), { two: true }); K.grid("under", m, 5, rf(0), { two: true }); for (const t of [1.05, fr]) K.path("tube", Array.from({ length: m + 1 }, (_, i) => pt(i, t, H(t) + 0.17)), 0.26, 6);
    const cs = Math.max(2, Math.round(L / 11)); for (let k = 0; k <= cs; k++) { const i = lerp(0.1, m - 0.1, k / cs); K.bar("tube", pt(i, 1.02, -4), pt(i, 1.02, H(1.02)), 0.24, 6); for (const [a, b] of [[1.02, 0.72], [0.72, 0.4], [0.4, fr]]) K.bar("tube", pt(i, a, H(a) - 0.2), pt(i, b, H(b) - 0.2), 0.14, 5); K.bar("tube", pt(i, 0.98, top - 0.4), pt(i, 0.55, H(0.55) - 0.25), 0.1, 5); }
  } else { // on scaffolding
    top = tier(0.01, 1.6, 0.97, 0.45); face("shade", 0.012, 1.35, 0.97, top - 0.28); face("board", 0, 0.35, 0, 1.6); const H = (t) => lerp(1.3, top - 0.3, t), cs = Math.max(2, Math.round(L / 5)), ts = Math.max(1, Math.round(D / 4));
    for (let k = 0; k <= cs; k++) { const i = (k / cs) * m; for (let q = 0; q <= ts; q++) { const t = 0.02 + (0.95 * q) / ts; K.bar("tube", pt(i, t, -3), pt(i, t, H(t)), 0.045, 4); if (q) { const t0 = t - 0.95 / ts; K.bar("tube", pt(i, t0, 0.2), pt(i, t, H(t)), 0.03, 3); if (k === 0 || k === cs || q === ts) for (let h = 2; h < H(t0); h += 2) K.bar("tube", pt(i, t0, h), pt(i, t, h), 0.03, 3); } } if (k) { const j = ((k - 1) / cs) * m; K.bar("tube", pt(j, 0.97, k % 2 ? 0 : H(0.97)), pt(i, 0.97, k % 2 ? H(0.97) : 0), 0.03, 3); for (let h = 2; h < H(0.97); h += 2) K.bar("tube", pt(j, 0.97, h), pt(i, 0.97, h), 0.03, 3); } }
    K.path("tube", Array.from({ length: m + 1 }, (_, i) => pt(i, 0.97, top + 1.1)), 0.04, 4); for (let k = 0; k <= cs; k++) { const i = (k / cs) * m; K.bar("tube", pt(i, 0.97, top - 0.3), pt(i, 0.97, top + 1.1), 0.035, 3); }
  }
  // great white dishes like lotus leaves, by turns high and low, each hung by cables from a mast through its middle
  for (const [x, z, top2] of opt.leaves ?? []) { const g = ground(x, z), h = g + top2 - 1.6; K.lathe("leaf", x, h, z, [[1.1, -2.4], [6, -1.3], [12, 0.5], [15.4, 2.2], [15.6, 2.6], [12, 1.1], [6, -0.7], [1.1, -1.7]], 36); K.bar("rim", V(x, g - 3, z), V(x, h + 15, z), 0.62, 10, 0.22); K.path("rim", Array.from({ length: 37 }, (_, k) => V(x + 15.6 * Math.cos((k / 36) * 2 * Math.PI), h + 2.45, z + 15.6 * Math.sin((k / 36) * 2 * Math.PI))), 0.13, 5);
    for (let k = 0; k < 12; k++) { const a = ((k + 0.5) / 12) * 2 * Math.PI, c = Math.cos(a), q = Math.sin(a); K.bar("rim", V(x, h + 14, z), V(x + 14.6 * c, h + 2.2, z + 14.6 * q), 0.055, 4); K.path("rim", [[1, -2.5], [6, -1.45], [12, 0.35], [15.4, 2.05]].map(([r, y2]) => V(x + r * c, h + y2, z + r * q)), 0.09, 4); } }
  // the stairs up to the back of it, in towers of their own
  for (const t of opt.stair ?? []) { const [x, z] = t.c, g = ground(x, z), [p0, p1, p2] = t.p, w = Math.hypot(p1[0] - p0[0], p1[1] - p0[1]), d = Math.hypot(p2[0] - p1[0], p2[1] - p1[1]), yaw = Math.atan2(p1[1] - p0[1], p1[0] - p0[0]); K.box("grey", x, g - 2, z, w, 10, d, yaw); K.box("white", x, g + 8, z, w + 0.8, 0.35, d + 0.8, yaw); K.box("shade", x, g + 1, z, w * 0.55, 6.2, d + 0.12, yaw); K.box("shade", x, g + 1, z, w + 0.12, 6.2, d * 0.5, yaw); }
  return true;
}
export const standMaterials = (crowd, board) => { const M = new Map(), mk = (name, color, o = {}) => new THREE.MeshStandardMaterial({ name, color, roughness: 0.7, ...o }), make = { leaf: () => mk("rl_cloth_leaf", 0xF1F2EE, { roughness: 0.75 }), rim: () => mk("rl_steel_white", 0xE4E7E8, { roughness: 0.45 }), grey: () => mk("rl_conc_stand", 0xB4B6B5), shade: () => mk("rl_panel_shade", 0x2A2D31), under: () => mk("rl_panel_under", 0x54585D), white: () => mk("rl_panel_white", 0xD3D7DA, { roughness: 0.5 }), pale: () => mk("rl_panel_pale", 0xAAB2B8, { roughness: 0.5 }), dark: () => mk("rl_panel_darkgrey", 0x3E444B, { roughness: 0.5 }), blue: () => mk("rl_panel_stblue", 0x35506E, { roughness: 0.5 }), glass: () => mk("rl_glaze_stand", 0x23303A, { roughness: 0.12, metalness: 0.4 }), tube: () => mk("rl_steel_stand", 0xB9BEC3, { roughness: 0.4, metalness: 0.6 }), board: () => mk("rl_panel_board", board ?? 0x1D4E89, { roughness: 0.55 }), crowd: () => new THREE.MeshStandardMaterial({ name: "rl_crowd", map: crowd, roughness: 0.9 }) }; return (n) => { if (!M.has(n)) M.set(n, make[n]()); return M.get(n); }; };
export { Kit };
