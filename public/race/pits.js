// The pit area's buildings and gear: the garage building (two garages a team, open and lit, with offices, a balcony and a
// race control tower above), what stands in front of it, and along the pit wall each team's stand, where the engineers sit.
// Everything of one material is joined into one mesh. Lettering comes from two sheets: a row (or a cell) for each team.
import * as THREE from "three";
import { RoundedBoxGeometry } from "three/addons/geometries/RoundedBoxGeometry.js";

const lum = (c) => { const n = parseInt(c.slice(1), 16); return (0.3 * (n >> 16) + 0.59 * ((n >> 8) & 255) + 0.11 * (n & 255)) / 255; };
const ink = (c) => (lum(c) > 0.5 ? "#101114" : "#F4F5F6");

export function pitKit({ tex, canvas, teams, sponsors }) {
  const n = teams.length;
  // a strip for each team: its colour, name and a flash of its second colour
  const signs = tex(canvas(1024, 128 * n, (g) => { teams.forEach((t, k) => { const y = k * 128; g.fillStyle = t.body; g.fillRect(0, y, 1024, 128); g.fillStyle = t.accent; g.beginPath(); g.moveTo(0, y); g.lineTo(150, y); g.lineTo(96, y + 128); g.lineTo(0, y + 128); g.fill(); g.beginPath(); g.moveTo(1024, y); g.lineTo(938, y); g.lineTo(884, y + 128); g.lineTo(1024, y + 128); g.fill(); g.fillStyle = ink(t.body); g.font = "italic 700 92px BC, sans-serif"; g.textAlign = "center"; g.textBaseline = "middle"; g.fillText(t.team, 512, y + 69); }); }));
  // the back wall of each team's garage: a graphic, screens, tool chests, a doorway
  const backs = tex(canvas(1024, 256 * Math.ceil(n / 2), (g) => { teams.forEach((t, k) => {
    const x = (k % 2) * 512, y = Math.floor(k / 2) * 256; g.save(); g.beginPath(); g.rect(x, y, 512, 256); g.clip();
    g.fillStyle = "#D9DBDE"; g.fillRect(x, y, 512, 256); g.fillStyle = t.body; g.fillRect(x, y + 26, 512, 118); g.fillStyle = t.accent; g.beginPath(); g.moveTo(x + 330, y + 26); g.lineTo(x + 420, y + 26); g.lineTo(x + 360, y + 144); g.lineTo(x + 270, y + 144); g.fill();
    g.fillStyle = ink(t.body); g.font = "italic 700 62px BC, sans-serif"; g.textBaseline = "middle"; g.textAlign = "left"; g.fillText(t.team, x + 22, y + 87);
    for (let m = 0; m < 3; m++) { g.fillStyle = "#0B0D10"; g.fillRect(x + 432 - m * 0, y + 34 + m * 36, 66, 32); g.fillStyle = ["#2F6E9E", "#3E8F5A", "#8A6A2A"][m]; g.fillRect(x + 436, y + 38 + m * 36, 58, 14); g.fillStyle = "rgba(255,255,255,.55)"; for (let q = 0; q < 3; q++) g.fillRect(x + 436, y + 55 + m * 36 + q * 4, 20 + ((q * 17 + m * 11) % 34), 2); }
    g.fillStyle = "#1B1D21"; for (let m = 0; m < 6; m++) { g.fillRect(x + 16 + m * 62, y + 172, 56, 72); g.fillStyle = "#6D727A"; for (let q = 0; q < 5; q++) g.fillRect(x + 20 + m * 62, y + 178 + q * 13, 48, 1.5); g.fillStyle = "#1B1D21"; }
    g.fillStyle = "#2A2D32"; g.fillRect(x + 408, y + 150, 74, 106); g.fillStyle = "rgba(0,0,0,.18)"; g.fillRect(x, y + 248, 512, 8); g.restore(); }); }));
  // glazing: dark, with the sky low in it, blinds here and there, a room's lights behind some panes
  const glazing = tex(canvas(1024, 256, (g, w, h) => { const gr = g.createLinearGradient(0, 0, 0, h); gr.addColorStop(0, "#5C7488"); gr.addColorStop(0.4, "#2C3A46"); gr.addColorStop(1, "#151B21"); g.fillStyle = gr; g.fillRect(0, 0, w, h);
    for (let k = 0; k < 8; k++) { const x = k * 128, r = (k * 37) % 11; if (r < 3) { g.fillStyle = "rgba(214,216,212,.5)"; g.fillRect(x, 0, 128, h * (0.25 + r * 0.16)); g.fillStyle = "rgba(0,0,0,.12)"; for (let q = 0; q < h * (0.25 + r * 0.16); q += 6) g.fillRect(x, q, 128, 1.5); } else if (r < 6) { g.fillStyle = "rgba(255,226,170,.20)"; g.fillRect(x, 0, 128, h); g.fillStyle = "rgba(255,240,210,.6)"; g.fillRect(x + 20, 18, 88, 5); } g.fillStyle = "rgba(8,10,12,.5)"; g.fillRect(x + 6, h * 0.72, 40 + r * 6, h * 0.28); }
    g.fillStyle = "#1A1C1F"; for (let k = 0; k <= 8; k++) g.fillRect(k * 128 - 3, 0, 6, h); g.fillRect(0, h * 0.86, w, 5); }));
  const cladding = tex(canvas(256, 256, (g, w, h) => { g.fillStyle = "#C9CBCD"; g.fillRect(0, 0, w, h); for (let k = 0; k < 900; k++) { g.fillStyle = `rgba(${k % 2 ? "255,255,255" : "60,62,66"},.05)`; g.fillRect((k * 71) % w, (k * 137) % h, 3 + (k % 9), 2); } g.fillStyle = "rgba(40,42,46,.55)"; for (const q of [0, 128]) { g.fillRect(q, 0, 2, h); g.fillRect(0, q, w, 2); } g.fillStyle = "rgba(60,62,66,.12)"; for (let k = 0; k < 9; k++) g.fillRect((k * 61) % w, 0, 5, h * (0.3 + ((k * 13) % 7) / 10)); }));
  const floorT = tex(canvas(256, 256, (g, w, h) => { g.fillStyle = "#A9ACAF"; g.fillRect(0, 0, w, h); for (let k = 0; k < 500; k++) { g.fillStyle = `rgba(30,30,32,${0.02 + (k % 5) * 0.012})`; g.fillRect((k * 53) % w, (k * 97) % h, 14 + (k % 40), 2 + (k % 3)); } }));
  const boards = tex(canvas(4096, 256, (g, w, h) => { const s = w / sponsors.length; sponsors.forEach(([name, bg, fg], k) => { g.fillStyle = bg; g.fillRect(k * s, 0, s, h); g.fillStyle = fg; g.font = "700 148px BC, sans-serif"; g.textAlign = "center"; g.textBaseline = "middle"; g.fillText(name, k * s + s / 2, h / 2 + 8); }); }));
  const pal = tex(canvas(n * 2 * 8, 8, (g) => teams.forEach((t, k) => { g.fillStyle = t.body; g.fillRect(k * 16, 0, 8, 8); g.fillStyle = t.accent; g.fillRect(k * 16 + 8, 0, 8, 8); }))); pal.magFilter = THREE.NearestFilter; pal.minFilter = THREE.NearestFilter; pal.generateMipmaps = false;
  const std = (o) => new THREE.MeshStandardMaterial(o);
  const M = {
    clad: std({ name: "rl_panel_clad", map: cladding, roughness: 0.72 }), concrete: std({ name: "rl_conc_pit", color: 0x8E9194, roughness: 0.9 }), white: std({ name: "rl_panel_white", color: 0xE4E5E6, roughness: 0.55 }), dark: std({ name: "rl_panel_dark", color: 0x1D1F23, roughness: 0.65 }), steel: std({ name: "rl_steel_pit", color: 0x9CA1A7, metalness: 0.7, roughness: 0.4 }),
    soffit: std({ color: 0xB9BBBD, roughness: 0.85, emissive: 0x55575A, emissiveIntensity: 0.35 }), glass: std({ map: glazing, roughness: 0.12, metalness: 0.35, emissiveMap: glazing, emissive: 0xffffff, emissiveIntensity: 0.12 }), rail: std({ color: 0x9FB4C0, roughness: 0.08, metalness: 0.1, transparent: true, opacity: 0.28, side: THREE.DoubleSide, depthWrite: false }),
    signs: std({ map: signs, roughness: 0.5, emissiveMap: signs, emissive: 0xffffff, emissiveIntensity: 0.25 }), backs: std({ map: backs, roughness: 0.6, emissiveMap: backs, emissive: 0xffffff, emissiveIntensity: 0.55 }), floor: std({ map: floorT, roughness: 0.35, emissive: 0x6A6C6E, emissiveIntensity: 0.35 }), inner: std({ color: 0xC4C6C9, roughness: 0.7, emissive: 0xB4B6B8, emissiveIntensity: 0.38 }), lamp: new THREE.MeshBasicMaterial({ color: 0xF6F8FF }),
    team: std({ map: pal, roughness: 0.5 }), teamIn: std({ map: pal, roughness: 0.5, emissiveMap: pal, emissive: 0xffffff, emissiveIntensity: 0.35 }), rubber: std({ color: 0x17181A, roughness: 0.85 }), screen: new THREE.MeshBasicMaterial({ color: 0x2C5A78 }), skin: std({ color: 0xC79A7B, roughness: 0.8 }), boards: std({ map: boards, roughness: 0.6 }),
  };
  return { M, n, teams };
}

// collects shapes by material and joins them: put(geometry, material, x, y, z, turn about y, cell of a sheet)
export function heap(kit) {
  const by = new Map(), m4 = new THREE.Matrix4(), q = new THREE.Quaternion(), e = new THREE.Euler(), one = new THREE.Vector3(1, 1, 1);
  const put = (geo, mat, x = 0, y = 0, z = 0, ry = 0, cell = null, rx = 0, rz = 0) => {
    const g = geo.index ? geo.toNonIndexed() : geo.clone(); m4.compose(new THREE.Vector3(x, y, z), q.setFromEuler(e.set(rx, ry, rz)), one); g.applyMatrix4(m4);
    if (cell) { const uv = g.attributes.uv, [u0, v0, u1, v1] = cell; for (let i = 0; i < uv.count; i++) uv.setXY(i, u0 + (u1 - u0) * uv.getX(i), v0 + (v1 - v0) * uv.getY(i)); }
    if (!by.has(mat)) by.set(mat, []); by.get(mat).push(g);
  };
  const { n } = kit;
  return {
    put,
    box: (mat, w, h, d, x, y, z, ry = 0, cell = null) => put(new THREE.BoxGeometry(w, h, d), mat, x, y, z, ry, cell),
    // a box whose picture keeps its size: `tile` metres to one repeat
    tiled: (mat, w, h, d, x, y, z, tile, ry = 0) => { const g = new THREE.BoxGeometry(w, h, d), uv = g.attributes.uv, nr = g.attributes.normal, p = g.attributes.position; for (let i = 0; i < uv.count; i++) { const ax = Math.abs(nr.getX(i)), ay = Math.abs(nr.getY(i)); uv.setXY(i, (ax > 0.5 ? p.getZ(i) : p.getX(i)) / tile, (ay > 0.5 ? p.getZ(i) : p.getY(i)) / tile); } put(g, mat, x, y, z, ry); },
    face: (mat, w, h, x, y, z, ry = 0, cell = null, rx = 0) => put(new THREE.PlaneGeometry(w, h), mat, x, y, z, ry, cell, rx),
    sign: (k) => [0, 1 - (k + 1) / n, 1, 1 - k / n], back: (k) => { const r = Math.ceil(n / 2), c = k % 2, w = Math.floor(k / 2); return [c / 2, 1 - (w + 1) / r, (c + 1) / 2, 1 - w / r]; }, col: (k, second = 0) => { const u = (k * 2 + second + 0.5) / (n * 2); return [u, 0.5, u, 0.5]; },
    done(parent, shadow = true) {
      for (const [mat, list] of by) {
        let c = 0; for (const g of list) c += g.attributes.position.count; const P = new Float32Array(c * 3), N = new Float32Array(c * 3), U = new Float32Array(c * 2); let o = 0;
        for (const g of list) { P.set(g.attributes.position.array, o * 3); N.set(g.attributes.normal.array, o * 3); U.set(g.attributes.uv.array, o * 2); o += g.attributes.position.count; g.dispose(); }
        const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.BufferAttribute(P, 3)); g.setAttribute("normal", new THREE.BufferAttribute(N, 3)); g.setAttribute("uv", new THREE.BufferAttribute(U, 2));
        const m = new THREE.Mesh(g, mat); m.castShadow = shadow && !mat.transparent && !mat.isMeshBasicMaterial; m.receiveShadow = true; parent.add(m);
      }
    },
  };
}

const tyreG = new THREE.LatheGeometry([[0.2, 0.13], [0.3, 0.155], [0.35, 0.11], [0.35, -0.11], [0.3, -0.155], [0.2, -0.13]].reverse().map(([r, y]) => new THREE.Vector2(r, y)), 12), ringG = new THREE.CircleGeometry(0.2, 10).rotateX(-Math.PI / 2).translate(0, 0.12, 0);

// a person: standing, or sitting at a desk; the team's colours
function person(H, kit, k, x, y, z, ry, sit) {
  const { M } = kit, c = H.col(k), c2 = H.col(k, 1), s = Math.sin(ry), t = Math.cos(ry), at = (dx, dy, dz) => [x + dx * t + dz * s, y + dy, z - dx * s + dz * t], hip = sit ? 0.62 : 0.88;
  H.put(new RoundedBoxGeometry(0.4, 0.58, 0.24, 1, 0.08), M.team, ...at(0, hip + 0.3, 0), ry, c);
  for (const d of [-1, 1]) { H.put(new THREE.BoxGeometry(0.11, 0.5, 0.12), M.team, ...at(d * 0.24, hip + 0.32, sit ? 0.12 : 0.02), ry, c, sit ? -0.7 : 0);
    if (sit) { H.put(new THREE.BoxGeometry(0.15, 0.15, 0.46), M.team, ...at(d * 0.1, hip, 0.2), ry, c2); H.put(new THREE.BoxGeometry(0.12, 0.5, 0.13), M.team, ...at(d * 0.1, hip - 0.28, 0.4), ry, c2); }
    else H.put(new THREE.BoxGeometry(0.15, 0.86, 0.17), M.team, ...at(d * 0.1, 0.44, 0), ry, c2); }
  H.put(new THREE.SphereGeometry(0.115, 8, 6), M.skin, ...at(0, hip + 0.74, 0.01), ry); H.put(new THREE.SphereGeometry(0.128, 8, 3, 0, Math.PI * 2, 0, Math.PI * 0.45), M.team, ...at(0, hip + 0.76, 0), ry, c2);
  H.put(new THREE.CylinderGeometry(0.045, 0.045, 0.3, 6), M.dark, ...at(0, hip + 0.76, 0), ry, null, 0, Math.PI / 2); // (the headset)
}

// The building, in its own space: x along the lane, y up, z towards the lane (the doors at z = 0), the ground at y = 0.
// seg: metres a team; depth: how far back it goes; order: +1 / -1, which way along x the teams run
export function pitBuilding(kit, { seg, depth, order }) {
  const { M, n } = kit, g = new THREE.Group(), H = heap(kit), L = seg * n, dw = Math.min(6.6, (seg - 3.4) / 2), mid = 1.3, DH = 3.9, gd = Math.min(11, depth - 1), F1 = 5.7, RF = 9.2, wing = (seg - 2 * dw - mid) / 2;
  // ---- the ground floor ----
  for (let t = 0; t < n; t++) {
    const x0 = order * (t - (n - 1) / 2) * seg;
    for (const d of [-1, 1]) {
      const xc = x0 + d * (dw + mid) / 2;
      // inside: floor, ceiling with its lights, side walls and the back wall
      H.tiled(M.floor, dw, 0.06, gd, xc, 0.03, -gd / 2, 5); H.face(M.inner, dw, gd, xc, DH + 0.02, -gd / 2, 0, null, Math.PI / 2);
      for (const q of [0.2, 0.5, 0.8]) H.box(M.lamp, dw * 0.8, 0.06, 0.14, xc, DH - 0.05, -gd * q);
      for (const sd of [-1, 1]) { H.face(M.inner, gd, DH, xc + sd * dw / 2, DH / 2, -gd / 2, -sd * Math.PI / 2); H.box(M.teamIn, 0.04, 1.0, gd, xc + sd * (dw / 2 - 0.02), 1.5, -gd / 2, 0, H.col(t)); }
      H.face(M.backs, dw, DH, xc, DH / 2, -gd + 0.01, 0, H.back(t));
      // what's in it: tool chests down one side, sets of tyres down the other, a screen on an arm
      for (let c = 0; c < 4; c++) { H.box(M.teamIn, 0.6, 0.95, 1.3, xc - d * (dw / 2 - 0.36), 0.52, -2.2 - c * 1.5, 0, H.col(t, 1)); H.box(M.steel, 0.62, 0.05, 1.32, xc - d * (dw / 2 - 0.36), 1.02, -2.2 - c * 1.5); }
      for (let c = 0; c < 2; c++) for (let h = 0; h < 4; h++) { H.put(tyreG, M.rubber, xc + d * (dw / 2 - 0.45), 0.24 + h * 0.31, -2.0 - c * 0.85); if (h === 3) H.put(ringG, M.steel, xc + d * (dw / 2 - 0.45), 0.24 + h * 0.31, -2.0 - c * 0.85); }
      H.box(M.steel, 0.06, 1.0, 0.06, xc, DH - 0.5, -gd * 0.55); H.box(M.dark, 1.3, 0.75, 0.06, xc, DH - 1.25, -gd * 0.55); H.face(M.screen, 1.2, 0.66, xc, DH - 1.25, -gd * 0.55 + 0.035);
      // the roller door's housing, the frame, and the boom that carries the air lines out over the car
      H.box(M.dark, dw + 0.3, 0.42, 0.5, xc, DH + 0.1, -0.05); for (const sd of [-1, 1]) H.box(M.steel, 0.14, DH, 0.3, xc + sd * (dw / 2 + 0.05), DH / 2, 0.0);
      H.box(M.steel, 0.12, 0.12, 4.6, xc, 3.42, 1.5); H.box(M.steel, 0.09, 0.5, 0.09, xc, 3.65, 0.1); H.box(M.team, 0.8, 0.22, 0.5, xc, 3.36, 3.6, 0, H.col(t)); for (const sd of [-1, 1]) H.box(M.rubber, 0.05, 1.3, 0.05, xc + sd * 0.34, 2.65, 3.6);
      // by the doorway: two crew, tyres ready in their warmers, a trolley jack
      person(H, kit, t, xc + d * (dw / 2 - 1.5), 0.06, -0.9, 0.3 * d, false); if (d > 0) person(H, kit, t, xc - 1.1, 0.06, -1.6, -0.5, false);
      for (let h = 0; h < 3; h++) H.put(tyreG, M.team, xc - d * (dw / 2 - 0.6), 0.22 + h * 0.31, -0.7, 0, H.col(t));
      H.box(M.team, 0.32, 0.16, 1.5, xc + d * 0.9, 0.2, -1.2, 0.2, H.col(t));
    }
    // the wall between the two garages, and either side of them: panels in the team's colour, a door, plain cladding
    H.tiled(M.clad, mid - 0.2, F1, 0.4, x0, F1 / 2, -0.2, 4); H.box(M.signs, mid - 0.4, 0.4, 0.04, x0, 2.6, 0.03, 0, H.sign(t));
    H.box(M.inner, mid - 0.2, DH, gd, x0, DH / 2, -gd / 2 - 0.4);
    for (const d of [-1, 1]) if (wing > 0.4) {
      const xw = x0 + d * (seg / 2 - wing / 2); H.tiled(M.clad, wing, F1, 0.5, xw, F1 / 2, -0.25, 4);
      if (wing > 3) { H.box(M.team, wing - 2.4, 2.9, 0.06, xw - d * 0.5, 2.05, 0.03, 0, H.col(t, d > 0 ? 1 : 0)); H.face(M.signs, Math.min(wing - 2.8, 4.6), Math.min(wing - 2.8, 4.6) / 7, xw - d * 0.5, 2.3, 0.07, 0, H.sign(t)); H.box(M.dark, 1.0, 2.2, 0.05, xw + d * (wing / 2 - 0.95), 1.1, 0.03); H.box(M.lamp, 0.5, 0.08, 0.1, xw + d * (wing / 2 - 0.95), 2.5, 0.05); }
    }
    // the name over the garages
    H.box(M.dark, seg - 0.5, 1.25, 0.3, x0, 4.85, 0.12); H.face(M.signs, Math.min(8.2, seg * 0.42), Math.min(8.2, seg * 0.42) / 8, x0, 4.85, 0.28, 0, H.sign(t));
    // ---- upstairs: glass over the garages, cladding over the walls between, fins, the balcony ----
    const gw = seg - 3.2; { const gg = new THREE.PlaneGeometry(gw, RF - F1 - 0.5), uv = gg.attributes.uv; for (let i = 0; i < uv.count; i++) uv.setX(i, uv.getX(i) * gw / 14 + t * 0.375); H.put(gg, M.glass, x0, (RF + F1) / 2 - 0.05, -1.2); }
    for (let c = 0; c <= Math.round(gw / 3.4); c++) H.box(M.dark, 0.1, RF - F1, 0.22, x0 - gw / 2 + c * gw / Math.round(gw / 3.4), (RF + F1) / 2, -1.12);
    H.tiled(M.clad, 3.4, RF - F1, 1.0, x0 + seg / 2, (RF + F1) / 2, -0.9, 4);
    H.tiled(M.concrete, 0.45, RF + 0.9, 1.7, x0 + seg / 2, (RF + 0.9) / 2, 0.05, 4);
  }
  H.tiled(M.concrete, 0.45, RF + 0.9, 1.7, -L / 2, (RF + 0.9) / 2, 0.05, 4);
  H.box(M.white, L + 1, 0.32, 3.0, 0, F1, 0.05); H.box(M.dark, L + 1.02, 0.1, 0.06, 0, F1 - 0.2, 1.52);        // the balcony's slab
  H.face(M.rail, L, 1.0, 0, F1 + 0.72, 1.4); H.box(M.steel, L, 0.06, 0.06, 0, F1 + 1.25, 1.4); for (let x = -L / 2; x <= L / 2 + 0.1; x += L / Math.round(L / 2.6)) H.box(M.steel, 0.05, 1.1, 0.05, x, F1 + 0.7, 1.4);
  // ---- the back, the sides, the roof ----
  H.tiled(M.clad, L + 0.4, RF, 0.4, 0, RF / 2, -depth + 0.2, 4); for (const d of [-1, 1]) H.tiled(M.clad, 0.4, RF, depth, d * (L / 2 + 0.2), RF / 2, -depth / 2, 4);
  if (depth > gd + 1) H.box(M.inner, L, 0.1, depth - gd, 0, 0.0, -(depth + gd) / 2);
  H.box(M.white, L + 2, 0.34, depth + 4.2, 0, RF + 0.2, -depth / 2 + 1.5); H.face(M.soffit, L + 1.9, 4.6, 0, RF + 0.02, 1.2, 0, null, Math.PI / 2); H.box(M.dark, L + 2.04, 0.12, 0.06, 0, RF + 0.42, 3.62);
  for (let x = -L / 2 + 6, k = 0; x < L / 2 - 4; x += 11 + (k % 3) * 4, k++) { const w = 2.2 + (k % 3), h = 1.1 + (k % 2) * 0.5; H.box(M.concrete, w, h, 2.4, x, RF + 0.4 + h / 2, -depth * 0.55 - (k % 2) * 2); H.box(M.dark, w * 0.8, h * 0.5, 0.04, x, RF + 0.4 + h / 2, -depth * 0.55 - (k % 2) * 2 + 1.21); }
  for (let x = -L / 2; x <= L / 2 + 0.1; x += L / Math.round(L / 6)) H.box(M.lamp, 1.2, 0.05, 0.16, x, RF - 0.02, 1.6); // (lights under the roof)
  // race control: a tower at one end, glass on three sides
  { const tw = 13, x = -order * (L / 2 + tw / 2 + 0.4), th = 14.4, td = Math.min(depth, 12); H.tiled(M.clad, tw, th, td, x, th / 2, -td / 2 + 0.4, 4);
    for (const y of [7.4, 11.2]) { const gg = new THREE.PlaneGeometry(tw - 1, 2.5), uv = gg.attributes.uv; for (let i = 0; i < uv.count; i++) uv.setX(i, uv.getX(i) * 0.9); H.put(gg, M.glass, x, y + 0.6, 0.45); for (const d of [-1, 1]) H.put(new THREE.PlaneGeometry(td - 2, 2.5), M.glass, x + d * (tw / 2 + 0.03), y + 0.6, -td / 2 + 0.4, d * Math.PI / 2); H.box(M.white, tw + 1.4, 0.3, td + 1.4, x, y + 2.1, -td / 2 + 0.5); H.box(M.white, tw + 1.0, 0.3, td + 1.0, x, y - 0.8, -td / 2 + 0.5); }
    H.box(M.dark, 2.4, 2.4, 0.05, x - 3, 1.2, 0.44); H.box(M.dark, tw - 1, 1.3, 0.1, x, 4.4, 0.46); H.put(new THREE.PlaneGeometry(6, 0.95), M.boards, x, 4.4, 0.53, 0, [0.834, 0.05, 0.999, 0.95]);
    for (const d of [-1, 1]) { H.box(M.steel, 0.08, 4, 0.08, x + d * 3, th + 2, -3); H.box(M.dark, 0.7, 0.7, 0.1, x + d * 3, th + 3.4, -3); } }
  H.done(g); return g;
}

// A team's stand on the pit wall, in its own space: x along the wall, z towards the lane, the top of the wall (h metres up) at z = 0
export function pitStand(kit, H, k, place, wall) {
  const { M } = kit, w = 5.2, { x, y, z, ry } = place, s = Math.sin(ry), t = Math.cos(ry), at = (dx, dy, dz) => [x + dx * t + dz * s, y + dy, z - dx * s + dz * t], B = (mat, a, b, c, dx, dy, dz, cell = null) => H.box(mat, a, b, c, ...at(dx, dy, dz), ry, cell);
  B(M.steel, w, 0.06, 0.62, 0, wall - 0.42, 0.42); for (const d of [-1, 1]) B(M.steel, 0.06, wall - 0.4, 0.06, d * (w / 2 - 0.1), (wall - 0.4) / 2, 0.68);        // the platform
  B(M.dark, w, 0.06, 0.55, 0, wall + 0.12, -0.02); B(M.team, w, 0.34, 0.05, 0, wall - 0.08, -0.3, H.col(k));                                                    // the desk
  for (let q = 0; q < 6; q++) { B(M.dark, 0.76, 0.48, 0.05, -w / 2 + 0.52 + q * 0.83, wall + 0.5, -0.12); H.face(M.screen, 0.68, 0.4, ...at(-w / 2 + 0.52 + q * 0.83, wall + 0.5, -0.09), ry); B(M.dark, 0.76, 0.42, 0.05, -w / 2 + 0.52 + q * 0.83, wall + 1.0, -0.14); H.face(M.screen, 0.68, 0.34, ...at(-w / 2 + 0.52 + q * 0.83, wall + 1.0, -0.11), ry); }
  for (const d of [-1, 0, 1]) { B(M.steel, 0.08, 1.9, 0.08, d * (w / 2 - 0.1), wall + 0.95, -0.22); }
  B(M.team, w + 0.5, 0.12, 1.75, 0, wall + 1.95, 0.32, H.col(k)); B(M.dark, w + 0.52, 0.42, 0.06, 0, wall + 1.86, -0.56); B(M.dark, w + 0.52, 0.42, 0.06, 0, wall + 1.86, 1.2);   // the roof, with the name both ways
  H.face(M.signs, 3.2, 0.4, ...at(0, wall + 1.86, 1.235), ry, H.sign(k)); H.face(M.signs, 3.2, 0.4, ...at(0, wall + 1.86, -0.595), ry + Math.PI, H.sign(k));
  for (const d of [-1, 1]) B(M.team, 0.05, 1.2, 0.9, d * (w / 2 + 0.2), wall + 1.25, 0.2, H.col(k, 1));
  for (let q = 0; q < 4; q++) { const dx = -1.75 + q * 1.15 + (q % 2) * 0.1; B(M.dark, 0.36, 0.06, 0.34, dx, wall + 0.1 - 0.02, 0.46); B(M.steel, 0.06, 0.5, 0.06, dx, wall - 0.16, 0.46); const p = at(dx, wall - 0.5, 0.46); person(H, kit, k, p[0], p[1], p[2], ry + Math.PI, true); }
}
