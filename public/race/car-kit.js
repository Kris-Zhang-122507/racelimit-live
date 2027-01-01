// Concept car v4: a much more detailed 2022–25 style car, still built from code.
// z forward, y up, metres; origin on the ground, middle of the wheelbase.
import * as THREE from "three";
import { RoundedBoxGeometry } from "three/addons/geometries/RoundedBoxGeometry.js";

try { await Promise.all(["700 120px BC", "600 40px JB", "600 40px B"].map((f) => document.fonts.load(f))); } catch {}

function canvas(w, h, draw) { const c = document.createElement("canvas"); c.width = w; c.height = h; draw(c.getContext("2d"), w, h); return c; }
function tex(c, { srgb = true, rx = 1, ry = 1 } = {}) { const t = new THREE.CanvasTexture(c); t.wrapS = t.wrapT = THREE.RepeatWrapping; t.repeat.set(rx, ry); if (srgb) t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 16; return t; }
function normalFrom(hf, w, h, k) {
  return canvas(w, h, (g) => { const img = g.createImageData(w, h); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const H = (xx, yy) => hf[((yy + h) % h) * w + ((xx + w) % w)]; const dx = (H(x + 1, y) - H(x - 1, y)) * k, dy = (H(x, y + 1) - H(x, y - 1)) * k; const l = Math.hypot(dx, dy, 1), i = (y * w + x) * 4; img.data[i] = (-dx / l * 0.5 + 0.5) * 255; img.data[i + 1] = (dy / l * 0.5 + 0.5) * 255; img.data[i + 2] = (1 / l * 0.5 + 0.5) * 255; img.data[i + 3] = 255; } g.putImageData(img, 0, 0); });
}

// ---------- shared textures ----------
// carbon twill: 16 cells across, 2x2 twill
const CW = 256, cell = 16, cH = new Float32Array(CW * CW);
const carbonC = canvas(CW, CW, (g) => {
  const img = g.createImageData(CW, CW);
  for (let y = 0; y < CW; y++) for (let x = 0; x < CW; x++) {
    const cx = Math.floor(x / cell), cy = Math.floor(y / cell), horiz = ((cx + cy) % 4) < 2;
    const f = horiz ? (y % cell) / cell : (x % cell) / cell, ridge = Math.sin(f * Math.PI);
    cH[y * CW + x] = ridge * (horiz ? 1 : 0.85);
    const v = 18 + ridge * (horiz ? 26 : 14) + Math.random() * 3, i = (y * CW + x) * 4;
    img.data[i] = v; img.data[i + 1] = v + 1; img.data[i + 2] = v + 3; img.data[i + 3] = 255;
  }
  g.putImageData(img, 0, 0);
});
const carbonMap = tex(carbonC), carbonN = tex(normalFrom(cH, CW, CW, 0.8), { srgb: false });
export const carbon = new THREE.MeshPhysicalMaterial({ name: "rl_carbon", map: carbonMap, normalMap: carbonN, normalScale: new THREE.Vector2(0.35, 0.35), roughness: 0.32, metalness: 0.1, clearcoat: 0.6, clearcoatRoughness: 0.15, side: THREE.DoubleSide });
const carbonMatte = new THREE.MeshStandardMaterial({ name: "rl_carbon_matte", map: carbonMap, normalMap: carbonN, normalScale: new THREE.Vector2(0.25, 0.25), roughness: 0.55, metalness: 0.05, side: THREE.DoubleSide });

const tyreTex = {};
// A tyre, unrolled: u round it, v across it — 0–0.3 the inner sidewall from the rim out, 0.3–0.7 the tread, 0.7–1 the
// outer sidewall back to the rim (the shape in car.js uses the same split). The compound shows as a broken ring with the
// maker's name set into it, as real ones do.
function tyreMap(compound, label, grooves = false) {
  const key = compound + label + grooves; if (tyreTex[key]) return tyreTex[key];
  const W = 2048, H = 512, word = (label.split("·").pop() || "").trim() || "SLICK";
  const c = canvas(W, H, (g) => {
    g.fillStyle = "#17181A"; g.fillRect(0, 0, W, H);
    const rnd = (i) => { const x = Math.sin(i * 127.1) * 43758.5453; return x - Math.floor(x); };
    // the tread: matt, greyer where it has scrubbed, streaked round the tyre
    const grd = g.createLinearGradient(0, H * 0.3, 0, H * 0.7); grd.addColorStop(0, "#1A1B1D"); grd.addColorStop(0.14, "#2B2C2E"); grd.addColorStop(0.5, "#313234"); grd.addColorStop(0.86, "#2B2C2E"); grd.addColorStop(1, "#1A1B1D"); g.fillStyle = grd; g.fillRect(0, H * 0.3, W, H * 0.4);
    for (let i = 0; i < 2600; i++) { g.fillStyle = `rgba(${rnd(i) < 0.55 ? "8,8,9" : "92,92,94"},${0.05 + rnd(i + 0.3) * 0.09})`; g.fillRect(rnd(i + 0.1) * W, H * (0.3 + 0.4 * rnd(i + 0.2)), 20 + rnd(i + 0.4) * 160, 1 + rnd(i + 0.5) * 1.5); }
    // (rain tyres: channels cut through the tread, sweeping back from the middle; the full wet has more of them, and deeper)
    if (typeof grooves === "string") {
      const wet = grooves === "wet", n = wet ? 46 : 38, T0 = H * 0.3, TH = H * 0.4; g.strokeStyle = "#060607"; g.lineCap = "round"; const line = (w, ...p) => { g.lineWidth = w; g.beginPath(); p.forEach(([x, y], i) => (i ? g.lineTo(x, T0 + y * TH) : g.moveTo(x, T0 + y * TH))); g.stroke(); };
      for (let i = -1; i <= n; i++) { const x = (i * W) / n, st = W / n; for (const m of [0, 1]) { const q = (v) => (m ? 1 - v : v), o = m ? st * 0.5 : 0; line(wet ? 13 : 9, [x + o, q(0.02)], [x + o + st * 0.9, q(0.2)], [x + o + st * 1.5, q(0.44)]); line(wet ? 8 : 5, [x + o + st * 0.5, q(0.02)], [x + o + st * 1.05, q(0.15)]); } }
      g.fillStyle = "#060607"; for (const v of wet ? [0.27, 0.5, 0.73] : [0.33, 0.67]) g.fillRect(0, T0 + v * TH - (wet ? 7 : 4), W, wet ? 14 : 8);
    } else if (grooves) { g.fillStyle = "#08090A"; for (const q of [0.38, 0.46, 0.54, 0.62]) g.fillRect(0, H * q - 5, W, 10); }
    for (const [v0, dir] of [[0.7, 1], [0.3, -1]]) {
      const y = (t) => H * (v0 + dir * t * 0.3); // t: 0 at the shoulder, 1 at the rim
      g.fillStyle = "rgba(255,255,255,.05)"; for (const t of [0.16, 0.9]) g.fillRect(0, y(t) - 1, W, 2); // (moulded ribs)
      for (let k = 0; k < 2; k++) {
        const x0 = (k * W) / 2, half = W / 2;
        // the coloured ring, broken twice each half for the lettering
        g.fillStyle = compound; for (const [a, b] of [[0.0, 0.2], [0.55, 0.62], [0.93, 1.0]]) g.fillRect(x0 + a * half, Math.min(y(0.43), y(0.6)), (b - a) * half, Math.abs(y(0.6) - y(0.43)));
        const put = (t, u, size, col, wide) => { g.save(); g.translate(x0 + u * half, y(0.515)); if (dir > 0) g.scale(1, 1); else g.scale(-1, -1); g.scale(wide, 1); g.fillStyle = col; g.font = `italic 700 ${size}px BC`; g.textAlign = "center"; g.textBaseline = "middle"; g.fillText(t, 0, 3); g.restore(); };
        put("APEXA", 0.375, 78, compound, 2.1); put(word, 0.775, 56, "#E9EAEC", 1.8);
      }
    }
  });
  return (tyreTex[key] = tex(c));
}

function helmetMap(a, b) {
  return tex(canvas(512, 256, (g, w, h) => {
    g.fillStyle = "#F3F3F3"; g.fillRect(0, 0, w, h);
    g.fillStyle = a; g.fillRect(0, h * 0.18, w, h * 0.12); g.fillRect(0, h * 0.62, w, h * 0.3);
    g.fillStyle = b; for (let k = 0; k < 6; k++) { g.beginPath(); g.moveTo(k * w / 6, h * 0.62); g.lineTo(k * w / 6 + 40, h * 0.62); g.lineTo(k * w / 6 + 10, h * 0.92); g.lineTo(k * w / 6 - 30, h * 0.92); g.fill(); }
  }));
}

// The livery: a picture of each side of the car, seen square on. u from z (-3 at the back … 3.3 at the front); the top
// half of the picture (v 0.5–1) is the car's left side, the bottom half (v 0–0.5) its right, each from the ground up to
// 1.3 m, so lettering reads the right way round on both. sideUV() below gives a mesh these coordinates.
const LZ0 = -3, LZ1 = 3.3, LY = 1.3;
const SPONSORS = ["NORTHWIND", "ARCLIGHT", "TIDELINE", "QUILLON", "BLUEFERN", "SUMMIT AIR"]; // (made up)
const lum = (c) => { const n = parseInt(c.slice(1), 16); return (0.3 * (n >> 16) + 0.59 * ((n >> 8) & 255) + 0.11 * (n & 255)) / 255; };
const mixC = (a, b, t) => { const A = parseInt(a.slice(1), 16), B = parseInt(b.slice(1), 16), f = (sh) => Math.round(((A >> sh) & 255) * (1 - t) + ((B >> sh) & 255) * t); return "#" + [16, 8, 0].map((sh) => f(sh).toString(16).padStart(2, "0")).join(""); };
function liveryMap({ body, accent, stripe, style = "split", team = "", W = 4096, H = 2048 }) {
  const K = "#0C0D0F";
  return tex(canvas(W, H, (g) => {
    const kx = W / (LZ1 - LZ0), ky = H / 2 / LY;
    for (const k of [0, 1]) {
      g.save(); g.beginPath(); g.rect(0, (k * H) / 2, W, H / 2); g.clip();
      const X = (z) => (z - LZ0) * kx, Y = (y) => (k + 1) * H / 2 - y * ky;
      const poly = (pts, col) => { g.beginPath(); pts.forEach(([z, y], i) => (i ? g.lineTo(X(z), Y(y)) : g.moveTo(X(z), Y(y)))); g.closePath(); g.fillStyle = col; g.fill(); };
      const under = (fn, col, off = 0) => { const p = []; for (let z = LZ0; z <= LZ1 + 0.01; z += 0.03) p.push([z, fn(z) + off]); poly([...p, [LZ1, -0.1], [LZ0, -0.1]], col); };
      const over = (fn, col, z0 = LZ0, z1 = LZ1) => { const p = []; for (let z = z0; z <= z1 + 0.01; z += 0.03) p.push([z, fn(z)]); poly([...p, [z1, 1.4], [z0, 1.4]], col); };
      const slash = (z, w, lean, col, y0 = 0, y1 = 1.3) => poly([[z + y0 * lean, y0], [z + w + y0 * lean, y0], [z + w + y1 * lean, y1], [z + y1 * lean, y1]], col); // (a slanted band)
      const sm = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
      // the bare carbon at the bottom, as on the real cars (paint is weight): low along the nose, sweeping up at the back
      const sill = (z) => 0.27 + 0.06 * sm(0.4, -0.6, z) + 0.13 * sm(-0.7, -1.7, z) - 0.05 * sm(1.6, 2.8, z);
      g.fillStyle = body; g.fillRect(0, (k * H) / 2, W, H / 2);
      if (style === "split") {
        // the second colour sweeps up from under the sidepod over the back of the engine cover
        const f = (z) => 0.3 + 0.78 * sm(-0.35, -1.75, z);
        under(f, stripe, 0.022); under(f, accent); poly([[2.2, 0], [2.36, 0.6], [2.42, 0.6], [2.26, 0]], stripe); poly([[2.36, 0], [2.52, 0.7], [3.3, 0.7], [3.3, 0]], accent);
      } else if (style === "stripe") {
        // one broad band along the car, rising towards the back, edged thinly
        const m = (z) => 0.545 - 0.085 * z + 0.02 * z * z; const f = (z) => m(z) + 0.075, h = (z) => m(z) - 0.02;
        g.save(); under(f, stripe, 0.014); under(f, accent); under(h, body); g.restore();
        slash(-2.05, 0.42, 0.55, accent, 0.4); slash(-1.6, 0.05, 0.55, accent, 0.4);
      } else if (style === "fade") {
        // the body colour breaks up into shards towards the back
        const n = 13; for (let i = 0; i < n; i++) { const z = -0.55 - i * 0.12; slash(z - 0.02 - i * 0.011, 0.02 + i * 0.011, 0.5, mixC(body, accent, Math.min(1, 0.25 + i / n))); } slash(-4.2, 2.12, 0.5, accent);
        slash(1.95, 0.035, -0.6, accent); slash(2.03, 0.09, -0.6, accent);
      } else if (style === "chevron") {
        // sharp blocks of the second colour behind the sidepod and at the nose, with one stripe between
        poly([[-0.7, 0], [-1.15, 0.52], [-0.75, 1.3], [-3, 1.3], [-3, 0]], accent); poly([[-0.62, 0], [-1.07, 0.52], [-0.67, 1.3], [-0.6, 1.3], [-1.0, 0.52], [-0.55, 0]], stripe);
        poly([[1.75, 0], [2.0, 0.5], [2.1, 0.5], [1.85, 0]], stripe); poly([[1.92, 0], [2.17, 0.5], [2.17, 0.9], [3.3, 0.9], [3.3, 0]], accent);
      } else {
        // "dual": the front in one colour, the back in the other, cut on a slant
        poly([[-0.05, 1.3], [-0.75, 0], [-3, 0], [-3, 1.3]], accent); poly([[-0.05, 1.3], [-0.75, 0], [-0.68, 0], [0.02, 1.3]], stripe);
        slash(1.98, 0.05, -0.5, stripe); slash(2.06, 1.6, -0.5, accent);
      }
      under(sill, K); // bare carbon
      // lettering: which colour shows on what's underneath
      const at = (z, y) => { const d = g.getImageData(Math.round(X(z)), Math.round(Y(y)), 1, 1).data; return "#" + [d[0], d[1], d[2]].map((v) => v.toString(16).padStart(2, "0")).join(""); };
      const ink = (z, y) => (lum(at(z, y)) > 0.52 ? "#101114" : "#F5F6F7");
      const text = (t, z, y, h, { col = ink(z, y), font = "700 {s}px BC", italic = false, gap = 0, wide = 1 } = {}) => {
        const s = h * ky * 1.38; g.save(); g.translate(X(z), Y(y)); g.scale((k ? 1 : -1) * (kx / ky) * wide, 1); g.fillStyle = col; g.textAlign = "center"; g.textBaseline = "alphabetic"; g.font = (italic ? "italic " : "") + font.replace("{s}", s.toFixed(1));
        if (gap && "letterSpacing" in g) g.letterSpacing = (gap * s).toFixed(1) + "px"; g.fillText(t, 0, h * ky * 0.5); const w = g.measureText(t).width; if ("letterSpacing" in g) g.letterSpacing = "0px"; g.restore(); return (w * wide) / ky; };
      // (each sponsor has its own small mark)
      const logo = (name, z, y, h) => {
        const col = ink(z, y), dir = k ? 1 : -1;
        const mark = (dz, fn) => { g.save(); g.translate(X(z + dz * dir), Y(y)); g.scale(dir * kx, -ky); g.fillStyle = g.strokeStyle = col; fn(h); g.restore(); };
        const tri = (a) => { g.beginPath(); a.forEach(([u, v], i) => (i ? g.lineTo(u, v) : g.moveTo(u, v))); g.closePath(); g.fill(); };
        if (name === "NORTHWIND") { const w = text(name, z, y, h * 0.8, { col, gap: 0.06, font: "600 {s}px B", wide: 0.9 }); mark(-w / 2 - h * 0.9, (q) => { tri([[0, -q / 2], [0, q / 2], [q * 0.55, 0]]); tri([[-q * 0.45, -q / 2], [-q * 0.45, q / 2], [q * 0.05, 0]]); }); }
        else if (name === "ARCLIGHT") { const w = text(name, z, y, h, { col, italic: true }); mark(0, (q) => { g.fillRect(-w / 2, -q * 0.78, w, q * 0.13); }); }
        else if (name === "TIDELINE") { text(name.toLowerCase(), z, y, h * 1.05, { col, font: "600 {s}px B", wide: 0.95 }); }
        else if (name === "QUILLON") { const w = text(name, z, y, h * 0.92, { col, gap: 0.12 }); mark(0, (q) => { g.lineWidth = q * 0.11; g.strokeRect(-w / 2 - q * 0.35, -q * 0.85, w + q * 0.7, q * 1.7); }); }
        else if (name === "BLUEFERN") { const w = text(name, z, y, h * 0.85, { col, font: "600 {s}px B", wide: 0.85 }); mark(-w / 2 - h * 0.7, (q) => { for (const [r, a] of [[0.5, 0], [0.34, 0.5]]) { g.beginPath(); g.ellipse(0, a * q * 0.2, q * r * 0.55, q * r, -0.5, 0, 7); g.globalAlpha = a ? 0.55 : 1; g.fill(); } }); }
        else { const w = text(name, z, y, h * 0.85, { col, font: "600 {s}px B", gap: 0.02, wide: 0.9 }); mark(-w / 2 - h * 0.85, (q) => { tri([[-q * 0.6, -q / 2], [0, q / 2], [q * 0.2, q * 0.12], [-q * 0.1, -q / 2]]); tri([[q * 0.05, -q / 2], [q * 0.3, 0.02], [q * 0.6, -q / 2]]); }); }
      };
      if (team) {
        const n = [...team].reduce((a, c) => a + c.charCodeAt(0), 0), sp = (i) => SPONSORS[(n + i) % SPONSORS.length];
        text(team, -0.4, 0.475, 0.1, { italic: true, gap: 0.03 });   // on the sidepod
        logo(sp(0), -1.16, 0.74, 0.066);                             // on the engine cover
        logo(sp(1), 1.62, 0.445, 0.045);                               // along the nose
        logo(sp(2), 0.8, 0.5, 0.036);                                 // on the chassis, ahead of the sidepod
        text(team, -2.65, 0.9, 0.05, { italic: true, gap: 0.04 });   // the rear wing's end
        logo(sp(3), -2.65, 0.81, 0.028);
      }
      // the joints between the panels, and their fasteners
      g.strokeStyle = "rgba(0,0,0,.42)"; g.lineWidth = Math.max(1, W / 2048); const seam = (pts) => { g.beginPath(); pts.forEach(([z, y], i) => (i ? g.lineTo(X(z), Y(y)) : g.moveTo(X(z), Y(y)))); g.stroke(); };
      seam([[1.24, 0.2], [1.27, 0.7]]); seam([[-0.52, 0.66], [-0.6, 1.1]]); seam([[-1.72, 0.3], [-1.68, 1.0]]); seam([[-0.52, 0.655], [-1.1, 0.62], [-1.72, 0.5]]); seam([[2.18, 0.1], [2.2, 0.5]]);
      g.fillStyle = "rgba(0,0,0,.5)"; for (const [z, y] of [[1.22, 0.36], [1.225, 0.46], [1.235, 0.56], [1.285, 0.38], [1.295, 0.52], [-0.56, 0.72], [-0.575, 0.82], [-1.0, 0.645], [-1.35, 0.6], [-1.65, 0.56], [-1.66, 0.44], [-1.66, 0.68]]) { g.beginPath(); g.ellipse(X(z), Y(y), 0.006 * kx, 0.006 * ky, 0, 0, 7); g.fill(); }
      g.restore();
    }
  }));
}
// gives a mesh the livery's coordinates: which side of the car each triangle is on decides which half of the picture it
// uses (points in the middle of the car are doubled, one for each side)
// (thin plates, like the wing's ends, go by which way each face looks, so the lettering is right on both faces)
export function sideUV(geo, dx = 0, dy = 0, dz = 0, flat = false) {
  if (geo.userData.sided) return geo;
  const p = geo.attributes.position, n = geo.attributes.normal, ix = geo.index ? geo.index.array : Array.from({ length: p.count }, (_, i) => i), map = new Map(), P = [], N = [], U = [], I = [];
  for (let t = 0; t < ix.length; t += 3) {
    const side = (flat ? n.getX(ix[t]) + n.getX(ix[t + 1]) + n.getX(ix[t + 2]) : p.getX(ix[t]) + p.getX(ix[t + 1]) + p.getX(ix[t + 2]) + 3 * dx) >= 0 ? 0 : 1;
    for (let k = 0; k < 3; k++) { const v = ix[t + k], key = v * 2 + side; let o = map.get(key); if (o == null) { o = P.length / 3; map.set(key, o); P.push(p.getX(v), p.getY(v), p.getZ(v)); N.push(n.getX(v), n.getY(v), n.getZ(v)); U.push((p.getZ(v) + dz - LZ0) / (LZ1 - LZ0), (Math.min(LY, Math.max(0, p.getY(v) + dy)) / LY + (side ? 0 : 1)) / 2); } I.push(o); }
  }
  const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(P, 3)); g.setAttribute("normal", new THREE.Float32BufferAttribute(N, 3)); g.setAttribute("uv", new THREE.Float32BufferAttribute(U, 2)); g.setIndex(I); g.userData.uvDone = g.userData.sided = true; return g;
}
function decal(text, { color = "#FFFFFF", w = 512, h = 128, font = "700 100px BC", italic = false, align = "center", bg = null } = {}) {
  const c = canvas(w, h, (g) => { if (bg) { g.fillStyle = bg; g.fillRect(0, 0, w, h); } g.fillStyle = color; g.font = (italic ? "italic " : "") + font; g.textAlign = align; g.textBaseline = "middle"; g.fillText(text, align === "center" ? w / 2 : 8, h / 2 + 4); });
  const t = tex(c); return new THREE.MeshStandardMaterial({ map: t, transparent: true, roughness: 0.4, polygonOffset: true, polygonOffsetFactor: -4, depthWrite: false });
}

// ---------- geometry helpers ----------
const CR = (a, b, c, d, t) => 0.5 * (2 * b + (-a + c) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (-a + 3 * b - 3 * c + d) * t * t * t);
const DEF = { x: 0, n: 3, bw: 1, tw: 1 };
function smooth(keys, per = 6) {
  keys = keys.map((k) => ({ ...DEF, ...k })); const f = Object.keys(keys[0]), out = [];
  for (let i = 0; i < keys.length - 1; i++) for (let j = 0; j < per; j++) { const t = j / per, o = {}; const a = keys[Math.max(i - 1, 0)], b = keys[i], c = keys[i + 1], d = keys[Math.min(i + 2, keys.length - 1)]; for (const k of f) o[k] = CR(a[k], b[k], c[k], d[k], t); out.push(o); }
  out.push(keys[keys.length - 1]); return out;
}
function ring(s, R) {
  const pts = [], e = 2 / s.n;
  for (let k = 0; k < R; k++) {
    const a = (k / R) * Math.PI * 2 - Math.PI / 2, c = Math.cos(a), sn = Math.sin(a);
    let x = Math.sign(c) * Math.abs(c) ** e * (s.w / 2);
    x *= sn < 0 ? 1 - (1 - s.bw) * Math.abs(sn) ** 0.8 : 1 - (1 - s.tw) * sn ** 0.8;
    pts.push([x + s.x, s.yc + (sn >= 0 ? s.ht : s.hb) * Math.sign(sn) * Math.abs(sn) ** e]);
  }
  return pts;
}
// (hole: leaves out the triangles whose middle is in it; snap: instead moves the points inside it out to its edge, for a clean opening)
function loft(keys, { R = 64, per = 6, uvFn = null, hole = null, snap = null, capStart = true, capEnd = true } = {}) {
  const secs = smooth(keys, per), pos = [], idx = [];
  for (const s of secs) for (const [x, y] of ring(s, R)) pos.push(x, y, s.z);
  const inside = snap ? secs.flatMap((_, j) => Array.from({ length: R }, (_, k) => { const i = (j * R + k) * 3; return !!snap(pos[i], pos[i + 1], pos[i + 2]); })) : null;
  if (snap) inside.forEach((q, i) => { if (q) [pos[i * 3], pos[i * 3 + 1], pos[i * 3 + 2]] = snap(pos[i * 3], pos[i * 3 + 1], pos[i * 3 + 2]); });
  for (let j = 0; j < secs.length - 1; j++) for (let k = 0; k < R; k++) { const a = j * R + k, b = j * R + ((k + 1) % R), c = a + R, d = b + R; if (inside) { if (!(inside[a] && inside[b] && inside[c])) idx.push(a, b, c); if (!(inside[b] && inside[c] && inside[d])) idx.push(b, d, c); continue; } if (hole) { let cx = 0, cy = 0, cz = 0; for (const v of [a, b, c, d]) { cx += pos[v * 3] / 4; cy += pos[v * 3 + 1] / 4; cz += pos[v * 3 + 2] / 4; } if (hole(cx, cy, cz)) continue; } idx.push(a, b, c, b, d, c); }
  const cap = (j, front) => { const ci = pos.length / 3, s = secs[j]; pos.push(s.x, s.yc + (s.ht - s.hb) / 2, s.z); for (let k = 0; k < R; k++) { const a = j * R + k, b = j * R + ((k + 1) % R); front ? idx.push(ci, a, b) : idx.push(ci, b, a); } };
  if (capStart) cap(0, false); if (capEnd) cap(secs.length - 1, true);
  const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); g.setIndex(idx);
  const uv = []; for (let i = 0; i < pos.length; i += 3) uv.push(...(uvFn ? uvFn(pos[i], pos[i + 1], pos[i + 2]) : [(pos[i + 2] - LZ0) / (LZ1 - LZ0), pos[i + 1] / LY]));
  g.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); g.computeVertexNormals(); return g;
}
// a wing element: stations across the span, each an airfoil section with its own height, chord and pitch
function wing(stations, { P = 12, camber = 0.05 } = {}) {
  const loop = []; for (let i = 0; i <= P; i++) loop.push([(1 - Math.cos((Math.PI * i) / P)) / 2, 1]); for (let i = P - 1; i >= 1; i--) loop.push([(1 - Math.cos((Math.PI * i) / P)) / 2, -1]);
  const M = loop.length, pos = [], uv = [], idx = [];
  const th = (u, t) => 5 * t * (0.2969 * Math.sqrt(u) - 0.126 * u - 0.3516 * u * u + 0.2843 * u ** 3 - 0.1036 * u ** 4);
  for (const s of stations) for (const [u, side] of loop) {
    const zl = -u * s.c, yl = (-camber * Math.sin(Math.PI * u) + side * th(u, s.t ?? 0.1)) * s.c;
    const ca = Math.cos(s.a), sa = Math.sin(s.a), dy = yl * ca - zl * sa, dz = zl * ca + yl * sa, ro = s.roll ?? 0;
    pos.push(s.x + dy * Math.sin(ro), s.y + dy * Math.cos(ro), s.z + dz); uv.push((s.x + s.y) * 10, u * s.c * 10);
  }
  for (let j = 0; j < stations.length - 1; j++) for (let k = 0; k < M; k++) { const a = j * M + k, b = j * M + ((k + 1) % M), c = a + M, d = b + M; idx.push(a, b, c, b, d, c); }
  for (const j of [0, stations.length - 1]) { const ci = pos.length / 3; let cx = 0, cy = 0, cz = 0; for (let k = 0; k < M; k++) { cx += pos[(j * M + k) * 3]; cy += pos[(j * M + k) * 3 + 1]; cz += pos[(j * M + k) * 3 + 2]; } pos.push(cx / M, cy / M, cz / M); uv.push(0, 0); for (let k = 0; k < M; k++) idx.push(ci, j * M + k, j * M + ((k + 1) % M)); }
  const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); g.setIndex(idx); g.computeVertexNormals(); g.userData.uvDone = true; return g;
}
export function boxUV(geo, k = 10) {
  if (geo.userData.uvDone) return geo; if (!geo.attributes.normal) geo.computeVertexNormals();
  const p = geo.attributes.position, n = geo.attributes.normal, uv = [];
  for (let i = 0; i < p.count; i++) { const ax = Math.abs(n.getX(i)), ay = Math.abs(n.getY(i)), az = Math.abs(n.getZ(i)); const x = p.getX(i), y = p.getY(i), z = p.getZ(i); uv.push(...(ax >= ay && ax >= az ? [z * k, y * k] : ay >= az ? [x * k, z * k] : [x * k, y * k])); }
  geo.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); geo.userData.uvDone = true; return geo;
}
const span = (x0, x1, n, fn) => { const out = []; for (let i = 0; i <= n; i++) { const x = x0 + ((x1 - x0) * i) / n; out.push({ x, ...fn(x) }); } return out; };
function plate(pts, depth) { const s = new THREE.Shape(); s.moveTo(pts[0][0], pts[0][1]); for (const p of pts.slice(1)) s.lineTo(p[0], p[1]); const g = new THREE.ExtrudeGeometry(s, { depth, bevelEnabled: true, bevelSize: 0.004, bevelThickness: 0.003, bevelSegments: 1, curveSegments: 12 }); g.translate(0, 0, -depth / 2); g.rotateY(-Math.PI / 2); return g; } // shape in (z, y), thickness along x

// an oval tube along a path (halo, struts): a = half-width sideways, b = half-height
function sweep(points, a, b, segs = 64, rs = 14) {
  const curve = new THREE.CatmullRomCurve3(points), pos = [], idx = [], up = new THREE.Vector3(0, 1, 0);
  for (let i = 0; i <= segs; i++) {
    const t = i / segs, p = curve.getPointAt(t), T = curve.getTangentAt(t);
    let side = new THREE.Vector3().crossVectors(T, up); if (side.lengthSq() < 1e-6) side.set(1, 0, 0); side.normalize();
    const nrm = new THREE.Vector3().crossVectors(side, T).normalize();
    for (let k = 0; k < rs; k++) { const q = (k / rs) * Math.PI * 2; pos.push(p.x + side.x * a * Math.cos(q) + nrm.x * b * Math.sin(q), p.y + side.y * a * Math.cos(q) + nrm.y * b * Math.sin(q), p.z + side.z * a * Math.cos(q) + nrm.z * b * Math.sin(q)); }
  }
  for (let i = 0; i < segs; i++) for (let k = 0; k < rs; k++) { const A = i * rs + k, B = i * rs + ((k + 1) % rs), C = A + rs, D = B + rs; idx.push(A, C, B, B, C, D); }
  for (const [i, f] of [[0, 1], [segs, 0]]) { const ci = pos.length / 3, p = curve.getPointAt(i / segs); pos.push(p.x, p.y, p.z); for (let k = 0; k < rs; k++) f ? idx.push(ci, i * rs + k, i * rs + ((k + 1) % rs)) : idx.push(ci, i * rs + ((k + 1) % rs), i * rs + k); }
  const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); g.setIndex(idx); g.computeVertexNormals(); return g;
}
// joins plain meshes' shapes into one (position + normal only)
export function join(geos) {
  const P = [], N = [], I = []; for (const g of geos) { const o = P.length / 3; if (!g.attributes.normal) g.computeVertexNormals(); P.push(...g.attributes.position.array); N.push(...g.attributes.normal.array); if (g.index) for (const i of g.index.array) I.push(i + o); else for (let i = 0; i < g.attributes.position.count; i++) I.push(i + o); }
  const q = new THREE.BufferGeometry(); q.setAttribute("position", new THREE.Float32BufferAttribute(P, 3)); q.setAttribute("normal", new THREE.Float32BufferAttribute(N, 3)); q.setAttribute("uv", new THREE.Float32BufferAttribute(new Float32Array((P.length / 3) * 2), 2)); q.setIndex(I); return q;
}
// a tube whose section changes along the way: sec(t) gives [half-width, half-height, (optional) push up] for t 0..1
export function tube(points, sec, segs = 64, rs = 16) {
  const curve = new THREE.CatmullRomCurve3(points, false, "centripetal"), pos = [], idx = [], up = new THREE.Vector3(0, 1, 0);
  for (let i = 0; i <= segs; i++) {
    const t = i / segs, p = curve.getPointAt(t), T = curve.getTangentAt(t), [a, b, lift = 0] = sec(t);
    let side = new THREE.Vector3().crossVectors(T, up); if (side.lengthSq() < 1e-6) side.set(1, 0, 0); side.normalize();
    const nrm = new THREE.Vector3().crossVectors(side, T).normalize();
    for (let k = 0; k < rs; k++) { const q = (k / rs) * Math.PI * 2, c = Math.cos(q) * a, d = Math.sin(q) * b + lift; pos.push(p.x + side.x * c + nrm.x * d, p.y + side.y * c + nrm.y * d, p.z + side.z * c + nrm.z * d); }
  }
  for (let i = 0; i < segs; i++) for (let k = 0; k < rs; k++) { const A = i * rs + k, B = i * rs + ((k + 1) % rs), C = A + rs, D = B + rs; idx.push(A, C, B, B, C, D); }
  for (const [i, f] of [[0, 1], [segs, 0]]) { const ci = pos.length / 3, p = curve.getPointAt(i / segs); pos.push(p.x, p.y, p.z); for (let k = 0; k < rs; k++) f ? idx.push(ci, i * rs + k, i * rs + ((k + 1) % rs)) : idx.push(ci, i * rs + ((k + 1) % rs), i * rs + k); }
  const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); g.setIndex(idx); g.computeVertexNormals(); return g;
}
// a front wing cascade: each flap starts just above and slightly ahead of the trailing edge of the one below,
// so the slot gaps stay tight; outboard, every element turns up harder and curls into the endplate
function cascade(W, { z0, chords = [0.34, 0.17, 0.13, 0.1], baseY = 0.07, rise = 0.05, sweepBack = 0.13, a0 = 0.05, step = 0.3, stepOut = 0.2, open = [0, 0, 0, 0], from = [0, 0, 0.12, 0.13], N = 44 }) {
  const els = chords.map(() => []);
  for (let i = 0; i <= N; i++) {
    const x = -W + (2 * W * i) / N, rr = Math.min(1, Math.abs(x) / W), r = Math.max(0, (Math.abs(x) - 0.22) / (W - 0.22));
    let y = baseY + rise * rr * rr, z = z0 - sweepBack * rr * rr, a = a0 + 0.07 * rr;
    for (let k = 0; k < chords.length; k++) {
      const c = chords[k] * (1 - 0.18 * rr) * (k ? 1 : 1 - 0.1 * r);
      els[k].push({ x, y, z, c, a, t: k ? 0.065 : 0.075 });
      const teZ = z - c * Math.cos(a), teY = y + c * Math.sin(a);
      z = teZ + 0.028; y = teY + 0.012;
      a += (step + stepOut * r ** 1.5) * (1 - (open[k + 1] ?? 0));
    }
  }
  return els.map((st, k) => from[k] ? [st.filter((p) => p.x <= -from[k]), st.filter((p) => p.x >= from[k])] : [st]);
}
// a rear wing whose tips roll down 90° and carry on down to form the endplates (2022+ shape)
function rollWing(W, { y0, z, c, a, R = 0.11, drop = 0.24, flatTip = true, n = 18 }) {
  const st = [];
  const push = (x, y, roll, f) => st.push({ x, y, z, c, a: flatTip ? a * (1 - f) + 0.02 * f : a, roll, t: 0.09 });
  for (const sgn of [-1, 1]) {
    const part = [];
    for (let k = 0; k <= 4; k++) { const f = k / 4; part.push([sgn * W, y0 - R - drop * (1 - f), sgn * Math.PI / 2, 1]); }
    for (let k = 1; k <= 8; k++) { const th = (Math.PI / 2) * (1 - k / 8); part.push([sgn * (W - R + R * Math.sin(th)), y0 - R + R * Math.cos(th), sgn * th, th / (Math.PI / 2)]); }
    if (sgn < 0) part.forEach((q) => push(...q));
    else { for (let k = 1; k < n; k++) { const x = -(W - R) + (2 * (W - R) * k) / n; push(x, y0, 0, 0); } part.reverse().forEach((q) => push(...q)); }
  }
  return st;
}

export { loft, wing, sweep, cascade, rollWing, plate, ring, DEF, tex, canvas, decal, liveryMap, tyreMap, helmetMap, carbonMatte, span, smooth };
