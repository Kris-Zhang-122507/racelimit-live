// RaceLimit race car (from the concept car v5): built per era from research.
// z forward, y up, metres; origin on the ground at the middle of the wheelbase.
import * as THREE from "three";
import { RoundedBoxGeometry } from "three/addons/geometries/RoundedBoxGeometry.js";
import { loft, wing, sweep, cascade, rollWing, plate, ring, DEF, tex, canvas, decal, liveryMap, tyreMap, helmetMap, carbon, carbonMatte, boxUV, span, tube, sideUV, join } from "./car-kit.js?v=mycyejp8";
import { buildWheel, drawWheelScreen } from "./wheel.js?v=mycyejp8";
export { drawWheelScreen };

// ---------- eras ----------
// wb wheelbase, fo front overhang to the front wing leading edge, ro rear overhang, tf/tr half track,
// r tyre radius, rim radius, wf/wr tyre widths
export const ERAS = {
  1998: { label: "1998–2008", wb: 3.05, fo: 1.0, ro: 0.8, tf: 0.71, tr: 0.69, r: 0.33, rim: 0.165, wf: 0.29, wr: 0.36, grooves: true, nose: "high98", fw: "spoon98", rw: "twoTier", pods: "box98", airbox: "oval", chimneys: true, winglets: true, barge: 3, rimCol: 0x9AA0A8 },
  2009: { label: "2009–2013", wb: 3.2, fo: 1.1, ro: 0.8, tf: 0.72, tr: 0.7, r: 0.33, rim: 0.165, wf: 0.245, wr: 0.325, nose: "high09", fw: "wide09", rw: "tall", beam: true, pods: "box", airbox: "oval", fin: "big", barge: 3, rimCol: 0x23262C },
  2014: { label: "2014–2016", wb: 3.4, fo: 1.15, ro: 0.8, tf: 0.72, tr: 0.7, r: 0.33, rim: 0.165, wf: 0.245, wr: 0.325, nose: "low16", fw: "wide14", rw: "tall", monkey: true, pods: "box", airbox: "tall", barge: 3, rimCol: 0x23262C },
  2017: { label: "2017–2021", wb: 3.6, fo: 1.25, ro: 0.85, tf: 0.81, tr: 0.79, r: 0.33, rim: 0.165, wf: 0.305, wr: 0.405, halo: true, nose: "narrow", fw: "wide19", rw: "low", beam: true, pods: "tapered", fin: "mid", barge: 6, airbox: "arch", rimCol: 0x23262C },
  2022: { label: "2022–2025", wb: 3.6, fo: 1.45, ro: 0.9, tf: 0.81, tr: 0.78, r: 0.362, rim: 0.229, wf: 0.3, wr: 0.4, covers: true, deflectors: true, halo: true, nose: "low22", fw: "swept22", rw: "spoon", beam: true, pods: "ground", fin: "small", airbox: "arch", edgeWing: true, rimCol: 0x23262C },
  2026: { label: "2026", wb: 3.4, fo: 1.38, ro: 0.86, tf: 0.78, tr: 0.76, r: 0.352, rim: 0.229, wf: 0.275, wr: 0.37, halo: true, nose: "mid26", fw: "active26", rw: "active26", pods: "ground26", fin: "small", airbox: "arch", wakeBoards: true, rimCol: 0x33363C },
};

// noses: stations from the front bulkhead (zf - 0.45) to the tip, as [t 0..1 from bulkhead to tip, w, yc, ht, hb]
const NOSES = {
  high98: [[0.0, 0.42, 0.47, 0.14, 0.24], [0.3, 0.32, 0.45, 0.1, 0.15], [0.7, 0.22, 0.41, 0.07, 0.09], [0.92, 0.13, 0.39, 0.045, 0.05], [1, 0.05, 0.38, 0.02, 0.02]],
  high09: [[0.0, 0.42, 0.5, 0.13, 0.24], [0.3, 0.32, 0.5, 0.1, 0.15], [0.7, 0.24, 0.49, 0.075, 0.1], [0.92, 0.15, 0.48, 0.05, 0.06], [1, 0.06, 0.47, 0.02, 0.03]],
  low16: [[0.0, 0.42, 0.46, 0.15, 0.24], [0.3, 0.32, 0.4, 0.12, 0.16], [0.65, 0.25, 0.27, 0.08, 0.09], [0.9, 0.2, 0.21, 0.055, 0.055], [1, 0.12, 0.19, 0.03, 0.03]],
  narrow: [[0.0, 0.4, 0.48, 0.15, 0.24], [0.3, 0.28, 0.44, 0.11, 0.15], [0.7, 0.18, 0.35, 0.07, 0.08], [0.92, 0.12, 0.3, 0.045, 0.05], [1, 0.05, 0.29, 0.02, 0.02]],
  low22: [[0.0, 0.44, 0.47, 0.16, 0.25], [0.3, 0.36, 0.41, 0.13, 0.16], [0.65, 0.29, 0.29, 0.085, 0.095], [0.88, 0.24, 0.195, 0.05, 0.055], [0.97, 0.19, 0.16, 0.03, 0.035], [1, 0.12, 0.15, 0.012, 0.018]],
  long26: [[0.0, 0.44, 0.47, 0.16, 0.25], [0.3, 0.33, 0.41, 0.13, 0.16], [0.65, 0.24, 0.3, 0.09, 0.1], [0.9, 0.15, 0.23, 0.05, 0.055], [1, 0.05, 0.2, 0.015, 0.025]],
  mid26: [[0.0, 0.43, 0.465, 0.165, 0.24], [0.3, 0.365, 0.42, 0.135, 0.165], [0.6, 0.312, 0.34, 0.098, 0.108], [0.8, 0.28, 0.272, 0.07, 0.072], [0.91, 0.262, 0.237, 0.056, 0.056], [0.96, 0.246, 0.222, 0.047, 0.047], [0.985, 0.216, 0.215, 0.036, 0.036], [0.997, 0.164, 0.212, 0.021, 0.021], [1, 0.09, 0.211, 0.006, 0.006]],
};
// how far the nose tip sits behind the front wing leading edge
const NOSE_BACK = { high98: 0.06, high09: 0.1, low16: 0.04, narrow: 0.1, low22: 0.02, mid26: 0.15, long26: 0.03 };

// the cross-section of a superellipse key at height y: half-width (0 if outside)
function halfWidthAt(k, y) {
  const n = k.n ?? 3, dy = y - k.yc, h = dy >= 0 ? k.ht : k.hb;
  const f = Math.abs(dy) / h; if (f >= 1) return 0;
  let w = (k.w / 2) * (1 - f ** n) ** (1 / n);
  if (dy < 0 && k.bw != null) w *= 1 - (1 - k.bw) * f ** 0.8;
  if (dy >= 0 && k.tw != null) w *= 1 - (1 - k.tw) * f ** 0.8;
  return w;
}
function keyAt(keys, z) {
  const ks = [...keys].sort((a, b) => a.z - b.z);
  if (z <= ks[0].z) return ks[0]; if (z >= ks[ks.length - 1].z) return ks[ks.length - 1];
  let i = 0; while (ks[i + 1].z < z) i++;
  const a = ks[i], b = ks[i + 1], t = (z - a.z) / (b.z - a.z), o = { z };
  for (const f of ["w", "yc", "ht", "hb", "x"]) o[f] = (a[f] ?? 0) + ((b[f] ?? 0) - (a[f] ?? 0)) * t; for (const f of ["tw", "bw"]) if (a[f] != null || b[f] != null) o[f] = (a[f] ?? 1) + ((b[f] ?? 1) - (a[f] ?? 1)) * t;
  o.n = (a.n ?? 3) + ((b.n ?? 3) - (a.n ?? 3)) * t; return o;
}
// a loft with an open front and a dark cavity behind it, so inlets have real depth
function inletLoft(keys, { R = 56, per = 6, depth = 0.22, inset = 0.8, outer, inner, x = 0 }) {
  const g = new THREE.Group();
  const shell = new THREE.Mesh(sideUV(loft(keys, { R, per, capEnd: false })), outer); g.add(shell);
  const f = keys[keys.length - 1], ins = (k) => ({ ...k, w: k.w * inset, ht: k.ht * inset, hb: k.hb * inset });
  const cav = new THREE.Mesh(loft([{ ...ins(f), z: f.z - depth }, { ...ins(f), z: f.z - 0.005 }], { R, per: 2, capEnd: false }), inner); g.add(cav);
  // lip joining the outer edge to the cavity
  const a = ring({ ...DEF, ...f }, R), b = ring({ ...DEF, ...ins(f) }, R), pos = [], idx = [];
  for (let i = 0; i < R; i++) { pos.push(a[i][0], a[i][1], f.z, b[i][0], b[i][1], f.z - 0.004); const j = (i + 1) % R; idx.push(i * 2, j * 2, i * 2 + 1, i * 2 + 1, j * 2, j * 2 + 1); }
  const lg = new THREE.BufferGeometry(); lg.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); lg.setIndex(idx); lg.computeVertexNormals();
  const luv = []; for (let i = 0; i < pos.length; i += 3) luv.push((pos[i + 2] + 3) / 6.3, pos[i + 1] / 1.3); lg.setAttribute("uv", new THREE.Float32BufferAttribute(luv, 2));
  g.add(new THREE.Mesh(sideUV(lg), outer));
  g.traverse((m) => { if (m.isMesh) { m.castShadow = m.receiveShadow = true; } });
  return g;
}

// what you'd see in a mirror: sky, trees, the track behind and a car following (painted, like a racing game's mirror)
const _mirror = {};
function mirrorTex(s) {
  if (_mirror[s]) return _mirror[s];
  const t = tex(canvas(360, 124, (g, w, h) => {
    const sky = g.createLinearGradient(0, 0, 0, h * 0.45); sky.addColorStop(0, "#AFC4D8"); sky.addColorStop(1, "#D9E2EA"); g.fillStyle = sky; g.fillRect(0, 0, w, h);
    g.fillStyle = "#24442A"; for (let x = 0; x < w; x += 9) { const th = 18 + ((x * 37) % 23); g.beginPath(); g.moveTo(x - 6, h * 0.5); g.lineTo(x + 3, h * 0.5 - th); g.lineTo(x + 12, h * 0.5); g.fill(); }
    g.fillStyle = "#3E7A4A"; g.fillRect(0, h * 0.5, w, h * 0.5);
    g.fillStyle = "#4A4E55"; g.beginPath(); g.moveTo(s > 0 ? w * 0.1 : -w * 0.2, h); g.lineTo(s > 0 ? w * 1.2 : w * 0.9, h); g.lineTo(w * (s > 0 ? 0.55 : 0.45) + 12, h * 0.52); g.lineTo(w * (s > 0 ? 0.55 : 0.45) - 12, h * 0.52); g.fill();
    g.fillStyle = "#C8102E"; g.fillRect(w * (s > 0 ? 0.4 : 0.5), h * 0.62, 26, 9); g.fillStyle = "#111"; g.fillRect(w * (s > 0 ? 0.4 : 0.5) - 4, h * 0.6, 34, 4);
    // the car's own bodywork in the corner of the mirror
    g.fillStyle = "#C88A26"; g.beginPath(); g.moveTo(s > 0 ? 0 : w, h); g.lineTo(s > 0 ? 0 : w, h * 0.55); g.quadraticCurveTo(s > 0 ? w * 0.18 : w * 0.82, h * 0.7, s > 0 ? w * 0.3 : w * 0.7, h); g.fill();
    g.fillStyle = "rgba(0,0,0,.18)"; g.fillRect(0, 0, w, h);
  }));
  return (_mirror[s] = t);
}

// turns a flap: 0 closed (corners), 1 open (straights)
export function setFlap(h, t) { const f = h.userData.flap; h.quaternion.copy(f.rest).multiply(new THREE.Quaternion().setFromAxisAngle(new THREE.Vector3(1, 0, 0), (-f.open * t * Math.PI) / 180)); }
// a thin curved plate: f(u, v) gives its middle surface, `th` how thick it is; rounded off at the edges
function sheet(I, J, f, th) {
  const P = [], at = (i, j) => P[i * (J + 1) + j]; for (let i = 0; i <= I; i++) for (let j = 0; j <= J; j++) P.push(new THREE.Vector3(...f(i / I, j / J)));
  const pos = [], idx = [], n = new THREE.Vector3(), M = (I + 1) * (J + 1);
  for (const sd of [1, -1]) for (let i = 0; i <= I; i++) for (let j = 0; j <= J; j++) { n.copy(at(Math.min(I, i + 1), j)).sub(at(Math.max(0, i - 1), j)).cross(at(i, Math.min(J, j + 1)).clone().sub(at(i, Math.max(0, j - 1)))).normalize(); const e = i === 0 || j === 0 || i === I || j === J ? 0.35 : 1; const p = at(i, j); pos.push(p.x + n.x * sd * th * e / 2, p.y + n.y * sd * th * e / 2, p.z + n.z * sd * th * e / 2); }
  const q = (a, b, c, d) => idx.push(a, b, c, a, c, d), k = (i, j) => i * (J + 1) + j;
  for (let i = 0; i < I; i++) for (let j = 0; j < J; j++) { q(k(i, j), k(i + 1, j), k(i + 1, j + 1), k(i, j + 1)); q(M + k(i, j), M + k(i, j + 1), M + k(i + 1, j + 1), M + k(i + 1, j)); }
  const rim = (a, b) => q(a, M + a, M + b, b); for (let i = 0; i < I; i++) { rim(k(i, 0), k(i + 1, 0)); rim(k(i + 1, J), k(i, J)); } for (let j = 0; j < J; j++) { rim(k(0, j + 1), k(0, j)); rim(k(I, j), k(I, j + 1)); }
  const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); g.setIndex(idx); g.computeVertexNormals(); return g;
}
const ball = (a, b, c) => { const g = new THREE.SphereGeometry(1, 18, 12); g.scale(a, b, c); g.computeVertexNormals(); return g; };

export function f1car(o = {}) {
  const { era = 2022, body = "#FFA51F", accent = "#16171B", stripe = "#F4F4F4", style = "split", team = "RACELIMIT", compound = "#FFD23F", compoundName = "C4 · SOFT", number = "27", helmet = ["#FFA51F", "#16171B"], tcam = "#111", damage = {}, aero = "corner", drs = false, wheel = true, glow = 0, finish = "gloss", rimColor = null, downforce = "med", podStyle = "downwash", noseStyle = "standard", cooling = null, sponsor = null, exGlow = 0, flame = 0 } = o;
  const E = { ...ERAS[era], ...(era === 2026 && noseStyle === "long" ? { nose: "long26" } : {}) }, g = new THREE.Group();
  const zf = E.wb / 2, zr = -E.wb / 2, ck = zf - 1.55, fwZ = zf + E.fo, tailZ = zr - E.ro + 0.22, rwZ = tailZ - 0.06;
  const tipZ = fwZ - NOSE_BACK[E.nose];
  g.userData = { era, ck, zf, zr, E };
  const liv = new THREE.MeshPhysicalMaterial({ map: liveryMap({ body, accent, stripe, style, team, W: 2048, H: 1024 }), roughness: 0.46, metalness: 0, clearcoat: 0.35, clearcoatRoughness: 0.22, envMapIntensity: 0.8, side: THREE.DoubleSide });
  const paint = new THREE.MeshPhysicalMaterial({ color: body, roughness: 0.46, metalness: 0, clearcoat: 0.35, clearcoatRoughness: 0.22, envMapIntensity: 0.8, side: THREE.DoubleSide });
  const dark = new THREE.MeshPhysicalMaterial({ color: accent, roughness: 0.42, metalness: 0.05, clearcoat: 0.4, clearcoatRoughness: 0.15, envMapIntensity: 0.7, side: THREE.DoubleSide });
  { const FIN = { gloss: {}, matte: { roughness: 0.66, clearcoat: 0, envMapIntensity: 0.45 }, satin: { roughness: 0.5, clearcoat: 0.12 }, chrome: { metalness: 0.95, roughness: 0.14, clearcoat: 0.6, envMapIntensity: 1.1 } }[finish] || {}; Object.assign(liv, FIN); Object.assign(paint, FIN); }
  const black = new THREE.MeshStandardMaterial({ color: 0x07080A, roughness: 0.85, side: THREE.DoubleSide });
  liv.name = "rl_livery"; paint.name = "rl_paint"; dark.name = "rl_accent"; // (named so the Unity version can repaint the car for each team)
  const metal = new THREE.MeshStandardMaterial({ color: 0x6E5E52, metalness: 1, roughness: 0.32, side: THREE.DoubleSide });
  const isC = (m) => m === carbon || m === carbonMatte;
  const add = (geo, m, x = 0, y = 0, z = 0, rx = 0, ry = 0, rz = 0) => { if (isC(m)) boxUV(geo); if (m === liv) geo = sideUV(geo, x, y, z); const ob = new THREE.Mesh(geo, m); ob.position.set(x, y, z); ob.rotation.set(rx, ry, rz); ob.castShadow = ob.receiveShadow = true; g.add(ob); return ob; };
  const arm = (a, b, w, h, m = carbon) => { a = new THREE.Vector3(...a); b = new THREE.Vector3(...b); const geo = new RoundedBoxGeometry(w, h, a.distanceTo(b), 2, Math.min(w, h) / 2.2); const ob = new THREE.Mesh(isC(m) ? boxUV(geo) : geo, m); ob.position.copy(a).lerp(b, 0.5); ob.lookAt(b); ob.castShadow = true; g.add(ob); return ob; };
  const V = (x, y, z) => new THREE.Vector3(x, y, z);

  // ---------- tub: gearbox cover → engine cover → cockpit → chassis (stays tall to the front axle) → nose ----------
  // (2017 on: a slim engine cover from the air inlet to the gearbox sits over it, so the tub itself ends inside that)
  const modern = E.airbox === "arch", hz = ck - 0.42, w26 = E.rw === "active26", CL = hz - (w26 ? zr - 0.13 : tailZ); // (2026: the cover stops just past the axle; the exhaust and the crash structure carry on under the wing)
  const cover = modern ? [w26 ? [1, 0.19, 0.42, 0.105, 0.13, 2.6, 0.7, 1] : [1, 0.13, 0.375, 0.085, 0.09, 2.6, 0.7, 1], [0.92, 0.17, 0.4, 0.115, 0.12, 2.6, 0.62, 1], [0.78, 0.24, 0.45, 0.185, 0.19, 2.5, 0.5, 1], [0.6, 0.31, 0.52, 0.265, 0.28, 2.4, 0.36, 1], [0.4, 0.35, 0.58, 0.305, 0.34, 2.4, 0.28, 1], [0.2, 0.34, 0.66, 0.29, 0.3, 2.4, 0.28, 1], [0.07, 0.29, 0.76, 0.215, 0.2, 2.4, 0.34, 1], [0, 0.235, 0.87, 0.112, 0.105, 2.5, 0.5, 0.92]].map(([t, w, yc, ht, hb, n, tw, bw]) => ({ z: hz - t * CL, w, yc, ht, hb, n, tw, bw })) : null;
  const keys = modern ? [
    { z: ck - 1.2, w: 0.3, yc: 0.48, ht: 0.2, hb: 0.36, n: 2.8, tw: 0.6 },
    { z: ck - 0.7, w: 0.5, yc: 0.52, ht: 0.25, hb: 0.42, n: 3, tw: 0.72 },
    { z: ck - 0.36, w: 0.62, yc: 0.56, ht: 0.24, hb: 0.45, n: 3.6, tw: 0.93 },
    { z: ck - 0.05, w: 0.63, yc: 0.555, ht: 0.225, hb: 0.44, n: 3.6, tw: 0.9 },
    { z: ck + 0.28, w: 0.6, yc: 0.535, ht: 0.19, hb: 0.41, n: 3.4, tw: 0.8 },
    { z: ck + 0.55, w: 0.54, yc: 0.51, ht: 0.155, hb: 0.36, n: 3.4, tw: 0.86 },
  ] : [
    { z: tailZ, w: 0.16, yc: 0.37, ht: 0.07, hb: 0.07 },
    { z: tailZ + 0.3, w: 0.26, yc: 0.41, ht: 0.12, hb: 0.12 },
    { z: zr + 0.15, w: 0.34, yc: 0.46, ht: 0.19, hb: 0.26, n: 2.6 },
    { z: zr + 0.75, w: 0.44, yc: 0.52, ht: 0.26, hb: 0.36, n: 2.8, tw: 0.45 },
    { z: ck - 0.75, w: 0.52, yc: 0.56, ht: 0.3, hb: 0.43, n: 2.8, tw: 0.45 },
    { z: ck - 0.3, w: 0.66, yc: 0.57, ht: 0.25, hb: 0.45, n: 3.2, tw: 0.6 },
    { z: ck, w: 0.7, yc: 0.55, ht: 0.22, hb: 0.43, n: 3.6 },
    { z: ck + 0.45, w: 0.6, yc: 0.51, ht: 0.15, hb: 0.37, n: 3.4 },
  ];
  const nb = zf - 0.45;
  for (const [t, w, yc, ht, hb] of NOSES[E.nose]) keys.push({ z: nb + (tipZ - nb) * t, w, yc, ht, hb, n: 2.4 + (1 - t) * 0.9 });
  // the cockpit's opening
  const OZ = ck + (modern ? 0.02 : 0.04), oval = (x, z) => ((z - OZ) / (modern ? 0.44 : 0.42)) ** 2 + (Math.abs(x) / (z > OZ ? (modern ? 0.2 : 0.18) : 0.205 )) ** (modern && z > OZ ? 1.7 : 2);
  const inHole = (x, y, z) => y > 0.64 && oval(x, z) < 1;
  const edgeOf = (x, y, z) => { if (y < 0.6 || oval(x, z) >= 1) return null; let lo = 1, hi = 60; for (let i = 0; i < 24; i++) { const m = (lo + hi) / 2; oval(x * m, OZ + (z - OZ) * m) < 1 ? (lo = m) : (hi = m); } return [x * lo, y, OZ + (z - OZ) * lo]; };
  add(loft(keys, { R: 88, per: 8, ...(modern ? { snap: edgeOf } : { hole: inHole }) }), liv).userData.extTub = true;
  // the driver's view uses its own front section (nose only) so the cockpit surround can replace the shoulders
  if (!modern) { const nk = keys.filter((k) => k.z >= ck + 0.45); const nm = add(loft(nk, { R: 88, per: 8 }), liv); nm.userData.cockpitOnly = true; nm.visible = false; }
  const tubAt = (z) => (modern && z < ck - 1.0 ? keyAt(cover, z) : keyAt(keys, z));
  // a point on the side of the tub at (z, y), pushed in a little so parts look attached
  const onTub = (s, y, z, inset = 0.045) => { const k = tubAt(z); const yy = Math.min(k.yc + k.ht * 0.85, Math.max(k.yc - k.hb * 0.85, y)); return [s * Math.max(0.02, halfWidthAt({ ...k, n: k.n }, yy) - inset), yy, z]; };
  // engine-cover cooling louvres (garage option): none / 4 / 9 slots each side
  if (cooling) { const n = { closed: 0, normal: 4, max: 9 }[cooling] ?? 0; for (const sd of [-1, 1]) for (let k = 0; k < n; k++) { const z = ck - 0.82 - k * 0.07, kk = tubAt(z), p = onTub(sd, kk.yc + kk.ht * 0.5, z, 0.002); const m = add(new RoundedBoxGeometry(0.012, 0.1, 0.028, 1, 0.004), black, ...p); m.rotation.z = -sd * 0.55; } }

  // ---------- airbox / roll hoop and the T-camera ----------
  if (E.airbox === "arch") {
    // the roll hoop with the engine's air inlet, and the engine cover falling away behind it in one piece
    const top = 0.98;
    g.add(inletLoft([...cover], { outer: liv, inner: black, depth: 0.2, inset: 0.84, R: 64, per: 8 }));
    add(new THREE.BoxGeometry(0.008, 0.17, 0.04), dark, 0, 0.875, hz - 0.03); // (the vane down the middle of the inlet)
    // T-camera: a flat T-shaped wing on a short stem on top of the hoop, with the two camera lenses
    const tcm = new THREE.MeshPhysicalMaterial({ color: tcam, roughness: 0.3, clearcoat: 0.8 });
    add(new RoundedBoxGeometry(0.016, 0.03, 0.06, 2, 0.005), tcm, 0, top + 0.005, hz - 0.08);
    add(wing(span(-0.13, 0.13, 10, () => ({ y: top + 0.025, z: hz - 0.02, c: 0.12, a: 0.04, t: 0.16 })), { P: 10, camber: 0.01 }), tcm);
    for (const s of [-1, 1]) { add(new THREE.CylinderGeometry(0.011, 0.013, 0.03, 14), tcm, s * 0.035, top + 0.045, hz - 0.05); add(new THREE.CircleGeometry(0.009, 14), new THREE.MeshStandardMaterial({ color: 0x050507, metalness: 0.8, roughness: 0.05 }), s * 0.035, top + 0.045, hz - 0.05 + 0.016, 0, 0, 0); }
  } else {
    // older cars: a big rounded inlet right behind the driver's head, T-cam as a bar on top
    const tall = E.airbox === "tall", hz = ck - 0.42, top = tall ? 1.02 : 0.98;
    const frontKey = { z: hz, w: tall ? 0.22 : 0.26, yc: top - 0.1, ht: 0.1, hb: tall ? 0.11 : 0.09, n: 2.4, tw: 0.5 };
    g.add(inletLoft([{ z: ck - 1.45, w: 0.12, yc: 0.78, ht: 0.03, hb: 0.07 }, { z: ck - 1.0, w: 0.24, yc: 0.83, ht: 0.07, hb: 0.12, n: 2.6, tw: 0.4 }, { ...frontKey, z: hz - 0.22 }, frontKey], { outer: liv, inner: black, depth: 0.25, inset: 0.75 }));
    const tcm = new THREE.MeshPhysicalMaterial({ color: tcam, roughness: 0.3, clearcoat: 0.8 });
    add(new RoundedBoxGeometry(0.2, 0.04, 0.09, 2, 0.015), tcm, 0, top + 0.03, hz - 0.12);
  }
  // engine cover fin
  if (E.fin && modern) {
    const cz = (t) => hz - t * CL, hi = E.fin === "mid" ? 0.95 : 0.9;
    add(plate(w26 ? rounded([[cz(0.12), 0.93], [cz(0.4), 0.905], [cz(0.8), 0.84], [cz(0.99), 0.78], [cz(1.0), 0.6], [cz(0.93), 0.46], [cz(0.5), 0.6]], 0.07) : [[cz(0.2), 0.93], [cz(0.42), 0.925], [cz(0.93), hi], [cz(1.0), hi - 0.06], [cz(0.99), hi - 0.13], [cz(0.9), 0.5], [cz(0.5), 0.7]], 0.007), liv).geometry.userData.fin = true;
  } else if (E.fin) {
    const h = E.fin === "big" ? 0.98 : 0.86, back = E.fin === "big" ? tailZ - 0.1 : tailZ + 0.4;
    add(plate([[ck - 1.0, 0.86], [back + 0.1, h], [back, h - 0.08], [back + 0.05, 0.55], [ck - 1.6, 0.7]], 0.01), liv);
  }

  // ---------- sidepods: they blend into the tub, with an open inlet that has depth ----------
  const P = (z, x, w, yc, ht, hb, n = 3, bw = 1, tw = 1) => ({ z, x, w, yc, ht, hb, n, bw, tw });
  let podDef;
  if (modern) {
    // a letterbox inlet high up, a deep undercut below it, the top falling away to the floor and the sides drawn in
    // tightly between the rear wheels
    const u = { ground26: 0, ground: 1, tapered: 2 }[E.pods] ?? 0, cw = [0.4, 0.35, 0.52][u], up = [0, 0.012, 0.02][u];
    podDef = { keys: [P(zr - 0.12, 0.07, 0.1, 0.25, 0.05, 0.14, 2.6, 0.95, 0.8), P(zr + 0.22, 0.12, 0.17, 0.28, 0.07, 0.175, 2.7, 0.9, 0.75), P(zr + 0.6, 0.2, 0.27, 0.335, 0.088, 0.23, 2.9, 0.85, 0.76), P(ck - 0.9, 0.288, 0.39, 0.405 + up, 0.1, 0.3, 3.1, 0.7, 0.82), P(ck - 0.55, 0.372, 0.48, 0.475 + up, 0.1, 0.37, 3.5, cw + 0.12, 0.88), P(ck - 0.2, 0.436, 0.51, 0.533 + up, 0.086, 0.42, 4, cw + 0.02, 0.92), P(ck + 0.06, 0.48, 0.48, 0.566 + up, 0.072, 0.36, 4.6, cw, 0.95), P(ck + 0.22, 0.51, 0.425, 0.582 + up, 0.06, 0.15, 5.2, 0.8, 0.96), P(ck + 0.32, 0.525, 0.395, 0.587 + up, 0.05, 0.062, 5.6, 0.95, 0.96)], depth: 0.16, inset: 0.88 };
  }
  else if (E.pods === "box98") podDef = { keys: [P(tailZ + 0.9, 0.24, 0.14, 0.27, 0.05, 0.1, 3, 1), P(tailZ + 1.3, 0.32, 0.28, 0.3, 0.1, 0.18, 3.6, 1), P(ck - 1.0, 0.42, 0.44, 0.36, 0.18, 0.27, 4.6, 1), P(ck - 0.4, 0.46, 0.5, 0.4, 0.21, 0.31, 5, 1), P(ck + 0.15, 0.46, 0.52, 0.41, 0.22, 0.32, 5.4, 1), P(ck + 0.42, 0.46, 0.5, 0.41, 0.2, 0.3, 5.4, 1)], depth: 0.3, inset: 0.8 };
  else podDef = { keys: [P(tailZ + 0.9, 0.24, 0.14, 0.27, 0.05, 0.1, 3, 1), P(tailZ + 1.3, 0.32, 0.26, 0.31, 0.1, 0.18, 3.6, 0.9), P(ck - 1.05, 0.42, 0.4, 0.38, 0.17, 0.27, 4.6, 0.85), P(ck - 0.5, 0.46, 0.48, 0.42, 0.2, 0.31, 5, 0.85), P(ck + 0.1, 0.47, 0.5, 0.43, 0.21, 0.32, 5.2, 0.85), P(ck + 0.4, 0.47, 0.48, 0.44, 0.19, 0.3, 5, 0.85)], depth: 0.3, inset: 0.78 };
  if (podStyle === "slim") podDef = { ...podDef, keys: podDef.keys.map((k) => ({ ...k, w: k.w * 0.68, x: k.x * 0.9, ht: k.ht * 0.8 })), inset: 0.7 };
  else if (podStyle === "wide") podDef = { ...podDef, keys: podDef.keys.map((k) => ({ ...k, w: k.w * 1.12, x: k.x * 1.04, ht: k.ht * 1.4, hb: k.hb * 1.08 })) };
  for (const s of [-1, 1]) {
    const pk = podDef.keys.map((k) => ({ ...k, x: s * k.x }));
    g.add(inletLoft(pk, { outer: liv, inner: black, depth: podDef.depth, inset: podDef.inset }));
    const front = pk[pk.length - 1], mid = pk.reduce((a, k) => (Math.abs(k.x) + k.w / 2 > Math.abs(a.x) + a.w / 2 ? k : a));
    // behind the inlet: the radiator's fins
    if (modern) { const rk = new THREE.MeshStandardMaterial({ color: 0x1A1C20, roughness: 0.6, metalness: 0.5 }); for (let k = 0; k < 9; k++) add(new THREE.BoxGeometry(front.w * 0.8, 0.003, 0.02), rk, front.x, front.yc - front.hb * 0.7 + k * (front.ht + front.hb) * 0.17, front.z - 0.14); }
    // cooling slots in the top, following its slope
    if (modern) for (let k = 0; k < 7; k++) { const z = ck - 0.42 - k * 0.062, pkz = keyAt(pk, z), xx = Math.abs(pkz.x) + 0.03 - k * 0.006; const m = add(new RoundedBoxGeometry(0.15 - k * 0.012, 0.006, 0.02, 1, 0.002), black, s * xx, pkz.yc + pkz.ht * 0.985, z, -0.24, 0, -s * 0.05); m.castShadow = false; }
    else for (let k = 0; k < 6; k++) add(new RoundedBoxGeometry(0.15, 0.008, 0.026, 1, 0.003), black, s * (Math.abs(mid.x) + 0.05), mid.yc + mid.ht * 0.6 - k * 0.012, mid.z - 0.12 - k * 0.055, -0.3);
    // 1998–2008 extras: chimneys and flip-up winglets in front of the rear wheels
    if (E.chimneys) { add(new RoundedBoxGeometry(0.09, 0.14, 0.15, 2, 0.03), liv, s * 0.44, 0.66, ck - 0.95); add(new THREE.CylinderGeometry(0.03, 0.035, 0.1, 12), metal, s * 0.4, 0.64, ck - 1.2); }
    if (E.winglets) { add(plate([[zr + 0.45, 0.42], [zr + 0.85, 0.45], [zr + 0.85, 0.62], [zr + 0.55, 0.6]], 0.01), carbon, s * 0.52, 0, 0); add(wing(span(s > 0 ? 0.38 : -0.52, s > 0 ? 0.52 : -0.38, 4, () => ({ y: 0.6, z: zr + 0.8, c: 0.12, a: 0.4, t: 0.08 }))), carbon); }
    // 2026 wheel-wake boards on the floor in front of the sidepods
    if (E.wakeBoards) {
      for (let k = 0; k < 3; k++) { const y0 = 0.1 + k * 0.074, f = ck + 0.95 - k * 0.045, r = ck + 0.46 + k * 0.03; const pl = add(plate(rounded([[r, y0], [f - 0.03, y0], [f, y0 + 0.062], [r + 0.05, y0 + 0.062]], 0.012), 0.004), carbon, s * (0.672 - k * 0.012), 0, 0); pl.rotation.y = s * 0.12; }
      for (const z of [0.55, 0.7, 0.86]) add(new THREE.BoxGeometry(0.005, 0.215, 0.022), carbon, s * (0.672 + (0.7 - z) * 0.12 - 0.012), 0.2, ck + z).rotation.z = s * 0.1;
    }
    // bargeboards (older eras): a row of vanes behind the front wheels
    if (E.barge) for (let k = 0; k < E.barge; k++) { const zb = ck + 0.5 + k * (0.5 / E.barge), xb = 0.44 + k * 0.035; const pl = add(plate([[zb, 0.08], [zb + 0.32, 0.08], [zb + 0.29, era >= 2017 ? 0.42 - k * 0.02 : 0.32], [zb + 0.04, era >= 2017 ? 0.38 - k * 0.02 : 0.28]], 0.006), carbon, s * xb, 0, 0); pl.rotation.y = s * 0.1; }

    // mirrors: a slim housing on a blade from the sidepod and a thin stay to the cockpit side
    const mz = E.halo ? ck + 0.5 : ck + 0.3, mx = E.halo ? 0.555 : 0.47, my = E.halo ? 0.79 : 0.77, mw = 0.185;
    add(loft([{ z: mz + 0.085, x: s * mx, w: mw * 0.55, yc: my, ht: 0.008, hb: 0.008, n: 2.4 }, { z: mz + 0.06, x: s * mx, w: mw * 0.9, yc: my, ht: 0.024, hb: 0.024, n: 2.8 }, { z: mz + 0.02, x: s * mx, w: mw * 1.05, yc: my, ht: 0.033, hb: 0.033, n: 3.4 }, { z: mz - 0.02, x: s * mx, w: mw * 1.06, yc: my, ht: 0.034, hb: 0.034, n: 4 }], { R: 40, per: 5 }), modern ? carbon : dark);
    { const gl = add(mirrorGlass(mw * 1.06 * 0.94, 0.068 * 0.88), new THREE.MeshBasicMaterial({ name: s > 0 ? "rl_mirror_l" : "rl_mirror_r", map: mirrorTex(s), toneMapped: true }), s * mx, my, mz - 0.0225, 0, Math.PI, 0); gl.userData.mirror = s; gl.castShadow = false; }
    if (modern) {
      const kS = tubAt(mz - 0.03), stayEnd = [s * (halfWidthAt(kS, kS.yc + kS.ht * 0.3) - 0.09), kS.yc + kS.ht * 0.42, mz - 0.03];
      add(tube([V(s * (mx + 0.03), my - 0.028, mz + 0.02), V(s * (mx + 0.035), my - 0.08, mz - 0.0), V(s * (mx + 0.01), front.yc + front.ht - 0.012, mz - 0.13)], () => [0.004, 0.022], 16, 10), carbon);
      add(tube([V(s * (mx - 0.085), my - 0.008, mz + 0.03), V(s * (mx - 0.17), my - 0.03, mz + 0.02), V(...stayEnd)], () => [0.004, 0.011], 16, 8), carbon);
    } else {
      add(sweep([V(s * (mx - 0.07), my - 0.03, mz + 0.01), V(s * (mx - 0.13), my - 0.01, mz + 0.02), V(s * 0.38, 0.7, mz + 0.05)], 0.006, 0.014, 16, 8), carbon);
      add(sweep([V(s * (mx + 0.04), my - 0.035, mz + 0.01), V(s * (mx + 0.03), my - 0.08, mz + 0.06), V(s * (mx - 0.02), front.yc + front.ht - 0.01, mz + 0.12)], 0.007, 0.018, 16, 8), carbon);
    }
  }

  // ---------- the headrest: a padded collar round the back and sides of the driver's head, level with the cockpit's edge ----------
  if (E.halo) {
    const padM = new THREE.MeshStandardMaterial({ color: 0x16171A, roughness: 0.95 });
    for (const s of [-1, 1]) add(tube([V(s * 0.05, 0.82, ck - 0.41), V(s * 0.14, 0.815, ck - 0.385), V(s * 0.19, 0.8, ck - 0.3), V(s * 0.2, 0.785, ck - 0.18), V(s * 0.197, 0.768, ck - 0.06)], (t) => [0.028 - 0.012 * t, 0.045 - 0.028 * t], 28, 14), padM).userData.inner = "pad";
  }
  // ---------- cockpit, headrest, driver ----------
  add(loft([{ z: ck - 0.4, w: 0.4, yc: 0.6, ht: 0.2, hb: 0.16, n: 3 }, { z: ck + 0.1, w: 0.38, yc: 0.58, ht: 0.18, hb: 0.15, n: 3 }, { z: ck + 0.47, w: 0.3, yc: 0.5, ht: 0.12, hb: 0.1, n: 3 }], { R: 40, per: 4, hole: (x, y) => y > 0.6 && Math.abs(x) < 0.15 }), new THREE.MeshStandardMaterial({ color: 0x0B0C0E, roughness: 0.95, side: THREE.DoubleSide })).userData.inner = true;
  if (modern) {
    // the opening's edge: a thin black seal following the bodywork
    const rim = [], topAt = (x, z) => { const kk = tubAt(z); let lo = kk.yc, hi = kk.yc + kk.ht; for (let i = 0; i < 20; i++) { const m = (lo + hi) / 2; halfWidthAt(kk, m) > Math.abs(x) ? (lo = m) : (hi = m); } return lo; };
    for (let k = 0; k < 72; k++) { const a = (k / 72) * Math.PI * 2, c = Math.cos(a), sn = Math.sin(a); let q = 0; while (oval(c * q, OZ + sn * q) < 1) q += 0.002; rim.push(V(c * q, topAt(c * q, OZ + sn * q) + 0.001, OZ + sn * q)); }
    add(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(rim, true), 144, 0.0085, 10, true), new THREE.MeshStandardMaterial({ color: 0x18191C, roughness: 0.9 })).userData.lid = true;
    // the cockpit's inside walls, hanging from that edge all the way round
    const wp = [], wu = [], wi = [], RN = rim.length, LV = [[1, 0], [0.965, 0.035], [0.93, 0.12], [0.86, 0.36]]; for (let k = 0; k <= RN; k++) for (const [q, d] of LV) { const r = rim[k % RN], z = OZ + (r.z - OZ) * q; wp.push(r.x * q, r.y - d, z); wu.push((k / RN) * 60, d * 40); }
    for (let k = 0; k < RN; k++) for (let j = 0; j < LV.length - 1; j++) { const a = k * LV.length + j, b = a + LV.length; wi.push(a, b, a + 1, a + 1, b, b + 1); }
    const wg = new THREE.BufferGeometry(); wg.setAttribute("position", new THREE.Float32BufferAttribute(wp, 3)); wg.setAttribute("uv", new THREE.Float32BufferAttribute(wu, 2)); wg.setIndex(wi); wg.computeVertexNormals();
    const wm = new THREE.Mesh(wg, new THREE.MeshStandardMaterial({ map: carbon.map, normalMap: carbon.normalMap, color: 0x6A6E76, roughness: 0.55, metalness: 0.1, side: THREE.DoubleSide })); wm.receiveShadow = true; g.add(wm);
  } else { const rim = []; for (let k = 0; k <= 48; k++) { const a = (k / 48) * Math.PI * 2, c = Math.cos(a), sn = Math.sin(a); const zz = ck + 0.04 + sn * 0.43, hw = 0.205 * (sn > 0 ? 1 - 0.3 * sn ** 2 : 1); rim.push(V(Math.sign(c) * Math.abs(c) ** 0.6 * hw, 0.787 - Math.max(0, sn) ** 1.2 * 0.13, zz)); } add(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(rim, true), 96, 0.011, 10, true), new THREE.MeshStandardMaterial({ color: 0x18191C, roughness: 0.9 })).userData.lid = true; }
  add(sweep([V(-0.19, 0.77, ck - 0.1), V(-0.19, 0.795, ck - 0.2), V(-0.15, 0.81, ck - 0.31), V(0, 0.82, ck - 0.36), V(0.15, 0.81, ck - 0.31), V(0.19, 0.795, ck - 0.2), V(0.19, 0.77, ck - 0.1)], 0.045, 0.05, 48, 14), new THREE.MeshStandardMaterial({ color: 0x1B1C20, roughness: 0.8 })).userData.inner = "pad";
  {
    const cf = new THREE.MeshStandardMaterial({ map: carbon.map, normalMap: carbon.normalMap, color: 0x4A4D52, roughness: 0.5, metalness: 0.1, side: THREE.DoubleSide });
    const suede = new THREE.MeshStandardMaterial({ color: 0x141518, roughness: 1, side: THREE.DoubleSide });
    // inner side walls of the tub, following the opening down into the cockpit
    for (const s of [-1, 1]) {
      const pos = [], idx = [], uv = [], N = 16;
      for (let k = 0; k <= N; k++) { const t = k / N, z = ck - 0.3 + t * 0.76, hw = 0.195 - 0.045 * t * t, top = 0.765 - Math.max(0, (t - 0.45) / 0.55) ** 1.2 * 0.13; pos.push(s * hw, top, z, s * (hw - 0.04), 0.46, z); uv.push(z * 40, top * 40, z * 40, 0.46 * 40); if (k < N) { const o = k * 2; idx.push(o, o + 2, o + 1, o + 1, o + 2, o + 3); } }
      const wg = new THREE.BufferGeometry(); wg.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); wg.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); wg.setIndex(idx); wg.computeVertexNormals();
      const wall = new THREE.Mesh(wg, cf); wall.userData.uvDone = true; wall.userData.inner = true; if (!modern) g.add(wall);
      // padded side pad along the opening beside the driver's shoulders
      add(sweep([V(s * 0.17, 0.765, ck - 0.3), V(s * 0.172, 0.77, ck - 0.08), V(s * 0.168, 0.762, ck + 0.12)], 0.028, 0.032, 24, 12), suede).userData.inner = "pad";
      // the edge of the opening on each side (black trim), running forward to the front of the cockpit
      const tr = []; for (let k = 0; k <= 20; k++) { const t = k / 20, z = ck - 0.28 + t * 0.74, hw = 0.2 - 0.05 * t * t, y = 0.768 - Math.max(0, (t - 0.45) / 0.55) ** 1.2 * 0.13; tr.push(V(s * hw, y, z)); }
      if (!modern) add(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(tr), 40, 0.008, 8), suede);
      // knees under the front cowl
      add(new THREE.SphereGeometry(0.06, 16, 12), new THREE.MeshStandardMaterial({ color: helmet[1] === "#16171B" ? 0x22252B : helmet[1], roughness: 0.85 }), s * 0.08, 0.53, ck + 0.5).scale.set(1, 0.8, 1.4);
    }
    // front cowl: the carbon lip at the front of the opening that the steering column comes out of
    add(loft([{ z: ck + 0.42, w: 0.3, yc: 0.62, ht: 0.05, hb: 0.08, n: 3 }, { z: ck + 0.5, w: 0.27, yc: 0.63, ht: 0.035, hb: 0.08, n: 3 }], { R: 32, per: 3 }), cf);
    // (the steering column is hidden behind the wheel)
    // seat back and belts behind/below the driver
    add(new RoundedBoxGeometry(0.34, 0.3, 0.06, 3, 0.02), suede, 0, 0.6, ck - 0.3).rotation.x = -0.35;
    for (const s of [-1, 1]) add(new THREE.BoxGeometry(0.05, 0.3, 0.006), new THREE.MeshStandardMaterial({ color: 0x9E1B1B, roughness: 0.9 }), s * 0.07, 0.66, ck - 0.18, -0.6, 0, s * 0.15);
  }
  const hm = new THREE.MeshPhysicalMaterial({ map: helmetMap(...helmet), roughness: 0.18, clearcoat: 1, clearcoatRoughness: 0.05 });
  const hy = 0.79, hz2 = ck - 0.15;
  const helm = add(new THREE.SphereGeometry(0.14, 40, 28), hm, 0, hy, hz2); helm.rotation.y = Math.PI / 2; helm.scale.set(1.13, 0.95, 1); helm.userData.helmet = true;
  const vis = add(new THREE.SphereGeometry(0.143, 40, 20, -Math.PI * 0.32, Math.PI * 0.64, Math.PI * 0.4, Math.PI * 0.17), new THREE.MeshPhysicalMaterial({ color: 0x0A0A0C, roughness: 0.03, metalness: 0.7, clearcoat: 1 }), 0, hy, hz2, -0.12, 0, 0); vis.scale.set(1.128, 0.965, 1.012); vis.rotation.set(0, Math.PI / 2, 0, "YXZ"); vis.userData.helmet = true;
  // ---------- cockpit surround: only drawn in the driver's view ----------
  // The exterior tub is shaped for looking at the car from outside. From the driver's eyes you need the real thing:
  // high shoulders either side of you that slope down towards the nose, a wide opening with a padded black edge.
  // (The 2017-on cars don't need it: their opening is modelled as it is, so the same body is right from both.)
  if (!modern) {
    const sm = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
    const z0 = ck - 0.42, z1 = ck + 0.95, NT = 46, NU = 22;
    const rimX = (z) => { const t = (z - (ck - 0.42)) / 0.98; if (t >= 1) return 0; return Math.max(0, (0.185 - 0.03 * sm(0.3, 0.8, t)) * Math.sqrt(Math.max(0, 1 - Math.max(0, (t - 0.82) / 0.18) ** 2))); };
    const topY = (z) => 0.745 - 0.15 * sm(ck + 0.0, ck + 0.75, z);
    const outX = (z) => 0.6 - 0.36 * sm(ck + 0.2, ck + 0.95, z);
    const shellM = new THREE.MeshPhysicalMaterial({ color: body, roughness: 0.42, metalness: 0.0, clearcoat: 0.25, clearcoatRoughness: 0.15, envMapIntensity: 0.5, side: THREE.FrontSide }); 
    const padM = new THREE.MeshStandardMaterial({ color: 0x0C0D10, roughness: 0.95, side: THREE.DoubleSide });
    // inside of the cockpit sides: same paint, a little darker (it's in shade)
    const innerM = new THREE.MeshStandardMaterial({ map: carbon.map, color: 0x3A3D44, roughness: 0.6, side: THREE.DoubleSide });
    // the driver's upper arms and shoulders in the race suit
    const suit = new THREE.MeshStandardMaterial({ color: helmet[1] === "#16171B" ? 0x1C1E23 : helmet[1], roughness: 0.85 });
    void suit;
    for (const s of [-1, 1]) {
      const pos = [], idx = [], uvs = [];
      for (let i = 0; i <= NT; i++) {
        const z = z0 + ((z1 - z0) * i) / NT, rx = rimX(z), ox = outX(z), ty = topY(z);
        for (let j = 0; j <= NU; j++) {
          const u = j / NU, x = rx + (ox - rx) * Math.min(u / 0.8, 1);
          // across: nearly flat, then rolls over the shoulder and down the outside
          let y = ty + 0.03 * Math.min(u / 0.8, 1) ** 1.3, xx = x;
          if (u > 0.8) { const a = ((u - 0.8) / 0.2) * Math.PI / 2; xx = ox + Math.sin(a) * 0.05; y = ty + 0.03 - (1 - Math.cos(a)) * 0.05 - ((u - 0.8) / 0.2) ** 2 * 0.25; }
          pos.push(s * xx, y, z); uvs.push(u, i / NT);
        }
      }
      for (let i = 0; i < NT; i++) for (let j = 0; j < NU; j++) { const a = i * (NU + 1) + j, b = a + 1, c = a + NU + 1, d = c + 1; s > 0 ? idx.push(a, c, b, b, c, d) : idx.push(a, b, c, b, d, c); }
      const sg = new THREE.BufferGeometry(); sg.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); sg.setAttribute("uv", new THREE.Float32BufferAttribute(uvs, 2)); sg.setIndex(idx); sg.computeVertexNormals();
      const sh = add(sg, shellM); sh.castShadow = false; sh.userData.cockpitOnly = true; sh.visible = false;
      // padded black edge along the opening, and a dark inner wall dropping into the cockpit
      const edge = [], wall = [], widx = [];
      let n = 0;
      for (let i = 0; i <= NT; i++) { const z = z0 + ((z1 - z0) * i) / NT, rx = rimX(z); if (rx < 0.02) continue; edge.push(V(s * rx, topY(z) + 0.008, z)); wall.push(s * rx, topY(z), z, s * (rx - 0.015), topY(z) - 0.14, z); n++; }
      for (let k = 0; k < n - 1; k++) { const o = k * 2; widx.push(o, o + 2, o + 1, o + 1, o + 2, o + 3); }
      const wg = new THREE.BufferGeometry(); wg.setAttribute("position", new THREE.Float32BufferAttribute(wall, 3)); wg.setIndex(widx); wg.computeVertexNormals();
      const wm = add(wg, innerM); wm.userData.cockpitOnly = true; wm.visible = false;
      const em = add(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(edge.filter((v) => v.z > ck + 0.3)), 48, 0.005, 8), padM); em.userData.cockpitOnly = true; em.visible = false;
      { const d = add(new THREE.PlaneGeometry(0.42, 0.075), decal(team, { color: stripe, w: 512, h: 92, font: "700 80px BC" }), s * 0.42, topY(ck + 0.45) + 0.032, ck + 0.45, -Math.PI / 2, 0, Math.PI + s * 0.35); d.userData.cockpitOnly = true; d.visible = false; d.castShadow = false; }
      // a dark floor inside the opening so you don't see through to the track
      if (s > 0) { const fl = add(new THREE.PlaneGeometry(0.46, 0.7), padM, 0, 0.5, ck + 0.2, -Math.PI / 2, 0, 0); fl.userData.cockpitOnly = true; fl.visible = false; }
      // shoulder pads either side of the helmet
      const pd = add(sweep([V(s * 0.2, 0.78, ck - 0.5), V(s * 0.205, 0.8, ck - 0.36), V(s * 0.2, 0.79, ck - 0.24)], 0.035, 0.04, 24, 12), padM); pd.userData.cockpitOnly = true; pd.visible = false;
    }
  }
  if (wheel) {
    const sw = buildWheel(helmet); sw.position.set(0, 0.635, ck + 0.33); sw.rotation.set(0.6, Math.PI, 0); g.add(sw);
    sw.traverse((m) => { if (m.isMesh) { m.castShadow = true; m.userData.wheel = true; } });
    g.userData.steering = sw;
    for (const s of [-1, 1]) arm([s * 0.2, 0.48, ck + 0.0], [s * 0.12, 0.575, ck + 0.36], 0.06, 0.06, new THREE.MeshStandardMaterial({ color: helmet[1] === "#16171B" ? 0x22252B : helmet[1], roughness: 0.85 })).userData.wheel = true;
  }
  if (E.halo) {
    // One titanium hoop at the height of the driver's helmet, nearly level: it leaves the bodywork behind the driver's
    // shoulders, runs forward along both sides and closes in a rounded front, on a slim pillar raked down to the chassis.
    const H = [[0.235, 0.63, -0.45], [0.258, 0.73, -0.43], [0.276, 0.815, -0.375], [0.286, 0.87, -0.25], [0.287, 0.892, -0.13], [0.283, 0.905, 0.0], [0.262, 0.918, 0.17], [0.208, 0.926, 0.31], [0.115, 0.93, 0.395]];
    const hoop = [...H.map(([x, y, z]) => V(-x, y, ck + z)), V(0, 0.931, ck + 0.42), ...H.slice().reverse().map(([x, y, z]) => V(x, y, ck + z))];
    const foot = (t) => Math.max(0, 1 - Math.min(t, 1 - t) / 0.13) ** 1.5; // (thicker where it's bolted down)
    add(tube(hoop, (t) => [0.0235 + 0.02 * foot(t), 0.022 + 0.014 * foot(t)], 128, 18), carbonMatte);
    // the fairing over it: a thin aerofoil lip, as the teams fit
    add(tube(hoop.slice(3, -3).map((p) => V(p.x * 1.012, p.y + 0.0165, p.z + 0.002)), (t) => [0.029 * Math.min(1, 0.35 + 6 * Math.min(t, 1 - t)), 0.007], 96, 12), dark);
    const pz = ck + 0.7, pk = tubAt(pz), py = pk.yc + pk.ht;
    add(tube([V(0, 0.925, ck + 0.41), V(0, 0.885, ck + 0.475), V(0, py + 0.09, ck + 0.6), V(0, py - 0.02, pz)], (t) => [0.011 + 0.006 * Math.abs(t - 0.5), 0.028 + 0.012 * t * t], 28, 14), carbonMatte);
    add(new RoundedBoxGeometry(0.05, 0.012, 0.13, 2, 0.005), carbonMatte, 0, py - 0.001, pz - 0.02, 0.1); // (its foot)
  }

  if (modern) {
    // the pitot tube and the camera ahead of the cockpit, two aerials, and the small cameras on the nose
    const z0 = ck + 0.98, k0 = tubAt(z0), y0 = k0.yc + k0.ht;
    add(tube([V(0, y0 - 0.01, z0), V(0, y0 + 0.055, z0 + 0.012), V(0, y0 + 0.066, z0 + 0.04), V(0, y0 + 0.066, z0 + 0.12)], (t) => [0.0035, t < 0.4 ? 0.007 : 0.0035], 20, 8), metal);
    for (const [z1, h] of [[ck + 0.86, 0.07], [ck + 0.8, 0.045]]) { const k1 = tubAt(z1); add(new THREE.CylinderGeometry(0.0022, 0.004, h, 6), black, 0.05, k1.yc + k1.ht + h / 2 - 0.01, z1); }
    for (const sd of [-1, 1]) { const z2 = zf + 0.42, p2 = onTub(sd, tubAt(z2).yc + 0.01, z2, 0.002); add(loft([{ z: z2 + 0.05, x: p2[0] + sd * 0.012, w: 0.022, yc: p2[1], ht: 0.012, hb: 0.012, n: 2.2 }, { z: z2 - 0.02, x: p2[0] + sd * 0.012, w: 0.034, yc: p2[1], ht: 0.02, hb: 0.02, n: 2.4 }, { z: z2 - 0.09, x: p2[0], w: 0.012, yc: p2[1], ht: 0.008, hb: 0.008 }], { R: 20, per: 4 }), black); }
  }

  // ---------- floor, plank, diffuser, rear lights ----------
  const fx = (E.tf + 0.09) / 0.9, fz0 = tailZ + 0.4, fz1 = ck + 1.1;
  const fl = new THREE.Shape(); const F = (x, z) => [x * fx, z];
  if (modern) {
    // its edge: narrow between the rear tyres, out to full width ahead of them, a scalloped leading edge at the front
    const half = [[0.5, fz0], [0.52, fz0 + 0.42], [0.6, fz0 + 0.62], [0.8, fz0 + 0.78], [0.855, fz0 + 1.0], [0.87, fz0 + 1.6], [0.86, ck + 0.1], [0.82, ck + 0.5], [0.72, ck + 0.78], [0.52, ck + 0.92], [0.3, ck + 1.0]];
    const cv = new THREE.SplineCurve(half.map(([x, z]) => new THREE.Vector2(x * fx, z))).getPoints(48);
    fl.moveTo(-cv[0].x, cv[0].y); for (const q of cv) fl.lineTo(q.x, q.y); for (const q of cv.slice().reverse()) fl.lineTo(-q.x, q.y);
  } else {
    const pts = [F(-0.5, fz0), F(0.5, fz0), F(0.86, fz0 + 0.8), F(0.9, fz1 - 0.9), F(0.5, fz1), F(-0.5, fz1), F(-0.9, fz1 - 0.9), F(-0.86, fz0 + 0.8)];
    fl.moveTo(...pts[0]); for (const p of pts.slice(1)) fl.lineTo(...p);
  }
  const flG = new THREE.ExtrudeGeometry(fl, { depth: modern ? 0.014 : 0.025, bevelEnabled: true, bevelSize: 0.008, bevelThickness: 0.006, bevelSegments: 2 }); flG.rotateX(Math.PI / 2);
  { const uv = flG.attributes.uv; for (let i = 0; i < uv.count; i++) uv.setXY(i, uv.getX(i) * 10, uv.getY(i) * 10); flG.userData.uvDone = true; }
  add(flG, carbonMatte, 0, 0.1, 0);
  if (modern) for (const s of [-1, 1]) {
    // the edge of the floor: a rolled lip, a small wing on brackets, the stay that holds it up, and the fences at the front
    add(tube([V(s * 0.835 * fx, 0.108, fz0 + 0.98), V(s * 0.862 * fx, 0.113, fz0 + 1.4), V(s * 0.862 * fx, 0.113, ck - 0.1), V(s * 0.83 * fx, 0.116, ck + 0.42)], () => [0.014, 0.008], 40, 10), carbon);
    if (E.edgeWing || era === 2026) { add(wing([0, 0.5, 1].map((t) => ({ x: s * (0.8 + 0.085 * (s > 0 ? t : 1 - t)) * fx, y: 0.14 + 0.012 * (s > 0 ? t : 1 - t), z: fz0 + 1.62, c: 0.62, a: 0.02, t: 0.02 })), { P: 8 }), carbonMatte); for (let k = 0; k < 4; k++) add(new THREE.BoxGeometry(0.003, 0.04, 0.05), carbon, s * 0.845 * fx, 0.122, fz0 + 1.55 - k * 0.16); }
    add(tube([V(s * 0.8 * fx, 0.1, fz0 + 0.9), V(s * 0.38, 0.33, fz0 + 0.96)], () => [0.004, 0.004], 4, 8), metal);
    for (let k = 0; k < (era === 2022 ? 4 : era === 2026 ? 2 : 0); k++) { const x = 0.34 + k * 0.105, zf0 = ck + 0.98 - k * 0.075; const pl = add(plate([[zf0 - 0.36, 0.055], [zf0, 0.055], [zf0 - 0.01, 0.17 - k * 0.012], [zf0 - 0.1, 0.18 - k * 0.012], [zf0 - 0.36, 0.1]], 0.005), carbon, s * x * fx, 0, 0); pl.rotation.y = s * (0.06 + k * 0.07); }
  }
  add(new THREE.BoxGeometry(0.3, 0.012, fz1 - fz0 - 0.6), new THREE.MeshStandardMaterial({ color: 0x9C7A4E, roughness: 0.9 }), 0, 0.066, (fz0 + fz1) / 2);
  if (E.edgeWing && !modern) for (const s of [-1, 1]) { const ew = new THREE.Mesh(boxUV(new RoundedBoxGeometry(0.03, 0.05, 1.6, 2, 0.012)), carbon); ew.position.set(s * 0.87 * fx, 0.15, ck - 0.7); ew.rotation.z = s * 0.5; g.add(ew); }
  const diffH = era === 2026 ? 0.24 : 0.17;
  // diffuser: rises towards the back, with vertical fences, so it reads as tunnels from behind
  {
    const DW = modern ? 0.5 : 0.49 * fx, zA = tailZ + 0.62, zB = tailZ - 0.04, dy = (t) => 0.1 + diffH * (0.25 * t + 0.75 * t * t), pos = [], idx = [], NZ = 16, NX = 12;
    for (let i = 0; i <= NZ; i++) for (let j = 0; j <= NX; j++) { const t = i / NZ, q = (j / NX) * 2 - 1; pos.push(q * DW, dy(t) - 0.03 * t * Math.abs(q) ** 6, zA + (zB - zA) * t); }
    for (let i = 0; i < NZ; i++) for (let j = 0; j < NX; j++) { const a = i * (NX + 1) + j, b = a + 1, c = a + NX + 1, d = c + 1; idx.push(a, b, c, b, d, c); }
    const dg = new THREE.BufferGeometry(); dg.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); dg.setIndex(idx); dg.computeVertexNormals(); add(dg, carbonMatte);
    add(new RoundedBoxGeometry(DW * 1.94, 0.012, 0.03, 2, 0.004), carbonMatte, 0, dy(1) + 0.004, zB + 0.004); // (the lip along its back edge)
    for (const q of [-1, -0.62, -0.3, 0.3, 0.62, 1]) { const out = Math.abs(q) === 1, pts = []; for (let k = 0; k <= 8; k++) { const t = 0.15 + 0.85 * (k / 8); pts.push([zA + (zB - zA) * t, dy(t) - (out ? 0.03 * t : 0)]); } pts.push([zB + (out ? 0.0 : 0.06), dy(1) - (out ? 0.17 : 0.1)], [zA + (zB - zA) * 0.45, 0.09], [zA + (zB - zA) * 0.15, 0.09]); add(plate(pts, 0.005), carbonMatte, q * DW * 0.995, 0, 0); }
  }
  add(new THREE.CylinderGeometry(0.048, 0.052, 0.22, 24, 1, true), metal, 0, 0.45, w26 ? zr - 0.1 : tailZ + 0.11, Math.PI / 2);
  // rain light: a ring of LEDs on 2022+, a bar before
  const rl = new THREE.MeshStandardMaterial({ color: 0x400000, emissive: 0xFF1010, emissiveIntensity: damage.rain ? 3 : 0.25 });
  if (w26) {} else if (era >= 2022) add(new THREE.TorusGeometry(0.032, 0.008, 8, 24), rl, 0, 0.34, tailZ - 0.01); else add(new RoundedBoxGeometry(0.12, 0.05, 0.02, 2, 0.008), rl, 0, 0.34, tailZ - 0.01);
  // central exhaust above the rain light (turbo era); it can glow with heat and spit a small flame on overrun
  if (era >= 2014) {
    const exM = new THREE.MeshStandardMaterial({ color: 0x6A5A50, metalness: 0.9, roughness: 0.35, side: THREE.DoubleSide, emissive: new THREE.Color(1, 0.32, 0.06), emissiveIntensity: exGlow * 2.5 });
    const ey = w26 ? 0.462 : 0.47, ez = w26 ? zr - 0.375 : tailZ - 0.02;
    if (w26) add(new THREE.CylinderGeometry(0.06, 0.066, 0.24, 32, 1, true), exM, 0, ey, ez + 0.2, Math.PI / 2);
    add(new THREE.CylinderGeometry(0.056, 0.062, 0.2, 32, 1, true), exM, 0, ey, ez + 0.08, Math.PI / 2);
    add(new THREE.TorusGeometry(0.058, 0.007, 10, 32), exM, 0, ey, ez - 0.02);
    add(new THREE.CircleGeometry(0.052, 32), new THREE.MeshBasicMaterial({ color: exGlow > 0.3 ? 0x3A1406 : 0x050505 }), 0, ey, ez + 0.06, 0, Math.PI, 0);
    if (flame > 0) {
      // a soft plume: glowing sprites shrinking and cooling along the jet (blue-white core at the pipe, orange tips)
      const glowTex = (inner, outer) => tex(canvas(128, 128, (cg, w, h) => { const gr = cg.createRadialGradient(64, 64, 0, 64, 64, 64); gr.addColorStop(0, inner); gr.addColorStop(0.35, outer); gr.addColorStop(1, "rgba(0,0,0,0)"); cg.fillStyle = gr; cg.fillRect(0, 0, w, h); }));
      const tHot = glowTex("rgba(235,245,255,1)", "rgba(120,170,255,.55)"), tMid = glowTex("rgba(255,240,190,1)", "rgba(255,150,40,.6)"), tOut = glowTex("rgba(255,170,60,.9)", "rgba(255,70,10,.45)");
      const L = 0.5 * flame;
      for (let k = 0; k < 14; k++) { const t = k / 13, map = t < 0.15 ? tHot : t < 0.5 ? tMid : tOut; const sp = new THREE.Sprite(new THREE.SpriteMaterial({ map, transparent: true, blending: THREE.AdditiveBlending, depthWrite: false, opacity: 0.95 - t * 0.55 })); const sz = 0.09 + Math.sin(Math.min(1, t * 1.6) * Math.PI * 0.5) * 0.16 * flame - t * 0.05; sp.scale.set(sz, sz, 1); sp.position.set((Math.sin(k * 2.1) * 0.012) * t, ey + t * 0.02, ez - 0.03 - t * L); g.add(sp); }
      const pl = new THREE.PointLight(0xFF7A2A, 1.1 * flame, 1.6, 2); pl.position.set(0, ey, ez - 0.25); g.add(pl);
    }
  }

  // a flap that turns: its parts hang in a group lying on the hinge line (its x axis, from a to b). userData.flap is how far it opens,
  // in degrees; the web game and the Unity version turn it between 0 and that.
  const hinge = (a, b, open, name, parts, parent = g) => { const h = new THREE.Group(); h.position.copy(a); h.quaternion.setFromUnitVectors(V(1, 0, 0), b.clone().sub(a).normalize()); g.add(h); g.updateMatrixWorld(true); if (parent !== g) parent.attach(h); for (const q of parts) h.attach(q); h.userData.flap = { open, name, rest: h.quaternion.clone() }; return h; };
  // ---------- front wing ----------
  const mats4 = [carbon, carbon, paint, dark, carbon];
  const fwEndplate = (W, els, s, tall = 0.04, foot = true) => {
    const tipSt = els.map((parts) => { const st = parts[parts.length - 1]; return s > 0 ? st[st.length - 1] : parts[0][0]; });
    const m = tipSt[0], tl = tipSt[tipSt.length - 1], te = (q) => [q.z - q.c * Math.cos(q.a), q.y + q.c * Math.sin(q.a)];
    const [tz, ty] = te(tl);
    const pl = add(plate([[m.z + 0.02, m.y - 0.035], [tz - 0.06, m.y - 0.035], [tz - 0.07, ty - 0.02], [tz - 0.02, ty + tall], [tl.z + 0.02, tl.y + tall], [m.z + 0.04, m.y + 0.03]], 0.01), carbon, s * (W + 0.006), 0, 0);
    pl.rotation.z = -s * 0.06;
    if (foot) add(wing([{ x: s * (W - 0.1), y: m.y - 0.03, z: m.z - 0.05, c: 0.3, a: 0.02, t: 0.05 }, { x: s * (W + 0.02), y: m.y - 0.03, z: m.z - 0.05, c: 0.3, a: 0.02, t: 0.05 }], { P: 8 }), carbon);
  };
  const buildFW = (W, opts, matsList = mats4) => { const els = cascade(W, opts); els.forEach((parts, k) => parts.forEach((st) => st.length > 1 && add(wing(st, { P: 14, camber: 0.06 }), matsList[k] ?? carbon))); return els; };
  // a modern front wing: `chords` from the main plane up, each flap tucked in just behind and above the one before with a
  // slot between; flatter by the nose, steeper outboard, washed out again at the tip where it meets the endplate
  const frontWing = (W, { chords, baseY, rise, sweepBack, angles, out, open = [], from = [], gap = 0.015 }, mats) => {
    const N = 60, els = chords.map(() => []);
    for (let i = 0; i <= N; i++) {
      const x = -W + (2 * W * i) / N, q = Math.abs(x) / W, mid = Math.sin(Math.PI * Math.min(1, Math.max(0, (q - 0.12) / 0.88)) ** 1.25); // (0 by the nose and at the tip, 1 in the working part)
      let y = baseY + rise * q * q - 0.012 * mid, z = fwZ - sweepBack * q ** 1.7;
      for (let k = 0; k < chords.length; k++) {
        const c = chords[k] * (1 - 0.12 * q + (k ? 0.1 * mid : 0)), a = (angles[k] + out[k] * mid) * (1 - (open[k] ?? 0));
        els[k].push({ x, y, z, c, a, t: k ? 0.075 : 0.085 });
        z = z - c * Math.cos(a) + gap * 0.9; y = y + c * Math.sin(a) + gap;
      }
    }
    els.forEach((st, k) => { for (const part of from[k] ? [st.filter((p) => p.x <= -from[k]), st.filter((p) => p.x >= from[k])] : [st]) if (part.length > 1) add(wing(part, { P: 16, camber: 0.075 }), mats[k] ?? carbon); });
    for (const s of [-1, 1]) {
      const st = els.map((e) => (s > 0 ? e[e.length - 1] : e[0])), a = st[0], b = st[st.length - 1], bz = b.z - b.c * Math.cos(b.a), by = b.y + b.c * Math.sin(b.a);
      // the endplate: low at the front, rising with the flaps, its lower edge just off the road, leaning out at the top
      const ep = add(plate([[a.z + 0.045, a.y - 0.038], [a.z + 0.05, a.y + 0.03], [a.z - 0.05, a.y + 0.075], [st[1].z - 0.06, st[1].y + 0.085], [bz + 0.05, by + 0.045], [bz - 0.03, by + 0.03], [bz - 0.045, by - 0.05], [bz - 0.02, a.y - 0.038]], 0.007), carbon, s * (W + 0.004), 0, 0); ep.rotation.z = -s * 0.1;
      add(wing([{ x: s > 0 ? W - 0.05 : -W - 0.045, y: a.y - 0.034, z: a.z - 0.02, c: bz < a.z ? (a.z - bz) * 0.92 : 0.4, a: 0.01, t: 0.03 }, { x: s > 0 ? W + 0.045 : -W + 0.05, y: a.y - 0.034, z: a.z - 0.02, c: (a.z - bz) * 0.92, a: 0.01, t: 0.03 }], { P: 8 }), carbon); // (footplate)
      add(wing([0, 1].map((t) => ({ x: s * (W + (s > 0 ? t : 1 - t) * 0.045 + 0.005), y: a.y + 0.055, z: a.z - 0.16, c: 0.15, a: 0.32, t: 0.05 })), { P: 8 }), carbon); // (dive plane)
      // the brackets between the elements, and the adjuster
      for (const f of [0.3, 0.52, 0.78]) { const i = Math.round(((s * f + 1) / 2) * N), e0 = els[0][i], e1 = els[els.length - 1][i]; add(plate([[e0.z - e0.c * 0.72, e0.y + 0.02], [e0.z - e0.c * 0.9, e0.y + 0.012], [e1.z - 0.02, e1.y + 0.012], [e1.z + 0.02, e1.y + 0.03]], 0.003), carbon, e0.x, 0, 0); }
    }
    return els;
  };
  if (damage.frontWing !== false) {
    if (E.fw === "active26") {
      // 2026: a main plane that runs low under the nose and sweeps up to each side, a middle element the nose stands on, and a deep
      // flap each side of the nose that turns flat on the straights. The ends stand inboard of the tips; outside them a footplate
      // rolls over and out to the full width.
      const W = 0.7, OUT = 0.944, N = 64, sm = (a, b, v) => { const t = Math.min(1, Math.max(0, (v - a) / (b - a))); return t * t * (3 - 2 * t); };
      const at = (x) => { const q = Math.abs(x) / W, lift = sm(0.16, 0.62, q), hump = sm(0.16, 0.6, q) * (1 - 0.3 * sm(0.72, 1, q));
        const y0 = 0.07 + 0.078 * lift - 0.012 * sm(0.7, 1, q), z0 = fwZ - 0.2 * q ** 1.7, c0 = 0.235 - 0.03 * q, a0 = 0.035 + 0.05 * hump, e0 = { x, y: y0, z: z0, c: c0, a: a0, t: 0.085 };
        const c1 = 0.118, a1 = 0.15 + 0.11 * hump, e1 = { x, y: y0 + c0 * Math.sin(a0) + 0.0125, z: z0 - c0 * Math.cos(a0) + 0.014, c: c1, a: a1, t: 0.085 };
        const e2 = { x, y: e1.y + c1 * Math.sin(a1) + 0.0125, z: e1.z - c1 * Math.cos(a1) + 0.014, c: 0.1 + 0.115 * hump, a: 0.34 + 0.2 * hump, t: 0.065 }; return [e0, e1, e2]; };
      const top = (x, k, u) => { const e = at(x)[k]; return V(x, e.y + u * e.c * Math.sin(e.a) + 0.006, e.z - u * e.c * Math.cos(e.a)); };
      add(wing(span(-W, W, N, (x) => at(x)[0]), { P: 18, camber: 0.075 }), carbon); add(wing(span(-W, W, N, (x) => at(x)[1]), { P: 16, camber: 0.06 }), carbon);
      const epDecal = decal("QUILLON", { w: 512, h: 160, font: "700 112px BC", color: "#F2F4F7" });
      for (const s of [-1, 1]) {
        const xa = s > 0 ? 0.152 : 0.012 - W, xb = s > 0 ? W - 0.012 : -0.152, fl = add(wing(span(xa, xb, 36, (x) => at(x)[2]), { P: 16, camber: 0.07 }), paint), ea = at(xa)[2], eb = at(xb)[2];
        hinge(V(xa, ea.y, ea.z), V(xb, eb.y, eb.z), 25, s > 0 ? "FL" : "FR", [fl]);
        // the end: low in front, its edge curving up to a tall back; it toes out and leans a little
        const end = (u, v) => { const q = u, lo = 0.056, hi = 0.1 + 0.222 * (1 - (1 - Math.min(1, q / 0.74)) ** 2.3) + 0.01 * q, y = lo + (hi - lo) * v; return [s * (W - 0.006 + 0.05 * q ** 1.6 + 0.05 * (y - 0.06)), y, fwZ - 0.17 - 0.475 * q - 0.04 * v * (1 - q)]; };
        add(sheet(26, 12, end, 0.009), carbon);
        { // (a sponsor's name on its outside)
          const I = 10, pos = [], uv = [], idx = []; for (let i = 0; i <= I; i++) for (const j of [0, 1]) { const u = 0.46 + 0.47 * (i / I), h = (q) => (end(u, 1)[1] - 0.056) * q, y = 0.16 + 0.07 * j, p = end(u, (y - 0.056) / h(1)); pos.push(p[0] + s * 0.0065, p[1], p[2]); uv.push(s > 0 ? i / I : 1 - i / I, j); if (i < I) { const a = i * 2; s > 0 ? idx.push(a, a + 2, a + 1, a + 1, a + 2, a + 3) : idx.push(a, a + 1, a + 2, a + 1, a + 3, a + 2); } }
          const dg = new THREE.BufferGeometry(); dg.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); dg.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); dg.setIndex(idx); dg.computeVertexNormals(); add(dg, epDecal).castShadow = false;
        }
        // the footplate: flat in front; further back it dips, rolls over and ends in a lip turned down
        add(sheet(26, 22, (u, v) => { const r = 0.25 + 0.75 * sm(0, 0.6, u), y = 0.056 + r * (-0.006 * Math.sin(Math.PI * Math.min(1, v / 0.3)) + 0.082 * sm(0.24, 0.68, v) - 0.052 * Math.max(0, (v - 0.68) / 0.32) ** 1.7) + 0.01 * u, toe = 0.05 * u ** 1.6, edge = OUT - W + 0.01 - toe - 0.02 * (1 - sm(0, 0.35, u)); return [s * (W - 0.01 + toe + edge * v), y, fwZ - 0.185 - 0.07 * v ** 1.6 - (0.455 - 0.05 * v) * u]; }, 0.008), carbon);
        // on it, an upright vane; near the end's top, a small winglet with a pod on its tip
        add(sheet(10, 4, (u, v) => [s * (0.868 + 0.022 * u), 0.118 + 0.006 * u + 0.062 * v, fwZ - 0.5 - 0.1 * u], 0.006), carbon);
        add(wing([0, 1].map((t) => { const k = s > 0 ? t : 1 - t; return { x: s * (W + 0.034 + 0.082 * k), y: 0.268, z: fwZ - 0.47 - 0.012 * k, c: 0.07, a: 0.2, t: 0.08 }; }), { P: 8 }), carbon);
        add(ball(0.011, 0.011, 0.03), dark, s * (W + 0.119), 0.272, fwZ - 0.5);
        // under the wing, a strake; between the elements, small links; on the hinge line, a rounded pod
        { const e = at(s * 0.49)[0]; add(sheet(8, 3, (u, v) => [s * (0.478 + 0.03 * u), e.y + 0.006 - 0.052 * v * (0.35 + 0.65 * sm(0, 0.4, u)), e.z - 0.045 - 0.17 * u], 0.005), carbon); }
        for (const x of [0.24, 0.57]) { const a = top(s * x, 0, 0.8), b = top(s * x, 1, 0.34); add(plate([[a.z, a.y - 0.008], [b.z, b.y - 0.006], [b.z - 0.014, b.y + 0.004], [a.z + 0.01, a.y + 0.006]], 0.002), carbon, s * x, 0, 0); }
        { const x = 0.375, e = at(s * x)[2], f = at(s * x)[0], m = add(loft([{ z: 0.052, w: 0.008, yc: 0, ht: 0.004, hb: 0.004, n: 2 }, { z: 0.04, w: 0.03, yc: 0, ht: 0.019, hb: 0.018, n: 2 }, { z: 0.01, w: 0.042, yc: 0.002, ht: 0.03, hb: 0.024, n: 2.1 }, { z: -0.04, w: 0.03, yc: 0.006, ht: 0.021, hb: 0.016, n: 2 }, { z: -0.085, w: 0.005, yc: 0.01, ht: 0.003, hb: 0.003, n: 2 }], { R: 28, per: 6 }), carbon, s * x, e.y + 0.014, e.z + 0.008); m.rotation.x = 0.22;
          add(plate([[f.z - 0.13, f.y + 0.012], [f.z - 0.19, f.y + 0.014], [e.z - 0.012, e.y + 0.012], [e.z + 0.03, e.y + 0.01]], 0.007), carbon, s * x, 0, 0); } // (with a leg down to the main plane)
        // the nose stands on the middle element on two blades
        const nz = at(0.07)[1], ny = nz.y + 0.01, pg = wing([0, 0.3, 0.65, 1].map((t) => ({ x: ny + (0.205 - ny) * t, y: 0, z: nz.z + 0.005 - 0.025 * t, c: 0.105 + 0.05 * t, a: 0, t: 0.13 })), { P: 12, camber: 0 }); pg.rotateZ(Math.PI / 2); add(pg, carbon, s * 0.068, 0, 0);
        // the actuator's arm out to the flap
        add(tube([V(s * 0.03, at(0)[2].y + 0.022, at(0)[2].z - 0.03), V(s * 0.1, ea.y + 0.02, ea.z - 0.032), V(s * 0.166, at(0.166)[2].y + 0.014, at(0.166)[2].z - 0.03)], () => [0.006, 0.006], 10, 8), dark);
      }
      // the actuator that turns the flaps, in its housing under the nose
      { const e = at(0); add(loft([{ z: e[1].z + 0.01, w: 0.03, yc: e[1].y + 0.018, ht: 0.008, hb: 0.012 }, { z: e[1].z - 0.05, w: 0.078, yc: e[1].y + 0.032, ht: 0.022, hb: 0.024, n: 2.8 }, { z: e[2].z - 0.06, w: 0.086, yc: e[2].y + 0.026, ht: 0.024, hb: 0.026, n: 2.8 }, { z: e[2].z - 0.15, w: 0.05, yc: e[2].y + 0.04, ht: 0.014, hb: 0.014, n: 2.4 }], { R: 32, per: 5 }), dark); }
    } else if (E.fw === "swept22") {
      // four elements running the full width, curling up into a rolled endplate
      frontWing(0.96, { chords: [0.27, 0.145, 0.125, 0.105], baseY: 0.08, rise: 0.05, sweepBack: 0.3, angles: [0.05, 0.19, 0.34, 0.5], out: [0.04, 0.13, 0.2, 0.26], from: [0, 0.1, 0.11, 0.12], gap: 0.014 }, [carbon, carbon, dark, paint]);
    } else if (E.fw === "wide19") {
      // 2019–21: wide, five elements, simple flat endplates
      frontWing(0.99, { chords: [0.24, 0.13, 0.115, 0.1, 0.08], baseY: 0.075, rise: 0.02, sweepBack: 0.12, angles: [0.05, 0.2, 0.36, 0.52, 0.66], out: [0.02, 0.1, 0.14, 0.18, 0.2], from: [0, 0.25, 0.25, 0.25, 0.25], gap: 0.014 }, [carbon, carbon, dark, paint, paint]);
    } else if (E.fw === "wide14" || E.fw === "wide09") {
      // 2009–16: very wide, neutral middle section, flaps only outboard, cascade winglets near the endplates
      const W = E.fw === "wide09" ? 0.9 : 0.825;
      buildFW(W, { z0: fwZ, chords: [0.3, 0.2, 0.15, 0.11], baseY: 0.08, rise: 0.02, sweepBack: 0.03, step: 0.35, stepOut: 0.08, from: [0, 0.25, 0.3, 0.38] }, [carbon, paint, dark, carbon]);
      for (const s of [-1, 1]) {
        add(plate([[fwZ - 0.5, 0.03], [fwZ + 0.03, 0.03], [fwZ + 0.03, 0.1], [fwZ - 0.15, 0.2], [fwZ - 0.5, 0.21]], 0.01), carbon, s * (W + 0.006), 0, 0);
        add(wing(span(s > 0 ? W - 0.25 : -W + 0.05, s > 0 ? W - 0.05 : -W + 0.25, 6, () => ({ y: 0.25, z: fwZ - 0.25, c: 0.12, a: 0.5, t: 0.08 }))), carbon);
      }
    } else {
      // 1998–2008: smaller wing hung under the high nose; raised neutral centre section
      const W = 0.7;
      for (const [y0, z0, c, a, m] of [[0.1, fwZ, 0.3, 0.06, carbon], [0.15, fwZ - 0.26, 0.17, 0.45, paint]]) add(wing(span(-W, W, 40, (x) => { const r = Math.min(1, Math.abs(x) / 0.25); return { y: y0 + 0.07 * (1 - r) ** 2, z: z0, c, a, t: 0.09 }; })), m);
      for (const s of [-1, 1]) add(plate([[fwZ - 0.38, 0.05], [fwZ + 0.02, 0.05], [fwZ + 0.02, 0.13], [fwZ - 0.1, 0.19], [fwZ - 0.38, 0.2]], 0.01), paint, s * (W + 0.006), 0, 0);
    }
    // pylons from the nose down to the wing (high noses)
    if (E.nose === "high98" || E.nose === "high09" || E.nose === "narrow") { const nz = fwZ - 0.25, nk = tubAt(Math.min(nz, tipZ - 0.05)); for (const s of [-1, 1]) add(plate([[nz - 0.15, 0.12], [nz + 0.12, 0.12], [nz + 0.08, nk.yc], [nz - 0.15, nk.yc]], 0.012), carbon, s * 0.07, 0, 0); }
    else if (E.fw !== "active26") for (const s of [-1, 1]) add(new THREE.BoxGeometry(0.014, 0.12, 0.18), carbon, s * 0.06, 0.16, tipZ - 0.15);
  }

  // ---------- rear wing ----------
  // the wing's ends: painted, with the lettering centred on them whatever the era
  const endplate = (pts, x) => { const zs = pts.map((q) => q[0]), zc = (Math.min(...zs) + Math.max(...zs)) / 2; const g0 = sideUV(plate(pts, 0.009), x, E.rw === "tall" ? -0.02 : 0, -2.65 - zc, true); return add(g0, liv, x, 0, 0); };
  const louvres = (W, z0, y0, n) => { for (const s of [-1, 1]) for (let k = 0; k < n; k++) add(new THREE.BoxGeometry(0.004, 0.008, 0.16), black, s * (W + 0.01), y0 + k * 0.035, z0); };
  const centrePillar = (yTop) => add(plate([[tailZ + 0.1, 0.4], [tailZ - 0.04, 0.44], [rwZ - 0.12, yTop], [rwZ + 0.02, yTop]], 0.03), carbon);
  const swanNeck = (x, yTop, zTop) => add(sweep([V(x, 0.45, tailZ + 0.12), V(x, 0.62, tailZ - 0.05), V(x, yTop + 0.05, zTop - 0.32), V(x, yTop + 0.05, zTop - 0.12), V(x, yTop + 0.01, zTop - 0.08)], 0.012, 0.03, 32, 10), carbon);
  const pod = (y, z) => add(loft([{ z: z + 0.04, w: 0.01, yc: y, ht: 0.005, hb: 0.005 }, { z: z - 0.04, w: 0.05, yc: y, ht: 0.035, hb: 0.03, n: 2.4 }, { z: z - 0.24, w: 0.05, yc: y, ht: 0.035, hb: 0.03, n: 2.4 }, { z: z - 0.3, w: 0.012, yc: y, ht: 0.006, hb: 0.006 }], { R: 24, per: 4 }), dark);
  let rwDecalX = 0.54, rwDecalY = 0.84;
  if (E.rw === "active26") {
    // 2026, laid out from the rules' own drawings (distances behind the rear axle): a three-element wing 1.1 m wide, low in the
    // middle and rising to its tips; ends that run all the way down, turning inwards below the wing towards the diffuser; two
    // thin pillars leaning back either side of the exhaust; and a bar joining the feet of the ends to the crash structure.
    // (Heights in the rules are measured from the car's reference plane, which rides about 7 cm above the road: UP.)
    const UP = 0.07, X = (r) => zr - r, W = 0.552, DF = { low: { c: 0.84, a: 0.45 }, med: { c: 1, a: 1 }, high: { c: 1.06, a: 1.12 } }[downforce] || { c: 1, a: 1 };
    const rise = (x) => { const q = Math.min(1, Math.max(0, (Math.abs(x) - 0.06) / 0.44)); return 0.036 * q * q * (3 - 2 * q); };
    let r = 0.245, y = 0.712 + UP; const el = []; for (const [c0, a0, aO, t] of [[0.215, 0.06, 0.06, 0.1], [0.14, 0.32, 0.05, 0.085], [0.105, 0.6, 0.08, 0.085]]) { const c = c0 * (el.length ? DF.c : 1), a = el.length ? a0 * (0.35 + 0.65 * DF.a) : a0; el.push({ y, r, c, a, t, to: aO }); r += c * Math.cos(a) - 0.016; y += c * Math.sin(a) + 0.017; }
    const rwEls = el.map((e, k) => add(wing(span(-W, W, 36, (x) => ({ y: e.y + rise(x), z: X(e.r), c: k === 2 && Math.abs(x) < 0.05 ? e.c * (0.8 + 0.2 * (Math.abs(x) / 0.05)) : e.c, a: e.a, t: e.t })), { P: 18, camber: k ? 0.055 : 0.085 }), k === 2 ? paint : k ? dark : carbon));
    // (on the straights the middle flap turns flat about its front edge and takes the top one with it, which turns on top of that)
    let rwHinge; { const q = (k) => [V(-W, el[k].y + rise(W), X(el[k].r)), V(W, el[k].y + rise(W), X(el[k].r))], DEG = 180 / Math.PI, t1 = (el[1].a - el[1].to) * DEG, h1 = hinge(...q(1), t1, "R1", [rwEls[1]]); rwHinge = h1; hinge(...q(2), (el[2].a - el[2].to) * DEG - t1, "R2", [rwEls[2]], h1); }
    // the ends
    const out = rounded([[0.305, 0.885], [0.75, 0.885], [0.75, 0.69], [0.655, 0.36], [0.62, 0.262], [0.405, 0.262], [0.222, 0.69], [0.24, 0.81]].map(([a, h]) => [a, h > 0.5 ? h + UP : h + UP * 0.5]), 0.045), across = (yy0) => { const yy = yy0 - UP; const q = Math.min(1, Math.max(0, (yy - 0.36) / 0.34)); return 0.366 + 0.196 * q * q * (3 - 2 * q) + 0.004 * Math.max(0, (yy - 0.82) / 0.06); };
    const row = (yy) => { let a = 9, b = -9; for (let i = 0; i < out.length; i++) { const p = out[i], q = out[(i + 1) % out.length]; if ((p[1] - yy) * (q[1] - yy) <= 0 && Math.abs(p[1] - q[1]) > 1e-9) { const u = p[0] + (q[0] - p[0]) * (yy - p[1]) / (q[1] - p[1]); a = Math.min(a, u); b = Math.max(b, u); } } return [a, b]; };
    const NY = 56, NZ = 14, T = 0.0045;
    for (const s of [-1, 1]) {
      const pos = [], idx = []; for (const o of [1, -1]) for (let j = 0; j <= NY; j++) { const yy = 0.2622 + UP * 0.5 + (0.8848 - 0.2622 + UP * 0.5) * (0.5 - 0.5 * Math.cos(Math.PI * j / NY)), [a, b] = row(yy); for (let i = 0; i <= NZ; i++) pos.push(s * (across(yy) + o * T), yy, X(a + (b - a) * i / NZ)); }
      const M = (NY + 1) * (NZ + 1), at = (o, j, i) => o * M + j * (NZ + 1) + i, quad = (a, b, c, d) => (s > 0 ? idx.push(a, b, c, b, d, c) : idx.push(a, c, b, b, c, d));
      for (let j = 0; j < NY; j++) { for (let i = 0; i < NZ; i++) { quad(at(0, j, i), at(0, j, i + 1), at(0, j + 1, i), at(0, j + 1, i + 1)); quad(at(1, j, i + 1), at(1, j, i), at(1, j + 1, i + 1), at(1, j + 1, i)); } quad(at(1, j, 0), at(0, j, 0), at(1, j + 1, 0), at(0, j + 1, 0)); quad(at(0, j, NZ), at(1, j, NZ), at(0, j + 1, NZ), at(1, j + 1, NZ)); }
      for (let i = 0; i < NZ; i++) { quad(at(1, 0, i), at(1, 0, i + 1), at(0, 0, i), at(0, 0, i + 1)); quad(at(0, NY, i), at(0, NY, i + 1), at(1, NY, i), at(1, NY, i + 1)); }
      const eg = new THREE.BufferGeometry(); eg.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); eg.setIndex(idx); eg.computeVertexNormals();
      add(sideUV(eg, 0, 0.1, -2.65 - X(0.5), true), liv);
      add(new RoundedBoxGeometry(0.011, 0.15, 0.012, 2, 0.004), rl, s * 0.562, 0.79 + UP, X(0.752));
      // the pillars
      const lo = 0.3, hi = 0.707 + UP, pg = wing([0, 0.15, 0.4, 0.7, 0.9, 1].map((t) => ({ x: lo + (hi - lo) * t, y: 0, z: X(0.1 + 0.15 * t ** 1.3), c: 0.165 - 0.035 * Math.sin(Math.PI * Math.min(1, t * 1.05)) - 0.012 * t, a: 0, t: 0.105 })), { P: 14, camber: 0 }); pg.rotateZ(Math.PI / 2); add(pg, carbon, s * 0.076, 0, 0);
      // small links between the main plane and the flaps
      for (const x of [0.2, 0.4]) add(plate(rounded([[X(0.395), el[0].y + rise(x) + 0.006], [X(0.5), el[1].y + rise(x) + 0.022], [X(0.49), el[1].y + rise(x) - 0.006], [X(0.41), el[0].y + rise(x) - 0.006]], 0.008), 0.003), carbon, s * x, 0, 0);
    }
    add(wing(span(-0.37, 0.37, 16, () => ({ y: 0.33 + UP * 0.5, z: X(0.405), c: 0.092, a: 0.05, t: 0.13 })), { P: 12, camber: 0.03 }), carbon);
    // the crash structure, with the rain light on its end
    add(loft([{ z: X(0.71), w: 0.105, yc: 0.292, ht: 0.05, hb: 0.05, n: 4 }, { z: X(0.5), w: 0.13, yc: 0.29, ht: 0.06, hb: 0.065, n: 4 }, { z: X(0.25), w: 0.18, yc: 0.29, ht: 0.075, hb: 0.085, n: 3.6 }, { z: X(0), w: 0.25, yc: 0.3, ht: 0.1, hb: 0.12, n: 3.2 }], { R: 44, per: 6 }), carbon);
    add(new RoundedBoxGeometry(0.066, 0.062, 0.014, 2, 0.006), rl, 0, 0.292, X(0.712));
    // the flaps' actuator: a low fin in the middle of the main plane, and on the flaps the plate it pulls, which turns with them
    const finP = (pts, w) => add(plate(rounded(pts.map(([a, h]) => [X(a), h + UP]), 0.012), w), carbon);
    finP([[0.285, 0.734], [0.36, 0.762], [0.455, 0.778], [0.492, 0.772], [0.488, 0.752], [0.43, 0.725]], 0.02); g.updateMatrixWorld(true); rwHinge.attach(finP([[0.458, 0.772], [0.52, 0.826], [0.57, 0.858], [0.576, 0.832], [0.5, 0.768], [0.47, 0.752]], 0.012));
    rwDecalX = 0.565; rwDecalY = 0.8 + UP;
  } else if (E.rw === "spoon") {
    const W = 0.52;
    add(wing(rollWing(W, { y0: 0.89, z: rwZ, c: 0.38, a: drs ? 0.03 : 0.13, R: 0.1, drop: 0.3 }), { P: 14, camber: 0.07 }), carbon);
    const fY = 0.89 + (drs ? 0.085 : 0.05);
    add(wing(span(-(W - 0.02), W - 0.02, 30, (x) => ({ y: fY - (Math.abs(x) > W - 0.12 ? ((Math.abs(x) - (W - 0.12)) / 0.1) ** 2 * 0.03 : 0), z: rwZ - 0.3, c: 0.22, a: drs ? 0.06 : 0.62, t: 0.09 })), { P: 12, camber: 0.05 }), paint);
    swanNeck(0, 0.94, rwZ); pod(fY + 0.06, rwZ - 0.2);
    for (const s of [-1, 1]) add(new THREE.BoxGeometry(0.012, 0.18, 0.02), rl, s * (W + 0.02), 0.62, rwZ - 0.36);
    rwDecalX = 0.548; rwDecalY = 0.66;
  } else if (E.rw === "low") {
    const W = 0.475;
    add(wing(span(-W, W, 24, () => ({ y: 0.8, z: rwZ, c: 0.42, a: 0.1, t: 0.1 }))), carbon);
    add(wing(span(-W, W, 24, () => ({ y: 0.92, z: rwZ - 0.32, c: 0.24, a: drs ? 0.05 : 0.6, t: 0.09 }))), paint);
    for (const s of [-1, 1]) endplate([[rwZ + 0.1, 0.45], [rwZ - 0.58, 0.42], [rwZ - 0.62, 1.04], [rwZ - 0.12, 1.04], [rwZ + 0.12, 0.72]], s * (W + 0.008));
    louvres(W + 0.008, rwZ - 0.32, 0.55, 5); centrePillar(0.8); pod(0.98, rwZ - 0.22); rwDecalX = W + 0.016;
  } else if (E.rw === "tall") {
    const W = 0.375;
    add(wing(span(-W, W, 20, () => ({ y: 0.88, z: rwZ, c: 0.38, a: 0.14, t: 0.1 }))), carbon);
    add(wing(span(-W, W, 20, () => ({ y: 1.0, z: rwZ - 0.3, c: 0.24, a: drs ? 0.05 : 0.62, t: 0.09 }))), paint);
    for (const s of [-1, 1]) endplate([[rwZ + 0.06, 0.3], [rwZ - 0.55, 0.3], [rwZ - 0.55, 1.12], [rwZ + 0.06, 1.12]], s * (W + 0.008));
    louvres(W + 0.008, rwZ - 0.22, 0.45, 8); centrePillar(0.88); pod(1.06, rwZ - 0.22); rwDecalX = W + 0.016;
  } else {
    // 1998–2008: an upper multi-element wing and a lower wing, between big endplates
    const W = 0.5;
    for (const [y, z, c, a, m] of [[0.8, rwZ, 0.3, 0.12, carbon], [0.87, rwZ - 0.24, 0.18, 0.5, paint], [0.95, rwZ - 0.37, 0.12, 0.85, paint], [0.5, rwZ + 0.05, 0.22, 0.2, carbon]]) add(wing(span(-W, W, 20, () => ({ y, z, c, a, t: 0.1 }))), m);
    for (const s of [-1, 1]) endplate([[rwZ + 0.08, 0.42], [rwZ - 0.46, 0.42], [rwZ - 0.46, 0.98], [rwZ - 0.3, 1.0], [rwZ + 0.06, 0.92]], s * (W + 0.008));
    centrePillar(0.5); rwDecalX = W + 0.016;
  }
  if (E.beam) { add(wing(span(-0.45, 0.45, 16, () => ({ y: 0.53, z: rwZ - 0.08, c: 0.15, a: 0.2, t: 0.1 }))), carbon); add(wing(span(-0.45, 0.45, 16, () => ({ y: 0.61, z: rwZ - 0.24, c: 0.12, a: 0.5, t: 0.1 }))), carbon); }
  if (E.monkey) add(wing(span(-0.2, 0.2, 8, () => ({ y: 0.5, z: rwZ + 0.25, c: 0.12, a: 0.4, t: 0.1 }))), carbon);

  // ---------- wheels and suspension (inboard ends sit on the tub / gearbox) ----------
  // (named so the Unity version can give them its own detail: rl_tyre, rl_rim, rl_disc)
  const rubber = new THREE.MeshStandardMaterial({ name: "rl_tyre", map: tyreMap(compound, compoundName, E.grooves), roughness: 0.78 });
  g.userData.rubber = rubber; g.userData.grooves = E.grooves;
  const rimM = new THREE.MeshStandardMaterial({ name: "rl_rim", color: rimColor ?? E.rimCol, metalness: 0.85, roughness: 0.36, side: THREE.DoubleSide });
  const coverM = new THREE.MeshPhysicalMaterial({ color: 0x18191C, roughness: 0.42, metalness: 0.2, clearcoat: 0.4, side: THREE.DoubleSide });
  const nutM = new THREE.MeshStandardMaterial({ color: 0xB3161C, metalness: 0.75, roughness: 0.38 }), edgeM = new THREE.MeshStandardMaterial({ color: 0xA9ADB3, metalness: 1, roughness: 0.28 });
  const R = E.r, RIM = E.rim;
  // the rim's face: a forged wheel, thin twin spokes from a small hub to the edge, dished inwards. One shape, bevelled.
  const rimGeo = (() => {
    if (E.covers) {
      // 2022–25: a smooth cover over the whole rim, with a raised ring and a row of small vents
      const L = [[0.0, -0.004], [0.3, -0.004], [0.34, 0.002], [0.6, 0.004], [0.86, 0], [0.9, -0.006], [0.975, -0.006]].map(([q, y]) => new THREE.Vector2(q * RIM, y)), c = new THREE.LatheGeometry(L, 56); c.rotateX(Math.PI / 2);
      return join([c, ...Array.from({ length: 12 }, (_, k) => { const b = new RoundedBoxGeometry(0.006, RIM * 0.2, 0.004, 1, 0.0015); b.translate(0, RIM * 0.72, 0.004); b.rotateZ((k / 12) * Math.PI * 2); return b; })]);
    }
    const N = era >= 2026 ? 9 : era >= 2014 ? 7 : 6, parts = [], dish = (q) => -0.052 * (1 - q * q);
    for (let k = 0; k < N; k++) for (const d of [-1, 1]) {
      const a = (k / N) * Math.PI * 2, P1 = [0.16, 0.4, 0.68, 0.96].map((q) => { const aa = a + d * ((0.05 + 0.125 * q ** 1.6) * (9 / N)); return V(Math.cos(aa) * RIM * q, Math.sin(aa) * RIM * q, dish(q)); });
      const sp = tube(P1, (t) => [0.0062 - 0.0014 * Math.sin(t * Math.PI), 0.0082 - 0.002 * t], 8, 8); parts.push(sp);
    }
    const hub = new THREE.CylinderGeometry(RIM * 0.24, RIM * 0.28, 0.018, 28); hub.rotateX(Math.PI / 2); hub.translate(0, 0, dish(0.1) + 0.002); parts.push(hub);
    const lipG = new THREE.LatheGeometry([[0.9, -0.05], [0.925, -0.012], [0.95, 0.002], [0.985, 0.006]].map(([q, y]) => new THREE.Vector2(q * RIM, y)), 56); lipG.rotateX(Math.PI / 2); parts.push(lipG);
    return join(parts);
  })();
  const prof = (w) => { const sd = R - RIM; return [[RIM + 0.002, -w / 2 + 0.012], [RIM + sd * 0.15, -w / 2 - 0.002], [RIM + sd * 0.45, -w / 2 - 0.009], [RIM + sd * 0.72, -w / 2 - 0.005], [R - 0.012, -w / 2 + 0.012], [R - 0.004, -w / 2 + 0.035], [R - 0.001, -w / 2 + 0.07], [R, 0], [R - 0.001, w / 2 - 0.07], [R - 0.004, w / 2 - 0.035], [R - 0.012, w / 2 - 0.012], [RIM + sd * 0.72, w / 2 + 0.005], [RIM + sd * 0.45, w / 2 + 0.009], [RIM + sd * 0.15, w / 2 + 0.002], [RIM + 0.002, w / 2 - 0.012]].map(([r, y]) => new THREE.Vector2(r, y)); };
  for (const [x, z, w, front] of [[-E.tf, zf, E.wf, true], [E.tf, zf, E.wf, true], [-E.tr, zr, E.wr, false], [E.tr, zr, E.wr, false]]) {
    const s = Math.sign(x), wg = new THREE.Group(); wg.position.set(x, R, z);
    if (front && damage.tilt && s === damage.tiltSide) { wg.rotation.z = damage.tilt; wg.rotation.y = damage.tilt * 1.6; wg.position.x += s * 0.08; }
    const tg = new THREE.LatheGeometry(prof(w), 80); { const uv = tg.attributes.uv, V0 = [0, 0.05, 0.14, 0.215, 0.27, 0.3, 0.335, 0.5, 0.665, 0.7, 0.73, 0.785, 0.86, 0.95, 1]; for (let i = 0; i < uv.count; i++) uv.setY(i, V0[i % V0.length]); } tg.rotateZ(Math.PI / 2);
    const tm = new THREE.Mesh(tg, rubber); tm.castShadow = tm.receiveShadow = true; wg.add(tm);
    const lip = new THREE.Mesh(new THREE.CylinderGeometry(RIM + 0.003, RIM + 0.003, w * 0.9, 48, 1, true), rimM); lip.rotation.z = Math.PI / 2; wg.add(lip);
    { const face = new THREE.Mesh(rimGeo, E.covers ? coverM : rimM); face.rotation.y = (s * Math.PI) / 2; face.position.x = s * (w / 2 - 0.026); face.castShadow = true; wg.add(face); }
    // the machined edge of the rim, and the barrel behind the spokes
    { const ed = new THREE.Mesh(new THREE.TorusGeometry(RIM - 0.001, 0.0045, 8, 64), edgeM); ed.rotation.y = Math.PI / 2; ed.position.x = s * (w / 2 - 0.006); wg.add(ed);
      const bk = new THREE.Mesh(new THREE.CylinderGeometry(RIM * 0.93, RIM * 0.93, 0.004, 40), black); bk.rotation.z = Math.PI / 2; bk.position.x = s * (w / 2 - 0.13); wg.add(bk); }
    const nut = new THREE.Mesh(new THREE.CylinderGeometry(0.03, 0.036, 0.034, 12), nutM); nut.rotation.z = -s * Math.PI / 2; nut.position.x = s * (w / 2 - (E.covers ? 0.026 : 0.052)); wg.add(nut);
    { const c1 = new THREE.Mesh(new THREE.CylinderGeometry(0.014, 0.014, 0.05, 16), edgeM); c1.rotation.z = Math.PI / 2; c1.position.x = s * (w / 2 - (E.covers ? 0.026 : 0.052)); wg.add(c1); }
    const duct = new THREE.Mesh(boxUV(new THREE.CylinderGeometry(RIM * (era >= 2022 ? 0.95 : 0.85), RIM * (era >= 2022 ? 0.95 : 0.9), era >= 2022 ? 0.16 : 0.12, 40)), carbonMatte); duct.rotation.z = Math.PI / 2; duct.position.x = -s * (w / 2 + 0.03); wg.add(duct);
    // brake disc and caliper inside the rim; glows orange when hot
    { const hot = front ? glow : glow * 0.7, discM = new THREE.MeshStandardMaterial({ name: "rl_disc", color: 0x3A3632, roughness: 0.6, metalness: 0.4, emissive: new THREE.Color(1, 0.33, 0.06), emissiveIntensity: hot * 5, toneMapped: hot < 0.05 });
      const disc = new THREE.Mesh(new THREE.CylinderGeometry(RIM * 0.82, RIM * 0.82, 0.032, 40), discM); disc.rotation.z = Math.PI / 2; disc.position.x = s * (w / 2 - 0.09); wg.add(disc);
      for (let k = 0; k < 24; k++) { const a = (k / 24) * Math.PI * 2, d = new THREE.Mesh(new THREE.BoxGeometry(0.034, 0.006, 0.006), new THREE.MeshStandardMaterial({ color: 0x111111 })); d.position.set(s * (w / 2 - 0.09), Math.cos(a) * RIM * 0.6, Math.sin(a) * RIM * 0.6); wg.add(d); }
      const cal = new THREE.Mesh(new RoundedBoxGeometry(0.05, 0.13, 0.08, 2, 0.015), new THREE.MeshStandardMaterial({ color: 0x1A1B1F, roughness: 0.4, metalness: 0.5 })); cal.position.set(s * (w / 2 - 0.09), RIM * 0.62, -RIM * 0.25); wg.add(cal);
      if (hot > 0.05) { const pl = new THREE.PointLight(0xFF6A1A, hot * 1.6, 1.6, 2); pl.position.set(s * (w / 2 - 0.05), 0, 0); wg.add(pl); } }
    if (front && E.deflectors) { const def = new THREE.Mesh(boxUV(new THREE.CylinderGeometry(R + 0.022, R + 0.026, 0.13, 24, 1, true, Math.PI * 0.24, Math.PI * 0.32)), carbon); def.rotation.z = Math.PI / 2; def.position.x = -s * w * 0.32; def.castShadow = true; wg.add(def); }
    g.add(wg); (g.userData.wheels ??= []).push({ group: wg, front, side: s });
    if (front && damage.tilt && s === damage.tiltSide) continue;
    const ux = x - s * (w / 2 + 0.06);
    if (front) {
      // front: pickups on the sides of the chassis, upper pair high, lower pair low
      const up = (dz) => onTub(s, tubAt(z + dz).yc + tubAt(z + dz).ht * 0.3, z + dz), lo = (dz) => onTub(s, tubAt(z + dz).yc - tubAt(z + dz).hb * 0.6, z + dz);
      arm(up(0.25), [ux, R + 0.17, z], 0.06, 0.02); arm(up(-0.28), [ux, R + 0.17, z], 0.06, 0.02);
      arm(lo(0.32), [ux, R - 0.15, z], 0.06, 0.02); arm(lo(-0.3), [ux, R - 0.15, z], 0.06, 0.02);
      arm(onTub(s, tubAt(z + 0.1).yc, z + 0.1), [ux, R + 0.02, z + 0.12], 0.045, 0.018); // track rod
      arm([ux + s * 0.02, R - 0.12, z - 0.02], up(-0.12), 0.04, 0.028); // push rod
    } else {
      // rear: pickups on the gearbox casing
      const gz = z, gk = tubAt(gz), gx = (y) => [s * Math.max(0.06, halfWidthAt(gk, y) - 0.01), y];
      arm([...gx(gk.yc + gk.ht * 0.3), gz + 0.22], [ux, R + 0.16, z], 0.06, 0.02); arm([...gx(gk.yc + gk.ht * 0.3), gz - 0.2], [ux, R + 0.16, z], 0.06, 0.02);
      arm([...gx(gk.yc - gk.hb * 0.5), gz + 0.26], [ux, R - 0.15, z], 0.06, 0.02); arm([...gx(gk.yc - gk.hb * 0.5), gz - 0.22], [ux, R - 0.15, z], 0.06, 0.02);
      arm([...gx(gk.yc), gz - 0.15], [ux, R, z - 0.14], 0.045, 0.018);
      arm([ux + s * 0.02, R + 0.14, z + 0.02], [...gx(gk.yc - gk.hb * 0.4), gz + 0.15], 0.04, 0.028); // pull rod
      // driveshaft
      const ds = new THREE.Mesh(new THREE.CylinderGeometry(0.022, 0.022, Math.abs(ux) - 0.08, 10), metal); ds.rotation.z = Math.PI / 2; ds.position.set((ux + s * 0.08) / 2, R, z); g.add(ds);
    }
  }
  if (modern) g.traverse((m) => { const u = m.userData; if (u.extTub || u.lid || (u.inner && u.inner !== "pad")) u.extTub = u.lid = u.inner = undefined; }); // (stays in view from the cockpit)
  if (aero === "straight") g.traverse((o) => o.userData.flap && setFlap(o, 1));
  return g;
}

export function setTyreLook(car, color, label) { const m = car.userData.rubber; if (!m) return; m.map = tyreMap(color, label, car.userData.grooves); m.needsUpdate = true; }

// ---------- the steering wheel's screen ----------
// d: { rpm, shiftRpm, gear, kmh, lapTime, delta, lap, ers (0..1), deploy, harvest, clip, overtake, limiter,
//      onPit, tyres: [{ wear, temp }] × 4 (FL FR RL RR) or null, compound, brakeBias, message }
const SCR = { x0: -64, x1: 64, y0: 2, y1: 77, w: 768, h: 450 };
// a mirror's glass: the housing's own rounded outline, a little smaller
function mirrorGlass(w, h) {
  const pos = [0, 0, 0], uv = [0.5, 0.5], idx = [], N = 48; for (let k = 0; k < N; k++) { const a = (k / N) * Math.PI * 2, c = Math.cos(a), s = Math.sin(a), x = Math.sign(c) * Math.abs(c) ** 0.5 / 2, y = Math.sign(s) * Math.abs(s) ** 0.5 / 2; pos.push(x * w, y * h, 0); uv.push(x + 0.5, y + 0.5); idx.push(0, k + 1, ((k + 1) % N) + 1); }
  const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); g.setIndex(idx); g.computeVertexNormals(); return g;
}
// a polygon with its corners rounded off
function rounded(pts, r) {
  const out = []; pts.forEach((p, i) => { const a = pts[(i + pts.length - 1) % pts.length], b = pts[(i + 1) % pts.length], to = (q) => { const d = Math.hypot(q[0] - p[0], q[1] - p[1]), k = Math.min(r, d * 0.45) / d; return [p[0] + (q[0] - p[0]) * k, p[1] + (q[1] - p[1]) * k]; }, A = to(a), B = to(b); for (let k = 0; k <= 5; k++) { const t = k / 5, u = 1 - t; out.push([u * u * A[0] + 2 * u * t * p[0] + t * t * B[0], u * u * A[1] + 2 * u * t * p[1] + t * t * B[1]]); } }); return out;
}

export const TEAMS = [
  { team: "RACELIMIT", body: "#FFA51F", accent: "#16171B", stripe: "#F4F4F4", style: "split", number: "27", helmet: ["#FFA51F", "#16171B"] },
  { team: "VELOCE", body: "#C8102E", accent: "#F2F2F2", stripe: "#111111", style: "stripe", number: "16", helmet: ["#C8102E", "#F2F2F2"] },
  { team: "KESTREL", body: "#0F4D3A", accent: "#9BE33A", stripe: "#F2F2F2", style: "fade", number: "14", helmet: ["#0F4D3A", "#9BE33A"] },
  { team: "NOVA", body: "#16B8A6", accent: "#0E0F12", stripe: "#F2F2F2", style: "chevron", number: "63", helmet: ["#16B8A6", "#0E0F12"] },
  { team: "AXIOM", body: "#16245C", accent: "#F2C230", stripe: "#E8002D", style: "dual", number: "1", helmet: ["#16245C", "#F2C230"] },
  { team: "HALCYON", body: "#F2F3F5", accent: "#121316", stripe: "#E8002D", style: "stripe", number: "31", helmet: ["#F2F3F5", "#121316"] },
  { team: "VORTEX", body: "#FF7A1A", accent: "#1C3F8C", stripe: "#7FD3FF", style: "split", number: "81", helmet: ["#FF7A1A", "#1C3F8C"] },
  { team: "ORBITA", body: "#5B2A86", accent: "#C9CED6", stripe: "#FF4FA3", style: "chevron", number: "22", helmet: ["#5B2A86", "#C9CED6"] },
  { team: "MERIDIAN", body: "#8C939E", accent: "#0B8F86", stripe: "#0E0F12", style: "split", number: "44", helmet: ["#8C939E", "#0B8F86"] },
  { team: "BRAVO", body: "#101114", accent: "#C9A23A", stripe: "#C9A23A", style: "dual", number: "10", helmet: ["#101114", "#C9A23A"] },
];
