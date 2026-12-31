// What makes each circuit's pit building its own: how many floors stand over the garages, the shape of the roof, the
// balconies, the colours and what race control looks like, after the real ones. The garages under it are the same
// everywhere (pits.js). Also the teams' buildings in the paddock. No real names or logos.
//   floors  floors above the first one       roof  flat, terrace, canopy, solar, wave, blade, sails, tents, fold, slab, screen
//   clad    the walls' colour                 trim  the roof's and the slabs' colour
//   front   bays (glass between pillars), ribbon (unbroken glass between deep bands), fins (upright blades), panels (half of it solid), arches
//   edge    "round": the balconies' edges     tower box, round, slim, none: race control at the end of the row
//   people  spectators up on the roof
import * as THREE from "three";
export const PIT_STYLE = {
  shanghai: { floors: 1, front: "bays", roof: "terrace", clad: 0x9FA3A4, trim: 0x55595C, edge: "round", tower: "none", people: true },
  silverstone: { floors: 1, front: "ribbon", roof: "blade", clad: 0xD9DDE0, trim: 0xF1F3F4, tower: "none" },
  "spa-francorchamps": { floors: 1, front: "panels", roof: "canopy", clad: 0x75675A, trim: 0x3B3D40, tower: "box", people: true },
  catalunya: { floors: 0, front: "ribbon", roof: "solar", clad: 0xEDEDEA, trim: 0xF4F4F2, tower: "slim" },
  melbourne: { floors: 0, front: "bays", roof: "flat", clad: 0xC7CBCD, trim: 0xE7E9EA, tower: "box" },
  suzuka: { floors: 1, front: "panels", roof: "canopy", clad: 0xE9ECEE, trim: 0xF6F7F8, tower: "box" },
  sakhir: { floors: 1, front: "fins", roof: "tents", clad: 0xE2D3B6, trim: 0xF5F1E6, tower: "none" },
  jeddah: { floors: 2, front: "ribbon", roof: "slab", clad: 0xD7DADD, trim: 0xF4F5F6, tower: "slim" },
  miami: { floors: 2, front: "ribbon", roof: "canopy", clad: 0xF0F1F1, trim: 0xF8F9F9, tower: "none", people: true },
  montreal: { floors: 1, front: "fins", roof: "fold", clad: 0xA98A63, trim: 0xB99466, tower: "none", people: true },
  "monte-carlo": { floors: 1, front: "arches", roof: "flat", clad: 0xE4E3DF, trim: 0xC43A34, tower: "none" },
  spielberg: { floors: 1, front: "panels", roof: "slab", clad: 0x4B5056, trim: 0x8D949B, tower: "box" },
  hungaroring: { floors: 2, front: "ribbon", roof: "slab", clad: 0xEDEEEE, trim: 0xF8F8F8, tower: "none" },
  zandvoort: { floors: 1, front: "panels", roof: "canopy", clad: 0x3A3E43, trim: 0xE9EAEB, tower: "none", people: true },
  monza: { floors: 1, front: "bays", roof: "flat", clad: 0xDEDBD2, trim: 0xE8E6DF, tower: "slim", people: true },
  madring: { floors: 2, front: "fins", roof: "fold", clad: 0xE9E7E2, trim: 0xF4F3F0, tower: "none" },
  baku: { floors: 1, front: "arches", roof: "flat", clad: 0xD9D4C6, trim: 0xF0EEE8, tower: "none" },
  "kuala-lumpur": { floors: 1, front: "bays", roof: "sails", clad: 0xDCD9D0, trim: 0xF3F1EA, tower: "round" },
  singapore: { floors: 1, front: "ribbon", roof: "wave", clad: 0xB9BEC3, trim: 0xE3E6E9, tower: "none" },
  austin: { floors: 1, front: "fins", roof: "canopy", clad: 0xE6E4DF, trim: 0xF2F1EE, tower: "round", people: true },
  "mexico-city": { floors: 1, front: "ribbon", roof: "fold", clad: 0xF0F0EE, trim: 0xFAFAF9, tower: "box" },
  interlagos: { floors: 1, front: "panels", roof: "slab", clad: 0xE3E2DC, trim: 0xF1F0EC, tower: "box" },
  "las-vegas": { floors: 1, front: "ribbon", roof: "screen", clad: 0x24272C, trim: 0x3A3E45, tower: "none", people: true },
  lusail: { floors: 2, front: "fins", roof: "slab", clad: 0x33373D, trim: 0xF3F4F5, tower: "none" },
  "yas-marina-circuit": { floors: 1, front: "ribbon", roof: "sails", clad: 0xE4E6E7, trim: 0xF7F8F8, tower: "round" },
};
const PI = Math.PI;
// a thick curved sheet: at(u, v) gives the top's points, u along (0..1), v from the back to the front
function sheet(nu, nv, at, thick) {
  const pos = [], uv = [], P = [], Q = []; for (let i = 0; i <= nu; i++) for (let j = 0; j <= nv; j++) { const p = at(i / nu, j / nv); P.push(p); Q.push([p[0], p[1] - thick, p[2]]); }
  const k = (i, j) => i * (nv + 1) + j, quad = (a, b, c, d) => { for (const q of [a, b, c, a, c, d]) { pos.push(...q); uv.push(q[0] / 8, q[2] / 8); } };
  for (let i = 0; i < nu; i++) for (let j = 0; j < nv; j++) { quad(P[k(i, j)], P[k(i, j + 1)], P[k(i + 1, j + 1)], P[k(i + 1, j)]); quad(Q[k(i, j)], Q[k(i + 1, j)], Q[k(i + 1, j + 1)], Q[k(i, j + 1)]); }
  for (let i = 0; i < nu; i++) { quad(P[k(i, nv)], Q[k(i, nv)], Q[k(i + 1, nv)], P[k(i + 1, nv)]); quad(P[k(i + 1, 0)], Q[k(i + 1, 0)], Q[k(i, 0)], P[k(i, 0)]); }
  for (let j = 0; j < nv; j++) { quad(P[k(0, j)], Q[k(0, j)], Q[k(0, j + 1)], P[k(0, j + 1)]); quad(P[k(nu, j + 1)], Q[k(nu, j + 1)], Q[k(nu, j)], P[k(nu, j)]); }
  const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); g.computeVertexNormals(); return g;
}
const tints = new WeakMap(); export const tint = (kit, c, plain) => { if (!tints.has(kit)) tints.set(kit, new Map()); const T = tints.get(kit), k = c + (plain ? "p" : ""); if (!T.has(k)) { const m = plain ? new THREE.MeshStandardMaterial({ color: new THREE.Color(c).multiplyScalar(0.8), roughness: 0.55 }) : kit.M.clad.clone(); m.name = (plain ? "rl_panel_t" : "rl_panel_c") + c.toString(16); if (!plain) m.color.set(c).multiplyScalar(1.25); T.set(k, m); } return T.get(k); };

// One floor's front, in the building's own style, from y up, h high, its glass at z
export function pitFront(H, kit, S, { L, seg, n, y, h, z, C, T, glass, f = 0 }) {
  const { M } = kit, F = S.front ?? "bays", mid = y + h / 2, posts = (every, w = 0.1) => { for (let x = -L / 2; x <= L / 2 + 0.05; x += L / Math.round(L / every)) H.box(M.dark, w, h - 0.4, 0.2, x, mid, z + 0.08); };
  if (F === "ribbon") { for (let k = 0; k < L / 14; k++) { const w = Math.min(14, L - k * 14); glass(w, h - 1.0, -L / 2 + k * 14 + w / 2, mid - 0.05, z, 0, k + f); } posts(2.8, 0.07); H.box(T, L + 1.3, 0.95, 0.5, 0, y + h - 0.35, 0.95); H.box(T, L + 1.3, 0.12, 1.5, 0, y + h - 0.82, 0.3); }
  else if (F === "fins") { for (let k = 0; k < L / 14; k++) { const w = Math.min(14, L - k * 14); glass(w, h - 0.7, -L / 2 + k * 14 + w / 2, mid, z, 0, k + f); } posts(3.5); const m = Math.round(L / 1.5); for (let k = 0; k <= m; k++) H.box(C, 0.14, h - 0.1, 0.75, -L / 2 + (k * L) / m, mid, z + 0.85); }
  else if (F === "panels") for (let t = 0; t < n * 2; t++) { const w = seg / 2, x = (t - (n * 2 - 1) / 2) * w; if ((t + f) % 2) { H.tiled(C, w, h, 0.5, x, mid, z + 0.05, 4); H.box(M.dark, w * 0.62, 0.5, 0.06, x, y + h - 1.0, z + 0.32); } else { glass(w - 0.4, h - 0.6, x, mid, z, 0, t + f); for (let c = 0; c <= 3; c++) H.box(M.dark, 0.09, h - 0.4, 0.2, x - w / 2 + 0.2 + (c * (w - 0.4)) / 3, mid, z + 0.08); } }
  else if (F === "arches") { const w = seg / 3; for (let t = 0; t < n * 3; t++) { const x = (t - (n * 3 - 1) / 2) * w; glass(w - 1.2, h - 0.8, x, mid - 0.1, z + 0.02, 0, t + f); H.box(M.dark, 0.09, h - 0.8, 0.12, x, mid - 0.1, z + 0.1); H.tiled(C, 1.2, h, 0.6, x + w / 2, mid, z + 0.1, 4); H.tiled(C, w, 0.55, 0.6, x, y + h - 0.28, z + 0.1, 4); for (const d of [-1, 1]) H.box(C, 0.7, 0.24, 0.55, x + d * (w / 2 - 0.85), y + h - 0.66, z + 0.1, 0, null, 0, d * -0.7); H.box(T, w - 0.9, 0.12, 0.8, x, y + 0.34, z + 0.25); } }
  else for (let t = 0; t < n; t++) { const x0 = (t - (n - 1) / 2) * seg, gw = seg - 1.4; glass(gw, h - 0.7, x0, mid + 0.05, z, 0, t + f * 3); for (let c = 0; c <= 5; c++) H.box(M.dark, 0.1, h - 0.4, 0.2, x0 - gw / 2 + (c * gw) / 5, mid, z + 0.08); H.tiled(C, 1.4, h, 0.9, x0 + seg / 2, mid, z + 0.2, 4); }
}
// Everything above the first floor (whose ceiling is at RF), in the building's own space (see pitBuilding).
export function pitTop(H, kit, { L, seg, n, depth, RF, order, slug }) {
  const S = PIT_STYLE[slug] ?? { floors: 0, roof: "flat", clad: 0xC9CBCD, trim: 0xE4E5E6, tower: "box" }, { M } = kit, C = tint(kit, S.clad), T = tint(kit, S.trim, true), FH = 3.7;
  const glass = (w, h, x, y, z, ry = 0, k = 0) => { const g = new THREE.PlaneGeometry(w, h), uv = g.attributes.uv; for (let i = 0; i < uv.count; i++) uv.setX(i, (uv.getX(i) * w) / 14 + k * 0.375); H.put(g, M.glass, x, y, z, ry); };
  const rail = (y, z, l = L) => { H.face(M.rail, l, 1.0, 0, y + 0.55, z); H.box(M.steel, l, 0.06, 0.06, 0, y + 1.08, z); for (let x = -l / 2; x <= l / 2 + 0.1; x += l / Math.round(l / 3)) H.box(M.steel, 0.05, 1.06, 0.05, x, y + 0.53, z); };
  const lip = (y, z) => { if (S.edge === "round") H.put(new THREE.CylinderGeometry(0.62, 0.62, L + 1.4, 10, 1), T, 0, y, z, 0, null, 0, PI / 2); else H.box(T, L + 1.2, 0.42, 0.3, 0, y, z); };
  let Y = RF;
  // ---- the floors over the first ----
  for (let f = 0; f < S.floors; f++) {
    H.box(T, L + 1, 0.34, depth + 2.4, 0, Y + 0.1, -depth / 2 + 0.7); lip(Y + 0.12, 1.95); H.face(M.soffit, L + 0.8, 3, 0, Y - 0.08, 0.45, 0, null, PI / 2);
    rail(Y + 0.25, 1.75); H.tiled(C, L + 0.4, FH, 0.4, 0, Y + FH / 2, -depth + 0.2, 4); for (const d of [-1, 1]) H.tiled(C, 0.4, FH, depth, d * (L / 2 + 0.2), Y + FH / 2, -depth / 2, 4);
    pitFront(H, kit, S, { L, seg, n, y: Y, h: FH, z: -0.9, C, T, glass, f });
    for (let x = -L / 2; x <= L / 2 + 0.1; x += L / Math.round(L / 7)) H.box(M.lamp, 1.1, 0.05, 0.14, x, Y + FH - 0.08, 0.6);
    Y += FH;
  }
  // ---- the roof ----
  const posts = (h, z, every, w = 0.22) => { for (let x = -L / 2 + 1; x <= L / 2 - 0.9; x += (L - 2) / Math.round(L / every)) H.box(M.steel, w, h, w, x, Y + h / 2, z); };
  const deck = () => { H.box(T, L + 1.6, 0.36, depth + 4, 0, Y + 0.16, -depth / 2 + 1.4); lip(Y + 0.16, 3.4); H.face(M.soffit, L + 1.2, 4.4, 0, Y - 0.03, 1.2, 0, null, PI / 2); };
  const crowd = (z0, rows, l) => { if (!S.people || !kit.crowd) return; const g = new THREE.PlaneGeometry(l, Math.hypot(rows * 0.4, rows * 0.7)), uv = g.attributes.uv; for (let i = 0; i < uv.count; i++) uv.setXY(i, (uv.getX(i) * l) / 40, (uv.getY(i) * rows) / 8); H.put(g, kit.crowd, 0, Y + 1.1 + rows * 0.2, z0 - rows * 0.35, 0, null, -Math.atan2(rows * 0.7, rows * 0.4)); };
  const plant = (z) => { for (let x = -L / 2 + 6, k = 0; x < L / 2 - 4; x += 11 + (k % 3) * 4, k++) { const w = 2.2 + (k % 3), h = 1.1 + (k % 2) * 0.5; H.box(M.concrete, w, h, 2.4, x, Y + 0.4 + h / 2, z - (k % 2) * 2); H.box(M.dark, w * 0.8, h * 0.5, 0.04, x, Y + 0.4 + h / 2, z - (k % 2) * 2 + 1.21); } };
  const R = S.roof, back = -depth - 1;
  deck();
  if (R === "flat") plant(-depth * 0.55);
  else if (R === "terrace") { rail(Y + 0.34, 3.0); crowd(2.4, 6, L * 0.94); plant(-depth * 0.7); for (let x = -L / 2 + 14; x < L / 2 - 6; x += 32) { H.box(C, 9, 3.2, 5, x, Y + 1.9, -depth * 0.62); glass(8, 2, x, Y + 2, -depth * 0.62 + 2.55); H.box(T, 10, 0.25, 6.4, x, Y + 3.6, -depth * 0.62); } }
  else if (R === "canopy" || R === "solar") {
    rail(Y + 0.34, 3.0); crowd(2.2, 5, L * 0.94); posts(4.2, 1.6, 9); posts(3.7, -depth + 2, 9); H.put(sheet(2, 4, (u, v) => [(u - 0.5) * (L + 5), Y + 3.7 + 1.0 * v, back + v * (depth + 6.5)], 0.28), T);
    if (R === "solar") for (let x = -L / 2 + 2.4; x < L / 2 - 1; x += 4.7) for (let q = 0; q < 4; q++) H.box(tint(kit, 0x16233A, true), 4.3, 0.07, 3.6, x, Y + 3.98 + 0.17 * q, back + 3 + q * 4.2);
    for (let x = -L / 2 + 5; x < L / 2; x += 9) H.box(M.lamp, 1.4, 0.05, 0.16, x, Y + 4.05, 1.2);
  }
  else if (R === "wave") { posts(3.4, 1.5, 11); posts(3.4, -depth + 2, 11); H.put(sheet(84, 6, (u, v) => [(u - 0.5) * (L + 12), Y + 4.4 + 1.9 * Math.sin(u * PI * 2 * 3.5) * (0.55 + 0.45 * v) + 1.1 * v, back - 1 + v * (depth + 9)], 0.35), T); rail(Y + 0.34, 3.0); }
  else if (R === "sails") { // a row of leaf-shaped roofs, each on two masts, tips up at the front
    const m = Math.round(L / 25), w = L / m; for (let k = 0; k < m; k++) { const x0 = (k + 0.5 - m / 2) * w; H.put(sheet(12, 10, (u, v) => { const a = u * 2 - 1, b = v * 2 - 1, s = Math.sqrt(Math.max(0, 1 - Math.abs(b) ** 2.4)); return [x0 + a * w * 0.55 * (0.16 + 0.84 * s), Y + 4.6 + 2.6 * v * v - 1.9 * a * a * s, back - 1 + v * (depth + 10)]; }, 0.16), T); for (const z of [1, -depth + 2]) H.box(M.steel, 0.36, 5.2, 0.36, x0, Y + 2.6, z); for (const d of [-1, 1]) H.put(new THREE.CylinderGeometry(0.05, 0.05, 6.2, 4), M.steel, x0 + d * 2.4, Y + 3.4, 1, 0, null, 0, d * 0.8); } rail(Y + 0.34, 3.0); }
  else if (R === "tents") { const m = Math.round(L / 16), w = L / m; for (let k = 0; k < m; k++) { const x0 = (k + 0.5 - m / 2) * w; H.put(sheet(12, 12, (u, v) => { const a = u * 2 - 1, b = v * 2 - 1, q = Math.max(Math.abs(a), Math.abs(b)); return [x0 + (a * w) / 2, Y + 3 + 4.6 * (1 - q) ** 1.9, -depth / 2 + 1.4 + (b * (depth + 4)) / 2]; }, 0.1), T); H.box(M.steel, 0.24, 7.8, 0.24, x0, Y + 3.9, -depth / 2 + 1.4); } posts(3, 3.2, w, 0.2); posts(3, -depth, w, 0.2); rail(Y + 0.34, 3.0); }
  else if (R === "fold") { const m = Math.round(L / 9), w = (L + 6) / m; for (let k = 0; k < m; k++) { const x0 = (k - m / 2) * w, up = k % 2; H.put(sheet(1, 1, (u, v) => [x0 + u * w, Y + 3.4 + (up ? 1 - u : u) * 1.9 * (0.5 + 0.5 * v) + 1.2 * v, back + v * (depth + 7.5)], 0.22), T); } posts(3.6, 1.6, 9); posts(3.4, -depth + 2, 9); rail(Y + 0.34, 3.0); crowd(2.2, 5, L * 0.94); }
  else if (R === "slab") { // a deep roof reaching out over the lane, its edge swept up and lit along the bottom
    posts(2.6, 0.6, 12, 0.3); H.put(sheet(24, 8, (u, v) => { const a = u * 2 - 1, f = Math.max(0, v - 0.55) / 0.45; return [a * (L / 2 + 6), Y + 2.6 + 1.5 * f * f + 0.7 * a * a, back - 1.5 + v * (depth + 10.5) * (1 - 0.05 * a * a)]; }, 0.75), T); for (let x = -L / 2 + 2; x < L / 2; x += 6) H.box(M.lamp, 4.4, 0.05, 0.12, x, Y + 2.55, 3.2); plant(-depth * 0.6); }
  else if (R === "screen") { // Las Vegas: a black box with a ribbon of light round its edge and a roof of screens
    const pic = kit.screenPic ??= new THREE.MeshStandardMaterial({ name: "rl_tex_ribbon", color: 0x111111, roughness: 0.5, emissive: 0xffffff, emissiveIntensity: 1.3, emissiveMap: kit.tex(kit.canvas(1024, 64, (g) => { const G = g.createLinearGradient(0, 0, 1024, 0); [[0, "#E2264D"], [0.25, "#FF7A2F"], [0.5, "#F4F6F8"], [0.75, "#2BA9E0"], [1, "#E2264D"]].forEach(([a, b]) => G.addColorStop(a, b)); g.fillStyle = G; g.fillRect(0, 0, 1024, 64); g.fillStyle = "rgba(0,0,0,.25)"; for (let x = 0; x < 1024; x += 8) g.fillRect(x, 0, 2, 64); })) });
    H.box(M.dark, L + 3, 2.4, 0.5, 0, Y + 1.4, 3.6); H.put(new THREE.PlaneGeometry(L + 2.4, 1.7), pic, 0, Y + 1.4, 3.87); for (const d of [-1, 1]) H.put(new THREE.PlaneGeometry(depth + 3, 1.7), pic, d * (L / 2 + 1.52), Y + 1.4, -depth / 2 + 1.4, (d * PI) / 2); crowd(2.2, 5, L * 0.94); H.box(M.dark, L * 0.62, 0.5, depth * 0.66, 0, Y + 0.7, -depth * 0.5); H.put(new THREE.PlaneGeometry(L * 0.6, depth * 0.6), pic, 0, Y + 0.97, -depth * 0.5, 0, null, -PI / 2); }
  else if (R === "blade") { // Silverstone: long flat planes, each rising to a corner, the last one far over the end of the building
    const F = [[-0.5, 1.2, 1.6], [-0.27, 1.6, 4.6], [-0.04, 1.4, 5.4], [0.2, 1.8, 7.2]], s = -order; for (let k = 0; k < F.length; k++) { const x0 = F[k][0], x1 = k + 1 < F.length ? F[k + 1][0] + 0.02 : 0.5 + 24 / L, h0 = F[k][1], h1 = k === 3 ? 13.5 : F[k][2]; H.put(sheet(6, 3, (u, v) => { const a = s > 0 ? u : 1 - u; return [s * (x0 + (x1 - x0) * a) * L, Y + h0 + (h1 - h0) * a ** 1.15 + (1 - v) * -0.8 * a, back - 1 + v * (depth + 6.5 + 2.2 * a)]; }, 0.5), T);
      // (the wall under each plane, in slats)
      for (let q = 0; q < 14; q++) { const a = (q + 0.5) / 14, x = s * (x0 + (x1 - x0) * a) * L; if (Math.abs(x) > L / 2) continue; const h = h0 + (h1 - h0) * a ** 1.15 - 0.5; if (h > 0.8) H.box(C, (Math.abs(x1 - x0) * L) / 14 + 0.05, h, 0.3, x, Y + 0.3 + h / 2, 0.4); } }
    H.box(M.dark, L * 0.9, 0.9, 0.1, 0, Y + 0.95, 0.62); }
  // ---- race control, at the end of the row ----
  const th = Y + 5.2, tw = 13, X = -order * (L / 2 + tw / 2 + 0.4), td = Math.min(depth, 12);
  if (S.tower === "box" || S.tower === "slim") {
    const w = S.tower === "slim" ? 9 : tw, top = S.tower === "slim" ? th + 9 : th, x = -order * (L / 2 + w / 2 + 0.4); H.tiled(C, w, top, td * 0.92, x, top / 2, -td / 2 + 0.2, 4);
    for (const y of S.tower === "slim" ? [top - 3.4, top - 7.2] : [7.4, 11.2, ...(S.floors ? [15] : [])]) { glass(w - 1, 2.5, x, y + 0.6, 0.45); for (const d of [-1, 1]) H.put(new THREE.PlaneGeometry(td - 2, 2.5), M.glass, x + d * (w / 2 + 0.03), y + 0.6, -td / 2 + 0.4, (d * PI) / 2); H.box(T, w + 1.4, 0.3, td + 1.4, x, y + 2.1, -td / 2 + 0.5); H.box(T, w + 1.0, 0.3, td + 1.0, x, y - 0.8, -td / 2 + 0.5); }
    H.box(M.dark, 2.4, 2.4, 0.05, x - 2.4, 1.2, 0.44); H.box(M.dark, w - 1, 1.3, 0.1, x, 4.4, 0.46); H.put(new THREE.PlaneGeometry(6, 0.95), M.boards, x, 4.4, 0.53, 0, [0.834, 0.05, 0.999, 0.95]);
    for (const d of [-1, 1]) { H.box(M.steel, 0.08, 4, 0.08, x + d * 2.6, top + 2, -3); H.box(M.dark, 0.7, 0.7, 0.1, x + d * 2.6, top + 3.4, -3); }
  } else if (S.tower === "round") {
    const r = 6.2, z = -r + 0.4, top = th + 5; H.put(new THREE.CylinderGeometry(r, r, top, 28, 1, true), C, X, top / 2, z);
    for (let y = 4.6; y < top - 1; y += 3.7) { const g = new THREE.CylinderGeometry(r + 0.06, r + 0.06, 2.3, 28, 1, true), uv = g.attributes.uv; for (let i = 0; i < uv.count; i++) uv.setX(i, uv.getX(i) * 2.8); H.put(g, M.glass, X, y + 1.3, z); H.put(new THREE.CylinderGeometry(r + 0.7, r + 0.7, 0.28, 28), T, X, y - 0.1, z); }
    H.put(new THREE.CylinderGeometry(r + 1.5, r + 1.1, 0.5, 28), T, X, top + 0.2, z); H.box(M.steel, 0.1, 6, 0.1, X, top + 3, z);
  }
}

// A team's building in the paddock, in its own space: 15 m wide (x), 10 m deep, its front to +z. Three designs.
export function motorhome(H, kit, k, deep = true) {
  const { M } = kit, D = deep ? 10 : 5.4, t = k % 3, W = 15, body = H.col(k), acc = H.col(k, 1), white = tint(kit, 0xEEF0F1, true), dark = tint(kit, 0x22252A, true), shell = t === 1 ? dark : white;
  const glass = (w, h, x, y, z, ry = 0) => { const g = new THREE.PlaneGeometry(w, h), uv = g.attributes.uv; for (let i = 0; i < uv.count; i++) uv.setX(i, (uv.getX(i) * w) / 14 + k * 0.23); H.put(g, M.glass, x, y, z, ry); };
  // ground floor: set back behind glass, under the floor above; a deck and steps in front
  H.box(M.concrete, W + 1.4, 0.24, D + 3, 0, 0.12, 0.8); H.box(shell, W - 1, 3.1, D - 1.2, 0, 1.75, -0.6); glass(W - 1.6, 2.7, 0, 1.7, D / 2 - 1.17); for (let c = 0; c <= 6; c++) H.box(M.dark, 0.09, 2.9, 0.12, -W / 2 + 0.8 + (c * (W - 1.6)) / 6, 1.75, D / 2 - 1.12); for (const d of [-1, 1]) glass(D - 3, 2.5, d * (W / 2 - 0.47), 1.7, -0.6, (d * PI) / 2);
  H.box(M.dark, 2.4, 2.5, 0.06, 0, 1.5, D / 2 - 1.08); H.box(M.team, 2.9, 0.3, 0.9, 0, 2.95, D / 2 - 0.7, 0, acc);
  // first floor: a frame in the team's colour, sticking out, with glass set in it
  H.box(M.team, W, 0.35, D, 0, 3.5, 0, 0, body); H.box(M.team, W, 0.45, D, 0, 6.9, 0, 0, body); for (const d of [-1, 1]) H.box(M.team, 0.4, 3.4, D, d * (W / 2 - 0.2), 5.2, 0, 0, body); H.box(shell, W - 0.6, 3.1, D - 1.4, 0, 5.2, -0.6); glass(W - 1, 3.0, 0, 5.2, D / 2 - 0.55); for (let c = 0; c <= 5; c++) H.box(M.dark, 0.1, 3.1, 0.14, -W / 2 + 0.6 + (c * (W - 1.2)) / 5, 5.2, D / 2 - 0.48);
  for (const d of [-1, 1]) glass(D - 2.6, 2.1, d * (W / 2 + 0.02), 5.3, -0.2, (d * PI) / 2); glass(W - 3, 2.1, 0, 5.3, -D / 2 - 0.02, PI); glass(W - 6, 2.0, 2, 1.8, -D / 2 - 0.13 + 0.1, PI); H.box(M.dark, 1.6, 2.3, 0.08, -W / 2 + 2.6, 1.4, -D / 2); H.face(M.signs, 7.6, 0.95, 0, 7.75, -D / 2 - 0.05, PI, H.sign(k)); H.box(M.dark, 7.8, 1.1, 0.1, 0, 7.75, -D / 2 + 0.02);
  H.face(M.signs, 7.6, 0.95, t === 2 ? -3 : 0, 7.75, D / 2 - 0.55, 0, H.sign(k)); H.box(M.dark, 7.8, 1.1, 0.12, t === 2 ? -3 : 0, 7.75, D / 2 - 0.65);
  // the top: a terrace with a sunroof, a second box, or a curved lid
  if (t === 0) { H.box(white, W - 7, 2.7, D - 4, -2.8, 8.45, -1.4); glass(W - 7.6, 2, -2.8, 8.5, D / 2 - 3.38); H.box(M.team, W - 6.2, 0.26, D - 3, -2.8, 9.9, -1.2, 0, acc); }
  else if (t === 1) { for (const x of [-6.4, 6.4]) for (const z of [-D / 2 + 1, D / 2 - 1.2]) H.box(M.steel, 0.14, 2.7, 0.14, x, 8.4, z); H.put(sheet(10, 2, (u, v) => [(u - 0.5) * (W - 0.4), 9.8 + 0.7 * Math.sin(u * PI), (v - 0.5) * (D - 0.6)], 0.14), white); }
  else { H.box(M.team, 5.2, 2.6, D - 3.4, 4.3, 8.4, -0.8, 0, acc); glass(4.4, 1.9, 4.3, 8.5, D / 2 - 2.46); H.box(M.steel, 0.08, 4, 0.08, 5.8, 11.4, -1.5); }
  H.face(M.rail, W - 0.6, 0.95, 0, 7.6, D / 2 - 0.12); H.box(M.steel, W - 0.6, 0.05, 0.05, 0, 8.1, D / 2 - 0.12);
}
