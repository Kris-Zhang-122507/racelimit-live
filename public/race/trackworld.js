// The real surroundings of a circuit, from OpenStreetMap (lined up with the track by
// scripts/race-align.mjs; tr.map): buildings at their real size and height, lakes, harbours, the sea and
// swimming pools, woods and single trees, the track's tunnels, bridges that carry roads and footpaths
// over the track, and the track's own bridges. Map data © OpenStreetMap contributors (ODbL).
import * as THREE from "three";
import { stand, Kit } from "./stands.js?v=mycyejp8";
import { buildLandmarks, clearedBy } from "./landmarks.js?v=mycyejp8";

let seed = 4242; const rnd = () => { seed = (seed * 16807) % 2147483647; return seed / 2147483647; };
const hash = (x, z) => { const s = Math.sin(x * 12.9898 + z * 78.233) * 43758.5453; return s - Math.floor(s); };
export function pointInPoly(x, y, P) { let inside = false; for (let i = 0, j = P.length - 1; i < P.length; j = i++) { const [xi, yi] = P[i], [xj, yj] = P[j]; if (yi > y !== yj > y && x < ((xj - xi) * (y - yi)) / (yj - yi) + xi) inside = !inside; } return inside; }
const area = (P) => { let a = 0; for (let i = 0, j = P.length - 1; i < P.length; j = i++) a += (P[j][0] + P[i][0]) * (P[j][1] - P[i][1]); return Math.abs(a / 2); };
// how much of P lies inside Q (0..1), from points spread over it
function inside(P, Q) { let x0 = 1e9, x1 = -1e9, z0 = 1e9, z1 = -1e9, a0 = 1e9, a1 = -1e9, b0 = 1e9, b1 = -1e9; for (const [x, z] of P) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); z0 = Math.min(z0, z); z1 = Math.max(z1, z); } for (const [x, z] of Q) { a0 = Math.min(a0, x); a1 = Math.max(a1, x); b0 = Math.min(b0, z); b1 = Math.max(b1, z); } if (x1 < a0 || x0 > a1 || z1 < b0 || z0 > b1) return 0; let n = 0, k = 0; const M = 11; for (let i = 0; i < M; i++) for (let j = 0; j < M; j++) { const x = x0 + ((x1 - x0) * (i + 0.5)) / M, z = z0 + ((z1 - z0) * (j + 0.5)) / M; if (!pointInPoly(x, z, P)) continue; n++; if (pointInPoly(x, z, Q)) k++; } return n ? k / n : 0; }
// the outline moved out by o everywhere (mitred corners); .side says which way round it goes
function grow(P, o) { const n = P.length; let a = 0; for (let i = 0, j = n - 1; i < n; j = i++) a += (P[j][0] + P[i][0]) * (P[j][1] - P[i][1]); const side = a > 0 ? 1 : -1, N = P.map(([x, z], i) => { const [e, f] = P[(i + 1) % n], l = Math.hypot(e - x, f - z) || 1; return [(-(f - z) / l) * side, ((e - x) / l) * side]; }), G = P.map(([x, z], i) => { const A = N[(i + n - 1) % n], B = N[i], d = Math.max(0.35, 1 + A[0] * B[0] + A[1] * B[1]); return [x + ((A[0] + B[0]) / d) * o, z + ((A[1] + B[1]) / d) * o]; }); G.side = side; return G; }
// The map draws many buildings in several parts, lists some twice, and has neighbours sharing a wall. Drawn as they come, walls and roofs
// lie exactly on top of each other and flicker. This leaves out what's inside something bigger, puts roofs that would be level a step
// apart, and cuts every wall down to the pieces that can be seen: spans[i] = [[from, to (0..1 along wall i), bottom, top], …]
function resolve(list) {
  const C = 60, grid = new Map(), out = [];
  for (const q of list) { q.x0 = Math.min(...q.P.map((p) => p[0])); q.x1 = Math.max(...q.P.map((p) => p[0])); q.z0 = Math.min(...q.P.map((p) => p[1])); q.z1 = Math.max(...q.P.map((p) => p[1])); }
  const cells = (q, f) => { for (let a = Math.floor((q.x0 - 1) / C); a <= Math.floor((q.x1 + 1) / C); a++) for (let b = Math.floor((q.z0 - 1) / C); b <= Math.floor((q.z1 + 1) / C); b++) f(a * 100003 + b); };
  const near = (q) => { const S = new Set(); cells(q, (k) => { for (const o of grid.get(k) ?? []) if (o !== q && !o.gone && o.x0 <= q.x1 + 0.1 && o.x1 >= q.x0 - 0.1 && o.z0 <= q.z1 + 0.1 && o.z1 >= q.z0 - 0.1) S.add(o); }); return [...S]; };
  // the biggest first: what's drawn first keeps its walls and its roof's height
  const all = list.slice().sort((a, b) => a.far - b.far || b.ar * (b.top - b.bottom) - a.ar * (a.top - a.bottom));
  all.forEach((q, i) => { q.at = i; });
  for (const q of all) cells(q, (k) => { if (!grid.has(k)) grid.set(k, []); grid.get(k).push(q); });
  // an outline that the map draws again in parts: its parts stay
  for (const q of all) if (!q.b.part && !q.slab) { let a = 0; for (const o of near(q)) if (o.b.part && !(o.b.mh > 4) && !o.slab && !o.far === !q.far && inside(o.P, q.P) > 0.9) a += o.ar; if (a > q.ar * 0.55) q.gone = true; }
  for (const q of all) { if (q.gone) continue; for (const o of near(q)) if (!o.slab && o.top >= q.top - 0.06 && o.bottom <= q.bottom + 0.6 && (o.ar > q.ar || o.at < q.at) && inside(q.P, o.P) > 0.97) { q.gone = true; break; } }
  // (a part the map hangs in the air over something it doesn't have as a building, like the boxes over Abu Dhabi's north stand: nothing holds it up)
  for (const q of all) if (!q.gone && q.b.mh > 4 && !near(q).some((o) => o.top >= q.bottom - 3 && o.bottom < q.bottom - 1)) q.gone = true;
  for (const q of all) if (!q.gone) out.push(q);
  out.forEach((q, i) => { q.rank = i; });
  for (const q of out) { const N2 = near(q).filter((o) => o.rank < q.rank && (inside(q.P, o.P) > 0 || inside(o.P, q.P) > 0)); for (let k = 0; k < 12 && N2.some((o) => Math.abs(o.top - q.top) < 0.07 || (o.slab || q.slab) && Math.abs(o.bottom - q.bottom) < 0.07); k++) { q.top -= 0.11; if (q.slab) q.bottom -= 0.11; } }
  for (const q of out) {
    const P = q.P, n = P.length, N2 = near(q).filter((o) => !o.slab); q.spans = P.map(() => []); q.rim = P.map(() => []); const RIM = 0.9;
    for (let i = 0; i < n; i++) {
      const [x0, z0] = P[i], [x1, z1] = P[(i + 1) % n], dx = x1 - x0, dz = z1 - z0, l = Math.hypot(dx, dz); if (l < 0.05) continue;
      let nx = -dz / l, nz = dx / l; if (pointInPoly((x0 + x1) / 2 + nx * 0.05, (z0 + z1) / 2 + nz * 0.05, P)) { nx = -nx; nz = -nz; }
      const T = [0, 1], on = [];
      for (const o of N2) {
        if (o.x0 > Math.max(x0, x1) + 0.1 || o.x1 < Math.min(x0, x1) - 0.1 || o.z0 > Math.max(z0, z1) + 0.1 || o.z1 < Math.min(z0, z1) - 0.1) continue; let any = false; const Q = o.P;
        for (let j = 0; j < Q.length; j++) { const [a, b] = Q[j], [c, d] = Q[(j + 1) % Q.length], sa = ((a - x0) * nx + (b - z0) * nz), sb = ((c - x0) * nx + (d - z0) * nz), ta = ((a - x0) * dx + (b - z0) * dz) / (l * l), tb = ((c - x0) * dx + (d - z0) * dz) / (l * l); for (const [w, t] of [[sa, ta], [sb, tb]]) if (Math.abs(w) < 0.06 && t > 0 && t < 1) { T.push(t); any = true; } for (const w of [0.04, 0, -0.04]) if (sa > w !== sb > w) { const t = ta + ((tb - ta) * (w - sa)) / (sb - sa); if (t > 0 && t < 1) { T.push(t); any = true; } } }
        if (any || pointInPoly((x0 + x1) / 2 + nx * 0.04, (z0 + z1) / 2 + nz * 0.04, Q) || pointInPoly((x0 + x1) / 2 - nx * 0.04, (z0 + z1) / 2 - nz * 0.04, Q)) on.push(o);
      }
      if (!on.length) { q.spans[i].push([0, 1, q.bottom, q.top]); q.rim[i].push([0, 1, q.top, q.top + RIM]); continue; }
      T.sort((a, b) => a - b); let last = [];
      for (let k = 0; k + 1 < T.length; k++) {
        const t0 = T[k], t1 = T[k + 1]; if ((t1 - t0) * l < 0.004) continue; const t = (t0 + t1) / 2, mx = x0 + dx * t, mz = z0 + dz * t; let R = [[q.bottom, q.top]], R2 = [[q.top, q.top + RIM]];
        const minus = (L, lo, hi) => L.flatMap(([a, b]) => (lo >= b || hi <= a ? [[a, b]] : [[a, Math.min(b, lo)], [Math.max(a, hi), b]].filter(([c, d]) => d - c > 0.02)));
        for (const o of on) { const out2 = pointInPoly(mx + nx * 0.04, mz + nz * 0.04, o.P), in2 = pointInPoly(mx - nx * 0.04, mz - nz * 0.04, o.P); const same = !out2 && in2 && edgeOf(mx, mz, nx, nz, o.P); if (!out2 && !same) continue; if (out2 || o.rank < q.rank) R = minus(R, o.bottom, o.top); R2 = minus(R2, o.bottom, o.top + (same && o.rank < q.rank ? RIM : 0)); }
        for (const [a, b] of R2) q.rim[i].push([t0, t1, a, b]);
        const prev = last; last = R.map(([a, b]) => { const p = prev.find((s) => Math.abs(s[2] - a) < 1e-6 && Math.abs(s[3] - b) < 1e-6 && Math.abs(s[1] - t0) * l < 0.02); if (p) { p[1] = t1; return p; } const s = [t0, t1, a, b]; q.spans[i].push(s); return s; });
      }
    }
  }
  return out;
}
// is there a wall of P through this point, facing the same way?
function edgeOf(x, z, nx, nz, P) { for (let i = 0; i < P.length; i++) { const [a, b] = P[i], [c, d] = P[(i + 1) % P.length], l = Math.hypot(c - a, d - b); if (l < 0.05) continue; const t = ((x - a) * (c - a) + (z - b) * (d - b)) / l; if (t < -0.05 || t > l + 0.05) continue; if (Math.abs((x - a) * (d - b) - (z - b) * (c - a)) / l < 0.045 && Math.abs(nx * (c - a) + nz * (d - b)) / l < 0.02) return true; } return false; }
const centroid = (P) => [P.reduce((s, p) => s + p[0], 0) / P.length, P.reduce((s, p) => s + p[1], 0) / P.length];

// window facades by day and lit at night (shared with the made-up buildings in trackprops.js)
export const FACADES = {
  glass: { bg: "#5F7F98", win: (g, x, y) => { g.fillStyle = `rgb(${70 + rnd() * 30},${105 + rnd() * 30},${130 + rnd() * 30})`; g.fillRect(x, y, 19, 30); g.fillStyle = "rgba(255,255,255,.12)"; g.fillRect(x, y, 19, 4); }, dx: 21, dy: 32 },
  office: { bg: "#B9BEC6", win: (g, x, y) => { g.fillStyle = rnd() < 0.15 ? "#3A4656" : "#5C6B7E"; g.fillRect(x, y, 14, 20); }, dx: 21, dy: 32 },
  flats: { bg: "#D8CDB8", win: (g, x, y) => { g.fillStyle = "#4C5563"; g.fillRect(x + 2, y + 4, 12, 16); g.fillStyle = "#EFE8DA"; g.fillRect(x - 2, y + 22, 22, 4); }, dx: 24, dy: 32 },
  brick: { bg: "#8E5A45", win: (g, x, y) => { g.fillStyle = "#2E3440"; g.fillRect(x + 3, y + 6, 10, 15); g.fillStyle = "#C9B79F"; g.fillRect(x + 2, y + 21, 12, 2); }, dx: 21, dy: 32 },
  metal: { bg: "#C3C8CE", win: (g, x, y) => { if (rnd() < 0.25) { g.fillStyle = "#56606E"; g.fillRect(x, y + 8, 18, 8); } g.fillStyle = "rgba(0,0,0,.08)"; g.fillRect(x + 19, y, 2, 32); }, dx: 21, dy: 32 },
};
// (each style in a few versions, so a street doesn't repeat; Unity puts its own detailed fronts on them by name: RLLook.Facades)
Object.assign(FACADES, {
  stone: { bg: "#D8C8A6", win: (g, x, y) => { g.fillStyle = "#3C4654"; g.fillRect(x + 3, y + 5, 11, 19); g.beginPath(); g.arc(x + 8.5, y + 5, 5.5, Math.PI, 0); g.fill(); g.fillStyle = "#EADFC6"; g.fillRect(x, y + 25, 17, 3); }, dx: 24, dy: 32 },
  hotel: { bg: "#C9B48E", win: (g, x, y) => { g.fillStyle = "#4A3B2A"; g.fillRect(x, y + 3, 15, 24); }, dx: 21, dy: 32 },
  house: { bg: "#E9E4D8", win: (g, x, y) => { if (rnd() < 0.6) { g.fillStyle = "#3E4855"; g.fillRect(x + 2, y + 8, 13, 13); g.strokeStyle = "#F7F7F4"; g.strokeRect(x + 2, y + 8, 13, 13); } }, dx: 28, dy: 32 },
  arab: { bg: "#DCC9A4", win: (g, x, y) => { g.fillStyle = "#6B5640"; g.fillRect(x + 4, y + 4, 8, 22); }, dx: 24, dy: 32 },
  shop: { bg: "#5A5F66", win: (g, x, y) => { g.fillStyle = "#26303B"; g.fillRect(x, y + 8, 22, 20); g.fillStyle = ["#A33A34", "#2F5E7A", "#3E6B4B", "#C8A24A"][Math.floor(rnd() * 4)]; g.fillRect(x, y + 2, 22, 5); }, dx: 26, dy: 32 },
});
export const FACADE_KINDS = { glass: 5, office: 2, flats: 3, brick: 2, metal: 1, stone: 2, hotel: 2, house: 2, arab: 1, shop: 1 };
// what the buildings of each country mostly look like: [houses and low ones, up to 12 storeys, towers], each a list of
// fronts (a front that's there twice comes up twice as often), whether low houses have pitched roofs, and in what
const LOOK = {
  MC: [["flats0", "stone1", "flats0"], ["flats0", "stone1", "flats1", "flats0", "flats2"], ["flats1", "hotel1", "flats1", "glass0"], "terracotta"],
  IT: [["flats0", "flats2", "house0"], ["flats2", "flats0", "stone1", "flats1"], ["flats1", "glass0"], "terracotta"], ES: [["flats2", "house0", "brick0"], ["brick1", "flats2", "flats1", "office1"], ["glass1", "glass0", "hotel1"], "terracotta"],
  GB: [["brick0", "house1", "brick0"], ["brick1", "office0", "office1"], ["glass1"], "slate"], BE: [["house0", "brick0", "house1"], ["brick0", "stone1", "flats2"], ["office1"], "slate"], NL: [["brick0", "brick1", "house1"], ["brick1", "flats1", "brick0"], ["flats1", "brick1"], "terracotta"],
  AT: [["house0", "house0", "house1"], ["house0", "flats2", "office1"], ["office1"], "brown"], HU: [["house0", "flats2", "house1"], ["flats2", "house0", "office0"], ["office0"], "terracotta"],
  AZ: [["stone0", "stone0", "flats2"], ["stone0", "stone1", "stone0", "flats2"], ["hotel0", "glass0", "flats2", "glass3"], null], SG: [["stone1", "house1", "office1"], ["office1", "flats1", "stone1", "office0"], ["glass0", "glass3", "office1", "glass1", "hotel1"], null],
  US: [["house0", "house1", "office1"], ["office1", "hotel1", "hotel0", "office0"], ["hotel0", "glass2", "hotel1", "glass1", "glass0"], "brown"], CA: [["brick0", "house1", "brick1"], ["brick1", "office0", "stone1", "flats1"], ["glass1", "glass0", "flats1"], "slate"], MX: [["house0", "flats2", "house0"], ["flats2", "office0", "brick1"], ["glass0", "glass1"], null],
  BR: [["house0", "flats2", "house0"], ["flats1", "flats2", "office0"], ["flats1", "flats2", "office1", "flats1"], "terracotta"], JP: [["house1", "house0", "metal0"], ["office1", "office0", "flats1"], ["office1", "flats1"], "slate"], CN: [["flats2", "office1"], ["flats2", "flats1", "office0"], ["flats1", "glass3", "flats2"], null],
  AU: [["house1", "brick0", "house0"], ["brick1", "flats1", "office1"], ["glass1", "flats1", "glass0", "glass3"], "slate"], MY: [["house0", "house1"], ["flats1", "office1"], ["flats1", "glass0"], "terracotta"], AE: [["arab0", "arab0", "flats1"], ["hotel1", "arab0", "flats1"], ["hotel1", "glass3", "glass0"], null], QA: [["arab0"], ["arab0", "office1"], ["glass0", "glass3"], null], SA: [["arab0", "arab0", "flats2"], ["arab0", "office1", "flats1"], ["glass0", "glass3", "hotel1"], null], BH: [["arab0"], ["arab0", "office1"], ["glass0"], null],
};
export const lookOf = (cc) => LOOK[cc] ?? [["house0"], ["office1", "flats2"], ["glass0"], "terracotta"];
const FACADE_BG = { glass4: "#3F7C82", glass2: "#8A6A35", glass3: "#A9BBC4", stone1: "#E8DEC8", hotel1: "#E9EBEB", house1: "#D9C6AE", flats1: "#E6E4DF", flats2: "#D9C2AC", brick1: "#6E4438", glass1: "#46525F", office1: "#D5D8DB" };
export function facadeMaterials({ tex, canvas, isNight, dusk }) {
  // 24 m × 24 m: 8 floors
  const facTex = (k, v, lit) => tex(canvas(256, 256, (g, w, h) => {
    const F = FACADES[k], bg = FACADE_BG[k + v] ?? F.bg; g.fillStyle = lit ? "#000" : bg; g.fillRect(0, 0, w, h);
    if (!lit && k === "brick") for (let y = 0; y < h; y += 6) for (let x = (y / 6) % 2 ? 0 : 6; x < w; x += 12) { g.fillStyle = `rgba(0,0,0,${0.05 + rnd() * 0.1})`; g.fillRect(x, y, 11, 5); }
    for (let y = 8; y < h; y += F.dy) for (let x = 6; x < w - 8; x += F.dx) {
      if (lit) { if (k !== "metal" && rnd() < (k === "glass" ? 0.4 : 0.5)) { g.fillStyle = k === "glass" ? `rgba(200,225,255,${0.6 + rnd() * 0.4})` : `rgba(255,${200 + rnd() * 40},${120 + rnd() * 60},1)`; g.fillRect(x + 1, y + 1, F.dx - 8, 18); } }
      else F.win(g, x, y);
    }
    if (!lit) { g.fillStyle = bg; g.fillRect(w - 4, h - 4, 4, 4); } // (the corner the made-up buildings' roofs use: plain)
  }));
  // (a flat relief map and an even roughness map, tiny: they're there so Unity's importer gives the material places for both)
  const flatN = tex(canvas(4, 4, (g) => { g.fillStyle = "rgb(128,128,255)"; g.fillRect(0, 0, 4, 4); }), false), mats = {};
  for (const k of Object.keys(FACADES)) for (let v = 0; v < FACADE_KINDS[k]; v++) {
    const day = facTex(k, v, false), nightT = isNight || dusk ? facTex(k, v, true) : null, rough = k === "glass" || k === "hotel" ? 0.25 : 0.75, metal = k === "glass" ? 0.5 : k === "metal" ? 0.3 : 0.05;
    const flatM = tex(canvas(4, 4, (g) => { g.fillStyle = "#FFFFFF"; g.fillRect(0, 0, 4, 4); }), false);
    const m = new THREE.MeshStandardMaterial({ map: day, normalMap: flatN, roughnessMap: flatM, metalnessMap: flatM, vertexColors: true, color: isNight ? 0x3A3F48 : 0xFFFFFF, roughness: rough, metalness: metal, emissiveMap: nightT, emissive: nightT ? 0xFFFFFF : 0x000000, emissiveIntensity: isNight ? 1.5 : nightT ? 0.45 : 0 });
    m.name = "rl_facade_" + k + v; mats[k + v] = m;
  }
  return mats;
}

// the smallest turned rectangle round an outline: middle, half length and width, and which way the length points
function oriented(P) { const [mx, mz] = centroid(P); let best = null; for (let i = 0; i < P.length; i++) { const [x0, z0] = P[i], [x1, z1] = P[(i + 1) % P.length], l = Math.hypot(x1 - x0, z1 - z0); if (l < 1) continue; const c = (x1 - x0) / l, s = (z1 - z0) / l; let u0 = 1e9, u1 = -1e9, v0 = 1e9, v1 = -1e9; for (const [x, z] of P) { const u = (x - mx) * c + (z - mz) * s, v = -(x - mx) * s + (z - mz) * c; u0 = Math.min(u0, u); u1 = Math.max(u1, u); v0 = Math.min(v0, v); v1 = Math.max(v1, v); } const A = (u1 - u0) * (v1 - v0); if (!best || A < best.A) best = { A, c, s, l: (u1 - u0) / 2, w: (v1 - v0) / 2, x: mx + ((u0 + u1) / 2) * c - ((v0 + v1) / 2) * s, z: mz + ((u0 + u1) / 2) * s + ((v0 + v1) / 2) * c }; } if (best && best.w > best.l) { const { c, s, l, w } = best; best.c = -s; best.s = c; best.l = w; best.w = l; } return best; }
// a box standing at (x, y, z), turned by (c, s), into a list of triangles
function boxInto(T, x, y, z, w, h, d, c, s, k) { const P = (u, v, e) => [x + u * c - v * s, y + e, z + u * s + v * c], W = w / 2, D = d / 2, q = [[-W, -D], [W, -D], [W, D], [-W, D]], put = (a, n, uvs) => { for (const i of [0, 1, 2, 0, 2, 3]) { T.pos.push(...a[i]); T.nor.push(...n); T.uv.push(...uvs[i]); T.col.push(k, k, k); } }; for (let i = 0; i < 4; i++) { const a = q[i], b = q[(i + 1) % 4], l = Math.hypot(b[0] - a[0], b[1] - a[1]), mx = (a[0] + b[0]) / 2, mz = (a[1] + b[1]) / 2, m = Math.hypot(mx, mz) || 1, n = [(mx * c - mz * s) / m, 0, (mx * s + mz * c) / m]; put([P(...b, 0), P(...a, 0), P(...a, h), P(...b, h)], n, [[l / 24, 0], [0, 0], [0, h / 24], [l / 24, h / 24]]); } put([P(...q[3], h), P(...q[2], h), P(...q[1], h), P(...q[0], h)], [0, 1, 0], [[0, 0], [w / 24, 0], [w / 24, d / 24], [0, d / 24]]); }
const L0 = (style, CS, cx, cz, get, pos, nor, uv, col) => ({ pos, nor, uv, col });

// ---------- once the ground's own height is known (rawH), before it's carved: settle each pond, lake and pool ----------
// Water lies flat, a little below the ground round it. The level from the track nearby (prepareMap) is right for a
// harbour or a lake beside the circuit, but wrong for water further away on a hillside, which got the height of some
// low bit of track and dug a pit tens of metres deep (the "huge drop in the grass" at Spa). So: water that would lie
// more than 4 m below its lowest bank is raised to just under that bank, and water on ground that slopes more than
// 7 m from one end to the other (a stream running downhill) is left out.
export function settleWater(tr, rawH) {
  if (!tr.water) return;
  const carve = (tr.carveExtra ??= []), keep = [];
  let bx0 = Infinity, bx1 = -Infinity, bz0 = Infinity, bz1 = -Infinity; for (let i = 0; i < tr.N; i += 4) { bx0 = Math.min(bx0, tr.X[i]); bx1 = Math.max(bx1, tr.X[i]); bz0 = Math.min(bz0, tr.Z[i]); bz1 = Math.max(bz1, tr.Z[i]); }
  for (const w of tr.water) {
    const P = w.p, xs = P.map((p) => p[0]), zs = P.map((p) => p[1]), pts = P.map((p) => [p[0], p[1]]);
    const FAR = w.hand ? 900 : 1e9, x0 = Math.max(bx0 - FAR, Math.min(...xs)), x1 = Math.min(bx1 + FAR, Math.max(...xs)), z0 = Math.max(bz0 - FAR, Math.min(...zs)), z1 = Math.min(bz1 + FAR, Math.max(...zs)), step = Math.max(5, Math.max(x1 - x0, z1 - z0) / 60);
    if (!w.hand) for (let x = x0; x <= x1; x += step) for (let z = z0; z <= z1; z += step) if (pointInPoly(x, z, P)) pts.push([x, z]);
    let lo = Infinity, hi = -Infinity; for (const [x, z] of pts) { const h = rawH(x, z); lo = Math.min(lo, h); hi = Math.max(hi, h); }
    if (!w.pool && !w.hand && hi - lo > 7) continue;
    if (!w.hand) if (lo - w.level > 4 || w.level > lo) w.level = lo - 0.5;
    const h = w.level - (w.pool ? 1.6 : 2.2);
    for (let x = x0; x <= x1; x += 5) for (let z = z0; z <= z1; z += 5) if (pointInPoly(x, z, P)) carve.push([x, z, h]);
    for (const [x, z] of P) carve.push([x, z, h]);
    keep.push(w);
  }
  tr.water = keep;
}

// ---------- before the terrain is built: how high the water is, and where the ground has to go under it ----------
export function prepareMap(tr) {
  const M = tr.map; if (!M) return;
  const { N, X, Z, Y } = tr, carve = (tr.carveExtra ??= []);
  // Grandstands the map draws as plain buildings: told by their names (from the skyline's outlines), or, where they have none, by where they are.
  { const RX = /tribun|tribün|grandstand|看台|graderia|^stand [a-z]?\d|hoofdtribune/i, OWN = { suzuka: /^([A-S]\d?|V[12])$/, silverstone: /^(club|stowe|abbey|luffield|woodcote [ab]|copse|becketts|stirling|village|farm curve|wellington|chapel|vale|hamilton|national pit)/i }[tr.cfg.slug], AT = { austin: [64], lusail: [5312], montreal: [2704], hungaroring: [3332], suzuka: [2964, 5024] }[tr.cfg.slug] ?? [], mid = (p) => [p.reduce((s, q) => s + q[0], 0) / p.length, p.reduce((s, q) => s + q[1], 0) / p.length], T = [];
    for (const [k, v] of Object.entries(M.skyline?.names ?? {})) if ((RX.test(k) || OWN?.test(k)) && !/pit|paddock|box|stand (f1|endurance)$/i.test(k)) T.push(mid(v.p));
    for (const b of M.buildings) { if (b.b && b.b !== "yes") continue; const [x, z] = mid(b.p), ar = area(b.p); if (ar < 180) continue; const per = b.p.reduce((s, q, i) => s + Math.hypot(q[0] - b.p[(i + 1) % b.p.length][0], q[1] - b.p[(i + 1) % b.p.length][1]), 0), long = (per * per) / ar > 21; if (long && T.some(([a, c]) => (a - x) ** 2 + (c - z) ** 2 < 49) || long && per > 110 && AT.some((i) => (X[i] - x) ** 2 + (Z[i] - z) ** 2 < 62 ** 2)) b.b = "grandstand"; }
    // Stands the map has by name but not as buildings (rows of seats, to it): on their real outlines. One that bends round a corner, or is as
    // big as Sepang's, is cut into pieces about 50 m long that each face the road: out from the road, where its front starts and how deep it is.
    if (!M.seats && tr.cfg.slug !== "shanghai") { /* (Shanghai's are made below, and in landmarks.js) */ M.seats = true; for (const [k, v] of Object.entries(M.skyline?.names ?? {})) { if (!(RX.test(k) || OWN?.test(k)) || /pit|paddock|box|stand (f1|endurance)$/i.test(k)) continue; const P = v.p, [cx, cz] = mid(P), ar = area(P); if (ar < 180 || M.buildings.some((b) => { const [x, z] = mid(b.p); return (x - cx) ** 2 + (z - cz) ** 2 < 400 && area(b.p) > ar * 0.4; })) continue;
      const O = oriented(P); if (P.length <= 8 && ar / (O.l * O.w * 4) > 0.8 && O.w * 2 < 34) { M.buildings.push({ p: P, b: "grandstand" }); continue; }
      const { LX, LZ } = tr; for (const s of [1, -1]) { let run = []; const flush = () => { const n = run.length, k2 = Math.max(1, Math.round((n * 4) / 52)); if (n >= 5) for (let c = 0; c < k2; c++) { const q = run.slice(Math.floor((c * (n - 1)) / k2), Math.floor(((c + 1) * (n - 1)) / k2) + 1); if (q.length > 2) M.buildings.push({ p: [...q.map((e) => e[0]), ...q.map((e) => e[1]).reverse()], b: "grandstand", ...(tr.cfg.slug === "kuala-lumpur" && /main/i.test(k) ? { stand: { walk: true } } : {}) }); } run = []; };
        for (let i = 0; i < N + 4; i += 4) { const j = i % N, t = []; for (let m = 0; m < P.length; m++) { const [x0, z0] = P[m], [x1, z1] = P[(m + 1) % P.length], ex = x1 - x0, ez = z1 - z0, dx = LX[j] * s, dz = LZ[j] * s, det = dx * -ez + ex * dz; if (Math.abs(det) < 1e-6) continue; const px = x0 - X[j], pz = z0 - Z[j], r = (px * -ez + ex * pz) / det, f = (dx * pz - dz * px) / det; if (f >= 0 && f < 1 && r > 0 && r < 110) t.push(r); } t.sort((g, h) => g - h);
          // (only where this is the nearest bit of road, and the ray meets its front, not its back from across another straight)
          const near = t.length > 1 && t[1] - t[0] > 4 ? [X[j] + LX[j] * s * t[0], Z[j] + LZ[j] * s * t[0]] : null; let mine = !!near; if (near) for (let m = 0; m < N && mine; m += 6) if (Math.abs(m - j) > 60 && Math.abs(m - j) < N - 60 && (X[m] - near[0]) ** 2 + (Z[m] - near[1]) ** 2 < (t[0] - 4) ** 2) mine = false;
          const last = run[run.length - 1]; if (!mine) { flush(); continue; } const d = Math.min(t[1] - t[0], 30), e = [near, [X[j] + LX[j] * s * (t[0] + d), Z[j] + LZ[j] * s * (t[0] + d)], t[0]]; if (last && (Math.abs(last[2] - t[0]) > 7 || Math.hypot(last[0][0] - near[0], last[0][1] - near[1]) > 14)) flush(); run.push(e); } flush(); } } }
    if (tr.cfg.slug === "silverstone") for (const b of M.buildings) { const [x, z] = mid(b.p); if (!b.b && b.h > 10 && [40, 90, 140, 200, 260].some((i) => (X[i] - x) ** 2 + (Z[i] - z) ** 2 < 62 ** 2)) b.b = "hotel"; } } // (the hotel across the road from the pits: one modern white front, not a street of brick)
  // Shanghai's stands H and K, either side of the hairpin at the end of the long straight: the map has only their roofs (round leaves of white
  // cloth, 24 m apart, by turns 19 and 23.5 m up) and the stair towers behind H, which were drawn as a row of round blocks of flats
  if (tr.cfg.slug === "shanghai" && !M.lotus) { M.lotus = true; const leaf = M.buildings.filter((b) => b.part && (b.h === 19 || b.h === 23.5)), stair = M.buildings.filter((b) => b.part && b.h === 8 && area(b.p) < 90), C = leaf.map((b) => [...centroid(b.p), b.h]); M.buildings = M.buildings.filter((b) => !leaf.includes(b) && !stair.includes(b));
    if (C.length > 10) { const a = C.reduce((p, q) => (q[1] > p[1] ? q : p)), order = (L) => L.sort((p, q) => Math.hypot(p[0] - a[0], p[1] - a[1]) - Math.hypot(q[0] - a[0], q[1] - a[1])), K = order(C.filter(([x, z]) => stair.every((b) => Math.hypot(centroid(b.p)[0] - x, centroid(b.p)[1] - z) > 40))), H0 = C.filter((c) => !K.includes(c)).sort((p, q) => p[1] - q[1]), H = []; const [h1, h2] = H0, far1 = stair.map((b) => centroid(b.p)).sort((p, q) => q[1] - p[1]), dx = far1[far1.length - 1][0] - far1[0][0], dz = far1[far1.length - 1][1] - far1[0][1]; /* (the row runs level with the stair towers behind it) */ for (let k = -1; k < 10; k++) H.push(k < 0 ? h2 : [h1[0] + (k * dx * 24.2) / Math.hypot(dx, dz), h1[1] + (k * dz * 24.2) / Math.hypot(dx, dz), k % 2 ? 19 : 23.5]);
      for (const [row, back, front] of [[K, 9.5, 11.5], [H, 9, 11]]) { const F = [], B = [], st = row === H ? row.slice(1) : row, ex = [st[0], ...st, st[st.length - 1]]; /* (H's last leaf reaches out past its seats, towards the hairpin's run-off) */ ex.forEach((c, i) => { const p = ex[Math.min(ex.length - 3, Math.max(0, i - 1))], q = ex[Math.max(2, Math.min(ex.length - 1, i + 1))], l = Math.hypot(q[0] - p[0], q[1] - p[1]), tx = (q[0] - p[0]) / l, tz = (q[1] - p[1]) / l; let nx = -tz, nz = tx; let d0 = 1e9, d1 = 1e9; for (let j = 0; j < N; j += 3) { d0 = Math.min(d0, (X[j] - c[0] - nx * 9) ** 2 + (Z[j] - c[1] - nz * 9) ** 2); d1 = Math.min(d1, (X[j] - c[0] + nx * 9) ** 2 + (Z[j] - c[1] + nz * 9) ** 2); } if (d0 > d1) { nx = -nx; nz = -nz; } const e = i === 0 ? (row === H ? -4 : -11) : i === ex.length - 1 ? 11 : 0; F.push([c[0] + tx * e + nx * front, c[1] + tz * e + nz * front]); B.push([c[0] + tx * e - nx * back, c[1] + tz * e - nz * back]); }); M.buildings.push({ p: [...F, ...B.reverse()], b: "grandstand", h: 13, stand: { roof: false, walk: true, leaves: row, stair: row === H ? stair.map((b) => ({ p: b.p, c: centroid(b.p) })) : [] } }); } } }
  // the water's level: a little below the lowest bit of track nearby (a harbour quay, a lakeside straight)
  const levelNear = (pts, reach, below) => { let lo = Infinity; for (let i = 0; i < N; i += 4) { for (let k = 0; k < pts.length; k += Math.max(1, Math.floor(pts.length / 40))) { const [x, z] = pts[k]; if ((X[i] - x) ** 2 + (Z[i] - z) ** 2 < reach * reach) { lo = Math.min(lo, Y[i]); break; } } } return (lo === Infinity ? Math.min(...Y) - 2 : lo) - below; };

  tr.water = [];
  // (Shanghai: the lake behind the pits that the teams' pavilions stand in isn't on the map; its shape, in metres along and back from the straight)
  if (tr.cfg.slug === "shanghai" && globalThis.RL_DENSE && !M.areas.some((a) => a.lake)) { const pw = (v) => Math.sign(v) * Math.abs(v) ** 0.55; M.areas.push({ k: "water", lake: 1, hand: 1, p: Array.from({ length: 40 }, (_, k) => { const a = (k * Math.PI) / 20, x = 190 + 178 * pw(Math.cos(a)) + 5 * Math.sin(3 * a), y = 214 + 72 * pw(Math.sin(a)) + 4 * Math.cos(5 * a); return [-184.2 + 0.978 * x - 0.2114 * y, 404.9 - 0.2082 * x - 0.9774 * y]; }) }); }
  for (const a of M.areas) {
    if (a.k !== "water" && a.k !== "pool") continue;
    const pool = a.k === "pool", ar = area(a.p); if (ar < (pool ? 30 : 200)) continue;
    const level = levelNear(a.p, pool ? 80 : 220, pool ? 0.9 : 1.6);
    tr.water.push({ p: a.p, level, pool, hand: a.hand }); // (the ground goes under it in settleWater, once the ground's own height is known)
  }
  if (M.sea) {
    const S = M.sea, pts = S.rows.filter((_, k) => k % 7 === 0).map(([iz, a]) => [S.x0 + (a + 0.5) * S.cell, S.z0 + (iz + 0.5) * S.cell]);
    S.level = levelNear(pts, 260, 1.8); for (const w of tr.water) if (w.hand === 2) w.level = S.level - 0.12; // (the open sea beyond the map)
    for (const [iz, a, n] of S.rows) for (let ix = a; ix <= a + n; ix++) for (const dz of [0, 1]) carve.push([S.x0 + ix * S.cell, S.z0 + (iz + dz) * S.cell, S.level - 3]);
  }
  // under the track's own bridges the ground drops away
  for (const [a, b] of M.bridges ?? []) for (let i = a; i <= b; i += 2) for (let o = -tr.half - 3; o <= tr.half + 3; o += 3) carve.push([X[i] + tr.LX[i] * o, Z[i] + tr.LZ[i] * o, Y[i] - 7]);
}

// ---------- the meshes ----------
export function buildMap(ctx) {
  const { tr, group, tex, canvas, groundAt, strip, sided, inKeepOut, clearOfPit, isNight, dusk, sideK, conc } = ctx;
  const M = tr.map, { N, X, Z, Y, LX, LZ, TX, TZ } = tr, W = tr.wall;
  const blockHash = new Map(), BC = 30;
  const block = (x, z, r) => { for (let a = Math.floor((x - r) / BC); a <= Math.floor((x + r) / BC); a++) for (let b = Math.floor((z - r) / BC); b <= Math.floor((z + r) / BC); b++) { const k = a * 100003 + b; if (!blockHash.has(k)) blockHash.set(k, []); blockHash.get(k).push([x, z, r]); } };
  const blocked = (x, z, pad = 0) => { for (const [bx, bz, r] of blockHash.get(Math.floor(x / BC) * 100003 + Math.floor(z / BC)) ?? []) if ((bx - x) ** 2 + (bz - z) ** 2 < (r + pad) ** 2) return true; return false; };
  if (!M) return { blocked, buildings: 0, treeSpots: [] };
  const cellsOf = (list, size, key) => { const cells = new Map(); for (const t of list) { const c = key(t), k = Math.floor(c[0] / size) * 10007 + Math.floor(c[1] / size); if (!cells.has(k)) cells.set(k, []); cells.get(k).push(t); } return [...cells.values()]; };

  // ---------- buildings ----------
  const mats = facadeMaterials({ tex, canvas, isNight, dusk });
  const TYPE_H = { house: 7, detached: 7, semidetached_house: 7, terrace: 9, bungalow: 4.5, apartments: 21, residential: 15, commercial: 16, office: 22, retail: 8, supermarket: 7, industrial: 10, warehouse: 11, hangar: 12, garage: 3.5, garages: 3.5, shed: 3, hut: 3, kiosk: 3, roof: 5, carport: 3.5, grandstand: 14, church: 18, cathedral: 26, hotel: 32, public: 14, civic: 14, government: 16, school: 11, university: 15, hospital: 22, train_station: 12, stadium: 22, parking: 12, service: 4, transformer_tower: 6, construction: 8 };
  // (the front a building gets: by what it is, how high, and which country it's in)
  const STYLE = (b, h, x, z, ar = 200) => {
    const t = b.b ?? "yes", K = lookOf(tr.cfg.cc), pick = (l) => l[Math.floor(hash(x * 1.7, z * 2.3) * l.length) % l.length];
    if (["industrial", "warehouse", "hangar", "garage", "garages", "shed", "hut", "service", "roof", "carport", "grandstand", "stadium", "construction", "transformer_tower"].includes(t) || (t === "yes" && ar > 3500 && h < 15)) return "metal0";
    if (["church", "cathedral", "chapel"].includes(t)) return K[3] === "slate" ? "brick0" : "stone1"; if (t === "parking") return "office0"; if (t === "hotel" && h > 24) return pick(["hotel1", "hotel0", ...K[2]]); if (t === "hotel" && ar > 500) return pick(["hotel1", "office1"]);
    const gold = /gold|#(b8860b|ffd700|f7be81|daa520)/i.test(b.c ?? ""); if (gold && h > 34) return "glass2"; return pick(K[h > 36 ? 2 : h > 11 ? 1 : 0]);
  };
  const city = tr.cfg.scenery === "city";
  { const rt = tex(canvas(128, 128, (g, w, h) => { g.fillStyle = "#77767A"; g.fillRect(0, 0, w, h); for (let i = 0; i < 1500; i++) { g.fillStyle = `rgba(${rnd() < 0.5 ? "0,0,0" : "255,255,255"},${rnd() * 0.08})`; g.fillRect(rnd() * w, rnd() * h, 2, 2); } }));
    mats.roof = new THREE.MeshStandardMaterial({ map: rt, vertexColors: true, color: isNight ? 0x3A3F48 : 0xFFFFFF, roughness: 0.95 }); mats.roof.name = "rl_roof";
    // (tiles and slates: Unity has pictures for them by name)
    for (const [k, c] of [["terracotta", 0xB0694A], ["slate", 0x565C66], ["brown", 0x6A4C3C]]) { const m = new THREE.MeshStandardMaterial({ map: tex(canvas(4, 4, (g) => { g.fillStyle = "#E1E1E1"; g.fillRect(0, 0, 4, 4); })), normalMap: tex(canvas(4, 4, (g) => { g.fillStyle = "rgb(128,128,255)"; g.fillRect(0, 0, 4, 4); }), false), color: isNight ? new THREE.Color(c).multiplyScalar(0.3) : c, vertexColors: true, roughness: 0.85, side: THREE.DoubleSide }); m.name = "rl_tiles_" + k; mats["tiles_" + k] = m; } }
  for (const [k, c] of [["finlight", 0xC6CCD1], ["finstone", 0xD8D2C6], ["findark", 0x2B3036]]) { mats[k] = new THREE.MeshStandardMaterial({ name: "rl_panel_" + k, color: isNight ? new THREE.Color(c).multiplyScalar(0.55) : c, vertexColors: true, roughness: 0.5, metalness: 0.15 }); }
  const parts = new Map(); // style → list of {pos, nor, uv, col}
  const get = (k) => { if (!parts.has(k)) parts.set(k, []); return parts.get(k); };
  const bd = [];
  let nB = 0;
  const look = lookOf(tr.cfg.cc), sky = globalThis.RL_DENSE ? M.skyline : null, SKYAT = sky ? (la, lo) => { const [c0, c1] = sky.center, [th, s, tx, tz] = sky.fit, e = (lo - c1) * Math.cos((c0 * Math.PI) / 180) * 111320, v = -(la - c0) * 110574, c = Math.cos(th), q = Math.sin(th); return [s * (c * e - q * v) + tx, s * (q * e + c * v) + tz]; } : null;
  const special = sky ? clearedBy(tr.cfg.slug, SKYAT, sky.names) : () => false, trackFar = (x, z) => { let d = 1e18; for (let i = 0; i < N; i += 6) d = Math.min(d, (X[i] - x) ** 2 + (Z[i] - z) ** 2); return Math.sqrt(d); };
  const standK = new Map(), todo = [], stood = [];
  const addBuilding = (b, far) => {
    let P = b.p; if (P.length < 3) return;
    // make the outline counter-clockwise seen from above, so the walls face out
    { let sa = 0; for (let i = 0, j = P.length - 1; i < P.length; j = i++) sa += (P[j][0] - P[i][0]) * (P[j][1] + P[i][1]); if (sa > 0) P = P.slice().reverse(); }
    // (a stand that would reach over the barrier moves straight back from the road until it's behind it, instead of being left out: the big one at Suzuka)
    if (b.b === "grandstand" && !far) { const [x, z] = centroid(P), n = tr.nearestGlobal(x, z, 4), i = n.i; if (i >= 0) { const dx = x - X[i], dz = z - Z[i], l = Math.hypot(dx, dz) || 1; for (let o = 0; o <= 45; o += 3) { const Q = P.map(([a, c]) => [a + (dx / l) * o, c + (dz / l) * o]); if (Q.every(([a, c], k) => { const [e, f] = Q[(k + 1) % Q.length], m = Math.max(1, Math.ceil(Math.hypot(e - a, f - c) / 6)); for (let q = 0; q < m; q++) if (!ctx.clearOfTrack(a + ((e - a) * q) / m, c + ((f - c) * q) / m, 1.2)) return false; return true; })) { P = Q; break; } } } }
    const [cx, cz] = centroid(P), ar = area(P);
    if (b.mh > 10 && b.h > 60 && ar < 150) return; // (a thin slab hung high in the air: the map's way of drawing the rim of a big wheel)
    if (special(cx, cz, far ? null : P, ar)) return; // (a landmark stands here: landmarks.js)
    // never on the pits, the garages, the stands or the pit road
    if (!far && (inKeepOut(cx, cz, 2) || P.some(([x, z]) => inKeepOut(x, z, 1) || !clearOfPit(x, z, 2)))) return;
    // nor on the track, its run-off or the pit lane anywhere along its walls, or with any of them passing through it (only the
    // corners were looked at, so a long building could cross the road, and one stood in the run-off at La Source). A
    // building over a tunnel, or raised on stilts, stays.
    if (!far && !b.tun && !(b.mh > 4)) {
      let bad = false;
      for (let i = 0; i < P.length && !bad; i++) { const [x0, z0] = P[i], [x1, z1] = P[(i + 1) % P.length], n = Math.max(1, Math.ceil(Math.hypot(x1 - x0, z1 - z0) / 1.5)); for (let k = 0; k < n && !bad; k++) if (!ctx.clearOfTrack(x0 + ((x1 - x0) * k) / n, z0 + ((z1 - z0) * k) / n, 0.7)) bad = true; }
      if (!bad) { let x0 = 1e9, x1 = -1e9, z0 = 1e9, z1 = -1e9; for (const [x, z] of P) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); z0 = Math.min(z0, z); z1 = Math.max(z1, z); } for (let i = 0; i < N && !bad; i += 3) if (X[i] > x0 && X[i] < x1 && Z[i] > z0 && Z[i] < z1 && !tr.tunnel?.[i] && pointInPoly(X[i], Z[i], P)) bad = true; }
      if (bad) { (tr.dropped ??= []).push([Math.round(cx), Math.round(cz), Math.round(ar)]); return; }
    }
    if (!b.b && ar > 4000 && (b.h ?? 0) > 14 && b.h < 45 && !b.mh) { let q = 0; P.forEach((p, i) => { const e = P[(i + 1) % P.length]; q += Math.hypot(e[0] - p[0], e[1] - p[1]); }); if ((q * q) / ar > 40 && trackFar(cx, cz) < 110) b = { ...b, b: "grandstand" }; } // (long, tall, by the track and not said what: a grandstand)
    if (stood.some((q) => inside(P, q) > 0.6)) return; // (the map has it twice, or has the rooms under a stand as a building of their own)
    if (b.b === "grandstand" && !far && ctx.standMats) { const k = Math.floor(cx / 450) * 10007 + Math.floor(cz / 450); if (stand(standK.get(k) ?? standK.set(k, new Kit()).get(k), P, ctx.roadFrom, (x, z) => groundAt(x, z).h, Math.floor(hash(cx, cz) * 30), b.stand)) { nB++; stood.push(P); block(cx, cz, Math.sqrt(ar / Math.PI) + 2); for (let i = 0; i < P.length; i++) { const [x0, z0] = P[i], [x1, z1] = P[(i + 1) % P.length], m = Math.max(1, Math.ceil(Math.hypot(x1 - x0, z1 - z0) / 5)); for (let q = 0; q < m; q++) for (const t of [0, 0.35, 0.7]) { const px = x0 + ((x1 - x0) * q) / m, pz = z0 + ((z1 - z0) * q) / m; block(px + (cx - px) * t, pz + (cz - pz) * t, 8); } } bd.push([cx, cz]); return; } }
    let h = b.h ?? TYPE_H[b.b] ?? (ar < 80 ? 5 : ar < 300 ? (city ? 14 : 8) : city ? 22 : 11);
    if (!b.h) h *= 0.8 + hash(cx, cz) * 0.45;
    let base = Math.min(...P.map(([x, z]) => groundAt(x, z).h)) - 0.2;
    if (far) base = groundAt(cx, cz).h - 0.2; if (b.mh) base += b.mh;
    if (b.tun) { let bi = 0, bdd = Infinity; for (let i = 0; i < N; i += 2) { const d = (X[i] - cx) ** 2 + (Z[i] - cz) ** 2; if (d < bdd) { bdd = d; bi = i; } } base = Math.max(base, Y[bi] + 7.6); }
    const slab = b.b === "roof" || b.b === "carport";
    const bottom = slab ? base + Math.max(2.8, h - 1) : b.mh ? base : base - (far ? 14 : 3), top = b.mh ? base - b.mh + h : base + h; if (tr.cfg.slug === "shanghai" && sky && b.mh > 25) return; // (the wings over the straight: landmarks.js)
    if (top - bottom < 0.5) return;
    todo.push({ b, far, P, cx, cz, ar, h, base, bottom, top, slab });
  };
  const drawBuilding = ({ b, far, P, cx, cz, ar, h, base, bottom, top, slab, spans, rim }) => {
    const CS = far ? 1500 : 450, dTrack = trackFar(cx, cz), style = STYLE(b, top - base + (b.mh ?? 0), cx, cz, ar), L = get(Math.floor(cx / CS) * 10007 + Math.floor(cz / CS) + "|" + style);
    const shows = (i, t, y) => spans[i].some(([a, c, y0, y1]) => t >= a && t <= c && y >= y0 && y <= y1);
    // tint: the map's colour if it has one, otherwise a little variety
    const tint = new THREE.Color(1, 1, 1); if (b.c) { try { tint.set(b.c); const q = {}; tint.getHSL(q); tint.setHSL(q.h, q.s * 0.45, Math.max(q.l, 0.5)); /* (the map's colours are paint names: no wall is that bright) */ tint.lerp(new THREE.Color(1, 1, 1), 0.35); } catch {} } else tint.setHSL(0.08 + hash(cz, cx) * 0.5, 0.06 + hash(cx * 3, cz) * 0.1, 0.8 + hash(cx, cz * 7) * 0.18);
    const pos = [], nor = [], uv = [], col = []; let u = 3 * Math.floor(hash(cx * 5.1, cz) * 8); const v0 = /^house/.test(style) ? 12 * Math.floor(hash(cx, cz * 3.7) * 2) : 3 * Math.floor(hash(cx, cz * 3.7) * 8); // (each starts at another window of the pattern)
    const roofL = get(Math.floor(cx / CS) * 10007 + Math.floor(cz / CS) + "|roof"), rp = [], rn = [], ru = [], rc = [];
    for (let i = 0; i < P.length; i++) {
      const [x0, z0] = P[i], [x1, z1] = P[(i + 1) % P.length], dx = x1 - x0, dz = z1 - z0, L2 = Math.hypot(dx, dz); if (L2 < 0.05) continue;
      let nx = -dz / L2, nz = dx / L2; if (pointInPoly((x0 + x1) / 2 + nx * 0.2, (z0 + z1) / 2 + nz * 0.2, P)) { nx = -nx; nz = -nz; }
      // (only the pieces of it that show: resolve() below)
      for (const [t0, t1, y0, y1] of spans[i]) {
        const xa = x0 + dx * t0, za = z0 + dz * t0, xb = x0 + dx * t1, zb = z0 + dz * t1, quad = [[xa, y0, za, u + L2 * t0, y0 - bottom], [xb, y0, zb, u + L2 * t1, y0 - bottom], [xb, y1, zb, u + L2 * t1, y1 - bottom], [xa, y1, za, u + L2 * t0, y1 - bottom]];
        // two triangles, wound to face (nx, nz)
        const ok = -dz * nx + dx * nz > 0;
        for (const t of ok ? [0, 1, 2, 0, 2, 3] : [0, 2, 1, 0, 3, 2]) { const q = quad[t]; pos.push(q[0], q[1], q[2]); nor.push(nx, 0, nz); uv.push(q[3] / 24, (q[4] + (bottom - base) + v0) / 24); col.push(tint.r, tint.g, tint.b); }
      }
      u += L2;
    }
    // a house has a pitched roof with a ridge along its length, over eaves that stand out a little (where the outline is
    // near enough a rectangle); domes and spires where the map says so
    const O = !slab && P.length <= 14 ? oriented(P) : null, houseish = ["house", "detached", "semidetached_house", "terrace", "bungalow", "farm", "church", "chapel"].includes(b.b ?? "") || ["gabled", "hipped", "half-hipped", "gambrel"].includes(b.r ?? "") || (!b.b && ar < 260 && h < 11), pitched = O && ar / (O.l * O.w * 4) > 0.72 && ar < 900 && h < 24 && (look[3] || b.r) && houseish, tileM = "tiles_" + (look[3] ?? "terracotta");
    if (pitched) {
      const T = get(Math.floor(cx / CS) * 10007 + Math.floor(cz / CS) + "|" + tileM), rise = Math.min(O.w * 0.95, b.b === "church" ? 9 : 5.5), e = 0.5, hip = hash(cx, cz * 1.3) < 0.45 && O.l > O.w * 1.15 ? O.w * 0.8 : 0, Q = (u, v, y) => [O.x + u * O.c - v * O.s, y, O.z + u * O.s + v * O.c], tp = { pos: [], nor: [], uv: [], col: [] }, tc = 0.82 + hash(cz, cx) * 0.3;
      const f = (...q) => { const ab = [q[1][0] - q[0][0], q[1][1] - q[0][1], q[1][2] - q[0][2]], ac = [q[2][0] - q[0][0], q[2][1] - q[0][1], q[2][2] - q[0][2]]; let n = [ab[1] * ac[2] - ab[2] * ac[1], ab[2] * ac[0] - ab[0] * ac[2], ab[0] * ac[1] - ab[1] * ac[0]]; const l = Math.hypot(...n) || 1; n = n.map((v) => v / l); if (n[1] < 0 && Math.abs(n[1]) > 0.01) { q.reverse(); n = n.map((v) => -v); } for (let k = 1; k + 1 < q.length; k++) for (const p of [q[0], q[k], q[k + 1]]) { tp.pos.push(...p); tp.nor.push(...n); { const a = (p[0] - O.x) * O.c + (p[2] - O.z) * O.s, b2 = -(p[0] - O.x) * O.s + (p[2] - O.z) * O.c, end = Math.abs(n[0] * O.c + n[2] * O.s) > Math.abs(-n[0] * O.s + n[2] * O.c); tp.uv.push((end ? b2 : a) / 6, -Math.abs(end ? a : b2) * 1.15 / 6); } tp.col.push(tc, tc, tc); } };
      const L1 = O.l + e, W1 = O.w + e, y0 = top - 0.15, y1 = top + rise, r0 = O.l + e - hip; f(Q(-L1, -W1, y0), Q(L1, -W1, y0), Q(r0, 0, y1), Q(-r0, 0, y1)); f(Q(L1, W1, y0), Q(-L1, W1, y0), Q(-r0, 0, y1), Q(r0, 0, y1));
      if (hip) { f(Q(L1, -W1, y0), Q(L1, W1, y0), Q(r0, 0, y1)); f(Q(-L1, W1, y0), Q(-L1, -W1, y0), Q(-r0, 0, y1)); } else for (const s of [-1, 1]) { const g0 = Q(s * O.l, -O.w, top), g1 = Q(s * O.l, O.w, top), g2 = Q(s * O.l, 0, y1 - 0.3), nx = O.c * s, nz = O.s * s; const w = ((g1[0] - g0[0]) * 0 + (g1[2] - g0[2]) * nx - (g1[0] - g0[0]) * nz) > 0 ? [g0, g2, g1] : [g0, g1, g2]; for (const p of w) { pos.push(...p); nor.push(nx, 0, nz); uv.push(0.02, 0.02); col.push(tint.r, tint.g, tint.b); } }
      T.push(tp);
      if (hash(cx * 3.3, cz) < 0.7) { const cq = Q(O.l * 0.45, O.w * 0.3, y1 - rise * 0.55); boxInto(tp, cq[0], cq[1], cq[2], 0.9, rise * 0.55 + 1.1, 0.7, O.c, O.s, 0.55); }
      if (b.b === "church" || b.b === "chapel") { const t = Math.min(7, O.w * 1.3), q = Q(-O.l - t * 0.3, 0, base - 2), th = top - base + rise + 12; boxInto(L0(style, CS, cx, cz, get, pos, nor, uv, col), q[0], q[1], q[2], t, th, t, O.c, O.s, 0.9); const k = [[-1, -1], [1, -1], [1, 1], [-1, 1]].map(([u, v]) => [q[0] + (u * t * 0.56) * O.c - (v * t * 0.56) * O.s, q[1] + th, q[2] + (u * t * 0.56) * O.s + (v * t * 0.56) * O.c]), a = [q[0], q[1] + th + 13, q[2]]; for (let i = 0; i < 4; i++) f(k[i], k[(i + 1) % 4], a); }
    }
    // the roof (and, for a canopy, its underside)
    const tri = THREE.ShapeUtils.triangulateShape(P.map(([x, z]) => new THREE.Vector2(x, z)), []);
    for (const [a, b2, c] of tri) {
      const A = P[a], B = P[b2], Cc = P[c], up = (B[0] - A[0]) * (Cc[1] - A[1]) - (B[1] - A[1]) * (Cc[0] - A[0]) < 0; // (y-up normal when the 2D cross product in x/z is negative)
      for (const q of up ? [A, B, Cc] : [A, Cc, B]) { rp.push(q[0], top, q[1]); rn.push(0, 1, 0); ru.push(q[0] / 24, q[1] / 24); rc.push(tint.r, tint.g, tint.b); }
      if (slab) for (const q of up ? [A, Cc, B] : [A, B, Cc]) { rp.push(q[0], bottom, q[1]); rn.push(0, -1, 0); ru.push(q[0] / 24, q[1] / 24); rc.push(0.8, 0.8, 0.82); }
    }
    // a low wall round the edge of a flat roof
    if (!slab && !pitched && ar > 60 && (!far || top - base > 30)) for (let i = 0; i < P.length; i++) {
      const [x0, z0] = P[i], [x1, z1] = P[(i + 1) % P.length], dx = x1 - x0, dz = z1 - z0, L2 = Math.hypot(dx, dz); if (L2 < 0.4) continue;
      let nx = -dz / L2, nz = dx / L2; if (pointInPoly((x0 + x1) / 2 + nx * 0.2, (z0 + z1) / 2 + nz * 0.2, P)) { nx = -nx; nz = -nz; }
      const ph = 0.9, t = 0.35, a = [x0, z0], b2 = [x1, z1], ai = [x0 - nx * t, z0 - nz * t], bi = [x1 - nx * t, z1 - nz * t];
      const face = (A, B, y0, y1, n3) => { const ok = (-(B[1] - A[1]) * n3[0] + (B[0] - A[0]) * n3[2]) > 0; const q = [[A[0], y0, A[1]], [B[0], y0, B[1]], [B[0], y1, B[1]], [A[0], y1, A[1]]]; for (const w of ok ? [0, 1, 2, 0, 2, 3] : [0, 2, 1, 0, 3, 2]) { rp.push(...q[w]); rn.push(...n3); ru.push((q[w][0] + q[w][2]) / 24, q[w][1] / 24); rc.push(tint.r * 1.02, tint.g * 1.02, tint.b * 1.02); } };
      for (const [t0, t1, y0, y1] of rim[i]) face([x0 + dx * t0, z0 + dz * t0], [x0 + dx * t1, z0 + dz * t1], y0, y1, [nx, 0, nz]); if (!rim[i].length) continue; face(ai, bi, top, top + ph, [-nx, 0, -nz]);
      const q = [a, b2, bi, ai], cr = (q[1][0] - q[0][0]) * (q[2][1] - q[0][1]) - (q[1][1] - q[0][1]) * (q[2][0] - q[0][0]) < 0; for (const w of cr ? [0, 1, 2, 0, 2, 3] : [0, 2, 1, 0, 3, 2]) { rp.push(q[w][0], top + ph, q[w][1]); rn.push(0, 1, 0); ru.push(q[w][0] / 24, q[w][1] / 24); rc.push(1, 1, 1); }
    }
    // what stands on a flat roof: the stairs' head, air conditioners, tanks
    if (!slab && !pitched && ar > 180 && (!far || top - base > 40)) { const k = Math.min(7, 1 + Math.floor(ar / 420)), tp = { pos: rp, nor: rn, uv: ru, col: rc }, d = O ?? { c: 1, s: 0 }; for (let i = 0, t = 0; i < k && t < 30; t++) { const v = P[Math.floor(hash(cx + t, cz) * P.length)], q = 0.15 + hash(cx, cz + t * 1.7) * 0.75, x = cx + (v[0] - cx) * q * 0.8, z = cz + (v[1] - cz) * q * 0.8; if (!pointInPoly(x, z, P)) continue; const big = i === 0; boxInto(tp, x, top, z, big ? 5 : 1.6 + hash(x, z) * 2.2, big ? 3 : 1 + hash(z, x) * 1.1, big ? 3.6 : 1.4 + hash(x * 2, z) * 1.2, d.c, d.s, big ? 1.25 : 1.4); i++; } }
    // along the track: shopfronts at street level, and balconies on the flats
    if (!far && !slab && !b.mh && dTrack < 130 && ar > 90 && h > 8 && sky) {
      const shops = city && !["house", "detached", "industrial", "warehouse", "parking", "church"].includes(b.b ?? ""), balc = /^(flats1|hotel1|stone1|flats2)$/.test(style) && h < 60, S = shops ? get(Math.floor(cx / CS) * 10007 + Math.floor(cz / CS) + "|shop0") : null, SB = balc ? get(Math.floor(cx / CS) * 10007 + Math.floor(cz / CS) + "|roof") : null, sp = { pos: [], nor: [], uv: [], col: [] }, bp = { pos: [], nor: [], uv: [], col: [] }, row = Math.floor(hash(cx, cz * 9.1) * 5); let run = hash(cx, cz) * 40;
      for (let i = 0; i < P.length; i++) {
        const [x0, z0] = P[i], [x1, z1] = P[(i + 1) % P.length], dx = x1 - x0, dz = z1 - z0, l = Math.hypot(dx, dz); if (l < 4) continue; let nx = -dz / l, nz = dx / l; if (pointInPoly((x0 + x1) / 2 + nx * 0.2, (z0 + z1) / 2 + nz * 0.2, P)) { nx = -nx; nz = -nz; } const ok = (-(z1 - z0) * nx + (x1 - x0) * nz) > 0;
        const quad = (t, a, b2, y0, y1, o0, o1, n, uvs, c) => { const q = [[a[0] + nx * o0, y0, a[1] + nz * o0], [b2[0] + nx * o0, y0, b2[1] + nz * o0], [b2[0] + nx * o1, y1, b2[1] + nz * o1], [a[0] + nx * o1, y1, a[1] + nz * o1]]; const e1 = [q[1][0] - q[0][0], q[1][1] - q[0][1], q[1][2] - q[0][2]], e2 = [q[2][0] - q[0][0], q[2][1] - q[0][1], q[2][2] - q[0][2]], cr = [e1[1] * e2[2] - e1[2] * e2[1], e1[2] * e2[0] - e1[0] * e2[2], e1[0] * e2[1] - e1[1] * e2[0]], fw = cr[0] * n[0] + cr[1] * n[1] + cr[2] * n[2] > 0; for (const k of fw ? [0, 1, 2, 0, 2, 3] : [0, 2, 1, 0, 3, 2]) { t.pos.push(...q[k]); t.nor.push(...n); t.uv.push(...uvs[k]); t.col.push(c, c, c); } };
        const Pa = P[i], Pb = P[(i + 1) % P.length], cutAt = (t) => [Pa[0] + (Pb[0] - Pa[0]) * t, Pa[1] + (Pb[1] - Pa[1]) * t];
        if (S) for (const [t0, t1, sy0, sy1] of spans[i]) { const y0 = base - 0.4, H = 4.4, l1 = l * (t1 - t0), A = cutAt(t0), B = cutAt(t1); if (l1 < 3 || sy0 > base + 0.6 || sy1 < y0 + H) continue; const run0 = run + l * t0; quad(sp, A, B, y0, y0 + H, 0.12, 0.12, [nx, 0, nz], [[run0 / 24, (row * 4.8) / 24], [(run0 + l1) / 24, (row * 4.8) / 24], [(run0 + l1) / 24, (row * 4.8 + H) / 24], [run0 / 24, (row * 4.8 + H) / 24]], 1); quad(sp, A, B, y0 + H, y0 + H + 0.01, 0, 0.12, [0, 1, 0], [[0, 0], [0, 0], [0, 0], [0, 0]], 1); } run += l;
        if (SB) for (const [t0, t1, sy0, sy1] of spans[i]) { const l1 = l * (t1 - t0); if (l1 < 7) continue; const e = 1.2 / l, a = cutAt(t0 + e), c2 = cutAt(t1 - e), w = 1.15, Z4 = [[0, 0], [l1 / 24, 0], [l1 / 24, 0.04], [0, 0.04]]; for (let y = base + (S ? 6 : 3) + 0.8 * hash(cx * 1.9, cz * 0.6); y < top - 2; y += 3) { if (y - 0.2 < sy0 || y + 1 > sy1) continue; quad(bp, a, c2, y - 0.16, y - 0.16, 0, w, [0, -1, 0], Z4, 1.05); quad(bp, a, c2, y + 0.02, y + 0.02, 0, w, [0, 1, 0], Z4, 1.3); quad(bp, a, c2, y - 0.16, y + (style === "stone1" ? 0.05 : 0.95), w, w, [nx, 0, nz], Z4, 1.75); if (style !== "stone1") quad(bp, a, c2, y + 0.05, y + 0.95, w - 0.08, w - 0.08, [-nx, 0, -nz], Z4, 1.5); } }
      }
      if (S) S.push(sp); if (SB) SB.push(bp);
    }
    // a canopy stands on posts, at its corners and along its longer sides
    if (slab && !far && !b.mh) for (let i = 0; i < P.length; i++) { const [x0, z0] = P[i], [x1, z1] = P[(i + 1) % P.length], l = Math.hypot(x1 - x0, z1 - z0), k = Math.max(1, Math.round(l / 9)); if (l < 1.5) continue; for (let q = 0; q < k; q++) { const px = x0 + ((x1 - x0) * q) / k, pz = z0 + ((z1 - z0) * q) / k, ix = px + (cx - px) * 0.04, iz = pz + (cz - pz) * 0.04, g0 = groundAt(ix, iz).h; if (bottom - g0 > 0.5) boxInto({ pos: rp, nor: rn, uv: ru, col: rc }, ix, g0 - 0.5, iz, 0.32, bottom - g0 + 0.6, 0.32, 1, 0, 0.75); } }
    // Towers aren't plain boxes: a wider base at street level, a slimmer top with the machines inside a screen, dark floors
    // between the offices, blades up the corners, and a mast on some of the tallest.
    if (sky && !slab && !pitched && !b.mh && !b.tun && top - base > 42 && ar > 260 && ar < 9000) {
      const hh = top - base, q0 = hash(cx * 2.9, cz * 1.1), q1 = hash(cx * 1.3, cz * 4.7), kind = Math.floor(q0 * 4), roofT = { pos: rp, nor: rn, uv: ru, col: rc }, wallT = { pos, nor, uv, col };
      const ring = (k, o = 0) => P.map(([x, z]) => { const dx = x - cx, dz = z - cz, l = Math.hypot(dx, dz) || 1; return [cx + dx * k + (dx / l) * o, cz + dz * k + (dz / l) * o]; });
      const prism = (R, y0, y1, T, cap, shade, v0b = 0) => { let run = 0; const F = (T2, a, b2, c, nx, ny, nz, uvs) => { const e1 = [b2[0] - a[0], b2[1] - a[1], b2[2] - a[2]], e2 = [c[0] - a[0], c[1] - a[1], c[2] - a[2]], w = (e1[1] * e2[2] - e1[2] * e2[1]) * nx + (e1[2] * e2[0] - e1[0] * e2[2]) * ny + (e1[0] * e2[1] - e1[1] * e2[0]) * nz > 0; for (const j of w ? [0, 1, 2] : [0, 2, 1]) { T2.pos.push(...[a, b2, c][j]); T2.nor.push(nx, ny, nz); T2.uv.push(...uvs[j]); T2.col.push(tint.r * shade, tint.g * shade, tint.b * shade); } };
        for (let i = 0; i < R.length; i++) { const [x0, z0] = R[i], [x1, z1] = R[(i + 1) % R.length], l = Math.hypot(x1 - x0, z1 - z0); if (l < 0.05) continue; let nx = (z1 - z0) / l, nz = -(x1 - x0) / l; if (nx * ((x0 + x1) / 2 - cx) + nz * ((z0 + z1) / 2 - cz) < 0) { nx = -nx; nz = -nz; } const U = [run / 24, (run + l) / 24], W2 = [v0b, v0b + (y1 - y0) / 24], A = [x0, y0, z0], B = [x1, y0, z1], C2 = [x1, y1, z1], D2 = [x0, y1, z0]; F(T, A, B, C2, nx, 0, nz, [[U[0], W2[0]], [U[1], W2[0]], [U[1], W2[1]]]); F(T, A, C2, D2, nx, 0, nz, [[U[0], W2[0]], [U[1], W2[1]], [U[0], W2[1]]]); run += l; }
        if (cap) for (const [a, b2, c] of THREE.ShapeUtils.triangulateShape(R.map(([x, z]) => new THREE.Vector2(x, z)), [])) { F(roofT, [R[a][0], y1, R[a][1]], [R[b2][0], y1, R[b2][1]], [R[c][0], y1, R[c][1]], 0, 1, 0, [[R[a][0] / 24, R[a][1] / 24], [R[b2][0] / 24, R[b2][1] / 24], [R[c][0] / 24, R[c][1] / 24]]); if (cap === 2) F(roofT, [R[a][0], y0, R[a][1]], [R[b2][0], y0, R[b2][1]], [R[c][0], y0, R[c][1]], 0, -1, 0, [[0, 0], [0, 0], [0, 0]]); } };
      // a band round the walls, `o` out from them all the way (scaled from the middle, it lay in the same plane as some of them, and flickered)
      const band = (o, y0, y1, T, at = (y0 + y1) / 2) => { const G = grow(P, o); let run = 0; for (let i = 0; i < P.length; i++) { const [x0, z0] = P[i], [x1, z1] = P[(i + 1) % P.length], l = Math.hypot(x1 - x0, z1 - z0); if (l < 0.05) continue; const nx = (-(z1 - z0) / l) * G.side, nz = ((x1 - x0) / l) * G.side, A = G[i], B = G[(i + 1) % P.length]; for (const [t0, t1, sy0, sy1] of spans[i]) { if (at < sy0 || at > sy1) continue; const a = [A[0] + (B[0] - A[0]) * t0, A[1] + (B[1] - A[1]) * t0], c = [A[0] + (B[0] - A[0]) * t1, A[1] + (B[1] - A[1]) * t1], q = [[a[0], y0, a[1]], [c[0], y0, c[1]], [c[0], y1, c[1]], [a[0], y1, a[1]]], U = [[run + l * t0, 0], [run + l * t1, 0], [run + l * t1, y1 - y0], [run + l * t0, y1 - y0]]; for (const k of G.side > 0 ? [0, 1, 2, 0, 2, 3] : [0, 2, 1, 0, 3, 2]) { T.pos.push(...q[k]); T.nor.push(nx, 0, nz); T.uv.push(U[k][0] / 24, U[k][1] / 24); T.col.push(tint.r, tint.g, tint.b); } } run += l; } };
      const FT = (kd) => { const T = { pos: [], nor: [], uv: [], col: [] }; get(Math.floor(cx / CS) * 10007 + Math.floor(cz / CS) + "|" + kd).push(T); return T; }, fin = FT(/^glass|^office/.test(style) ? "finlight" : "finstone"), dark = FT("findark");
      if (kind !== 3 && !far || q1 < 0.5 && dTrack < 900) { const hb = 6.4 + 2.2 * hash(cx * 0.7, cz * 1.9); prism(ring(1, 2.4), base - 2, base + hb, wallT, 1, 0.95, v0 / 24); prism(ring(1, 2.9), base + hb, base + hb + 0.6, fin, 2, 1); } // (the base)
      const cr = Math.min(16, hh * (0.05 + q1 * 0.05)); if (kind === 0 || kind === 2) { prism(ring(0.8), top, top + cr, wallT, 1, 1); prism(ring(0.8, 0.35), top + cr, top + cr + 0.6, fin, 2, 1); if (kind === 2) prism(ring(0.55), top + cr, top + cr * 1.7, wallT, 1, 1); } else if (kind === 1) { prism(ring(0.86), top, top + cr * 0.55, dark, 1, 1); band(0.12, top - 0.6, top + cr * 0.55 + 1.6, fin, top - 0.3); } else { prism(ring(0.5), top, top + 4.5, dark, 1, 1); band(0.3, top - 0.8, top + 1.4, fin, top - 0.3); }
      const every = 24 + Math.floor(q1 * 3) * 9; for (let y = base + every; y < top - 14; y += every) band(0.14, y, y + 2.2, dark);
      if (P.length <= 12 && kind !== 1) P.forEach(([x, z], i) => { const a = P[(i + P.length - 1) % P.length], e = P[(i + 1) % P.length]; if (Math.hypot(x - a[0], z - a[1]) < 5 || Math.hypot(e[0] - x, e[1] - z) < 5 || !shows(i, 0.02, (base + top) / 2) || !shows((i + P.length - 1) % P.length, 0.98, (base + top) / 2)) return; const dx = x - cx, dz = z - cz, l = Math.hypot(dx, dz), w = 0.45; boxInto(fin, x + (dx / l) * 0.15, base, z + (dz / l) * 0.15, w * 2, hh + (kind === 0 ? cr * 0.5 : 1.8), w * 2, 1, 0, 1); });
      if (hh > 95 && q0 * 7 % 1 < 0.42) { const y = top + (kind === 0 ? cr : kind === 2 ? cr * 1.7 : 4); boxInto(fin, cx, y - 1, cz, 0.9, hh * 0.09, 0.9, 1, 0, 1); boxInto(fin, cx, y + hh * 0.09 - 1, cz, 0.4, hh * 0.08, 0.4, 1, 0, 1); }
    }
    roofL.push({ pos: rp, nor: rn, uv: ru, col: rc });
    L.push({ pos, nor, uv, col }); nB++;
    block(cx, cz, Math.sqrt(ar / Math.PI) + 2); bd.push([cx, cz]);
  };
  // (the stands first, so nothing else is put where they are)
  for (const b of M.buildings) if (b.b === "grandstand") addBuilding(b, false);
  for (const b of M.buildings) if (b.b !== "grandstand") addBuilding(b, false);
  if (sky) for (const b of sky.buildings) addBuilding({ p: b.p, h: b.h, mh: b.mh, c: b.c, b: b.b, r: b.r }, true);
  for (const q of resolve(todo)) drawBuilding(q);
  for (const K of standK.values()) K.into(group, ctx.standMats);
  for (const [key, list] of parts) {
    const style = key.split("|")[1], pos = [], nor = [], uv = [], col = [];
    for (const p of list) { pos.push(...p.pos); nor.push(...p.nor); uv.push(...p.uv); col.push(...p.col); }
    const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute("normal", new THREE.Float32BufferAttribute(nor, 3)); g.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); g.setAttribute("color", new THREE.Float32BufferAttribute(col, 3));
    g.computeBoundingSphere();
    const m = new THREE.Mesh(g, mats[style]); m.receiveShadow = true; m.castShadow = false; group.add(m);
  }

  // ---------- water: lakes, rivers, harbours and pools; the sea ----------
  const waterN = tex(canvas(256, 256, (g, w, h) => { const img = g.createImageData(w, h); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = (y * w + x) * 4, a = Math.sin(x * 0.11 + Math.sin(y * 0.05) * 2) * 0.5 + Math.sin(y * 0.17 + x * 0.03) * 0.5; img.data[i] = 128 + a * 22; img.data[i + 1] = 128 + Math.cos(x * 0.07 + y * 0.09) * 22; img.data[i + 2] = 255; img.data[i + 3] = 255; } g.putImageData(img, 0, 0); }), false);
  waterN.repeat.set(0.05, 0.05);
  const waterM = new THREE.MeshStandardMaterial({ name: "rl_water", color: isNight ? 0x0C2235 : 0x2C5E78, roughness: 0.12, metalness: 0.25, normalMap: waterN, normalScale: new THREE.Vector2(0.35, 0.35), envMapIntensity: 1.2 });
  const poolM = new THREE.MeshStandardMaterial({ name: "rl_pool", color: 0x3FB5D8, roughness: 0.1, metalness: 0.1, normalMap: waterN, normalScale: new THREE.Vector2(0.15, 0.15) });
  const rimM = new THREE.MeshStandardMaterial({ color: 0xE9ECEF, roughness: 0.7 });
  // a competition pool seen from above: bright water over a pale floor, dark lane lines with T-ends
  const lanesT = tex(canvas(512, 256, (g2, w, h) => { const gr = g2.createLinearGradient(0, 0, 0, h); gr.addColorStop(0, "#45C3E4"); gr.addColorStop(0.5, "#5ACDE8"); gr.addColorStop(1, "#45C3E4"); g2.fillStyle = gr; g2.fillRect(0, 0, w, h); g2.fillStyle = "#1E5C8C"; for (let k = 1; k < 8; k++) { const y = (k / 8) * h; g2.fillRect(w * 0.06, y - 3, w * 0.88, 6); g2.fillRect(w * 0.06, y - 10, 6, 20); g2.fillRect(w * 0.94 - 6, y - 10, 6, 20); } g2.fillRect(w * 0.06, 0, 4, h); g2.fillRect(w * 0.94 - 4, 0, 4, h); }));
  const poolLanesM = new THREE.MeshStandardMaterial({ map: lanesT, roughness: 0.08, metalness: 0.05, normalMap: waterN, normalScale: new THREE.Vector2(0.08, 0.08) });
  for (const w of tr.water ?? []) {
    const P = w.p, tri = THREE.ShapeUtils.triangulateShape(P.map(([x, z]) => new THREE.Vector2(x, z)), []), pos = [], uv = [];
    for (const [a, b, c] of tri) for (const q of [P[a], P[c], P[b]]) { pos.push(q[0], w.level, q[1]); uv.push(q[0], q[1]); }
    const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); g.computeVertexNormals();
    // (make sure it faces up)
    if (g.attributes.normal.getY(0) < 0) { const p2 = g.attributes.position.array; for (let i = 0; i < p2.length; i += 9) for (let k = 0; k < 3; k++) { const t = p2[i + 3 + k]; p2[i + 3 + k] = p2[i + 6 + k]; p2[i + 6 + k] = t; } g.computeVertexNormals(); }
    // (a big pool gets lane lines along its length and a paved deck round it)
    const big = w.pool && area(P) > 250;
    if (big) {
      let bl = 0, ang = 0; for (let i = 0; i < P.length; i++) { const [x0, z0] = P[i], [x1, z1] = P[(i + 1) % P.length], L = Math.hypot(x1 - x0, z1 - z0); if (L > bl) { bl = L; ang = Math.atan2(z1 - z0, x1 - x0); } }
      const ca = Math.cos(-ang), sa = Math.sin(-ang), loc = P.map(([x, z]) => [x * ca - z * sa, x * sa + z * ca]);
      const u0 = Math.min(...loc.map((q) => q[0])), u1 = Math.max(...loc.map((q) => q[0])), v0 = Math.min(...loc.map((q) => q[1])), v1 = Math.max(...loc.map((q) => q[1]));
      const ua = g.attributes.uv.array, pa = g.attributes.position.array;
      for (let i = 0, j = 0; i < pa.length; i += 3, j += 2) { const x = pa[i], z = pa[i + 2]; ua[j] = (x * ca - z * sa - u0) / (u1 - u0); ua[j + 1] = (x * sa + z * ca - v0) / (v1 - v0); }
      const deck = [], o = 3.2, n = P.length, cw = (() => { let a = 0; for (let i = 0, j = n - 1; i < n; j = i++) a += (P[j][0] - P[i][0]) * (P[j][1] + P[i][1]); return a > 0 ? 1 : -1; })();
      const outP = P.map((q, i) => { const a = P[(i + n - 1) % n], b = P[(i + 1) % n], n1 = [q[1] - a[1], a[0] - q[0]], n2 = [b[1] - q[1], q[0] - b[0]], l1 = Math.hypot(...n1) || 1, l2 = Math.hypot(...n2) || 1, nx = n1[0] / l1 + n2[0] / l2, nz = n1[1] / l1 + n2[1] / l2, l = Math.hypot(nx, nz) || 1; return [q[0] - (cw * nx / l) * o, q[1] - (cw * nz / l) * o]; });
      for (let i = 0; i < n; i++) { const a = P[i], b = P[(i + 1) % n], c = outP[(i + 1) % n], d = outP[i]; for (const q of [a, b, c, a, c, d]) deck.push(q[0], w.level + 0.32, q[1]); }
      const gd = new THREE.BufferGeometry(); gd.setAttribute("position", new THREE.Float32BufferAttribute(deck, 3)); gd.computeVertexNormals();
      group.add(new THREE.Mesh(gd, new THREE.MeshStandardMaterial({ name: "rl_conc_quay", color: 0xD9D6CF, roughness: 0.85, side: THREE.DoubleSide })));
    }
    const m = new THREE.Mesh(g, big ? poolLanesM : w.pool ? poolM : waterM); m.receiveShadow = true; group.add(m);
    if (w.pool) { // a white edge round the pool
      const pos2 = []; for (let i = 0; i < P.length; i++) { const [x0, z0] = P[i], [x1, z1] = P[(i + 1) % P.length]; pos2.push(x0, w.level + 0.3, z0, x1, w.level + 0.3, z1, x1, w.level - 0.4, z1, x0, w.level + 0.3, z0, x1, w.level - 0.4, z1, x0, w.level - 0.4, z0); }
      const g2 = new THREE.BufferGeometry(); g2.setAttribute("position", new THREE.Float32BufferAttribute(pos2, 3)); g2.computeVertexNormals(); group.add(new THREE.Mesh(g2, new THREE.MeshStandardMaterial({ color: 0xDDE6EA, roughness: 0.6, side: THREE.DoubleSide })));
    }
    for (let k = 0; k < P.length; k += 2) block(P[k][0], P[k][1], 4);
    if (w.hand) { // (traced by hand: big shapes, so the ground they take is marked bit by bit; a stone quay runs round the ones by the circuit)
      let a0 = Infinity, a1 = -Infinity, b0 = Infinity, b1 = -Infinity; for (let i = 0; i < N; i += 8) { a0 = Math.min(a0, X[i]); a1 = Math.max(a1, X[i]); b0 = Math.min(b0, Z[i]); b1 = Math.max(b1, Z[i]); }
      for (let x = Math.max(a0 - 800, Math.min(...P.map((q) => q[0]))); x < Math.min(a1 + 800, Math.max(...P.map((q) => q[0]))); x += 26) for (let z = Math.max(b0 - 800, Math.min(...P.map((q) => q[1]))); z < Math.min(b1 + 800, Math.max(...P.map((q) => q[1]))); z += 26) if (pointInPoly(x, z, P)) block(x, z, 19);
      if (w.hand === 1) {
        const n = P.length, cw = (() => { let a = 0; for (let i = 0, j = n - 1; i < n; j = i++) a += (P[j][0] - P[i][0]) * (P[j][1] + P[i][1]); return a > 0 ? 1 : -1; })(), q = [], top = w.level + 0.95, qa = P.map((p, i) => { const a = P[(i + n - 1) % n], b = P[(i + 1) % n], n1 = [p[1] - a[1], a[0] - p[0]], n2 = [b[1] - p[1], p[0] - b[0]], l1 = Math.hypot(...n1) || 1, l2 = Math.hypot(...n2) || 1, nx = n1[0] / l1 + n2[0] / l2, nz = n1[1] / l1 + n2[1] / l2, l = Math.hypot(nx, nz) || 1; return [-(cw * nx) / l, -(cw * nz) / l]; });
        const at = (i, o, y) => [P[i][0] + qa[i][0] * o, y, P[i][1] + qa[i][1] * o], face = (i, k, [o0, y0], [o1, y1]) => { const a = at(i, o0, y0), b = at(k, o0, y0), c = at(k, o1, y1), d = at(i, o1, y1); q.push(...a, ...b, ...c, ...a, ...c, ...d); };
        for (let i = 0; i < n; i++) { const k = (i + 1) % n; if (Math.max(Math.abs(P[i][0]), Math.abs(P[i][1])) > 5000) continue; face(i, k, [0, w.level - 2.5], [0, top]); face(i, k, [0, top], [3.2, top]); face(i, k, [3.2, top], [9, w.level - 2.4]); }
        const gq = new THREE.BufferGeometry(); gq.setAttribute("position", new THREE.Float32BufferAttribute(q, 3)); gq.computeVertexNormals(); const mq = new THREE.Mesh(gq, new THREE.MeshStandardMaterial({ name: "rl_conc_quay", color: 0xB9B4AA, roughness: 0.9, side: THREE.DoubleSide })); mq.receiveShadow = true; group.add(mq);
      }
      continue;
    }
    const [cx, cz] = centroid(P); block(cx, cz, Math.sqrt(area(P) / Math.PI));
  }
  if (M.sea) {
    const S = M.sea, pos = [], uv = [];
    for (const [iz, a, n] of S.rows) { const x0 = S.x0 + a * S.cell, x1 = S.x0 + (a + n) * S.cell, z0 = S.z0 + iz * S.cell, z1 = z0 + S.cell; pos.push(x0, S.level, z0, x0, S.level, z1, x1, S.level, z1, x0, S.level, z0, x1, S.level, z1, x1, S.level, z0); uv.push(x0, z0, x0, z1, x1, z1, x0, z0, x1, z1, x1, z0); for (let x = x0; x < x1; x += 24) block(x, z0 + 4, 14); }
    const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); g.computeVertexNormals();
    if (g.attributes.normal.getY(0) < 0) { const p2 = g.attributes.position.array; for (let i = 0; i < p2.length; i += 9) for (let k = 0; k < 3; k++) { const t = p2[i + 3 + k]; p2[i + 3 + k] = p2[i + 6 + k]; p2[i + 6 + k] = t; } g.computeVertexNormals(); }
    const m = new THREE.Mesh(g, waterM); m.receiveShadow = true; group.add(m);
  }

  // ---------- the landmarks (landmarks.js; for the Unity version) ----------
  if (sky) {
    const seaRow = new Map(); if (M.sea) for (const [iz, a, n] of M.sea.rows) { if (!seaRow.has(iz)) seaRow.set(iz, []); seaRow.get(iz).push([a, a + n]); }
    const water = (x, z) => { for (const w of tr.water ?? []) if (!w.pool && pointInPoly(x, z, w.p)) return w.level; if (M.sea) { const ix = (x - M.sea.x0) / M.sea.cell, r = seaRow.get(Math.floor((z - M.sea.z0) / M.sea.cell)); if (r?.some(([a, b]) => ix >= a && ix < b)) return M.sea.level; } return null; };
    // Monaco: a berth in the harbour by the paddock for the timber team's floating building (trackprops.js puts it there): all
    // water under it, the quay a few metres off its front, off the circuit. The yachts keep clear of it.
    if (tr.cfg.slug === "monte-carlo") { const [gx, gz] = SKYAT(43.7341, 7.4222); let best = null; for (let r = 0; r < 200 && !best; r += 4) for (let a = 0; a < 48; a++) { const x = gx + r * Math.cos((a * Math.PI) / 24), z = gz + r * Math.sin((a * Math.PI) / 24); if (water(x, z) === null) continue; for (let y = 0; y < 24; y++) { const yaw = (y * Math.PI) / 12, c = Math.cos(yaw), s = Math.sin(yaw), P = (u, v) => [x + u * c + v * s, z - u * s + v * c]; let ok = true; for (let u = -24; u <= 24 && ok; u += 4) for (const v of [-13, -6, 0, 6, 12.5]) if (water(...P(u, v)) === null) ok = false; if (!ok || !ctx.clearOfTrack(x, z, 28)) continue; let gap = 0; for (let g = 13; g < 24 && !gap; g++) if (water(...P(10.3, g)) === null) gap = g - 11; if (!gap) continue; if (!best || gap < best.gap) best = { x, z, yaw, gap, level: water(x, z) }; } } tr.bargeAt = best; console.log("landmarks barge", JSON.stringify(best)); }
    const byQuay = (x, z) => (tr.open ?? []).some((q) => q.quay && [...q.quay, ...(q.jetty?.p ?? [])].some((A, m, all) => { const B = all[m + 1]; if (!B) return false; const ex = B[0] - A[0], ez = B[1] - A[1], f = Math.max(0, Math.min(1, ((x - A[0]) * ex + (z - A[1]) * ez) / (ex * ex + ez * ez))); return Math.hypot(x - A[0] - ex * f, z - A[1] - ez * f) < 4; })); // (yachts keep off a quay that's been put in by hand)
    const free0 = tr.bargeAt ? (x, z) => { const b = tr.bargeAt, dx = x - b.x, dz = z - b.z, c = Math.cos(b.yaw), s = Math.sin(b.yaw); return Math.abs(dx * c - dz * s) < 29 && Math.abs(dx * s + dz * c) < 19 ? null : water(x, z); } : water, free = (tr.open ?? []).some((q) => q.quay) ? (x, z) => (byQuay(x, z) ? null : free0(x, z)) : free0;
    const pitAt = (() => { for (let o = 14; o < 60; o += 2) for (const s of [1, -1]) if (!clearOfPit(X[0] + LX[0] * s * o, Z[0] + LZ[0] * s * o, 1)) return s; return 1; })();
    const n = buildLandmarks({ slug: tr.cfg.slug, group, at: SKYAT, names: sky.names, banking: sky.banking, taken: special.taken ?? [], crowd: () => new THREE.MeshStandardMaterial({ name: "rl_crowd", map: ctx.crowd, roughness: 0.9 }), ground: (x, z) => groundAt(x, z).h, night: !!isNight || !!dusk, front: (k) => mats[k] ?? mats.office1, water: free, block, clear: (x, z, r) => ctx.clearOfTrack(x, z, r) && !inKeepOut(x, z, r), start: { x: X[0], y: Y[0], z: Z[0], tx: TX[0], tz: TZ[0], lx: LX[0], lz: LZ[0], pit: pitAt } });
    console.log("landmarks", tr.cfg.slug, Math.round(n), "triangles,", nB, "buildings");
  }

  // ---------- tunnels: walls up to a roof, lights along the roof, the portals ----------
  if (M.tunnels?.length) {
    const lightG = new THREE.BoxGeometry(0.5, 0.08, 1.6), lightM = new THREE.MeshStandardMaterial({ color: 0xFFFFFF, emissive: 0xFFE9C4, emissiveIntensity: 2.2 }), spots = [];
    const tunM = new THREE.MeshStandardMaterial({ name: "rl_conc_tunnel", color: 0xBFC3C8, roughness: 0.85, side: THREE.DoubleSide });
    // (Monaco's tunnel is open on the harbour side: a row of square pillars under the roof's edge instead of a wall)
    const open = tr.cfg.tunnelOpen, pillars = [];
    for (const [a, b] of M.tunnels) {
      const H = 6.4, wl = (i) => W[0][i], wr = (i) => W[1][i];
      const prof = (i) => open === "left" ? [[-wr(i) - 0.08, 0], [-wr(i) - 0.08, H], [-wr(i) - 0.5, H + 1.6], [wl(i) + 1.7, H + 1.6], [wl(i) + 1.7, H - 0.9], [wl(i) + 0.2, H - 0.9]] : open === "right" ? [[-wr(i) - 0.2, H - 0.9], [-wr(i) - 1.7, H - 0.9], [-wr(i) - 1.7, H + 1.6], [wl(i) + 0.5, H + 1.6], [wl(i) + 0.08, H], [wl(i) + 0.08, 0]] : [[-wr(i) - 0.08, 0], [-wr(i) - 0.08, H], [-wr(i) - 0.5, H + 1.6], [wl(i) + 0.5, H + 1.6], [wl(i) + 0.08, H], [wl(i) + 0.08, 0]];
      strip(a, b, (i) => prof(i).reverse(), tunM, { vScale: 6 }).castShadow = true; // (its shadow darkens the inside round the car)
      if (open) for (let i = a + 4; i < b - 2; i += 8) pillars.push([i, open === "left" ? wl(i) + 1.0 : -(wr(i) + 1.0), H]);
      for (let i = a + 3; i < b; i += 7) spots.push(i);
      // portal faces: a band of wall above each opening
      for (const [e, dir] of [[a, -1], [b, 1]]) strip(e, e + 1, (i) => [[-wr(i) - 3, H], [-wr(i) - 3, H + 6], [wl(i) + 3, H + 6], [wl(i) + 3, H]].reverse(), tunM, { vScale: 6 });
    }
    if (pillars.length) {
      const pg = new THREE.BoxGeometry(1.3, 1, 1.5), pm = new THREE.InstancedMesh(pg, tunM, pillars.length), m = new THREE.Matrix4(), qq = new THREE.Quaternion(), upv = new THREE.Vector3(0, 1, 0);
      pillars.forEach(([i, o, H], j) => { qq.setFromAxisAngle(upv, Math.atan2(TX[i], TZ[i])); const y0 = Y[i] - 0.3, h = H - 0.9 + 0.3; m.compose(new THREE.Vector3(X[i] + LX[i] * o, y0 + h / 2 + (tr.bankH ? tr.bankH(i, o) : 0), Z[i] + LZ[i] * o), qq, new THREE.Vector3(1, h, 1)); pm.setMatrixAt(j, m); });
      pm.castShadow = true; pm.receiveShadow = true; group.add(pm);
    }
    const im = new THREE.InstancedMesh(lightG, lightM, spots.length), m4 = new THREE.Matrix4(), q = new THREE.Quaternion(), up = new THREE.Vector3(0, 1, 0);
    spots.forEach((i, j) => { q.setFromAxisAngle(up, Math.atan2(TX[i], TZ[i])); m4.compose(new THREE.Vector3(X[i], Y[i] + 6.3, Z[i]), q, new THREE.Vector3(1, 1, 1)); im.setMatrixAt(j, m4); });
    group.add(im);
  }

  // ---------- bridges: the track's own (decks under it), and roads and footpaths crossing over it ----------
  const deckM = new THREE.MeshStandardMaterial({ name: "rl_conc_deck", color: 0x9EA3A8, roughness: 0.8, side: THREE.DoubleSide }), railM = new THREE.MeshStandardMaterial({ color: 0x6B7078, metalness: 0.5, roughness: 0.5 });
  const trackBridges = [...(M.bridges ?? [])];
  for (const c of tr.crossings) if (!trackBridges.some(([a, b]) => c.up >= a - 20 && c.up <= b + 20)) trackBridges.push([c.up - 30, c.up + 30]);
  for (const [a, b] of trackBridges) {
    strip(a, b, (i) => [[-W[1][i] - 0.4, -0.05], [-W[1][i] - 0.4, -1.7], [W[0][i] + 0.4, -1.7], [W[0][i] + 0.4, -0.05]].reverse(), deckM, { vScale: 6 });
    // piers at each end, down to the ground
    for (const e of [a, b]) for (const s of [1, -1]) { const o = s * (W[sideK(s)][e] - 0.5), x = X[e] + LX[e] * o, z = Z[e] + LZ[e] * o, gy = groundAt(x, z).h, h = Y[e] - 1.7 - gy; if (h > 0.5) { const p = new THREE.Mesh(new THREE.BoxGeometry(1.4, h, 1.4), deckM); p.position.set(x, gy + h / 2, z); group.add(p); } }
  }
  // the streets round the circuit, at ground level (stopping at the circuit's fences), and the flyovers and
  // bridges among them raised on piers (high enough over the track)
  if (M.roads?.length) {
    const roadM = new THREE.MeshStandardMaterial({ color: isNight ? 0x2E3136 : 0x4A4D53, roughness: 0.93, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -4 });
    const bridgeM = new THREE.MeshStandardMaterial({ name: "rl_conc_bridge", color: isNight ? 0x5C6066 : 0x9A9FA5, roughness: 0.85, side: THREE.DoubleSide });
    const ground = new Map(), deck = [], piers = [];
    const dens = (pts, step) => { const out = []; for (let k = 0; k < pts.length - 1; k++) { const [x0, z0] = pts[k], [x1, z1] = pts[k + 1], n = Math.max(1, Math.ceil(Math.hypot(x1 - x0, z1 - z0) / step)); for (let j = 0; j < n; j++) out.push([x0 + ((x1 - x0) * j) / n, z0 + ((z1 - z0) * j) / n]); } out.push(pts[pts.length - 1]); return out; };
    const ribbon = (pts, ys, w, list, thick = 0) => {
      for (let k = 0; k < pts.length - 1; k++) {
        const [x0, z0] = pts[k], [x1, z1] = pts[k + 1], L = Math.hypot(x1 - x0, z1 - z0) || 1, nx = (-(z1 - z0) / L) * (w / 2), nz = ((x1 - x0) / L) * (w / 2), y0 = ys[k], y1 = ys[k + 1];
        const A = [x0 + nx, y0, z0 + nz], B = [x1 + nx, y1, z1 + nz], Cc = [x1 - nx, y1, z1 - nz], D = [x0 - nx, y0, z0 - nz];
        list.push(...A, ...B, ...Cc, ...A, ...Cc, ...D); // (faces up)
        if (thick) { const dn = (p) => [p[0], p[1] - thick, p[2]]; list.push(...dn(A), ...dn(Cc), ...dn(B), ...dn(A), ...dn(D), ...dn(Cc)); for (const [P1, P2] of [[A, B], [Cc, D]]) { const u1 = [P1[0], P1[1] + 1.0, P1[2]], u2 = [P2[0], P2[1] + 1.0, P2[2]]; list.push(...P1, ...P2, ...dn(P2), ...P1, ...dn(P2), ...dn(P1), ...P1, ...u1, ...P2, ...P2, ...u1, ...u2); } } // (sides, and a parapet along each edge)
      }
    };
    for (const r of M.roads) {
      const pts = dens(r.p, 4);
      if (!r.b) {
        // ground level: only the bits clear of the circuit and the pits
        let run = [];
        const flush = () => { if (run.length > 1) { const key = Math.floor(run[0][0] / 500) * 10007 + Math.floor(run[0][1] / 500); if (!ground.has(key)) ground.set(key, []); ribbon(run, run.map(([x, z]) => groundAt(x, z).h + 0.1), r.w, ground.get(key)); } run = []; };
        for (const q of pts) { if (ctx.clearOfTrack(q[0], q[1], 1.5 + r.w / 2) && !inKeepOut(q[0], q[1], 1)) run.push(q); else flush(); }
        flush();
      } else {
        // (one that never goes over the circuit isn't lifted over it: the little bridge over the stream at Eau Rouge hung in the air. Inside the barriers it's left out.)
        const over = pts.some(([x, z]) => { const n = tr.nearestGlobal(x, z, 3); return n.i >= 0 && n.d2 < (tr.half + 1) ** 2; }), len = pts.reduce((s, p, k) => s + (k ? Math.hypot(p[0] - pts[k - 1][0], p[1] - pts[k - 1][1]) : 0), 0);
        if (!over && pts.some(([x, z]) => !ctx.clearOfTrack(x, z, 1.5 + r.w / 2))) continue; if (!over && len < 45) { ribbon(pts, pts.map(([x, z]) => groundAt(x, z).h + 0.5), r.w, deck, 0.8); continue; }
        // raised: above the ground by its layer, and with room for the cars wherever it passes over the circuit
        const ys = pts.map(([x, z]) => { let y = groundAt(x, z).h + 6.5 * Math.max(1, r.l); const n = tr.nearestGlobal(x, z, 3); if (n.i >= 0 && n.d2 < 60 * 60) y = Math.max(y, Y[n.i] + 7.8 + 6 * (Math.max(1, r.l) - 1)); return y; });
        for (let pass = 0; pass < 4; pass++) for (let k = 1; k < ys.length - 1; k++) ys[k] = Math.max(ys[k], (ys[k - 1] + ys[k + 1]) / 2);
        ribbon(pts, ys, r.w, deck, 1.2);
        for (let k = 0; k < pts.length; k += 8) { const [x, z] = pts[k]; if (ctx.clearOfTrack(x, z, 1.2) && clearOfPit(x, z, 1)) piers.push([x, z, groundAt(x, z).h, ys[k] - 1.2]); }
      }
    }
    for (const list of ground.values()) { const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(list, 3)); g.computeVertexNormals(); const m = new THREE.Mesh(g, roadM); m.receiveShadow = true; group.add(m); }
    if (deck.length) { const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(deck, 3)); g.computeVertexNormals(); const m = new THREE.Mesh(g, bridgeM); m.castShadow = m.receiveShadow = true; group.add(m); }
    if (piers.length) {
      const pg = new THREE.CylinderGeometry(0.7, 0.8, 1, 8); pg.translate(0, 0.5, 0);
      const im = new THREE.InstancedMesh(pg, bridgeM, piers.length), m4 = new THREE.Matrix4(), q = new THREE.Quaternion();
      piers.forEach(([x, z, y0, y1], j) => { m4.compose(new THREE.Vector3(x, y0 - 0.5, z), q, new THREE.Vector3(1, Math.max(0.5, y1 - y0 + 0.5), 1)); im.setMatrixAt(j, m4); });
      im.castShadow = true; group.add(im);
    }
  }
  for (const c of M.crossings ?? []) {
    if (!c.over || c.p.length < 2) continue;
    const foot = ["footway", "path", "steps", "cycleway", "pedestrian", "bridleway"].includes(c.k); if (!foot) continue; // (roads are drawn above)
    const w = 3, y = Y[c.i] + 6.2, t = 0.6;
    // the deck as a box ribbon along the road, only over the circuit (and a little beyond its barriers)
    const dense = []; for (let k = 0; k < c.p.length - 1; k++) { const [x0, z0] = c.p[k], [x1, z1] = c.p[k + 1], n = Math.max(1, Math.ceil(Math.hypot(x1 - x0, z1 - z0) / 3)); for (let j = 0; j < n; j++) dense.push([x0 + ((x1 - x0) * j) / n, z0 + ((z1 - z0) * j) / n]); } dense.push(c.p[c.p.length - 1]);
    const keep = dense.filter(([x, z]) => { let bd2 = Infinity, bi = 0; for (let i = 0; i < N; i += 2) { const d = (X[i] - x) ** 2 + (Z[i] - z) ** 2; if (d < bd2) { bd2 = d; bi = i; } } return Math.sqrt(bd2) < Math.max(W[0][bi], W[1][bi]) + 10; });
    if (keep.length < 2) continue;
    // (the map's path can stop at the edge of the road, or in the pit lane, and that's where the pillar stood: Monza, Las
    // Vegas, Madrid. The bridge carries on straight until its pillar is clear of both.)
    for (const first of [true, false]) {
      const e = first ? keep[0] : keep[keep.length - 1], f = first ? keep[Math.min(2, keep.length - 1)] : keep[Math.max(0, keep.length - 3)], L = Math.hypot(e[0] - f[0], e[1] - f[1]) || 1, ux = (e[0] - f[0]) / L, uz = (e[1] - f[1]) / L;
      let t = 0; while (t < 60 && !ctx.clearOfTrack(e[0] + ux * t, e[1] + uz * t, 1.6)) t += 1;
      if (t > 0 && t < 60) { const q = [e[0] + ux * t, e[1] + uz * t]; if (first) keep.unshift(q); else keep.push(q); }
    }
    const pos = []; const quad = (a, b, c2, d) => pos.push(...a, ...b, ...c2, ...a, ...c2, ...d);
    for (let k = 0; k < keep.length - 1; k++) {
      const [x0, z0] = keep[k], [x1, z1] = keep[k + 1], L = Math.hypot(x1 - x0, z1 - z0) || 1, nx = (-(z1 - z0) / L) * (w / 2), nz = ((x1 - x0) / L) * (w / 2);
      const A = [x0 + nx, y, z0 + nz], B = [x1 + nx, y, z1 + nz], Cc = [x1 - nx, y, z1 - nz], D = [x0 - nx, y, z0 - nz];
      quad(A, D, Cc, B); quad([A[0], y - t, A[2]], [B[0], y - t, B[2]], [Cc[0], y - t, Cc[2]], [D[0], y - t, D[2]]);
      quad(A, B, [B[0], y - t, B[2]], [A[0], y - t, A[2]]); quad(D, [D[0], y - t, D[2]], [Cc[0], y - t, Cc[2]], Cc);
      for (const s of [1, -1]) { const ox = nx * s, oz = nz * s; quad([x0 + ox, y, z0 + oz], [x1 + ox, y, z1 + oz], [x1 + ox, y + (foot ? 1.3 : 1.0), z1 + oz], [x0 + ox, y + (foot ? 1.3 : 1.0), z0 + oz]); }
    }
    const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); g.computeVertexNormals();
    const m = new THREE.Mesh(g, new THREE.MeshStandardMaterial({ name: "rl_conc_foot", color: foot ? 0x8F959C : 0xA3A8AD, roughness: 0.8, side: THREE.DoubleSide })); m.castShadow = true; m.receiveShadow = true; group.add(m);
    // piers at the ends of the span (outside the barriers)
    for (const [x, z] of [keep[0], keep[keep.length - 1]]) { const gy = groundAt(x, z).h, h = y - t - gy; if (h > 0.5) { const p = new THREE.Mesh(new THREE.BoxGeometry(foot ? 0.6 : 1.6, h, foot ? 0.6 : w * 0.8), railM); p.position.set(x, gy + h / 2, z); p.rotation.y = Math.atan2(keep[1][0] - keep[0][0], keep[1][1] - keep[0][1]); group.add(p); } }
  }

  // ---------- where trees really are: single trees, and spots scattered through the woods ----------
  const treeSpots = (M.trees ?? []).map(([x, z]) => ({ x, z }));
  const woods = M.areas.filter((a) => a.k === "wood" || a.k === "scrub").map((a) => ({ ...a, ar: area(a.p) }));
  const totalWood = woods.reduce((s, a) => s + a.ar, 0);
  for (const w of woods) { const xs = w.p.map((p) => p[0]), zs = w.p.map((p) => p[1]), n = Math.min(3000, Math.round((w.ar / Math.max(totalWood, 1)) * Math.min(9000, totalWood / 70))); let got = 0, tries = 0; while (got < n && tries++ < n * 6) { const x = Math.min(...xs) + rnd() * (Math.max(...xs) - Math.min(...xs)), z = Math.min(...zs) + rnd() * (Math.max(...zs) - Math.min(...zs)); if (pointInPoly(x, z, w.p)) { treeSpots.push({ x, z, scrub: w.k === "scrub" }); got++; } } }
  return { blocked, buildings: nB, treeSpots, woods, inPoly: pointInPoly };
}
