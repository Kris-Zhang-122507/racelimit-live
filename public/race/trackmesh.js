// Builds the 3D circuit from the track data: asphalt, white lines, kerbs, run-off, barriers
// (Tecpro rows that squash and stay dented when you hit them, armco, the pit wall), catch fencing,
// terrain that follows the track's height, trees, grandstands, the pit lane and garages, the
// start gantry and brake boards. Everything is generated, nothing is downloaded.
import * as THREE from "three";
import { RoundedBoxGeometry } from "three/addons/geometries/RoundedBoxGeometry.js";
import { addProps } from "./trackprops.js?v=mycy0kom";
import { pitKit, pitBuilding, pitStand, heap } from "./pits.js?v=mycy0kom";
import { TEAMS } from "./car.js?v=mycy0kom";
import { prepareMap, settleWater, buildMap } from "./trackworld.js?v=mycy0kom";
import { pointInPoly as inPoly } from "./trackworld.js?v=mycy0kom";
import { stand, standMaterials, Kit } from "./stands.js?v=mycy0kom";
import { keepFree } from "./landmarks.js?v=mycy0kom";
import { farLand } from "./farland.js?v=mycy0kom";

const smoothstep = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
let seed = 7; const rnd = () => { seed = (seed * 16807) % 2147483647; return seed / 2147483647; };

// ---------- generated textures ----------
function canvas(w, h, draw) { const c = document.createElement("canvas"); c.width = w; c.height = h; draw(c.getContext("2d"), w, h); return c; }
function tex(c, srgb = true) { const t = new THREE.CanvasTexture(c); t.wrapS = t.wrapT = THREE.RepeatWrapping; if (srgb) t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8; return t; }
function normalFrom(height, w, h, strength) {
  return canvas(w, h, (g) => { const img = g.createImageData(w, h); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = y * w + x, l = height[y * w + ((x - 1 + w) % w)], r = height[y * w + ((x + 1) % w)], u = height[((y - 1 + h) % h) * w + x], d = height[((y + 1) % h) * w + x]; const nx = (l - r) * strength, ny = (u - d) * strength, n = Math.hypot(nx, ny, 1); img.data[i * 4] = (nx / n * 0.5 + 0.5) * 255; img.data[i * 4 + 1] = (ny / n * 0.5 + 0.5) * 255; img.data[i * 4 + 2] = (1 / n * 0.5 + 0.5) * 255; img.data[i * 4 + 3] = 255; } g.putImageData(img, 0, 0); });
}
function textures() {
  const AW = 512, agg = new Float32Array(AW * AW).map(() => Math.random() ** 3);
  const asphalt = tex(canvas(AW, AW, (g) => { const img = g.createImageData(AW, AW); for (let i = 0; i < AW * AW; i++) { const x = i % AW, rub = Math.exp(-(((x / AW) - 0.5) ** 2) / 0.03) * 16; const v = 62 + agg[i] * 66 - rub + (Math.random() - 0.5) * 10; img.data[i * 4] = v; img.data[i * 4 + 1] = v + 1; img.data[i * 4 + 2] = v + 4; img.data[i * 4 + 3] = 255; } g.putImageData(img, 0, 0); }));
  const asphaltN = tex(normalFrom(agg, AW, AW, 2.2), false);
  const kerb = tex(canvas(128, 512, (g, w, h) => { g.fillStyle = "#C8161A"; g.fillRect(0, 0, w, h / 2); g.fillStyle = "#F1F1EE"; g.fillRect(0, h / 2, w, h / 2); for (let i = 0; i < 1200; i++) { g.fillStyle = `rgba(30,30,30,${Math.random() * 0.16})`; g.fillRect(Math.random() * w, Math.random() * h, 1 + Math.random() * 4, 1 + Math.random() * 10); } g.fillStyle = "rgba(0,0,0,.35)"; g.fillRect(0, h / 2 - 2, w, 3); g.fillRect(0, h - 2, w, 2); }));
  const grassH = new Float32Array(256 * 256).map(() => Math.random());
  const grass = tex(canvas(256, 256, (g, w, h) => { const img = g.createImageData(w, h); for (let i = 0; i < w * h; i++) { const y = Math.floor(i / w), stripe = Math.floor(y / 64) % 2 ? 3 : -2, n = (grassH[i] - 0.5) * 22; img.data[i * 4] = 60 + n * 0.6 + stripe * 0.5; img.data[i * 4 + 1] = 106 + n + stripe; img.data[i * 4 + 2] = 46 + n * 0.4; img.data[i * 4 + 3] = 255; } g.putImageData(img, 0, 0); }));
  const grassN = tex(normalFrom(grassH, 256, 256, 2.5), false);
  const runoff = tex(canvas(256, 256, (g, w, h) => { const img = g.createImageData(w, h); for (let i = 0; i < w * h; i++) { const v = (Math.random() - 0.5) * 16 + agg[i] * 22; img.data[i * 4] = 64 + v; img.data[i * 4 + 1] = 76 + v; img.data[i * 4 + 2] = 88 + v; img.data[i * 4 + 3] = 255; } g.putImageData(img, 0, 0); }));
  // (catch fencing: a fine mesh of wire on steel cables, 3 m of it; it used to be drawn with half-metre holes)
  const fence = tex(canvas(512, 512, (g) => { g.strokeStyle = "rgba(168,173,179,1)"; g.lineWidth = 3.4; for (let k = -512; k < 1024; k += 32) { g.beginPath(); g.moveTo(k, 0); g.lineTo(k + 512, 512); g.stroke(); g.beginPath(); g.moveTo(k + 512, 0); g.lineTo(k, 512); g.stroke(); } g.fillStyle = "rgba(146,151,157,1)"; for (const x of [2, 172, 342]) g.fillRect(x, 0, 7, 512); }));
  const needle = tex(canvas(128, 128, (g, w, h) => { g.fillStyle = "#2E4A26"; g.fillRect(0, 0, w, h); for (let i = 0; i < 1600; i++) { const x = Math.random() * w, y = Math.random() * h, l = 3 + Math.random() * 7, v = 30 + Math.random() * 60; g.strokeStyle = `rgb(${v * 0.55},${v + 20},${v * 0.45})`; g.beginPath(); g.moveTo(x, y); g.lineTo(x + (Math.random() - 0.5) * 3, y + l); g.stroke(); } }));
  // eight rows of a full grandstand, 40 m long: people shoulder to shoulder, mostly in dark and plain clothes with some of the
  // teams' colours between them, each row hiding the legs of the one behind (Unity has a finer one: RL_HD/crowd_a)
  const crowd = tex(canvas(2048, 512, (g, w, h) => {
    g.fillStyle = "#23262B"; g.fillRect(0, 0, w, h);
    const plain = ["#1B1D22", "#24282F", "#2E3440", "#3B3F45", "#1E2A3D", "#55595F", "#8B8F94", "#C9CBCC", "#E4E3DF", "#4A3F38", "#6A2B2C", "#37506E"], team = ["#C8102E", "#F28C1E", "#1F4E9A", "#0F7C79", "#F1C22E", "#2E6B45", "#EDEDED"], skin = ["#E3B998", "#CF9F7C", "#A8764F", "#6E4A34", "#EBC7A8"], hair = ["#17130F", "#2A1D13", "#4A3522", "#6E5638", "#777472"], pick = (l) => l[Math.floor(Math.random() * l.length)];
    for (let r = 0; r < 9; r++) { const y0 = r * 64 - 8; g.fillStyle = "rgba(10,12,15,.55)"; g.fillRect(0, y0 + 44, w, 26);
      for (let x = -6; x < w; x += 23 + Math.random() * 5) { if (Math.random() < 0.07) continue; const y = y0 + Math.random() * 9, c = Math.random() < 0.3 ? pick(team) : pick(plain); g.fillStyle = c; g.beginPath(); g.moveTo(x - 1, y + 84); g.lineTo(x, y + 30); g.quadraticCurveTo(x + 2, y + 22, x + 8, y + 21); g.lineTo(x + 15, y + 21); g.quadraticCurveTo(x + 21, y + 22, x + 23, y + 30); g.lineTo(x + 24, y + 84); g.fill(); g.fillStyle = "rgba(0,0,0,.2)"; g.fillRect(x - 1, y + 20, 25, 66); g.fillRect(x + 16, y + 25, 8, 60);
        const s = pick(skin); if (Math.random() < 0.16) { g.strokeStyle = s; g.lineWidth = 4; g.beginPath(); g.moveTo(x + 2, y + 32); g.lineTo(x - 2, y + 12); g.lineTo(x + 3, y + 2); g.stroke(); } g.fillStyle = s; g.beginPath(); g.ellipse(x + 11.5, y + 13, 5.6, 7.2, 0, 0, 7); g.fill(); g.fillStyle = Math.random() < 0.3 ? pick(team) : pick(hair); g.beginPath(); g.ellipse(x + 11.5, y + 9, 6.4, 5.4, 0, Math.PI, 0); g.fill(); } }
  }));
  const concrete = tex(canvas(128, 128, (g, w, h) => { const img = g.createImageData(w, h); for (let i = 0; i < w * h; i++) { const v = 168 + (Math.random() - 0.5) * 22; img.data[i * 4] = v; img.data[i * 4 + 1] = v; img.data[i * 4 + 2] = v + 3; img.data[i * 4 + 3] = 255; } g.putImageData(img, 0, 0); g.fillStyle = "rgba(0,0,0,.25)"; g.fillRect(0, 0, 2, h); }));
  const checker = tex(canvas(64, 16, (g) => { for (let x = 0; x < 64; x += 8) for (let y = 0; y < 16; y += 8) { g.fillStyle = (x + y) / 8 % 2 ? "#111" : "#F2F2F2"; g.fillRect(x, y, 8, 8); } }));
  // sand (desert and dune circuits), tree leaves, and the windows of city buildings (by day and lit at night)
  const sandH = new Float32Array(256 * 256).map(() => Math.random());
  const sand = tex(canvas(256, 256, (g, w, h) => { const img = g.createImageData(w, h); for (let i = 0; i < w * h; i++) { const n = (sandH[i] - 0.5) * 18, y = Math.floor(i / w), rip = Math.sin(y * 0.18 + Math.sin(i % w * 0.05) * 2) * 4; img.data[i * 4] = 196 + n + rip; img.data[i * 4 + 1] = 168 + n + rip; img.data[i * 4 + 2] = 124 + n * 0.8 + rip; img.data[i * 4 + 3] = 255; } g.putImageData(img, 0, 0); }));
  const sandN = tex(normalFrom(sandH, 256, 256, 1.6), false);
  const leaf = tex(canvas(128, 128, (g, w, h) => { g.fillStyle = "#3D6B2E"; g.fillRect(0, 0, w, h); for (let i = 0; i < 900; i++) { const v = 40 + Math.random() * 70; g.fillStyle = `rgb(${v * 0.6},${v + 25},${v * 0.4})`; g.beginPath(); g.ellipse(Math.random() * w, Math.random() * h, 2 + Math.random() * 3, 1 + Math.random() * 2, Math.random() * 3, 0, 7); g.fill(); } }));
  const windows = (lit) => tex(canvas(256, 512, (g, w, h) => {
    g.fillStyle = lit ? "#000" : "#B9BEC6"; g.fillRect(0, 0, w, h);
    for (let y = 8; y < h; y += 32) for (let x = 6; x < w; x += 21) { const on = Math.random(); g.fillStyle = lit ? (on < 0.55 ? `rgba(255,${200 + Math.random() * 40},${120 + Math.random() * 60},1)` : "#000") : on < 0.15 ? "#3A4656" : "#5C6B7E"; g.fillRect(x, y, 14, 20); }
  }));
  // gravel traps: stones of a few sizes and shades; the apron: plain, slightly lighter tarmac
  const GW = 256, gH = new Float32Array(GW * GW);
  const gravel = tex(canvas(GW, GW, (g, w, h) => {
    g.fillStyle = "#9A9186"; g.fillRect(0, 0, w, h);
    for (let n = 0; n < 5200; n++) {
      const x = Math.random() * w, y = Math.random() * h, r = 0.8 + Math.random() ** 2 * 3.2, v = 110 + Math.random() * 110, warm = Math.random() * 18;
      g.fillStyle = `rgb(${v + warm},${v + warm * 0.6},${v - 6})`; g.beginPath(); g.ellipse(x, y, r, r * (0.6 + Math.random() * 0.4), Math.random() * 3, 0, 7); g.fill();
      for (let yy = Math.max(0, Math.floor(y - r)); yy < Math.min(h, y + r); yy++) for (let xx = Math.max(0, Math.floor(x - r)); xx < Math.min(w, x + r); xx++) { const d = Math.hypot(xx - x, yy - y) / r; if (d < 1) gH[yy * w + xx] = Math.max(gH[yy * w + xx], Math.sqrt(1 - d * d) * (0.5 + r / 8)); }
    }
  }));
  const gravelN = tex(normalFrom(gH, GW, GW, 3.2), false);
  const apron = tex(canvas(256, 256, (g, w, h) => { const img = g.createImageData(w, h); for (let i = 0; i < w * h; i++) { const v = 84 + agg[i] * 50 + (Math.random() - 0.5) * 10; img.data[i * 4] = v; img.data[i * 4 + 1] = v + 1; img.data[i * 4 + 2] = v + 3; img.data[i * 4 + 3] = 255; } g.putImageData(img, 0, 0); }));
  return { gravel, gravelN, apron, asphalt, asphaltN, kerb, grass, grassN, runoff, fence, needle, crowd, concrete, checker, sand, sandN, leaf, windowsDay: windows(false), windowsNight: windows(true) };
}

// (materials the Unity export classifies by name: rl_ground_* get colliders and a surface type)
const named = (n, m) => { m.name = n; return m; };
export function buildCircuit(tr, scene, { profile, team, line } = {}) {
  const T = textures(), { N, X, Y, Z, LX, LZ, TX, TZ, dist, kerb } = tr, half = tr.half;
  const at = tr.wrap, W = tr.wall, WT = tr.wallType, pit = tr.pit;
  const sideK = (s) => (s > 0 ? 0 : 1); // +1 = left → wall[0], −1 = right → wall[1]
  const hAt = (i, o) => Y[i] + (tr.bankH ? tr.bankH(i, o) : 0); // the ground's height at offset o (+ = left) beside sample i (banked corners tilt)
  // How far each side's run-off reaches before it runs into another part of the track (the inside of a hairpin, two
  // legs side by side): it stops at the halfway line, and its height eases to the halfway height of the two legs there,
  // so two run-offs never lie over each other at different heights (in Unity the wheels ride the higher one: steps of up
  // to 65 cm at La Source) and they meet without a step. (A leg more than 5 m above or below is another level — a
  // bridge — and is left alone.)
  // (how far past the barrier's face the ground carries on: under a wall's foot, and under all of a Tecpro barrier, whose
  // rows squash up to 2 m deep. It stopped 60 cm in, so a car that went in dropped its front wheels 45 cm, and was thrown
  // up as it came back out.)
  const under = [0, 1].map((k) => Float32Array.from({ length: N }, (_, i) => { let v = 0.6; for (let d = -3; d <= 3; d++) if (WT[k][at(i + d)] === 1) v = 2.6; return v; }));
  const PR = tr.pitRoad, REACH = [new Float32Array(N), new Float32Array(N)], MEET = [new Float32Array(N).fill(NaN), new Float32Array(N).fill(NaN)];
  for (const s of [1, -1]) {
    const k = s > 0 ? 0 : 1;
    for (let i = 0; i < N; i++) {
      // (on the inside of a tight corner, no further than 85% of its radius: beyond that the rows of run-off cross over each other)
      let kk = 0; for (let w = -6; w <= 6; w++) { const q = tr.K[at(i + w)]; if ((k === 1 && q > 0) || (k === 0 && q < 0)) kk = Math.max(kk, Math.abs(q)); }
      const lim = Math.min(W[k][i] + under[k][i], kk > 0 ? Math.max(half + 1, 0.85 / kk) : Infinity); REACH[k][i] = lim;
      const pr = PR && PR.fromMain ? PR.fromMain[i] : -1;
      for (let o = half + 1; o <= lim + 0.01; o += 0.5) {
        const x = X[i] + LX[i] * s * o, z = Z[i] + LZ[i] * s * o;
        // (the pit road: the run-off stops where it starts — under it, at the track's height, it stepped up and down by up to a metre)
        if (pr >= 0) { const q = PR.nearestFrom(x, z, pr, 60), lat = (x - PR.X[q]) * PR.LX[q] + (z - PR.Z[q]) * PR.LZ[q], al = (x - PR.X[q]) * PR.TX[q] + (z - PR.Z[q]) * PR.TZ[q];
          if (Math.abs(lat) < PR.hw[q] + 0.3 && Math.abs(al) < 1.5) { REACH[k][i] = Math.max(half + 1, o + 0.3); MEET[k][i] = PR.groundY ? PR.groundY(q, lat) : PR.Y[q]; break; } }
        const n = tr.nearestGlobal(x, z, 2);
        if (!(n.i >= 0) || n.d2 >= o * o - 0.25) continue;
        let dj = Math.abs(n.i - i); dj = Math.min(dj, N - dj); if (dj <= 3) continue;
        // (rows that cross each other, on the inside of a bend: stop before they do)
        if (dj <= 30) { REACH[k][i] = Math.max(half + 1, o - 0.5); break; }
        const j = n.i, oj = (x - X[j]) * LX[j] + (z - Z[j]) * LZ[j], yj = hAt(j, oj), yi = hAt(i, s * o);
        if (Math.abs(yj - yi) > 5) continue;
        REACH[k][i] = Math.max(half + 1, o - 0.25); MEET[k][i] = (yi + yj) / 2; break;
      }
    }
  }
  tr.reach = REACH;
  // the run-off's height at offset o beside sample i: the track's ground, easing to the meeting height near another leg
  const rAt = (i, o) => {
    const k = o >= 0 ? 0 : 1, m = MEET[k][i], y = hAt(i, o); if (!(m === m)) return y;
    const e0 = half + 0.6, r = REACH[k][i], f = Math.min(1, Math.max(0, (Math.abs(o) - e0) / Math.max(1, r - e0)));
    return y + (m - hAt(i, Math.sign(o) * r)) * f * f * (3 - 2 * f);
  };
  tr.runoffY = rAt;

  // ---------- floodlights (night races, and Abu Dhabi at dusk): where the lamps are, and how brightly lit the
  // ground is anywhere — pools of light under the lamps, darker in between. The poles themselves are built
  // in trackprops.js. ----------
  const isNight = tr.cfg.time === "night", lit = isNight || tr.cfg.time === "dusk", lamps = [], lampGrid = new Map(), LG = 40;
  if (lit) {
    for (let i = 0; i < N; i += 24) for (const s of [1, -1]) {
      if ((i / 24 + (s > 0 ? 0 : 1)) % 2) continue; // staggered: each side every 48 m
      const k = sideK(s); if (WT[k][i] === 2 || tr.tunnel?.[i] > 0) continue; // not along the pit wall, nor in a tunnel
      const base = W[k][i] + (WT[k][i] === 1 ? 2.8 : WT[k][i] === 3 ? 1.3 : 2.4), reach = Math.min(4, base - half - 0.5);
      const px = X[i] + LX[i] * s * base, pz = Z[i] + LZ[i] * s * base, py = hAt(i, s * base);
      // the lamps are aimed at the track: the middle of their pool of light is on the near half of the track
      const aim = s * half * 0.35;
      lamps.push({ i, s, px, pz, py, hx: X[i] + LX[i] * s * (base - reach), hz: Z[i] + LZ[i] * s * (base - reach), hy: py + 15 + Math.min(8, (base - half) * 0.25), ax: X[i] + LX[i] * aim, az: Z[i] + LZ[i] * aim });
    }
    lamps.forEach((l, n) => { const key = Math.floor(l.ax / LG) * 100003 + Math.floor(l.az / LG); if (!lampGrid.has(key)) lampGrid.set(key, []); lampGrid.get(key).push(n); });
  }
  const lightAt = (x, z) => {
    let sum = 0; const gx = Math.floor(x / LG), gz = Math.floor(z / LG);
    for (let a = -2; a <= 2; a++) for (let b = -2; b <= 2; b++) for (const n of lampGrid.get((gx + a) * 100003 + gz + b) ?? []) { const l = lamps[n], d2 = (l.ax - x) ** 2 + (l.az - z) ** 2; sum += Math.exp(-d2 / (2 * 12 * 12)); }
    return isNight ? 0.3 + 0.95 * Math.min(1.25, sum) : 0.9 + 0.15 * Math.min(1, sum);
  };
  // vertex colours carrying that light, for a ribbon's positions (and, inside a tunnel, the gloom: `rows`
  // gives each vertex's track sample)
  const hasTunnel = tr.tunnel?.some((v) => v > 0);
  const lightUp = (g, mat, pos, rows) => {
    if (!lit && !hasTunnel && !mat.vertexColors) return; // (a material that already uses them needs them on every mesh)
    const c = new Float32Array(pos.length);
    for (let v = 0; v < pos.length; v += 3) { const L = (lit ? lightAt(pos[v], pos[v + 2]) : 1) * (rows ? 1 - 0.7 * tr.tunnel[rows[v / 3]] : 1); c[v] = L; c[v + 1] = L; c[v + 2] = L * 0.97; }
    g.setAttribute("color", new THREE.BufferAttribute(c, 3)); if (!mat.vertexColors) { mat.vertexColors = true; mat.needsUpdate = true; }
  };
  prepareMap(tr); // (the water's level and where the ground must go under it, before the terrain is built)
  const group = new THREE.Group(); group.name = "RL_Circuit"; scene.add(group);
  const keepOut = []; // rectangles (centre, half-sizes, angle) where nothing else may go: pits, stands

  // a strip along the track with a cross-section [[offset, height], …] from index a to b;
  // `prof` can also be a function of the track index
  function strip(a, b, prof, mat, { vScale = 10, uScale = 1, hf = hAt } = {}) {
    const P0 = typeof prof === "function" ? prof(at(a)) : prof, M = P0.length, pos = [], uv = [], idx = [], rows = [];
    for (let k = 0; k <= b - a; k++) {
      const i = at(a + k), d = dist[i] + (a + k >= N ? tr.len : 0) - (a + k < 0 ? tr.len : 0), pr = typeof prof === "function" ? prof(i) : prof;
      for (let m = 0; m < M; m++) { const [o, h] = pr[m]; pos.push(X[i] + LX[i] * o, hf(i, o) + h, Z[i] + LZ[i] * o); uv.push((m / (M - 1)) * uScale, d / vScale); rows.push(i); }
      if (k < b - a) for (let m = 0; m < M - 1; m++) { const o = k * M + m; idx.push(o, o + M, o + 1, o + 1, o + M, o + M + 1); }
    }
    const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); g.setIndex(idx); g.computeVertexNormals();
    lightUp(g, mat, pos, rows);
    const m = new THREE.Mesh(g, mat); m.receiveShadow = true; group.add(m); return m;
  }
  // runs of the lap where `test(i)` holds, as [start, end] index pairs (end may pass N)
  function runs(test, minLen = 1) {
    const out = []; let s = -1;
    let start = 0; while (start < N && test(start)) start++;
    if (start === N) return [[0, N]]; // (the whole lap: once. It used to come out twice, and everything that runs all the way round was built twice, on top of itself)
    for (let k = start; k < start + N; k++) { const ok = test(at(k)); if (ok && s < 0) s = k; if ((!ok || k === start + N - 1) && s >= 0) { if (k - s >= minLen) out.push([s, k]); s = -1; } }
    return out;
  }
  // mirror a profile for the right-hand side so triangles face up
  const sided = (s, pts) => (s > 0 ? pts : pts.map(([o, h]) => [-o, h]).reverse());

  // ---------- asphalt, lines, start line, grid ----------
  const asphaltMat = named("rl_ground_track", new THREE.MeshStandardMaterial({ map: T.asphalt, normalMap: T.asphaltN, normalScale: new THREE.Vector2(0.5, 0.5), roughness: 0.9 }));
  strip(0, N, [[-half - 0.6, 0.0], [-half / 2, 0.035], [0, 0.05], [half / 2, 0.035], [half + 0.6, 0.0]], asphaltMat, { vScale: 6 });
  const lineMat = named("rl_ground_line", new THREE.MeshStandardMaterial({ color: 0xF2F2EE, roughness: 0.6, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -2 }));
  { const NL = (k) => (tr.open ?? []).filter((q) => q.k === k && q.noLine); // (no edge line where the open tarmac just carries on)
    for (const [k, pr] of [[0, [[half - 0.32, 0.012], [half - 0.12, 0.012]]], [1, [[-half + 0.12, 0.012], [-half + 0.32, 0.012]]]]) { let a = 0; const s = k ? -1 : 1; for (const q of NL(k)) { let c = q.a, d = q.b; const u = (i) => q.along(X[i] + LX[i] * s * half, Z[i] + LZ[i] * s * half); while (c < d && u(c) < q.noLine[0]) c++; while (d > c && u(d) > q.noLine[1]) d--; strip(a, c, pr, lineMat); a = d; } strip(a, N, pr, lineMat); } }
  {
    const sl = new THREE.Mesh(new THREE.PlaneGeometry(half * 2, 1.0), new THREE.MeshStandardMaterial({ map: T.checker, roughness: 0.6, polygonOffset: true, polygonOffsetFactor: -2 }));
    T.checker.repeat.set(half * 2 / 2, 0.25);
    sl.position.set(X[0], Y[0] + 0.06, Z[0]); sl.rotation.set(-Math.PI / 2, 0, Math.atan2(TX[0], TZ[0])); group.add(sl);
    // the grid boxes: a square-cornered bracket open at the back, one thick white bar in front of the front tyres and a short leg
    // back from each end of it, and one long yellow line level with the front axle, out to the right, where the driver can still
    // see it past the wheel. Nothing else. The cars' places are RaceLogic.SlotPose: 8 m apart.
    const yellow = named("rl_ground_line_yellow", new THREE.MeshStandardMaterial({ color: 0xF2B90F, roughness: 0.6, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -2 })), ds = tr.len / N, heaps = new Map([[lineMat, []], [yellow, []]]);
    const P = (s, o) => { const q = s / ds, i0 = Math.floor(q), f = q - i0, a = at(i0), b = at(i0 + 1), L = (A) => A[a] + (A[b] - A[a]) * f, e = Math.abs(o), y = e < half / 2 ? 0.05 - (0.015 * e) / (half / 2) : 0.035 * Math.max(0, 1 - (e - half / 2) / (half / 2 + 0.6)); return [L(X) + L(LX) * o, L(Y) + y + 0.016, L(Z) + L(LZ) * o]; };
    const paint = (m, s0, s1, o0, o1) => { const n = Math.max(1, Math.ceil((s1 - s0) / 1)), w = Math.max(1, Math.ceil((o1 - o0) / 1.6)); for (let i = 0; i < n; i++) for (let j = 0; j < w; j++) { const sa = s0 + ((s1 - s0) * i) / n, sb = s0 + ((s1 - s0) * (i + 1)) / n, oa = o0 + ((o1 - o0) * j) / w, ob = o0 + ((o1 - o0) * (j + 1)) / w, A = P(sa, oa), B = P(sb, oa), C = P(sb, ob), D = P(sa, ob); heaps.get(m).push(...A, ...B, ...C, ...A, ...C, ...D); } };
    for (let p = 0; p < 22; p++) {
      const s = -(8 + 8 * p), sd = p % 2 ? -1 : 1, o = sd * Math.min(2.9, half - 2.2), f = s + 2.16, W2 = 1.35, T2 = 0.2;
      paint(lineMat, f, f + T2, o - W2, o + W2); for (const d of [-1, 1]) paint(lineMat, f - 1.15, f, d > 0 ? o + W2 - T2 : o - W2, d > 0 ? o + W2 : o - W2 + T2); // (the bracket)
      paint(yellow, s + 1.62, s + 1.77, Math.max(-half + 0.25, o - W2 - 2.4), o - W2 - 0.14); // (right of the box: + is left)
    }
    for (const [m, q] of heaps) { const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(q, 3)); g.setAttribute("uv", new THREE.Float32BufferAttribute(new Float32Array((q.length / 3) * 2), 2)); g.computeVertexNormals(); if (g.attributes.normal.getY(0) < 0) { const v = g.attributes.position.array; for (let i = 0; i < v.length; i += 9) for (let k = 0; k < 3; k++) [v[i + 3 + k], v[i + 6 + k]] = [v[i + 6 + k], v[i + 3 + k]]; g.computeVertexNormals(); } const b = new THREE.Mesh(g, m); b.receiveShadow = true; group.add(b); }
  }

  // ---------- the racing line, dark with rubber: a soft-edged strip along the line the quick cars take, darkest where they
  // brake and turn, with the tyres' own streaks in it ----------
  if (line && profile) {
    // (a groove laid by slick tyres: smooth and broad, a little darker where the wheels run, no tread-like stripes in it; the
    // rubber sits on the tops of the stones, so it's grainy, not a coat of paint)
    const grain = (w, h, seed) => { let q = seed; const r = () => ((q = (q * 16807) % 2147483647) / 2147483647), G = new Float32Array(w * h); for (let k = 0; k < w * h; k++) G[k] = r(); const o = new Float32Array(w * h); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const f = (a, b) => G[((y + b + h) % h) * w + ((x + a + w) % w)]; o[y * w + x] = (f(0, 0) * 2 + f(1, 0) + f(-1, 0) + f(0, 1) + f(0, -1)) / 6; } return o; };
    const rt = tex(canvas(256, 1024, (g, w, h) => {
      const img = g.createImageData(w, h), gr = grain(w, h, 77);
      for (let x = 0; x < w; x++) { const u = Math.abs(x / (w - 1) * 2 - 1), body = (1 - smoothstep(0.3, 1, u)) * 0.62, wheel = Math.exp(-(((u - 0.47) / 0.17) ** 2)) * 0.36, slow = 1 + 0.05 * Math.sin(x * 0.11 + 1) + 0.035 * Math.sin(x * 0.27), a0 = Math.min(1, body + wheel) * slow * (1 - smoothstep(0.84, 1, u));
        for (let y = 0; y < h; y++) { const i = (y * w + x) * 4, t = (y / h) * Math.PI * 2, wob = 0.95 + 0.05 * Math.sin(t * 2 + x * 0.03), k = 0.72 + 0.56 * gr[y * w + x]; img.data[i] = 15; img.data[i + 1] = 15; img.data[i + 2] = 16; img.data[i + 3] = Math.max(0, Math.min(255, 255 * a0 * wob * k)); } }
      g.putImageData(img, 0, 0);
    }));
    const m = named("rl_rubber", new THREE.MeshStandardMaterial({ map: rt, transparent: true, depthWrite: false, vertexColors: true, roughness: 0.84, polygonOffset: true, polygonOffsetFactor: -1, polygonOffsetUnits: -1 }));
    const camber = (o) => { const a = Math.min(half + 0.6, Math.abs(o)); return a < half / 2 ? 0.05 - (0.015 * a) / (half / 2) : 0.035 * (1 - (a - half / 2) / (half / 2 + 0.6)); };
    // how much rubber: a little everywhere, more the harder they brake or turn, eased along the lap
    const amt = new Float32Array(N); for (let i = 0; i < N; i++) { const brake = Math.max(0, (profile[i] ** 2 - profile[at(i + 6)] ** 2) / 12) / 35, turn = Math.abs(line.K[i]) * profile[i] ** 2 / 38; amt[i] = Math.min(1, 0.5 + 0.5 * Math.min(1, brake) + 0.42 * Math.min(1, turn)); }
    { const c = Float32Array.from(amt); let a = 0; for (let d = -18; d <= 18; d++) a += c[at(d)]; for (let i = 0; i < N; i++) { amt[i] = a / 37; a += c[at(i + 19)] - c[at(i - 18)]; } }
    const P = 300; for (let a = 0; a < N; a += P) { // (in pieces, so only what's in view is drawn)
      const b = Math.min(N, a + P), pos = [], nor = [], uv = [], colR = [], idx = [], M = 9;
      for (let k = a; k <= b; k++) { const i = at(k), wd = 1.9 + 0.9 * amt[i], lt = lit ? lightAt(X[i], Z[i]) : 1; for (let q = 0; q < M; q++) { const u = q / (M - 1), o = Math.max(-half - 0.3, Math.min(half + 0.3, line.off[i] + (u * 2 - 1) * wd)); pos.push(X[i] + LX[i] * o, hAt(i, o) + camber(o) + 0.008, Z[i] + LZ[i] * o); nor.push(0, 1, 0); uv.push(u, dist[i] / 14 + (k >= N ? tr.len / 14 : 0)); colR.push(lt, lt, lt, amt[i] * 0.82); } }
      for (let k = 0; k < b - a; k++) for (let q = 0; q < M - 1; q++) { const o = k * M + q; idx.push(o, o + M, o + 1, o + 1, o + M, o + M + 1); }
      const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute("normal", new THREE.Float32BufferAttribute(nor, 3)); g.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); g.setAttribute("color", new THREE.Float32BufferAttribute(colR, 4)); g.setIndex(idx);
      const r = new THREE.Mesh(g, m); r.receiveShadow = true; r.renderOrder = 1; group.add(r);
    }
    // single marks over it: where cars have locked up into the corners, spun their rears out of them, and left the grid. A slick
    // leaves one wide, smooth band: 30 cm for a front, 40 cm for a rear, sharp at its edges and a touch darker there.
    const st = tex(canvas(128, 1024, (g, w, h) => {
      const img = g.createImageData(w, h), gr = grain(w, h, 191);
      for (let x = 0; x < w; x++) { const u = Math.abs(x / (w - 1) * 2 - 1), a0 = (1 - smoothstep(0.86, 0.985, u)) * (0.8 + 0.2 * smoothstep(0.55, 0.85, u)) * (1 + 0.05 * Math.sin(x * 0.19 + 2) + 0.03 * Math.sin(x * 0.47));
        for (let y = 0; y < h; y++) { const i = (y * w + x) * 4, k = 0.62 + 0.76 * gr[y * w + x]; img.data[i] = 11; img.data[i + 1] = 11; img.data[i + 2] = 12; img.data[i + 3] = Math.max(0, Math.min(255, 255 * a0 * k)); } }
      g.putImageData(img, 0, 0);
    }));
    const sm = named("rl_rubber_mark", new THREE.MeshStandardMaterial({ map: st, transparent: true, depthWrite: false, vertexColors: true, roughness: 0.8, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -2 }));
    let sq = 4711; const sr = () => ((sq = (sq * 16807) % 2147483647) / 2147483647), bins = new Map();
    // one tyre's mark from sample a, n long, o from the line, drifting d sideways, w wide, as dark as k
    const lay = (a, n, o, d, w, k, fade) => { const key = Math.floor(at(a) / 300), B = bins.get(key) ?? bins.set(key, { pos: [], nor: [], uv: [], col: [], idx: [] }).get(key), base = B.pos.length / 3; let c = 0;
      for (let q = 0; q <= n; q += 2) { const i = at(a + q), t = q / n, e = o + d * t * t, m0 = line.off[i] + e; if (Math.abs(m0) + w / 2 > half - 0.1) { break; } const lt = lit ? lightAt(X[i], Z[i]) : 1, al = k * smoothstep(0, fade ? 0.35 : 0.06, t) * (1 - smoothstep(0.8, 1, t)); for (const v of [-1, 1]) { const f = m0 + (v * w) / 2; B.pos.push(X[i] + LX[i] * f, hAt(i, f) + camber(f) + 0.0105, Z[i] + LZ[i] * f); B.nor.push(0, 1, 0); B.uv.push((v + 1) / 2, (a + q) / 5); B.col.push(lt, lt, lt, al); } c++; }
      for (let q = 0; q < c - 1; q++) { const v = base + q * 2; B.idx.push(v, v + 2, v + 1, v + 1, v + 2, v + 3); } };
    // Many cars over a weekend, none quite on the same line: they lie across each other at small angles, some short and dark
    // where a wheel locked hard, some long and even, most of them in the braking zones and through the corners, a few anywhere.
    const G3 = () => sr() + sr() + sr() - 1.5; // (-1.5..1.5, mostly near 0)
    for (let i = 0; i < N; i += 2) { const v = profile[i], brake = (v ** 2 - profile[at(i + 6)] ** 2) / 12, go = (profile[at(i + 6)] ** 2 - v ** 2) / 12, turn = Math.abs(line.K[i]) * v ** 2, near = profile[at(i + 45)] < v - 9, inn = -Math.sign(line.K[i]) || 1;
      if ((brake > 7 || near) && sr() < 0.3 + brake / 80) { const o = G3() * 2.5, n = 8 + sr() ** 2 * 78, both = sr() < 0.45, s0 = sr() < 0.5 ? -1 : 1, k = 0.5 + sr() * 0.5, d = G3() * 1.5, w = 0.27 + sr() * 0.09; if (both) for (const s of [-1, 1]) lay(i, n * (0.75 + sr() * 0.25), o + s * 0.79, d, w, k * (0.7 + sr() * 0.3), sr() < 0.6); else lay(i, n, o + s0 * 0.79, d, w, k, sr() < 0.6); }
      if (turn > 9 && sr() < 0.34) { const o = G3() * 2.1 - inn * 0.4, n = 12 + sr() * 62, k = 0.42 + sr() * 0.42, d = inn * (sr() - 0.35) * 2.4; for (const s of [-1, 1]) lay(i, n, o + s * 0.77, d + (sr() - 0.5) * 0.3, s === inn ? 0.42 : 0.31, k * (s === inn ? 1 : 0.6), true); } // (sliding a little through the corner: the outer tyres carry the car)
      if (go > 2.5 && v < 72 && turn > 4 && sr() < 0.34) { const o = G3() * 2, n = 12 + sr() * 55, k = 0.45 + sr() * 0.45, d = inn * sr() * 2.2; for (const s of [-1, 1]) lay(i, n, o + s * 0.77, d, 0.4, k * (s === inn ? 1 : 0.75), sr() < 0.7); }
      if (sr() < 0.055) { const o = G3() * 3 - line.off[i] * 0.35, n = 30 + sr() * 110, k = 0.3 + sr() * 0.34, d = G3() * 2.4; for (const s of [-1, 1]) lay(i, n, o + s * 0.78, d, 0.34 + sr() * 0.08, k, true); } }
    for (let p = 0; p < 22; p++) { const i = at(-5 - p * 8), o = (p % 2 ? -1 : 1) * Math.min(2.9, half - 2.2); for (const s of [-1, 1]) lay(i - 5, 24 + sr() * 16, o - line.off[i] + s * 0.77, 0, 0.4, 0.62 + sr() * 0.25, false); if (sr() < 0.7) for (const s of [-1, 1]) lay(i - 3 + Math.floor(sr() * 6), 18 + sr() * 30, o - line.off[i] + s * 0.77 + (sr() - 0.5) * 0.5, (sr() - 0.5) * 0.6, 0.4, 0.4 + sr() * 0.25, true); } // (away from the grid, practice starts and all)
    for (const B of bins.values()) { if (!B.idx.length) continue; const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(B.pos, 3)); g.setAttribute("normal", new THREE.Float32BufferAttribute(B.nor, 3)); g.setAttribute("uv", new THREE.Float32BufferAttribute(B.uv, 2)); g.setAttribute("color", new THREE.Float32BufferAttribute(B.col, 4)); g.setIndex(B.idx); const r = new THREE.Mesh(g, sm); r.receiveShadow = true; r.renderOrder = 2; group.add(r); }
  }

  // ---------- kerbs ----------
  const kerbMat = named("rl_ground_kerb", new THREE.MeshStandardMaterial({ map: T.kerb, roughness: 0.55 }));
  const kerbProf = (side) => { const pts = []; for (let k = 0; k <= 6; k++) { const u = k / 6; pts.push([side * (half - 0.05 + u * 1.55), 0.008 + 0.07 * Math.sin(Math.min(1, u * 1.15) * Math.PI / 2) ** 0.8 - (u > 0.9 ? (u - 0.9) * 0.6 : 0)]); } return side > 0 ? pts : pts.reverse(); };
  for (const [a, b] of runs((i) => (kerb[i] & 1) !== 0, 10)) strip(a, b, kerbProf(1), kerbMat, { vScale: 6 }); // left (bit 1)
  for (const [a, b] of runs((i) => (kerb[i] & 2) !== 0, 10)) strip(a, b, kerbProf(-1), kerbMat, { vScale: 6 }); // right (bit 2)

  // ---------- run-off up to the barrier (see computeWalls): a tarmac apron just past the kerb, then grass,
  // a gravel trap, painted tarmac or (street circuits) the road ----------
  const SC = tr.cfg.scenery ?? "forest", sandy = SC === "desert" || SC === "dunes", night = tr.cfg.time === "night", dusk = tr.cfg.time === "dusk";
  const runMat = named("rl_ground_runoff", new THREE.MeshStandardMaterial({ map: T.runoff, roughness: 0.92 }));
  const DUNE = SC === "dunes", grassMat = DUNE ? named("rl_ground_grass_dune", new THREE.MeshStandardMaterial({ map: T.grass, normalMap: T.grassN, roughness: 1, color: 0xF2E3B4 })) : named("rl_ground_grass", sandy ? new THREE.MeshStandardMaterial({ map: T.sand, normalMap: T.sandN, roughness: 1 }) : new THREE.MeshStandardMaterial({ map: T.grass, normalMap: T.grassN, roughness: 1 }));
  const streetMat = named("rl_ground_street", new THREE.MeshStandardMaterial({ map: T.asphalt, normalMap: T.asphaltN, normalScale: new THREE.Vector2(0.4, 0.4), color: 0xC9CCD2, roughness: 0.92 }));
  const gravelMat = named("rl_ground_gravel", new THREE.MeshStandardMaterial({ map: T.gravel, normalMap: T.gravelN, normalScale: new THREE.Vector2(1.2, 1.2), color: sandy ? 0xF2DDB8 : 0xFFFFFF, roughness: 1 }));
  const apronMat = named("rl_ground_apron", new THREE.MeshStandardMaterial({ map: T.apron, normalMap: T.asphaltN, normalScale: new THREE.Vector2(0.35, 0.35), roughness: 0.9 }));
  const SURF_MAT = [grassMat, runMat, gravelMat, streetMat], AP = tr.apron, SF = tr.surf;
  // (escape roads: the run-off's own surface up to where the road starts, then the road out to the barrier)
  const ESC = tr.esc, escMat = named("rl_ground_escape", new THREE.MeshStandardMaterial({ map: T.asphalt, normalMap: T.asphaltN, normalScale: new THREE.Vector2(0.4, 0.4), color: 0xB4B8BF, roughness: 0.93 }));
  for (const s of [1, -1]) {
    const k = sideK(s), e0 = half + 0.6, RC = REACH[k], ap = (i) => Math.min(AP ? AP[k][i] : 0, RC[i] - e0), es = (i) => (ESC ? ESC[k][i] : 0);
    // (each run one row longer at both ends: where one surface hands over to the next, their edges taper across the
    // last metre, which left holes a car dropped through — onto Unity's safety ground, 33 cm down)
    const OP = (i) => (tr.open ?? []).some((q) => q.k === k && i >= q.a && i < q.b); // (open ground: drawn further down)
    for (const [a, b] of runs((i) => ap(i) > 0.05 && SF?.[k][i] !== 3 && !OP(i), 2)) strip(a - 1, b + 1, (i) => sided(s, [[e0, -0.005], [e0 + Math.max(0.01, ap(i)), -0.008]]), apronMat, { vScale: 8, hf: rAt });
    for (let code = 0; code < 4; code++) {
      const h = code === 2 ? -0.06 : -0.02, end = (i) => Math.max(e0 + ap(i) + 0.15, Math.min(RC[i], es(i) > e0 + ap(i) + 0.5 ? es(i) : es(i) ? e0 + ap(i) + 0.5 : W[k][i] + under[k][i]));
      const prof = (i) => sided(s, [[e0 + ap(i), code === 2 ? -0.01 : -0.008], [Math.min(end(i) - 0.05, e0 + ap(i) + (code === 2 ? 0.35 : 0.01)), h], [end(i), h - 0.01]]);
      for (const [a, b] of runs((i) => !OP(i) && (SF ? SF[k][i] : WT[k][i] === 3 ? 3 : WT[k][i] === 0 ? 0 : 1) === code, 2)) strip(a - 1, b + 1, prof, SURF_MAT[code], { vScale: code === 0 ? 8 : code === 2 ? 5 : 12, uScale: code === 0 ? 3 : code === 2 ? 2 : 1, hf: rAt });
    }
    if (ESC) for (const [a, b] of runs((i) => es(i) > 0, 4)) strip(a - 1, b + 1, (i) => { const e1 = Math.min(RC[i] - 0.2, Math.max(es(i), e0 + ap(i) + 0.5)); return sided(s, [[e1, -0.012], [Math.max(e1 + 0.1, Math.min(RC[i], W[k][i] + under[k][i])), -0.022]]); }, escMat, { vScale: 10, hf: rAt });
  }

  // the paint on the run-off (blue at Yas Marina, red and blue in Austin, the cream corners of Monaco…), where it really is: measured, see
  // scripts/race-walls. A picture on the tarmac, a centimetre or two up, never on grass or gravel.
  const RP = tr.map?.real; if (RP?.cols && RP.n === N) {
    const tint = RP.cols.map((c) => named(`rl_ground_line_tint_${c}`, new THREE.MeshStandardMaterial({ color: new THREE.Color(`#${c}`).multiplyScalar(0.72), roughness: 0.85, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -2 })));
    for (const s of [1, -1]) { const k = sideK(s); (RP["p" + "LR"[k]] ?? []).forEach(([a0, n, c, u0, v0, u1, v1], j) => { if ((tr.map.hand?.noPaint ?? []).some(([k1, i0, i1]) => k1 === k && a0 >= i0 && a0 < i1)) return;
      const e = (i) => { const f = Math.min(1, Math.max(0, ((i - a0 + N) % N) / n)), lim = Math.min(REACH[k][i], W[k][i] - 0.12), u = Math.max(half + 0.12, u0 + (u1 - u0) * f), v = Math.min(lim, v0 + (v1 - v0) * f); return [u, Math.max(u + 0.01, v)]; };
      const ok = (i) => { const [u, v] = e(i); return v - u > 0.15 && !(tr.tunnel?.[i] > 0.5) && !(tr.open ?? []).some((q) => q.k === k && i >= q.a && i < q.b) && (SF?.[k][i] === 1 || SF?.[k][i] === 3 || (AP ? AP[k][i] : 0) + half + 0.7 >= v); };
      for (let x = a0; x < a0 + n; x++) { if (!ok(at(x))) continue; let y = x; while (y < a0 + n && ok(at(y + 1))) y++; if (y > x) strip(x, y, (i) => { const [u, v] = e(i), h = 0.008 + (j % 4) * 0.003; return sided(s, [[u, h], [(u + v) / 2, h], [v, h]]); }, tint[c], { hf: rAt }); x = y; }
    }); }
  }

  // ---------- barriers ----------
  const m4 = new THREE.Matrix4(), q = new THREE.Quaternion(), up = new THREE.Vector3(0, 1, 0), col = new THREE.Color();
  const _p = new THREE.Vector3(), _q = new THREE.Quaternion(), _q2 = new THREE.Quaternion(), _s = new THREE.Vector3(), _e = new THREE.Euler(0, 0, 0, "YXZ");
  // Tecpro, like the real thing: grey "pill" modules (rounded ends, an oval dip in the top) about 1.5 m
  // long, 0.5 m deep and 1.1 m tall, lined up in rows with red spacers between the rows and a sponsor
  // banner across the front. Three rows on the outside of corners, two elsewhere, a concrete wall behind.
  // When a car goes in, the rows get pushed back and squashed and stay that way (tr.dent, shared with
  // the physics). Modules are grouped into ~120 m sections, one instanced mesh each, so only the
  // sections in view (and near the camera) get drawn.
  const ROWD = 0.5, GAP = 0.16, PITCH = ROWD + GAP, MODL = 1.5, MODH = 1.1;
  tr.dent = [new Float32Array(N), new Float32Array(N)]; tr.crush = [new Float32Array(N), new Float32Array(N)];
  const tecRows = [new Uint8Array(N), new Uint8Array(N)];
  for (const k of [0, 1]) for (let i = 0; i < N; i++) {
    if (WT[k][i] !== 1) continue;
    let out = false; for (let j = -40; j <= 40 && !out; j += 4) { const kk = tr.K[at(i + j)]; if ((k === 1 && kk < -0.002) || (k === 0 && kk > 0.002)) out = true; /* K > 0 turns right, so its outside is the left */ }
    tecRows[k][i] = out ? 3 : 2; tr.crush[k][i] = tecRows[k][i] * ROWD * 0.62 + (tecRows[k][i] - 1) * GAP; // how far the rows can be squashed
  }
  const tecBack = (k, i) => (tecRows[k][i] || 2) * PITCH - GAP; // depth of the rows
  const fo = (k, i) => W[k][i] + (WT[k][i] === 1 ? tecBack(k, i) + 0.6 : WT[k][i] === 3 ? 0.3 : 1.6); // where the catch fence is
  const tec = { blocks: [], chunks: [], banners: [], dirty: new Set(), cullR: 480 };
  {
    // one module: an extruded "stadium" outline plus a darker oval on top (vertex colours; each block's
    // instance colour tints it)
    const moduleG = (() => {
      const r = ROWD / 2, L = MODL, sh = new THREE.Shape();
      sh.moveTo(-L / 2 + r, -r); sh.lineTo(L / 2 - r, -r); sh.absarc(L / 2 - r, 0, r, -Math.PI / 2, Math.PI / 2, false); sh.lineTo(-L / 2 + r, r); sh.absarc(-L / 2 + r, 0, r, Math.PI / 2, Math.PI * 1.5, false);
      const pos = [], nor = [], colA = [];
      const add = (g, colourAt) => { const P = g.attributes.position, Nn = g.attributes.normal; for (let v = 0; v < P.count; v += 3) { if (Nn.getY(v) < -0.9 && Nn.getY(v + 1) < -0.9) continue; for (let q = 0; q < 3; q++) { pos.push(P.getX(v + q), P.getY(v + q), P.getZ(v + q)); nor.push(Nn.getX(v + q), Nn.getY(v + q), Nn.getZ(v + q)); const c = colourAt(P.getY(v + q)); colA.push(c, c, c * 1.02); } } };
      // the moulded plastic body (no bottom: nobody sees it), a bit grubby towards the ground
      const body = new THREE.ExtrudeGeometry(sh, { depth: MODH, bevelEnabled: false, curveSegments: 4 }); body.rotateX(-Math.PI / 2);
      add(body, (y) => (y < 0.01 ? 0.55 : 1));
      // the strap that ties each row together: a dark band round the module
      const outline = sh.getPoints(4), band = [];
      for (let k = 0; k < outline.length; k++) {
        const p0 = outline[k], p1 = outline[(k + 1) % outline.length], grow = 1.012;
        const q = (p, y) => [p.x * grow, y, -p.y * grow], A = q(p0, 0.52), B = q(p1, 0.52), C = q(p1, 0.6), D = q(p0, 0.6);
        band.push(...A, ...B, ...C, ...A, ...C, ...D);
      }
      const bandG = new THREE.BufferGeometry(); bandG.setAttribute("position", new THREE.Float32BufferAttribute(band, 3)); bandG.computeVertexNormals(); add(bandG, () => 0.16);
      // the oval dip on top, with a lighter rim
      const rim = new THREE.CircleGeometry(1, 14).toNonIndexed(); rim.rotateX(-Math.PI / 2); rim.scale(L * 0.37, 1, r * 0.72); rim.translate(0, MODH + 0.002, 0); add(rim, () => 0.78);
      const dip = new THREE.CircleGeometry(1, 14).toNonIndexed(); dip.rotateX(-Math.PI / 2); dip.scale(L * 0.32, 1, r * 0.6); dip.translate(0, MODH + 0.004, 0); add(dip, () => 0.42);
      const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute("normal", new THREE.Float32BufferAttribute(nor, 3)); g.setAttribute("color", new THREE.Float32BufferAttribute(colA, 3));
      return g;
    })();
    const spacerG = new RoundedBoxGeometry(0.34, 1.0, GAP + 0.02, 1, 0.04); spacerG.translate(0, 0.5 + 0.04, 0);
    const modM = named("rl_tecpro", new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.7, metalness: 0 })), spacerM = named("rl_tecpro_spacer", new THREE.MeshStandardMaterial({ color: 0xB0242A, roughness: 0.6 }));
    const MAX = 16000;
    for (const s of [1, -1]) {
      const k = sideK(s);
      for (const [a, b] of runs((i) => WT[k][i] === 1, 2)) {
        // space the modules evenly along the barrier itself (round the outside of a hairpin it is much
        // longer than the centre line), end to end with a small gap
        const pts = [];
        for (let kk = a; kk <= b; kk++) { const i = at(kk); pts.push({ i, d: dist[i] + (kk >= N ? tr.len : 0), x: X[i] + LX[i] * s * W[k][i], z: Z[i] + LZ[i] * s * W[k][i] }); }
        let segA = 0, acc = 0;
        for (let target = MODL / 2; ; target += MODL + 0.04) {
          while (segA < pts.length - 1) { const sl = Math.hypot(pts[segA + 1].x - pts[segA].x, pts[segA + 1].z - pts[segA].z); if (acc + sl >= target) break; acc += sl; segA++; }
          if (segA >= pts.length - 1) break;
          const p0 = pts[segA], p1 = pts[segA + 1], sl = Math.hypot(p1.x - p0.x, p1.z - p0.z) || 1, f = (target - acc) / sl;
          const pt = f < 0.5 ? p0 : p1, i = pt.i, d = p0.d + (p1.d - p0.d) * f;
          const yaw = Math.atan2(p1.x - p0.x, p1.z - p0.z) + Math.PI / 2, rows = tecRows[k][i] || 2;
          // where along the centre-line index this module's middle is (it sits between two indices)
          const ex = p0.x + (p1.x - p0.x) * f - (X[i] + LX[i] * s * W[k][i]), ez = p0.z + (p1.z - p0.z) * f - (Z[i] + LZ[i] * s * W[k][i]);
          for (let row = 0; row < rows; row++) {
            if (tec.blocks.length >= MAX) break;
            const shade = 0.12 + ((Math.sin(d * 12.9898 + row * 78.233) * 43758.5453) % 1 + 1) % 1 * 0.045;
            tec.blocks.push({ i, k, s, d, row, rows, w: W[k][i], ex, ez, yaw, twist: 0, color: new THREE.Color(shade, shade + 0.01, shade + 0.025), spacer: row > 0 });
          }
        }
      }
    }
    const byChunk = new Map();
    tec.blocks.forEach((bl, n) => { const key = bl.k * 1000 + Math.floor(bl.d / 120); if (!byChunk.has(key)) byChunk.set(key, []); byChunk.get(key).push(n); });
    for (const list of byChunk.values()) {
      const nSp = list.filter((n) => tec.blocks[n].spacer).length;
      const mesh = new THREE.InstancedMesh(moduleG, modM, list.length), spacers = new THREE.InstancedMesh(spacerG, spacerM, Math.max(1, nSp)), ch = { mesh, spacers, dirty: false, list };
      let sp = 0;
      list.forEach((n, j) => { const bl = tec.blocks[n]; bl.chunk = ch; bl.slot = j; if (bl.spacer) bl.spSlot = sp++; mesh.setColorAt(j, bl.color); poseBlock(bl); });
      spacers.count = sp;
      mesh.instanceColor.needsUpdate = true; mesh.computeBoundingSphere(); spacers.computeBoundingSphere(); mesh.boundingSphere.radius += 4; spacers.boundingSphere.radius += 4;
      ch.center = mesh.boundingSphere.center.clone(); ch.radius = mesh.boundingSphere.radius;
      mesh.receiveShadow = true; group.add(mesh, spacers); tec.chunks.push(ch);
    }
    // concrete wall behind the rows
    const conc = named("rl_concrete", new THREE.MeshStandardMaterial({ map: T.concrete, roughness: 0.85, side: THREE.DoubleSide }));
    for (const s of [1, -1]) { const k = sideK(s); for (const [a, b] of runs((i) => WT[k][i] === 1, 2)) strip(a, b, (i) => sided(s, [[W[k][i] + tecBack(k, i) + 0.06, 0], [W[k][i] + tecBack(k, i) + 0.06, 1.3], [W[k][i] + tecBack(k, i) + 0.36, 1.3]]), conc, { vScale: 4 }); }
    // the banner across the front row: made-up sponsors
    const sponsors = [["NORTHWIND", "#1D4E89", "#F2F4F7"], ["ARCLIGHT", "#F2F4F7", "#E2502B"], ["TIDELINE", "#0E7C7B", "#F2F4F7"], ["QUILLON", "#16181D", "#F5C518"], ["BLUEFERN", "#F2F4F7", "#2E7D4F"], ["RACELIMIT", "#16181D", "#FFA51F"]];
    const bannerTex = tex(canvas(4096, 256, (g, w, h) => {
      const seg = w / sponsors.length;
      sponsors.forEach(([name, bg, fg], n) => { g.fillStyle = bg; g.fillRect(n * seg, 0, seg, h); g.fillStyle = fg; g.font = "700 152px BC, sans-serif"; g.textAlign = "center"; g.textBaseline = "middle"; g.fillText(name, n * seg + seg / 2, h / 2 + 6); g.fillRect(n * seg + 36, h - 32, seg - 72, 10); });
      g.fillStyle = "rgba(0,0,0,.25)"; for (let n = 0; n <= sponsors.length; n++) g.fillRect(n * seg - 2, 0, 4, h);
    }));
    const bannerM = new THREE.MeshStandardMaterial({ map: bannerTex, roughness: 0.75, side: THREE.DoubleSide });
    tec.bannerM = bannerM; const BANNER_LEN = 42; // metres for one run of all the sponsors
    for (const s of [1, -1]) {
      const k = sideK(s);
      for (const [a, b] of runs((i) => WT[k][i] === 1 || WT[k][i] === 3, 6)) {
        const idx = [], pos = [], uv = [], ind = [];
        let along = 0, px = null, pz = null;
        for (let kk = a; kk <= b; kk++) {
          const i = at(kk), o = s * (W[k][i] - 0.025), x = X[i] + LX[i] * o, z = Z[i] + LZ[i] * o;
          if (px !== null) along += Math.hypot(x - px, z - pz); px = x; pz = z;
          const u = (s > 0 ? along : -along) / BANNER_LEN; // flipped on the right so the words read the right way round
          const yb = hAt(i, o); pos.push(x, yb + 0.14, z, x, yb + 0.98, z); uv.push(u, 0.02, u, 0.98); idx.push(i);
          if (kk < b) { const v = (kk - a) * 2; ind.push(v, v + 2, v + 1, v + 1, v + 2, v + 3); }
        }
        const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); g.setIndex(ind); g.computeVertexNormals();
        const m = new THREE.Mesh(g, bannerM); m.receiveShadow = true; m.name = "RL_TecproBanner"; m.userData.tec = { k, idx }; group.add(m); // (the Unity export keeps only the bits in front of plain walls: Unity makes its own on Tecpro)
        tec.banners.push({ k, s, idx, mesh: m });
      }
    }
  }
  // where a module sits: the rows between the dent and the concrete are squashed evenly, so the front
  // face is exactly where the physics says the barrier now is; hit modules are also knocked a bit crooked
  function poseBlock(bl) {
    const i = bl.i, D = Math.max(tr.dent[bl.k][i], tr.dent[bl.k][at(i - 1)], tr.dent[bl.k][at(i + 1)]);
    const T0 = bl.rows * PITCH - GAP, sq = Math.max(0.2, (T0 - D) / T0);
    const o = bl.s * (bl.w + D + bl.row * PITCH * sq + (ROWD * sq) / 2), yaw = bl.yaw + bl.twist * Math.min(1, D / 0.4);
    _p.set(X[i] + LX[i] * o + bl.ex, hAt(i, o), Z[i] + LZ[i] * o + bl.ez); _q.setFromAxisAngle(up, yaw);
    _s.set(1, 1, sq); m4.compose(_p, _q, _s); bl.chunk.mesh.setMatrixAt(bl.slot, m4);
    if (bl.spacer) { const os = bl.s * (bl.w + D + (bl.row * PITCH - GAP / 2) * sq); _p.set(X[i] + LX[i] * os + bl.ex, hAt(i, os), Z[i] + LZ[i] * os + bl.ez); _q.setFromAxisAngle(up, bl.yaw); m4.compose(_p, _q, _s); bl.chunk.spacers.setMatrixAt(bl.spSlot, m4); }
    bl.chunk.dirty = true;
  }
  // armco: two rails on posts
  {
    const armMat = named("rl_armco", new THREE.MeshStandardMaterial({ color: 0xC9CED4, metalness: 0.8, roughness: 0.35, side: THREE.DoubleSide }));
    const posts = new THREE.InstancedMesh(new THREE.BoxGeometry(0.1, 0.9, 0.1), new THREE.MeshStandardMaterial({ color: 0x8A9098, metalness: 0.6, roughness: 0.5 }), 6000); let np = 0;
    for (const s of [1, -1]) {
      const k = sideK(s);
      for (const [a, b] of runs((i) => WT[k][i] === 0, 2)) {
        for (const yy of [0.42, 0.78]) strip(a, b, (i) => sided(s, [[W[k][i], yy], [W[k][i], yy + 0.3]]).map((p) => p), armMat, { vScale: 4 });
        for (let kk = a; kk < b; kk += 4) { const i = at(kk), o = s * (W[k][i] + 0.12); m4.makeTranslation(X[i] + LX[i] * o, hAt(i, o) + 0.45, Z[i] + LZ[i] * o); if (np < 6000) posts.setMatrixAt(np++, m4); }
      }
    }
    posts.count = np; group.add(posts);
  }
  // street circuits: concrete walls (painted, with the sponsor band) and a tall catch fence on top
  {
    const sw = named("rl_concrete_wall", new THREE.MeshStandardMaterial({ map: T.concrete, color: 0xF0F1F3, roughness: 0.8, side: THREE.DoubleSide }));
    for (const s of [1, -1]) { const k = sideK(s); for (const [a, b] of runs((i) => WT[k][i] === 3, 2)) strip(a, b, (i) => sided(s, [[W[k][i], 0], [W[k][i], 1.05], [W[k][i] + 0.6, 1.05], [W[k][i] + 0.6, 0]]), sw, { vScale: 4 }); }
  }
  // catch fence behind every barrier (the pit wall has its own)
  {
    const fenceMat = named("rl_fence", new THREE.MeshStandardMaterial({ map: T.fence, alphaTest: 0.3, side: THREE.DoubleSide, metalness: 0.6, roughness: 0.5 }));
    const posts = new THREE.InstancedMesh(new THREE.CylinderGeometry(0.07, 0.07, 4.2, 4, 1, true), new THREE.MeshStandardMaterial({ color: 0x8A9098, metalness: 0.8, roughness: 0.35 }), 6000); let np = 0;
    for (const s of [1, -1]) {
      const k = sideK(s);
      for (const [a, b] of runs((i) => WT[k][i] !== 2 && !(tr.tunnel?.[i] > 0.3), 2)) { // (none inside a tunnel)
        strip(a, b, (i) => sided(s, [[fo(k, i), 0], [fo(k, i), 4.0]]), fenceMat, { vScale: 3, uScale: 1.3 });
        for (let kk = a; kk < b; kk += 6) { const i = at(kk), o = s * fo(k, i); m4.makeTranslation(X[i] + LX[i] * o, hAt(i, o) + 2.1, Z[i] + LZ[i] * o); if (np < 6000) posts.setMatrixAt(np++, m4); }
      }
    }
    posts.count = np; group.add(posts);
  }

  // ---------- open ground beside the track (tr.open; Monaco's Nouvelle Chicane): the tarmac from the edge of the road out to a
  // barrier that runs its own straight way, and what's painted on it: the kerb's yellow bump, an advert, the street's own lines ----------
  const blocks3 = () => named("rl_ground_line_blocks_it", new THREE.MeshStandardMaterial({ map: (() => { const t = tex(canvas(512, 64, (g, cw, ch) => { ["#C7252C", "#EDEBE4", "#1E8A4C", "#EDEBE4"].forEach((c, n) => { g.fillStyle = c; g.fillRect((n * cw) / 4, 0, cw / 4, ch); }); g.fillStyle = "rgba(40,40,42,.16)"; for (let n = 0; n < 420; n++) g.fillRect((n * 7919) % cw, (n * 10473) % ch, 3, 2); })); t.wrapS = THREE.RepeatWrapping; return t; })(), roughness: 0.7, side: THREE.DoubleSide, polygonOffset: true, polygonOffsetFactor: -3, polygonOffsetUnits: -3 }));
  const openRoad = named("rl_ground_street_road", new THREE.MeshStandardMaterial({ map: T.asphalt, normalMap: T.asphaltN, normalScale: new THREE.Vector2(0.4, 0.4), roughness: 0.92 })), foam = []; tr.foam = foam;
  for (const q of tr.open ?? []) {
    const { s, k, a, b, along } = q, P = q.p, cut = []; for (let m = 0; m + 1 < P.length; m++) { const l = Math.hypot(P[m + 1][0] - P[m][0], P[m + 1][1] - P[m][1]), n = Math.max(1, Math.round(l)); for (let j = m ? 1 : 0; j <= n; j++) cut.push([P[m][0] + ((P[m + 1][0] - P[m][0]) * j) / n, P[m][1] + ((P[m + 1][1] - P[m][1]) * j) / n]); }
    const us = cut.map(([x, z]) => along(x, z)), e0 = half + 0.55, at0 = (u) => { let m = 0; while (m < us.length - 2 && us[m + 1] < u) m++; const f = Math.max(0, Math.min(1, (u - us[m]) / (us[m + 1] - us[m] || 1))); return [cut[m][0] + (cut[m + 1][0] - cut[m][0]) * f, cut[m][1] + (cut[m + 1][1] - cut[m][1]) * f]; };
    // (across from the road's edge to the point of the barrier level with it, never going back)
    const E = []; let far = -1e9; for (let i = a - 1; i <= b + 1; i++) { const x = X[i] + LX[i] * s * e0, z = Z[i] + LZ[i] * s * e0; far = Math.max(far, along(x, z)); E.push({ x, z, y: hAt(i, s * e0) - 0.006, u: far }); }
    let yOf = (x, z) => { const u = along(x, z); let m = 0; while (m < E.length - 2 && E[m + 1].u < u) m++; const f = E[m + 1].u - E[m].u > 1e-3 ? Math.max(0, Math.min(1, (u - E[m].u) / (E[m + 1].u - E[m].u))) : 0; return E[m].y + (E[m + 1].y - E[m].y) * f; };
    { const M = 16, pos = [], uv = [], idx = []; E.forEach((p, r) => { const [wx, wz] = at0(p.u), o = Math.hypot(wx - p.x, wz - p.z) || 1; for (let j = 0; j <= M; j++) { const f = (j / M) * (1 + 0.7 / o), x = p.x + (wx - p.x) * f, z = p.z + (wz - p.z) * f; pos.push(x, p.y + (yOf(wx, wz) - p.y) * Math.min(1, f), z); uv.push(x / 10, z / 10); } if (r) for (let j = 0; j < M; j++) { const c = r * (M + 1) + j, d = c - M - 1; idx.push(...(s > 0 ? [d, c, d + 1, d + 1, c, c + 1] : [d, d + 1, c, d + 1, c + 1, c])); } }); const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); g.setIndex(idx); g.computeVertexNormals(); const road = q.ground === "grass" ? grassMat : openRoad; lightUp(g, road, pos); const m = new THREE.Mesh(g, road); m.receiveShadow = true; group.add(m);
      // (what lies on it follows this very ground, triangle by triangle)
      if (q.areas) { const plain = yOf, T3 = []; for (let n = 0; n < idx.length; n += 3) { const [A, B, C] = [idx[n] * 3, idx[n + 1] * 3, idx[n + 2] * 3], ax = pos[A], az = pos[A + 2], d = (pos[B] - ax) * (pos[C + 2] - az) - (pos[C] - ax) * (pos[B + 2] - az); if (Math.abs(d) > 1e-7) T3.push([ax, pos[A + 1], az, pos[B] - ax, pos[B + 1] - pos[A + 1], pos[B + 2] - az, pos[C] - ax, pos[C + 1] - pos[A + 1], pos[C + 2] - az, d]); }
        yOf = (x, z) => { let hi = -1e9; for (const [ax, ay, az, ex, ey, ez, fx, fy, fz, d] of T3) { const px = x - ax, pz = z - az, v = (px * fz - fx * pz) / d, w = (ex * pz - px * ez) / d; if (v >= -1e-4 && w >= -1e-4 && v + w <= 1.0001) hi = Math.max(hi, ay + v * ey + w * fy); } return hi > -1e8 ? hi : plain(x, z); }; } }
    // the barrier: concrete, sponsors along it, the fence behind
    const line = cut.map(([x, z], m) => { const [x0, z0] = cut[Math.max(0, m - 1)], [x1, z1] = cut[Math.min(cut.length - 1, m + 1)], l = Math.hypot(x1 - x0, z1 - z0) || 1; return { x, z, y: yOf(x, z), nx: ((z1 - z0) / l) * s, nz: (-(x1 - x0) / l) * s }; }); q.line = line;
    const rib = (prof, mat, uvOf) => { const pos = [], uv = [], idx = [], M = prof.length; let d = 0; line.forEach((p, r) => { if (r) d += Math.hypot(p.x - line[r - 1].x, p.z - line[r - 1].z); prof.forEach(([o, h], j) => { pos.push(p.x + p.nx * o, p.y + h, p.z + p.nz * o); uv.push(...uvOf(d, j / (M - 1))); }); if (r) for (let j = 0; j < M - 1; j++) { const c = r * M + j, e = c - M; idx.push(e, c, e + 1, e + 1, c, c + 1); } }); const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); g.setIndex(idx); g.computeVertexNormals(); const m = new THREE.Mesh(g, mat); m.receiveShadow = true; group.add(m); return m; };
    rib([[0, -0.1], [0, 1.05], [0.6, 1.05], [0.6, -0.1]], named("rl_concrete_wall", new THREE.MeshStandardMaterial({ map: T.concrete, color: 0xF0F1F3, roughness: 0.8, side: THREE.DoubleSide })), (d, v) => [v * 1.0, d / 4]);
    rib([[-0.025, 0.14], [-0.025, 0.98]], tec.bannerM, (d, v) => [((s > 0 ? 1 : -1) * d) / 42, 0.02 + v * 0.96]); rib([[0.3, 0], [0.3, 4]], named("rl_fence", new THREE.MeshStandardMaterial({ map: T.fence, alphaTest: 0.3, side: THREE.DoubleSide })), (d, v) => [v * 1.3, d / 3]);
    { const g = new THREE.CylinderGeometry(0.07, 0.07, 4.2, 5, 1, true), L = line.filter((_, m) => m % 5 === 0), pm = new THREE.InstancedMesh(g, new THREE.MeshStandardMaterial({ color: 0x8A9098, metalness: 0.8, roughness: 0.35 }), L.length); L.forEach((p, m) => { m4.makeTranslation(p.x + p.nx * 0.3, p.y + 2.1, p.z + p.nz * 0.3); pm.setMatrixAt(m, m4); }); group.add(pm); }
    // an escape road on it, and the rest of what it's made of: each a strip between two lines of points, a little up so nothing flickers
    // through, level with the road where it meets it; painted ones (c a colour) lie on top
    { const cutUp = (L, n) => { const d = [0]; for (let m = 1; m < L.length; m++) d.push(d[m - 1] + Math.hypot(L[m][0] - L[m - 1][0], L[m][1] - L[m - 1][1])); const o = []; for (let j = 0, m = 0; j <= n; j++) { const at1 = (d[d.length - 1] * j) / n; while (m < L.length - 2 && d[m + 1] < at1) m++; const f = (at1 - d[m]) / (d[m + 1] - d[m] || 1); o.push([L[m][0] + (L[m + 1][0] - L[m][0]) * f, L[m][1] + (L[m + 1][1] - L[m][1]) * f]); } return [o, d[d.length - 1]]; };
      (q.areas ?? []).forEach((A, n0) => { const nu = Math.max(2, Math.ceil(Math.max(cutUp(A.l, 1)[1], cutUp(A.r, 1)[1]) / 1.5)), [Lp] = cutUp(A.l, nu), [Rp] = cutUp(A.r, nu), nv = Math.max(1, Math.ceil(Math.max(...Lp.map((p, j) => Math.hypot(p[0] - Rp[j][0], p[1] - Rp[j][1]))) / 2)), top = (A.c[0] === "#" ? 0.04 : 0.028) + n0 * 0.0015, pos = [], uv = [], idx = [];
        Lp.forEach((p, j) => { for (let m = 0; m <= nv; m++) { const f = m / nv, x = p[0] + (Rp[j][0] - p[0]) * f, z = p[1] + (Rp[j][1] - p[1]) * f; let d = 1e9; for (const e of E) d = Math.min(d, (e.x - x) ** 2 + (e.z - z) ** 2); pos.push(x, yOf(x, z) + Math.min(top, (A.c[0] === "#" ? 0.014 : 0.005) + 0.02 * Math.sqrt(d)), z); uv.push(x / 10, z / 10); } if (j) for (let m = 0; m < nv; m++) { const c = j * (nv + 1) + m, e = c - nv - 1; idx.push(e, c, e + 1, e + 1, c, c + 1); } });
        const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); g.setIndex(idx); g.computeVertexNormals(); let up1 = 0; for (let m = 1; m < g.attributes.normal.array.length; m += 3) up1 += g.attributes.normal.array[m]; if (up1 < 0) { for (let m = 0; m < idx.length; m += 3) [idx[m + 1], idx[m + 2]] = [idx[m + 2], idx[m + 1]]; g.setIndex(idx); g.computeVertexNormals(); }
        const mt = A.c[0] === "#" ? named(`rl_ground_line_tint_${A.c.slice(1)}`, new THREE.MeshStandardMaterial({ color: new THREE.Color(A.c).multiplyScalar(0.72), roughness: 0.85, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -2 })) : A.c === "gravel" ? gravelMat : A.c === "run" ? runMat : openRoad; if (A.c[0] !== "#") lightUp(g, mt, pos); const m = new THREE.Mesh(g, mt); m.receiveShadow = true; group.add(m); }); }
    // (rows of foam blocks across it, so nobody can go straight through: [from, to] for each row)
    for (const [A, B] of q.foam ?? []) { const l = Math.hypot(B[0] - A[0], B[1] - A[1]), n = Math.round(l / 1.06), yaw = Math.atan2(-(B[1] - A[1]), B[0] - A[0]); for (let j = 0; j < n; j++) { const f = (j + 0.5) / n, x = A[0] + (B[0] - A[0]) * f, z = A[1] + (B[1] - A[1]) * f; foam.push([x, yOf(x, z) + 0.03, z, yaw, j % 2]); } }
    // what's painted on it
    const flat = (Q, mat, lift, uvs) => { const pos = [], uv = [], idx = [], nu = Math.max(1, Math.ceil(Math.hypot(Q[1][0] - Q[0][0], Q[1][1] - Q[0][1]) / 2)), nv = Math.max(1, Math.ceil(Math.hypot(Q[3][0] - Q[0][0], Q[3][1] - Q[0][1]) / 2)); for (let i = 0; i <= nu; i++) for (let j = 0; j <= nv; j++) { const f = i / nu, g = j / nv, c = (n) => (Q[0][n] * (1 - f) + Q[1][n] * f) * (1 - g) + (Q[3][n] * (1 - f) + Q[2][n] * f) * g, x = c(0), z = c(1); pos.push(x, yOf(x, z) + lift, z); uv.push(f, g); if (i && j) { const e = i * (nv + 1) + j; idx.push(e - nv - 2, e - 1, e, e - nv - 2, e, e - nv - 1); } } const ge = new THREE.BufferGeometry(); ge.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); ge.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); const up1 = (pos[3 * (nv + 1)] - pos[0]) * (pos[5] - pos[2]) - (pos[3 * (nv + 1) + 2] - pos[2]) * (pos[3] - pos[0]) > 0; if (up1) for (let i = 0; i < idx.length; i += 3) [idx[i + 1], idx[i + 2]] = [idx[i + 2], idx[i + 1]]; ge.setIndex(idx); ge.computeVertexNormals(); const m = new THREE.Mesh(ge, mat); m.receiveShadow = true; group.add(m); };
    const bar = (A, B, w, lift = 0.016) => { const l = Math.hypot(B[0] - A[0], B[1] - A[1]) || 1, nx = (-(B[1] - A[1]) / l) * w / 2, nz = ((B[0] - A[0]) / l) * w / 2; flat([[A[0] + nx, A[1] + nz], [B[0] + nx, B[1] + nz], [B[0] - nx, B[1] - nz], [A[0] - nx, A[1] - nz]], lineMat, lift); }, mix = (A, B, f) => [A[0] + (B[0] - A[0]) * f, A[1] + (B[1] - A[1]) * f];
    for (const [L, w, lift] of q.lines ?? []) for (let m = 0; m + 1 < L.length; m++) bar(L[m], L[m + 1], w, lift);
    // (a band of paint, or a kerb, along a line of points, its corners mitred: c rw red and white blocks L long, white, dark, yellow; h how high it stands)
    for (const { p: Q, w, c, L = 1.6, h = 0, lift = 0.02 } of q.bands ?? []) { const mt = c === "rwg" ? blocks3() : c === "rw" ? named("rl_ground_line_blocks", new THREE.MeshStandardMaterial({ map: (() => { const t = tex(canvas(256, 64, (g, cw, ch) => { g.fillStyle = "#C7252C"; g.fillRect(0, 0, cw, ch); g.fillStyle = "#EDEBE4"; g.fillRect(cw / 2, 0, cw / 2, ch); g.fillStyle = "rgba(40,40,42,.16)"; for (let n = 0; n < 260; n++) g.fillRect((n * 7919) % cw, (n * 10473) % ch, 3, 2); })); t.wrapS = THREE.RepeatWrapping; return t; })(), roughness: 0.7, side: THREE.DoubleSide, polygonOffset: true, polygonOffsetFactor: -3, polygonOffsetUnits: -3 })) : c === "yellow" ? named("rl_panel_sausage", new THREE.MeshStandardMaterial({ color: 0xF2B90F, roughness: 0.55 })) : c === "dark" ? named("rl_ground_line_dark", new THREE.MeshStandardMaterial({ color: 0x35373B, roughness: 0.9, side: THREE.DoubleSide, polygonOffset: true, polygonOffsetFactor: -1, polygonOffsetUnits: -1 })) : lineMat;
      const R = []; let d = 0; for (let m = 0; m < Q.length; m++) { const A = Q[Math.max(0, m - 1)], B = Q[m], C = Q[Math.min(Q.length - 1, m + 1)], n1 = [-(B[1] - A[1]), B[0] - A[0]], n2 = [-(C[1] - B[1]), C[0] - B[0]], l1 = Math.hypot(...n1), l2 = Math.hypot(...n2), a1 = l1 ? [n1[0] / l1, n1[1] / l1] : [n2[0] / l2, n2[1] / l2], a2 = l2 ? [n2[0] / l2, n2[1] / l2] : a1; let nx = a1[0] + a2[0], nz = a1[1] + a2[1]; const l = Math.hypot(nx, nz) || 1; nx /= l; nz /= l; const k2 = 1 / Math.max(0.5, nx * a1[0] + nz * a1[1]); if (m) { const st = Math.max(1, Math.ceil(l1 / 2)); for (let j = 1; j < st; j++) R.push([A[0] + ((B[0] - A[0]) * j) / st, A[1] + ((B[1] - A[1]) * j) / st, a1[0], a1[1], d + (l1 * j) / st]); d += l1; } R.push([B[0], B[1], nx * k2, nz * k2, d]); }
      const pr = h ? [[-0.5, 0], [-0.3, h * 0.8], [0, h], [0.3, h * 0.8], [0.5, 0]] : [[-0.5, 0], [0.5, 0]], pos = [], uv = [], idx = []; R.forEach(([x, z, nx, nz, dd], m) => { pr.forEach(([o, hh], j) => { const X1 = x + nx * o * w, Z1 = z + nz * o * w; pos.push(X1, yOf(X1, Z1) + lift + hh, Z1); uv.push(dd / (2 * L), j / (pr.length - 1)); }); if (m) for (let j = 0; j + 1 < pr.length; j++) { const e = m * pr.length + j, f = e - pr.length; idx.push(f, f + 1, e, f + 1, e + 1, e); } }); const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); g.setIndex(idx); g.computeVertexNormals(); if (g.attributes.normal.getY(0) < 0) { for (let j = 0; j < idx.length; j += 3) [idx[j + 1], idx[j + 2]] = [idx[j + 2], idx[j + 1]]; g.setIndex(idx); g.computeVertexNormals(); } const ms = new THREE.Mesh(g, mt); ms.receiveShadow = true; group.add(ms); }
    for (const [[A, B], w] of q.dash ?? []) { const l = Math.hypot(B[0] - A[0], B[1] - A[1]); for (let d = 0; d + 1.5 < l; d += 3) bar(mix(A, B, d / l), mix(A, B, (d + 1.5) / l), w); }
    for (const [[A, B], w] of q.zebra ?? []) { const l = Math.hypot(B[0] - A[0], B[1] - A[1]), nx = (B[1] - A[1]) / l, nz = -(B[0] - A[0]) / l; for (let d = 0.25; d < l; d += 1) { const c = mix(A, B, d / l); bar([c[0] - nx * w / 2, c[1] - nz * w / 2], [c[0] + nx * w / 2, c[1] + nz * w / 2], 0.5); } }
    for (const Q of q.ad ?? []) flat(Q, named("rl_ground_line_ad", new THREE.MeshStandardMaterial({ map: tex(canvas(1024, 816, (g, w, h) => { g.fillStyle = "#23613F"; g.fillRect(0, 0, w, h); g.fillStyle = "#E9E4DC"; g.textAlign = "center"; g.textBaseline = "middle"; g.font = "700 270px BC, sans-serif"; g.fillText("BLUE", w / 2, h * 0.31); g.fillText("FERN", w / 2, h * 0.72); g.fillStyle = "rgba(60,60,62,.20)"; for (let n = 0; n < 2600; n++) g.fillRect((n * 7919) % w, (n * 104729) % h, 5, 3); })), roughness: 0.85, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -2 })), 0.013);
    // (the quay it stands on: a paved outline by the water, its edge a pale kerbstone, its face going down into the harbour; and a wooden landing stage)
    if (q.quay) { const st = named("rl_conc_quay", new THREE.MeshStandardMaterial({ color: 0x9A9B9C, roughness: 0.9, side: THREE.DoubleSide })), ed = named("rl_conc_quay_edge", new THREE.MeshStandardMaterial({ color: 0xD3CEC2, roughness: 0.85, side: THREE.DoubleSide })), Q = q.quay, pos = [], pe = []; for (const [A, B, C] of THREE.ShapeUtils.triangulateShape(Q.map(([x, z]) => new THREE.Vector2(x, z)), [])) for (const n of [A, B, C]) pos.push(Q[n][0], yOf(...Q[n]) - 0.06, Q[n][1]);
      const [e0q, e1q] = q.quayEdge; let cx = 0, cz = 0; for (const [x, z] of Q) { cx += x / Q.length; cz += z / Q.length; } for (let m = e0q; m < e1q; m++) { const A = Q[m], B = Q[m + 1], l = Math.hypot(B[0] - A[0], B[1] - A[1]); let nx = (B[1] - A[1]) / l, nz = -(B[0] - A[0]) / l; if ((A[0] - cx) * nx + (A[1] - cz) * nz < 0) { nx = -nx; nz = -nz; } const ya = yOf(...A), yb = yOf(...B), v = (P1, y, o, h) => [P1[0] + nx * o, y + h, P1[1] + nz * o], quad = (a1, b1, c1, d1) => pe.push(...a1, ...b1, ...c1, ...a1, ...c1, ...d1); quad(v(A, ya, -1.1, 0.1), v(B, yb, -1.1, 0.1), v(B, yb, 0.1, 0.1), v(A, ya, 0.1, 0.1)); quad(v(A, ya, 0.1, 0.1), v(B, yb, 0.1, 0.1), v(B, yb, 0.1, -4.6), v(A, ya, 0.1, -4.6)); quad(v(A, ya, -1.1, 0.1), v(B, yb, -1.1, 0.1), v(B, yb, -1.1, -0.1), v(A, ya, -1.1, -0.1)); }
      for (const [P1, mt] of [[pos, st], [pe, ed]]) { const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(P1, 3)); g.setAttribute("uv", new THREE.Float32BufferAttribute(P1.flatMap((v1, n) => (n % 3 === 0 ? [v1 / 4, P1[n + 2] / 4] : [])), 2)); g.computeVertexNormals(); if (mt === st && g.attributes.normal.getY(0) < 0) { for (let n = 0; n < P1.length; n += 9) for (let c = 0; c < 3; c++) [P1[n + 3 + c], P1[n + 6 + c]] = [P1[n + 6 + c], P1[n + 3 + c]]; g.setAttribute("position", new THREE.Float32BufferAttribute(P1, 3)); g.computeVertexNormals(); } const m = new THREE.Mesh(g, mt); m.receiveShadow = true; group.add(m); } }
    if (q.jetty) { const { p: J, y } = q.jetty, y0 = yOf(...J[0]) + y, tim = named("rl_wood_jetty", new THREE.MeshStandardMaterial({ color: 0xB9A88C, roughness: 0.85, side: THREE.DoubleSide })), sh = new THREE.Shape(J.map(([x, z]) => new THREE.Vector2(x, -z))), g = new THREE.ExtrudeGeometry(sh, { depth: 0.35, bevelEnabled: false }); g.rotateX(-Math.PI / 2); g.translate(0, y0, 0); const m = new THREE.Mesh(g, tim); m.castShadow = m.receiveShadow = true; group.add(m); }
    // (a big sponsor's board on a scaffold behind the barrier, facing the cars)
    for (const { at: [x, z], face: [fx, fz], w, h, y } of q.board ?? []) { const yaw = Math.atan2(fx - x, fz - z), y0 = yOf(x, z), G = new THREE.Group(), pole = named("rl_steel_scaffold", new THREE.MeshStandardMaterial({ color: 0x8C9298, metalness: 0.7, roughness: 0.4 })), bx = (a1, b1, c1, X1, Y1, Z1, mt) => { const o = new THREE.Mesh(new THREE.BoxGeometry(a1, b1, c1), mt); o.position.set(X1, Y1, Z1); o.castShadow = true; G.add(o); }; for (const u of [-1, -0.33, 0.33, 1]) for (const v of [0, -2]) bx(0.1, y + h, 0.1, (u * w) / 2, (y + h) / 2, v, pole); for (let l = 1; l < y + h; l += 1.6) for (const v of [0, -2]) bx(w, 0.08, 0.08, 0, l, v, pole); const f = new THREE.Mesh(new THREE.PlaneGeometry(w, h), named("rl_tex_quayboard", new THREE.MeshStandardMaterial({ map: tex(canvas(1024, 360, (g, cw, ch) => { g.fillStyle = "#0E7C7B"; g.fillRect(0, 0, cw, ch); g.fillStyle = "#F2F4F7"; g.textAlign = "center"; g.textBaseline = "middle"; g.font = "700 230px BC, sans-serif"; g.fillText("TIDELINE", cw / 2, ch / 2 + 8); })), roughness: 0.6 }))); f.position.set(0, y + h / 2, 0.08); G.add(f); G.position.set(x, y0, z); G.rotation.y = yaw; group.add(G); }
    // the yellow bump on the inside of the kerb, round the tightest bit of the bend
    if (q.kerb) { let c = a, kb = 0; for (let i = a; i <= b; i++) { const v = tr.K[at(i)] * -s; if (v > kb) { kb = v; c = i; } } const bump = named("rl_panel_sausage", new THREE.MeshStandardMaterial({ color: 0xF2B90F, roughness: 0.55 })), o0 = half + 1.05; strip(c - 5, c + 4, () => sided(s, [[o0, 0.0], [o0 + 0.1, 0.1], [o0 + 0.28, 0.13], [o0 + 0.46, 0.1], [o0 + 0.56, 0]]), bump); }
  }

  if (foam.length) for (const red of [0, 1]) { const L = foam.filter((f) => f[4] === red), im = new THREE.InstancedMesh(new THREE.BoxGeometry(1, 0.5, 0.5), named(red ? "rl_panel_foam_red" : "rl_panel_foam", new THREE.MeshStandardMaterial({ color: red ? 0xC8232B : 0xF1F1EC, roughness: 0.85 })), L.length); im.name = "RL_Foam"; L.forEach(([x, y, z, yaw], n) => { im.setMatrixAt(n, new THREE.Matrix4().makeRotationY(yaw).setPosition(x, y + 0.25, z)); }); im.castShadow = im.receiveShadow = true; im.userData.foam = L; group.add(im); }

  // ---------- the flats right behind that barrier: white, a deep balcony with a solid front along every floor, dark glass behind ----------
  for (const { p, h = 27, front } of tr.map?.hand?.flats ?? []) {
    const wh = named("rl_panel_flats", new THREE.MeshStandardMaterial({ color: 0xE6E3DC, roughness: 0.7 })), gl = named("rl_mirror_flats", new THREE.MeshStandardMaterial({ color: 0x59636B, roughness: 0.15, metalness: 0.4 })), dk = named("rl_panel_flats_dark", new THREE.MeshStandardMaterial({ color: 0x33363A, roughness: 0.7 })), e0 = front[front.length - 1], n0 = tr.nearestGlobal((p[e0][0] + p[(e0 + 1) % p.length][0]) / 2, (p[e0][1] + p[(e0 + 1) % p.length][1]) / 2, 4).i, y0 = Y[n0 < 0 ? 0 : n0] - 0.6;
    let area = 0; p.forEach(([x, z], m) => { const [x1, z1] = p[(m + 1) % p.length]; area += x * z1 - x1 * z; }); const sg = area > 0 ? 1 : -1, prism = (Q, a, b, m) => { const sh = new THREE.Shape(Q.map(([x, z]) => new THREE.Vector2(x, -z))), g = new THREE.ExtrudeGeometry(sh, { depth: b - a, bevelEnabled: false }); g.rotateX(-Math.PI / 2); g.translate(0, a, 0); const o = new THREE.Mesh(g, m); o.castShadow = o.receiveShadow = true; group.add(o); };
    prism(p, y0, y0 + h, wh); const F0 = 4.6, FH = 3.05, nf = Math.floor((h - F0 - 0.6) / FH);
    for (const m of front) { const [x0, z0] = p[m], [x1, z1] = p[(m + 1) % p.length], l = Math.hypot(x1 - x0, z1 - z0), tx = (x1 - x0) / l, tz = (z1 - z0) / l, nx = tz * sg, nz = -tx * sg, yaw = Math.atan2(nx, nz), put = (w, hh, d, u, o, y, mt) => { const b = new THREE.Mesh(new THREE.BoxGeometry(w, hh, d), mt); b.position.set(x0 + tx * u + nx * o, y0 + y + hh / 2, z0 + tz * u + nz * o); b.rotation.y = yaw; b.castShadow = b.receiveShadow = true; group.add(b); };
      for (let u = 2.4; u < l - 1.6; u += 4.1) { put(2.3, 3.1, 0.12, u, 0.02, 0.6, dk); } put(l, 0.35, 0.5, l / 2, 0.1, F0 - 0.45, wh);
      for (let f = 0; f < nf; f++) { const y = F0 + f * FH, back = f === nf - 1 ? -0.6 : 0; put(l - 0.4, FH - 0.5, 0.1, l / 2, 0.04, y + 0.25, gl); put(l, 0.28, 1.5, l / 2, 0.35 + back, y - 0.05, wh); put(l, 0.95, 0.14, l / 2, 1.05 + back, y + 0.1, wh); for (let u = 0.1; u <= l; u += (l - 0.2) / Math.max(1, Math.round(l / 7.5))) put(0.24, FH, 1.2, u, 0.5 + back, y, wh); }
      put(l + 0.3, 0.5, 1.7, l / 2, 0.3, h - 0.4, wh); }
  }

  // ---------- pit lane: its own road (tr.pitRoad), the pit wall, garages, boxes and the speed-limit lines ----------
  const pitInfo = { boxes: [] };
  if (tr.pitRoad) {
    const R = tr.pitRoad, M = R.N, s = pit.side, tk = R.tk, ts = tk === 0 ? 1 : -1; // ts: sign of "towards the track" in pit-road terms
    const cl = (i) => Math.max(0, Math.min(M - 1, i));
    // a ribbon along the pit road with a cross-section [[offset, height], …] (offsets in the pit road's own
    // left/right terms, listed right to left); `prof` may be a function of the sample
    const pstrip = (a, b, prof, mat, { vScale = 10, uScale = 1, lift = 0 } = {}) => {
      const pos = [], uv = [], idx = []; let M0 = 0;
      for (let n = a; n <= b; n++) {
        const i = cl(n), pr0 = typeof prof === "function" ? prof(i) : prof;
        // (each piece of the cross-section split in 6, so the surface can follow the track's ground where it lies over it: R.groundY)
        const pr = []; for (let m = 0; m < pr0.length; m++) { if (m === 0) { pr.push(pr0[0]); continue; } const [o0, h0] = pr0[m - 1], [o1, h1] = pr0[m]; for (let q = 1; q <= 6; q++) pr.push([o0 + (o1 - o0) * q / 6, h0 + (h1 - h0) * q / 6]); }
        M0 = pr.length;
        for (let m = 0; m < M0; m++) { const [o, h] = pr[m]; pos.push(R.X[i] + R.LX[i] * o, (R.groundY ? R.groundY(i, o) : R.Y[i]) + h + lift, R.Z[i] + R.LZ[i] * o); uv.push((m / (M0 - 1)) * uScale, R.dist[i] / vScale); }
        if (n < b) for (let m = 0; m < M0 - 1; m++) { const o = (n - a) * M0 + m; idx.push(o, o + M0, o + 1, o + 1, o + M0, o + M0 + 1); }
      }
      const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); g.setIndex(idx); g.computeVertexNormals();
      lightUp(g, mat, pos);
      const m = new THREE.Mesh(g, mat); m.receiveShadow = true; group.add(m); return m;
    };
    const order = (pts) => (pts[0][0] <= pts[pts.length - 1][0] ? pts : pts.slice().reverse()); // right to left, so faces point up
    const prunsP = (test) => { const out = []; let a = -1; for (let i = 0; i <= M; i++) { const ok = i < M && test(i); if (ok && a < 0) a = i; if (!ok && a >= 0) { if (i - a > 1) out.push([a, i - 1]); a = -1; } } return out; };
    const conc = named("rl_concrete", new THREE.MeshStandardMaterial({ map: T.concrete, roughness: 0.85, side: THREE.DoubleSide }));
    // the teams, in the game's order; on the web your team gets the first garage (nearest the pit entry)
    const crews = TEAMS.map((t) => ({ team: t.team, body: t.body, accent: t.accent })); if (team && team.team !== crews[0].team) { const k = crews.findIndex((t) => t.team === team.team); if (k > 0) [crews[0], crews[k]] = [crews[k], crews[0]]; }
    const SP = [["NORTHWIND", "#1D4E89", "#F2F4F7"], ["ARCLIGHT", "#F2F4F7", "#E2502B"], ["TIDELINE", "#0E7C7B", "#F2F4F7"], ["QUILLON", "#16181D", "#F5C518"], ["BLUEFERN", "#F2F4F7", "#2E7D4F"], ["RACELIMIT", "#16181D", "#FFA51F"]];
    const kit = pitKit({ tex, canvas, teams: crews, sponsors: SP });
    // (the boards again, turned to run along the pit road's own strips: they repeat along v)
    kit.boardsV = new THREE.MeshStandardMaterial({ map: tex(canvas(256, 4096, (g, w, h) => { g.translate(w, 0); g.rotate(Math.PI / 2); if (ts < 0) { g.translate(h, w); g.rotate(Math.PI); } g.drawImage(kit.M.boards.map.image, 0, 0); })), roughness: 0.6, side: THREE.DoubleSide });
    // (garTrack: the garages stand on the track's side of the lane — Monaco; GS is the garages' side, gDoor where their doors are)
    const garTrack = !!R.garTrack, GS = garTrack ? ts : -ts, inGar = (i) => R.mj[i] >= R.garages[0] - 24 && R.mj[i] <= R.garages[1] + 24;
    const gOut = (i) => R.wall[R.gk][i], gDoor = (i) => (garTrack ? R.wall[R.tk][i] : gOut(i));
    const tIn = (i) => (garTrack && inGar(i) ? R.wall[R.tk][i] : R.bar[i] ? R.hw[i] : R.hw[i] + 0.3);
    // the surface: from the pit wall (or the track's edge where they merge) out to the garages / outer wall
    // (in front of the garages it carries on under the building, which is straight where the lane may bend)
    pstrip(0, M - 1, (i) => order(garTrack ? [[ts * (tIn(i) + (inGar(i) ? 2.5 : 0)), 0.0], [-ts * gOut(i), 0.0]] : [[ts * tIn(i), 0.0], [-ts * (gOut(i) + (inGar(i) ? 5 : 0)), 0.0]]), asphaltMat, { vScale: 6, lift: 0.012 });
    // white lines: along the edge on the track side where they merge (you mustn't cross it), the fast
    // lane / working lane line by the garages, and the speed-limit lines across the lane
    const yellowM = new THREE.MeshStandardMaterial({ color: 0xE9B91E, roughness: 0.75 });
    for (const [a, b] of prunsP((i) => !R.bar[i])) pstrip(a, b, (i) => order([[ts * (R.hw[i] + 0.05), 0.02], [ts * (R.hw[i] + 0.3), 0.02]]), tr.cfg.pitExitLine && R.dist[a] > R.limitTo ? yellowM : lineMat, { lift: 0.012 });
    const gIdx = []; for (let i = 0; i < M; i++) if (R.mj[i] >= R.garages[0] && R.mj[i] <= R.garages[1]) gIdx.push(i);
    if (gIdx.length) pstrip(gIdx[0], gIdx[gIdx.length - 1], order([[GS * (R.hw[gIdx[0]] - 0.05), 0.02], [GS * (R.hw[gIdx[0]] + 0.15), 0.02]]), lineMat, { lift: 0.012 });
    const limitLine = (d, label) => {
      let i = 0; while (i < M - 1 && R.dist[i] < d) i++;
      pstrip(i, i + 1, order([[ts * tIn(i), 0.022], [-ts * gOut(i), 0.022]]), lineMat, { lift: 0.012 });
      // a sign on the pit wall side: the speed limit
      const sign = new THREE.Mesh(new THREE.BoxGeometry(1.0, 1.0, 0.06), new THREE.MeshStandardMaterial({ map: tex(canvas(128, 128, (g) => { g.fillStyle = "#F4F4F4"; g.fillRect(0, 0, 128, 128); g.lineWidth = 12; g.strokeStyle = label === "end" ? "#16181D" : "#C8161A"; g.beginPath(); g.arc(64, 64, 52, 0, 7); g.stroke(); g.fillStyle = "#16181D"; g.font = "700 50px BC, sans-serif"; g.textAlign = "center"; g.textBaseline = "middle"; g.fillText("80", 64, 67); if (label === "end") { g.lineWidth = 8; g.beginPath(); g.moveTo(26, 102); g.lineTo(102, 26); g.stroke(); } })), roughness: 0.6 }));
      const o = -ts * (gOut(i) - 0.4); sign.position.set(R.X[i] + R.LX[i] * o, R.Y[i] + 1.6, R.Z[i] + R.LZ[i] * o); sign.rotation.y = Math.atan2(R.TX[i], R.TZ[i]) + Math.PI; group.add(sign);
      const post = new THREE.Mesh(new THREE.CylinderGeometry(0.04, 0.04, 1.1, 6), new THREE.MeshStandardMaterial({ color: 0x8A9098 })); post.position.set(sign.position.x, R.Y[i] + 0.55, sign.position.z); group.add(post);
    };
    limitLine(R.limitFrom, "start"); limitLine(R.limitTo, "end");
    // the pit wall between the track and the lane, with a debris fence along the garages
    // (each end of the pit wall gets a striped crash cushion, like the real ones)
    const noseM = new THREE.MeshStandardMaterial({ map: tex(canvas(64, 64, (g) => { g.fillStyle = "#F5C518"; g.fillRect(0, 0, 64, 64); g.fillStyle = "#16181D"; for (let k = -64; k < 128; k += 22) { g.beginPath(); g.moveTo(k, 0); g.lineTo(k + 11, 0); g.lineTo(k + 11 - 64, 64); g.lineTo(k - 64, 64); g.fill(); } })), roughness: 0.6 });
    for (const [a, b] of prunsP((i) => R.bar[i] && !(garTrack && inGar(i)))) {
      pstrip(a, b, (i) => order([[ts * R.hw[i], 0], [ts * R.hw[i], 1.1], [ts * (R.hw[i] + R.WALL), 1.1], [ts * (R.hw[i] + R.WALL), 0]]), conc, { vScale: 4 });
      for (const [e, dir] of [[a, -1], [b, 1]]) {
        const o = ts * (R.hw[e] + R.WALL / 2), nose = new THREE.Mesh(new RoundedBoxGeometry(0.95, 1.1, 2.2, 2, 0.3), noseM);
        nose.position.set(R.X[e] + R.LX[e] * o - R.TX[e] * dir * 1.0, R.Y[e] + 0.55, R.Z[e] + R.LZ[e] * o - R.TZ[e] * dir * 1.0); nose.rotation.y = Math.atan2(R.TX[e], R.TZ[e]); nose.castShadow = true; group.add(nose);
      }
    }
    // the fence on it: fine steel mesh between posts (see-through, so it doesn't hide the garages)
    const meshT = tex(canvas(128, 128, (g) => { g.clearRect(0, 0, 128, 128); g.fillStyle = "rgba(120,125,130,.95)"; for (let k = 0; k < 128; k += 16) { g.fillRect(k, 0, 1.6, 128); g.fillRect(0, k, 128, 1.6); } }));
    const pf = new THREE.MeshStandardMaterial({ map: meshT, transparent: true, opacity: 0.55, depthWrite: false, side: THREE.DoubleSide, metalness: 0.3, roughness: 0.6 }), fenceO = (i) => (garTrack ? -ts * (gOut(i) + 0.1) : ts * (R.hw[i] + 0.3)), WTOP = garTrack ? 1.0 : 1.1;
    if (gIdx.length) {
      const f0 = Math.max(0, gIdx[0] - 40), f1 = Math.min(M - 1, gIdx[gIdx.length - 1] + 40), pH = heap(kit); pstrip(f0, f1, (i) => [[fenceO(i), WTOP], [fenceO(i), 3.4]], pf, { vScale: 1.4, uScale: 1.7 });
      let last = -99; for (let i = f0; i <= f1; i++) if (R.dist[i] - last >= 4) { last = R.dist[i]; const o = fenceO(i); pH.box(kit.M.steel, 0.07, 2.45, 0.07, R.X[i] + R.LX[i] * o, R.Y[i] + WTOP + 1.2, R.Z[i] + R.LZ[i] * o); }
      pH.done(group);
      for (const h of [1.6, 3.4]) pstrip(f0, f1, (i) => [[fenceO(i) - 0.02, WTOP + h - 1.05], [fenceO(i) + 0.02, WTOP + h - 1.0]], kit.M.steel);
      // sponsors' boards along the wall, facing the track
      if (!garTrack) pstrip(f0, f1, (i) => [[ts * (R.hw[i] + R.WALL + 0.03), ts > 0 ? 1.0 : 0.15], [ts * (R.hw[i] + R.WALL + 0.03), ts > 0 ? 0.15 : 1.0]].reverse(), kit.boardsV, { vScale: 38 });
    }
    // the outer wall where there are no garages (with the garages on the track side, all the way)
    for (const [a, b] of prunsP((i) => garTrack || !(R.mj[i] >= R.garages[0] && R.mj[i] <= R.garages[1]))) pstrip(a, b, (i) => order([[-ts * gOut(i), 0], [-ts * gOut(i), 1.0], [-ts * (gOut(i) + 0.4), 1.0]]), conc, { vScale: 4 });
    const teams = crews.map((t) => t.team), cols = crews.map((t) => t.body);
    const [g0, g1] = pit.garages, segLen = (g1 - g0) / 10;
    // (on the track side the garages are only as deep as the room between the track's barrier and the lane allows)
    const depthAt = (pg) => (garTrack ? Math.max(7, Math.min(18, R.off[pg] - gDoor(pg) - (W[pit.k][at(Math.round(R.mj[pg]))] + 1.8))) : 18), depth = 18;
    pitInfo.garageRow = { at: [], out: [], depth, cols, len: g1 - g0, trackSide: garTrack };
    const pitAt = (j) => { let pi = 0, bd = Infinity; for (let n = 0; n < M; n++) { const q2 = Math.abs(R.mj[n] - j); if (q2 < bd) { bd = q2; pi = n; } } return pi; };
    // The pit building: one straight building for all ten teams, following the lane's slope end to end (pits.js).
    {
      const pgs = []; for (let t = 0; t < 10; t++) pgs.push(pitAt(g0 + (t + 0.5) * segLen));
      const doorPt = (pg) => { const o = GS * gDoor(pg); return new THREE.Vector3(R.X[pg] + R.LX[pg] * o, R.Y[pg], R.Z[pg] + R.LZ[pg] * o); };
      const A = doorPt(pgs[0]), B = doorPt(pgs[9]), xAxis = B.clone().sub(A), span = xAxis.length(); xAxis.normalize();
      const pm = pgs[5], zAxis = new THREE.Vector3(-GS * R.LX[pm], 0, -GS * R.LZ[pm]); zAxis.sub(xAxis.clone().multiplyScalar(zAxis.dot(xAxis))).normalize();
      const yAxis = new THREE.Vector3().crossVectors(zAxis, xAxis).normalize(); let dir = 1;
      if (yAxis.y < 0) { xAxis.negate(); yAxis.negate(); dir = -1; } // (keep it the right way up: then the row runs the other way along x)
      const seg = span / 9, depth = Math.min(...pgs.map(depthAt), ...(garTrack ? [-16, 16].map((d) => depthAt(pitAt((d < 0 ? g0 : g1) + d))) : []));
      kit.crowd = kit.crowd ?? new THREE.MeshStandardMaterial({ name: "rl_crowd", map: T.crowd, roughness: 0.9 });
      const g = pitBuilding(kit, { seg, depth, order: dir, slug: tr.cfg.slug }); pitInfo.kit = kit;
      for (let t = 0; t < 10; t++) { pitInfo.garageRow.at.push(pgs[t]); pitInfo.garageRow.out.push(gOut(pgs[t])); }
      const mid = A.clone().add(B).multiplyScalar(0.5);
      g.quaternion.setFromRotationMatrix(new THREE.Matrix4().makeBasis(xAxis, yAxis, zAxis)); g.position.copy(mid);
      group.add(g);
      // each team's stand on the pit wall, opposite its garages (where there is a pit wall across the lane)
      const S = heap(kit);
      for (let t = 0; t < 10; t++) { const i = pgs[t]; const o = garTrack ? -ts * gOut(i) : ts * R.hw[i]; if (!garTrack && !R.bar[i]) continue; pitStand(kit, S, t, { x: R.X[i] + R.LX[i] * o, y: R.Y[i], z: R.Z[i] + R.LZ[i] * o, ry: Math.atan2(GS * R.LX[i], GS * R.LZ[i]) }, WTOP); }
      S.done(group);
    }
    for (let t = 0; t < 10; t++) {
      const pg = pitAt(g0 + (t + 0.5) * segLen);
      // the pit box: a painted rectangle in the working lane in front of the garage
      const pi = pg;
      const bo = GS * (R.hw[pi] + (gDoor(pi) - R.hw[pi]) * 0.45), bx = R.X[pi] + R.LX[pi] * bo, bz = R.Z[pi] + R.LZ[pi] * bo;
      const box = new THREE.Mesh(new THREE.PlaneGeometry(3.6, 7.2), new THREE.MeshStandardMaterial({ map: tex(canvas(144, 288, (cg, w, h) => {
        // (corners, and a bar for each axle to stop on, in white and the team's colour)
        cg.clearRect(0, 0, w, h); cg.fillStyle = "#EDEEEF"; const c = 34, l = 6; for (const x of [2, w - 2 - l]) cg.fillRect(x, 2, l, h - 4); for (const y of [2, h - 2 - l]) cg.fillRect(2, y, w - 4, l); void c;
        for (const y of [h * 0.2, h * 0.68]) { cg.fillStyle = cols[t]; cg.fillRect(18, y, w - 36, 13); cg.fillStyle = "#EDEEEF"; for (const x of [18, w - 40]) cg.fillRect(x, y - 16, 22, 5); }
        cg.fillStyle = "rgba(20,20,22,.55)"; for (const x of [32, w - 62]) for (let q = 0; q < 5; q++) { cg.globalAlpha = 0.34; cg.fillRect(x + (q % 2), 6 + q * 16, 30 - (q % 2) * 2, h - 12 - q * 34); } cg.globalAlpha = 1; // (rubber laid down by the slicks: wide smooth bands)
      })), transparent: true, roughness: 0.7, polygonOffset: true, polygonOffsetFactor: -3 }));
      box.rotation.set(-Math.PI / 2, 0, Math.atan2(R.TX[pi], R.TZ[pi])); box.position.set(bx, R.Y[pi] + 0.03, bz); group.add(box);
      pitInfo.boxes.push({ team: teams[t], color: cols[t], x: bx, z: bz, pidx: pi, yaw: Math.atan2(R.TX[pi], R.TZ[pi]) });
    }
    { const pm = pitAt((g0 + g1) / 2), om = GS * (gDoor(pm) + depthAt(pm) / 2); keepOut.push({ x: R.X[pm] + R.LX[pm] * om, z: R.Z[pm] + R.LZ[pm] * om, hl: (g1 - g0) / 2 + 30, hw: depth / 2 + 20, ang: Math.atan2(R.TX[pm], R.TZ[pm]) }); }
  }

  // ---------- terrain: follows the track, rolling away from it ----------
  let minX = Infinity, maxX = -Infinity, minZ = Infinity, maxZ = -Infinity;
  for (let i = 0; i < N; i += 10) { minX = Math.min(minX, X[i]); maxX = Math.max(maxX, X[i]); minZ = Math.min(minZ, Z[i]); maxZ = Math.max(maxZ, Z[i]); }
  const PAD = 450; minX -= PAD; maxX += PAD; minZ -= PAD; maxZ += PAD;
  const samples = []; for (let i = 0; i < N; i += 25) samples.push(i);
  const CS = 50, cw = Math.ceil((maxX - minX) / CS) + 1, ch = Math.ceil((maxZ - minZ) / CS) + 1, coarse = new Float32Array(cw * ch);
  for (let gz = 0; gz < ch; gz++) for (let gx = 0; gx < cw; gx++) { const x = minX + gx * CS, z = minZ + gz * CS; let ws = 0, hs = 0; for (const i of samples) { const d2 = (X[i] - x) ** 2 + (Z[i] - z) ** 2 + 400; const w = 1 / (d2 * d2); ws += w; hs += w * Y[i]; } coarse[gz * cw + gx] = hs / ws; }
  const coarseAt = (x, z) => { const fx = (x - minX) / CS, fz = (z - minZ) / CS, ix = Math.min(cw - 2, Math.max(0, Math.floor(fx))), iz = Math.min(ch - 2, Math.max(0, Math.floor(fz))), tx = fx - ix, tz = fz - iz; const a = coarse[iz * cw + ix], b = coarse[iz * cw + ix + 1], c = coarse[(iz + 1) * cw + ix], d = coarse[(iz + 1) * cw + ix + 1]; return a + (b - a) * tx + (c - a) * tz + (a - b - c + d) * tx * tz; };
  const land = globalThis.RL_DENSE && tr.map?.skyline ? farLand(tr, tr.map.skyline) : null; // (the hills round it, for the Unity version: farland.js)
  const hills = (x, z) => (land ? land.relief(x, z) : 0) + Math.sin(x * 0.004) * 9 + Math.cos(z * 0.0033) * 11 + Math.sin((x + z) * 0.009) * 3;
  // Zandvoort lies in real sand dunes: steep, crooked ridges up to 10 m high and 60–80 m apart that start right behind the
  // barriers, with hollows between them, bare sand where the wind has opened them up. [height, how sandy 0..1]; lower where houses stand.
  const DU = (tr.cfg.scenery ?? "") === "dunes", duB = new Map(); if (DU) for (const b of [...(tr.map?.buildings ?? []), ...(tr.map?.skyline?.buildings ?? [])]) { let x = 0, z = 0; for (const q of b.p) { x += q[0]; z += q[1]; } x /= b.p.length; z /= b.p.length; const key = Math.floor(x / 60) * 10007 + Math.floor(z / 60); (duB.get(key) ?? duB.set(key, []).get(key)).push([x, z]); }
  const duneAt = (x, z) => {
    if (!DU) return [0, 0];
    let bd = 1e9; for (let a = -1; a <= 1; a++) for (let b = -1; b <= 1; b++) for (const q of duB.get((Math.floor(x / 60) + a) * 10007 + Math.floor(z / 60) + b) ?? []) bd = Math.min(bd, (q[0] - x) ** 2 + (q[1] - z) ** 2);
    const edge = Math.min(x - minX, maxX - x, z - minZ, maxZ - z), f = (0.12 + 0.88 * smoothstep(14, 58, Math.sqrt(bd))) * smoothstep(20, 150, edge);
    const u = x + 15 * Math.sin(z * 0.021) + 8 * Math.sin(z * 0.053 + 1), v = z + 13 * Math.sin(x * 0.019 + 2) + 7 * Math.sin(x * 0.061), rg = (q) => (1.14 - Math.sqrt(Math.sin(q) ** 2 + 0.02)) ** 1.5, a = rg(u * 0.039 + 0.9 * Math.sin(v * 0.016)), b = rg(v * 0.047 + 0.9 * Math.sin(u * 0.021) + 1), big = 0.6 + 0.4 * Math.sin(u * 0.011 + 1) * Math.sin(v * 0.013), h = (a * 0.62 + b * 0.5 + a * b * 0.3) * big, small = Math.sin(u * 0.16 + 2 * Math.sin(v * 0.09)) * Math.sin(v * 0.18 + 1);
    return [f * (15 * h + 0.9 * small - 1), smoothstep(0.16, 0.42, h * 0.5 + 0.42 * Math.sin(u * 0.034 + 2) * Math.sin(v * 0.041) + 0.12 * small - 0.08) * smoothstep(0.35, 0.7, f)];
  };
  // the ground right by the track sits just under it (out to the barrier, or the garages by the pits);
  // further out it blends between nearby parts of the track, then into rolling hills
  let terrainH = null; // the terrain mesh's heights once it's built (carved under the roads), see below
  const groundAt = (x, z) => { const g = groundRaw(x, z); if (terrainH) { const t = terrainH(x, z); if (t != null && t < g.h) g.h = t; } return g; };
  const groundRaw = (x, z) => { const g = groundBase(x, z); if (DU) g.h += duneAt(x, z)[0] * (g.flat == null ? 1 : smoothstep(g.flat + 1, g.flat + 19, g.d)); return g; };
  const groundBase = (x, z) => {
    let n = tr.nearestGlobal(x, z, 3);
    // (that only looks about 75 m round; the ground keeps some of the track's height out to 185 m or so, and where the
    // search stopped short it jumped straight to the far hills' height: straight-edged cliffs up to 30 m tall all
    // round the circuit. So further out, the nearest of the 6 m samples, then the points round it.)
    if (n.i < 0 || n.d2 > 60 * 60) {
      let bq = -1, bd = Infinity; for (let q = 0; q < gS.length; q++) { const j = gS[q], dd = (X[j] - x) ** 2 + (Z[j] - z) ** 2; if (dd < bd) { bd = dd; bq = j; } }
      for (let j = Math.max(0, bq - 5); j <= Math.min(N - 1, bq + 5); j++) { const dd = (X[j] - x) ** 2 + (Z[j] - z) ** 2; if (dd < bd) { bd = dd; bq = j; } }
      n = { i: bd < 260 * 260 ? bq : -1, d2: bd };
    }
    if (n.i < 0) return { h: coarseAt(x, z) + hills(x, z), d: 999 };
    const i = n.i, d = Math.sqrt(n.d2), lat = (x - X[i]) * LX[i] + (z - Z[i]) * LZ[i], k = lat >= 0 ? 0 : 1;
    let flat = W[k][i] + 3; if (pit && k === pit.k && WT[k][i] === 2) flat = pit.laneOut + 26;
    const far = coarseAt(x, z) + hills(x, z), t = smoothstep(flat, flat + 160, d);
    if (d <= flat || t >= 1) return { h: (hAt(i, lat) - 0.3) * (1 - t) + far * t, d, flat };
    // Beyond the verge the ground takes its height from every part of the track nearby, the closer the more — not
    // just from the nearest one. With the nearest alone, half way between two parts of the lap at different heights
    // (Spa's hillside between Les Combes and Bruxelles: 30 m apart in height) the ground jumped from one to the
    // other in a sheer cliff, a "huge drop in the grass". Now it slopes from one to the other.
    // (each sample of the track says what the ground here would be if it were the only track near — its own height
    // close by, the far hills' beyond 160 m — and they're averaged, the closer the sample the more it counts)
    let ws = 0, hs = 0;
    for (let q = 0; q < gS.length; q++) {
      const j = gS[q], dx = x - X[j], dz = z - Z[j], dj = Math.sqrt(dx * dx + dz * dz), fj = (dx * LX[j] + dz * LZ[j] >= 0 ? gF0[q] : gF1[q]), tj = smoothstep(fj, fj + 160, dj);
      const e = Math.max(0, dj - fj), w = 1 / (e * e * e + 8);
      ws += w; hs += w * ((Y[j] - 0.3) * (1 - tj) + far * tj);
    }
    return { h: hs / ws, d, flat };
  };
  // (the track sampled every 6 m for that, with how far the flat ground reaches on each side)
  const gS = [], gF0 = [], gF1 = [];
  for (let j = 0; j < N; j += 6) { gS.push(j); for (const [k, arr] of [[0, gF0], [1, gF1]]) arr.push(pit && k === pit.k && WT[k][j] === 2 ? pit.laneOut + 26 : W[k][j] + 3); }
  {
    const STEP = DU ? 5 : 8, nx = Math.ceil((maxX - minX) / STEP), nz = Math.ceil((maxZ - minZ) / STEP);
    const g = new THREE.PlaneGeometry(nx * STEP, nz * STEP, nx, nz); g.rotateX(-Math.PI / 2);
    const pos = g.attributes.position, uv = g.attributes.uv, colA = [];
    const x0 = (minX + maxX) / 2 - (nx * STEP) / 2, z0 = (minZ + maxZ) / 2 - (nz * STEP) / 2, H = new Float32Array((nx + 1) * (nz + 1));
    for (let iz = 0; iz <= nz; iz++) for (let ix = 0; ix <= nx; ix++) H[iz * (nx + 1) + ix] = groundRaw(x0 + ix * STEP, z0 + iz * STEP).h;
    // carve: wherever there's a road surface (the track out to its barriers, the pit lane, the garages),
    // the four corners of the terrain square it's in go below it, so the ground can never poke through
    const carve = (x, z, hs) => { const fx = (x - x0) / STEP, fz = (z - z0) / STEP, ix = Math.floor(fx), iz = Math.floor(fz); if (ix < 0 || iz < 0 || ix >= nx || iz >= nz) return; for (const [a, b] of [[0, 0], [1, 0], [0, 1], [1, 1]]) { const k = (iz + b) * (nx + 1) + ix + a; if (H[k] > hs) H[k] = hs; } };
    for (let i = 0; i < N; i += 2) for (const s of [1, -1]) { const k = sideK(s), lim = W[k][i] + 6; for (let o = 0; o <= lim; o += 2.5) { const oo = s * Math.min(o, lim); carve(X[i] + LX[i] * oo, Z[i] + LZ[i] * oo, hAt(i, oo) - 0.4); } }
    if (tr.pitRoad) { const R = tr.pitRoad; for (let i = 0; i < R.N; i += 2) { const out = Math.max(R.wall[0][i] === 40 ? R.hw[i] : R.wall[0][i], R.wall[1][i] === 40 ? R.hw[i] : R.wall[1][i]) + 4; for (let o = -out; o <= out; o += 2.5) carve(R.X[i] + R.LX[i] * o, R.Z[i] + R.LZ[i] * o, (R.groundY ? R.groundY(i, Math.max(-out + 4, Math.min(out - 4, o))) : R.Y[i]) - 0.4); } }
    settleWater(tr, (x, z) => groundRaw(x, z).h);
    // the shore: the land comes down to the water in a slope, not a cliff (only where it's clear of the track)
    if (tr.map && (tr.map.sea || tr.water?.some((w) => !w.pool))) {
      const D = new Float32Array(H.length).fill(1e6), LV = new Float32Array(H.length), sx = nx + 1, set = (x, z, l) => { const a = Math.round((x - x0) / STEP), b = Math.round((z - z0) / STEP); if (a >= 0 && b >= 0 && a <= nx && b <= nz) { D[b * sx + a] = 0; LV[b * sx + a] = l; } };
      if (tr.map.sea) { const S = tr.map.sea; for (const [iz, a, n] of S.rows) for (let k = 0; k < n; k += 1) set(S.x0 + (a + k + 0.5) * S.cell, S.z0 + (iz + 0.5) * S.cell, S.level); }
      for (const w of tr.water ?? []) if (!w.pool) { const xs = w.p.map((q) => q[0]), zs = w.p.map((q) => q[1]); for (let b = Math.max(0, Math.ceil((Math.min(...zs) - z0) / STEP)); b <= Math.min(nz, (Math.max(...zs) - z0) / STEP); b++) for (let a = Math.max(0, Math.ceil((Math.min(...xs) - x0) / STEP)); a <= Math.min(nx, (Math.max(...xs) - x0) / STEP); a++) if (inPoly(x0 + a * STEP, z0 + b * STEP, w.p)) { D[b * sx + a] = 0; LV[b * sx + a] = w.level; } }
      const see = (k, q, d) => { if (D[q] + d < D[k]) { D[k] = D[q] + d; LV[k] = LV[q]; } }, dg = STEP * 1.414;
      for (let b = 0; b <= nz; b++) for (let a = 0; a <= nx; a++) { const k = b * sx + a; if (a) see(k, k - 1, STEP); if (b) { see(k, k - sx, STEP); if (a) see(k, k - sx - 1, dg); if (a < nx) see(k, k - sx + 1, dg); } }
      for (let b = nz; b >= 0; b--) for (let a = nx; a >= 0; a--) { const k = b * sx + a; if (a < nx) see(k, k + 1, STEP); if (b < nz) { see(k, k + sx, STEP); if (a) see(k, k + sx - 1, dg); if (a < nx) see(k, k + sx + 1, dg); } }
      for (let b = 0; b <= nz; b++) for (let a = 0; a <= nx; a++) { const k = b * sx + a, d = D[k]; if (!d || d > 260) continue; const want = LV[k] + 1.2 + Math.max(0, d - 8) * 0.2 + (d / 60) ** 2; if (H[k] <= want) continue; const g = groundRaw(x0 + a * STEP, z0 + b * STEP), t = smoothstep((g.flat ?? 0) + 6, (g.flat ?? 0) + 46, g.d); H[k] += (want - H[k]) * t; }
    } // (ponds and lakes: their level, and the ground under them)
    for (const c of tr.carveExtra ?? []) carve(c[0], c[1], c[2]); // (water and the like, see trackprops)
    terrainH = (x, z) => { const fx = (x - x0) / STEP, fz = (z - z0) / STEP, ix = Math.floor(fx), iz = Math.floor(fz); if (ix < 0 || iz < 0 || ix >= nx || iz >= nz) return null; const tx = fx - ix, tz = fz - iz, a = H[iz * (nx + 1) + ix], b = H[iz * (nx + 1) + ix + 1], c = H[(iz + 1) * (nx + 1) + ix], d = H[(iz + 1) * (nx + 1) + ix + 1]; return Math.max(a, b, c, d) === Math.min(a, b, c, d) ? a : a + (b - a) * tx + (c - a) * tz + (a - b - c + d) * tx * tz; };
    tr.terrain = { H, x0, z0, nx, nz, STEP };
    for (let i = 0; i < pos.count; i++) { const x = pos.getX(i) + (minX + maxX) / 2, z = pos.getZ(i) + (minZ + maxZ) / 2, ix = Math.round((x - x0) / STEP), iz = Math.round((z - z0) / STEP), h = H[iz * (nx + 1) + ix]; pos.setY(i, h); uv.setXY(i, x / 5, z / 5); const v = (0.88 + Math.sin(x * 0.03) * Math.cos(z * 0.025) * 0.08 + (Math.random() - 0.5) * 0.05) * (lit ? lightAt(x, z) : 1), s = DU ? duneAt(x, z)[1] : 0; colA.push(v * (0.97 + 0.42 * s), v * (1 + 0.16 * s), v * (0.92 - 0.02 * s)); }
    g.setAttribute("color", new THREE.Float32BufferAttribute(colA, 3)); g.computeVertexNormals();
    // (in a city the ground between the buildings is paved, not grass)
    const m = new THREE.Mesh(g, named(SC === "city" ? "rl_ground_terrain_paved" : DUNE ? "rl_ground_terrain_dune" : "rl_ground_terrain", new THREE.MeshStandardMaterial({ map: SC === "city" ? T.apron : sandy && !DUNE ? T.sand : T.grass, normalMap: SC === "city" ? T.asphaltN : sandy && !DUNE ? T.sandN : T.grassN, vertexColors: true, roughness: 1, color: SC === "city" ? 0xD8D6D0 : DUNE ? 0xEBDDB0 : 0xFFFFFF })));
    m.position.set((minX + maxX) / 2, 0, (minZ + maxZ) / 2); m.receiveShadow = true; group.add(m);
    // (for the Unity version, in the green cities: paved only near the road, the streets and the buildings, lawns with trees in between)
    const GREEN = SC === "city" && ["singapore", "monte-carlo", "baku", "madring"].includes(tr.cfg.slug);
    if (globalThis.RL_DENSE && tr.map) {
      const pav = new Uint8Array(nx * nz), mark = (x, z, r) => { for (let a = Math.floor((x - r - x0) / STEP); a <= Math.floor((x + r - x0) / STEP); a++) for (let b = Math.floor((z - r - z0) / STEP); b <= Math.floor((z + r - z0) / STEP); b++) if (a >= 0 && b >= 0 && a < nx && b < nz) pav[b * nx + a] = 1; };
      const along = (p, r, close) => { for (let i = close ? 0 : 1; i < p.length; i++) { const [a, b] = p[(i || p.length) - 1], [c, d] = p[i], n = Math.max(1, Math.ceil(Math.hypot(c - a, d - b) / 5)); for (let k = 0; k <= n; k++) mark(a + ((c - a) * k) / n, b + ((d - b) * k) / n, r); } };
      if (GREEN) for (let i = 0; i < N; i += 3) for (const s of [1, -1]) for (let o = 0; o < W[sideK(s)][i] + 11; o += 6) mark(X[i] + LX[i] * o * s, Z[i] + LZ[i] * o * s, 3);
      if (GREEN && tr.pitRoad) { const R = tr.pitRoad; for (let i = 0; i < R.N; i += 3) mark(R.X[i], R.Z[i], 26); }
      if (GREEN) { for (const r of tr.map.roads ?? []) if (!r.t) along(r.p, (r.w ?? 6) / 2 + 1.5); for (const b of tr.map.buildings ?? []) along(b.p, 3.5, true); for (const a of tr.map.areas ?? []) if (a.k === "paved") along(a.p, 1, true); }
      // (Monaco's harbour has quays round it, not lawns)
      if (tr.cfg.slug === "monte-carlo") { for (const w of tr.water ?? []) if (!w.pool) along(w.p, 30, true); const S = tr.map.sea; if (S) for (const [iz, a, n] of S.rows) for (const q of [a, a + n]) mark(S.x0 + q * S.cell, S.z0 + (iz + 0.5) * S.cell, 30); }
      const src = g.index.array, A = [], B = [], C = [], steep = (ix, iz) => { const k = iz * (nx + 1) + ix, a = H[k], b = H[k + 1], c = H[k + nx + 1], d = H[k + nx + 2]; return !sandy && Math.max(a, b, c, d) - Math.min(a, b, c, d) > STEP * 1.05; }; for (let iz = 0; iz < nz; iz++) for (let ix = 0; ix < nx; ix++) { const q = (iz * nx + ix) * 6, L = steep(ix, iz) ? C : !GREEN || pav[iz * nx + ix] ? A : B; for (let k = 0; k < 6; k++) L.push(src[q + k]); }
      const g2 = g.clone(), g3 = g.clone(); g.setIndex(A); g2.setIndex(B); g3.setIndex(C);
      if (DU) { // (bare sand: the squares that are sandy at all four corners)
        const src = [...g.index.array], A = [], S = [], sd = new Uint8Array((nx + 1) * (nz + 1)); for (let iz = 0; iz <= nz; iz++) for (let ix = 0; ix <= nx; ix++) sd[iz * (nx + 1) + ix] = duneAt(x0 + ix * STEP, z0 + iz * STEP)[1] > 0.55 ? 1 : 0;
        for (let t = 0; t < src.length; t += 3) (sd[src[t]] + sd[src[t + 1]] + sd[src[t + 2]] === 3 ? S : A).push(src[t], src[t + 1], src[t + 2]); const gs = g.clone(), ca = Float32Array.from(gs.attributes.color.array); for (let k = 0; k < ca.length; k += 3) { const l = ca[k + 1] / 1.16; ca[k] = l; ca[k + 1] = l; ca[k + 2] = l; } gs.setAttribute("color", new THREE.BufferAttribute(ca, 3)); g.setIndex(A); gs.setIndex(S);
        const ms = new THREE.Mesh(gs, named("rl_ground_terrain_sand", new THREE.MeshStandardMaterial({ map: T.sand, normalMap: T.sandN, vertexColors: true, roughness: 1 }))); ms.position.copy(m.position); ms.receiveShadow = true; group.add(ms); }
      if (C.length) { const m3 = new THREE.Mesh(g3, new THREE.MeshStandardMaterial({ name: "rl_conc_rock", color: 0x9C9382, roughness: 1 })); g3.deleteAttribute("color"); m3.position.copy(m.position); m3.receiveShadow = true; group.add(m3); } // (too steep for grass: bare rock)
      if (GREEN) { const m2 = new THREE.Mesh(g2, named("rl_ground_terrain", new THREE.MeshStandardMaterial({ map: T.grass, normalMap: T.grassN, vertexColors: true, roughness: 1 }))); m2.position.copy(m.position); m2.receiveShadow = true; group.add(m2); }
      if (GREEN) tr.lawn = (x, z) => { const a = Math.floor((x - x0) / STEP), b = Math.floor((z - z0) / STEP); return a > 0 && b > 0 && a < nx - 1 && b < nz - 1 && !pav[b * nx + a]; }, tr.lawnBox = [x0, z0, nx * STEP, nz * STEP];
    }
    const skirt = new THREE.Mesh(new THREE.RingGeometry(Math.max(maxX - minX, maxZ - minZ) * 0.55, 9000, 64, 1), new THREE.MeshStandardMaterial({ name: "rl_far_ground", color: DUNE ? 0x7C7650 : sandy ? 0xB59A6E : SC === "city" ? (tr.lawn ? 0x59694A : 0x7A776C) : 0x4A5E38, roughness: 1 })); // (a city goes on as a city: grey-green)
    skirt.rotation.x = -Math.PI / 2; skirt.position.set((minX + maxX) / 2, Math.min(coarseAt((minX + maxX) / 2, (minZ + maxZ) / 2) - 6, ...(tr.water ?? []).filter((w) => w.hand).map((w) => w.level - 5)), (minZ + maxZ) / 2); group.add(skirt);
    if (land) { // the land beyond, to the horizon
      const wet = (x, z) => { for (const w of tr.water ?? []) if (!w.pool && inPoly(x, z, w.p)) return w.level; return null; }, R = land.ring([x0, z0, x0 + nx * STEP, z0 + nz * STEP], (x, z) => coarseAt(x, z) + hills(x, z), wet);
      const gr = new THREE.BufferGeometry(); gr.setAttribute("position", new THREE.Float32BufferAttribute(R.pos, 3)); gr.setAttribute("color", new THREE.Float32BufferAttribute(R.col, 3)); gr.setAttribute("uv", new THREE.Float32BufferAttribute(R.pos.flatMap((_, k) => (k % 3 ? [] : [R.pos[k] / 420, R.pos[k + 2] / 420])), 2)); gr.setIndex(R.idx); gr.computeVertexNormals();
      group.add(new THREE.Mesh(gr, new THREE.MeshStandardMaterial({ name: "rl_far_hills", vertexColors: true, roughness: 1, map: (() => { // (trees and bare patches seen from kilometres off: dark clumps on lighter ground)
        const t = tex(canvas(1024, 1024, (c) => { c.fillStyle = sandy ? "#E9E6E0" : "#D8DACB"; c.fillRect(0, 0, 1024, 1024); let q = 5; const rr = () => ((q = (q * 16807) % 2147483647) / 2147483647); for (let k = 0; k < (sandy ? 1500 : 15000); k++) { const g = Math.sin(k * 0.31) * 0.5 + 0.5, x = rr() * 1024, y = rr() * 1024, r = 2 + rr() * 5, cl = Math.sin(x * 0.0123) * Math.sin(y * 0.0184) + Math.sin(x * 0.0307 + 2) * Math.sin(y * 0.0245 + 1); if (cl < rr() * 1.4 - 0.9) continue; c.fillStyle = sandy ? `rgba(150,140,125,${0.1 + g * 0.2})` : `rgba(${70 + g * 40},${84 + g * 40},${62 + g * 30},${0.35 + g * 0.4})`; for (const ox of [-1024, 0, 1024]) for (const oy of [-1024, 0, 1024]) if (x + ox > -9 && x + ox < 1033 && y + oy > -9 && y + oy < 1033) { c.beginPath(); c.arc(x + ox, y + oy, r, 0, 6.3); c.fill(); } } })); t.wrapS = t.wrapT = THREE.RepeatWrapping; return t; })() })));
    }
  }

  if (land) { const sky = tr.map.skyline, [c0, c1] = sky.center, [th, s, tx, tz] = sky.fit, at2 = (la, lo) => { const e = (lo - c1) * Math.cos((c0 * Math.PI) / 180) * 111320, v = -(la - c0) * 110574; return [s * (Math.cos(th) * e - Math.sin(th) * v) + tx, s * (Math.sin(th) * e + Math.cos(th) * v) + tz]; }; for (const [x, z, r] of keepFree(tr.cfg.slug, sky, at2)) keepOut.push({ x, z, hl: r, hw: r, ang: 0 }); } // (a landmark's own stand goes there)
  // ---------- grandstands: only where the whole stand is clear of the track and the pits ----------
  const inPits = (x, z, pad) => { if (!pit) return false; const n = tr.nearestGlobal(x, z, 3); if (n.i < 0) return false; const i = n.i, lat = (x - X[i]) * LX[i] + (z - Z[i]) * LZ[i]; return Math.sign(lat) === pit.side && WT[pit.k][i] === 2 && Math.abs(lat) < pit.laneOut + 18 + pad; };
  const inKeepOut = (x, z, pad = 0) => inPits(x, z, pad) || keepOut.some((r) => { const dx = x - r.x, dz = z - r.z, c = Math.cos(r.ang), s2 = Math.sin(r.ang); const al = dx * s2 + dz * c, ac = dx * c - dz * s2; return Math.abs(al) < r.hl + pad && Math.abs(ac) < r.hw + pad; });
  // the pit road (where it runs on its own away from the track, too)
  const pitGrid = new Map(), PC = 25, RR = tr.pitRoad;
  if (RR) for (let i = 0; i < RR.N; i += 2) { const key = Math.floor(RR.X[i] / PC) * 100003 + Math.floor(RR.Z[i] / PC); if (!pitGrid.has(key)) pitGrid.set(key, []); pitGrid.get(key).push(i); }
  const clearOfPit = (x, z, margin) => { if (!RR) return true; const gx = Math.floor(x / PC), gz = Math.floor(z / PC); for (let a = -2; a <= 2; a++) for (let b = -2; b <= 2; b++) for (const i of pitGrid.get((gx + a) * 100003 + gz + b) ?? []) { const r = Math.max(RR.hw[i] + 3, RR.wall[RR.gk][i]) + margin; if ((RR.X[i] - x) ** 2 + (RR.Z[i] - z) ** 2 < r * r) return false; } return true; };
  const clearOfTrack = (x, z, margin) => { if (!clearOfPit(x, z, margin)) return false; const n = tr.nearestGlobal(x, z, 3); if (n.i < 0) return true; const i = n.i, lat = (x - X[i]) * LX[i] + (z - Z[i]) * LZ[i], k = lat >= 0 ? 0 : 1; const op = (tr.open ?? []).find((q) => q.k === k && i >= q.a && i <= q.b); if (op) { const u = op.along(x, z), P = op.p; let m = 0; while (m < P.length - 2 && op.along(...P[m + 1]) < u) m++; const [x0, z0] = P[m], [x1, z1] = P[m + 1], l = Math.hypot(x1 - x0, z1 - z0); return Math.sqrt(n.d2) > half + margin && (((x - x0) * (z1 - z0) - (z - z0) * (x1 - x0)) / l) * op.s > margin; } return Math.sqrt(n.d2) > W[k][i] + margin; };
  // (the stands the map knows are built by trackworld.js on their own outlines; these made-up ones keep off them)
  const isStand = (b) => b.b === "grandstand", mapStands = []; for (const b of tr.map?.buildings ?? []) if (isStand(b)) for (let i = 0; i < b.p.length; i++) { const [x0, z0] = b.p[i], [x1, z1] = b.p[(i + 1) % b.p.length], n = Math.max(1, Math.ceil(Math.hypot(x1 - x0, z1 - z0) / 8)); for (let k = 0; k < n; k++) mapStands.push([x0 + ((x1 - x0) * k) / n, z0 + ((z1 - z0) * k) / n]); }
  const byMapStand = (x, z) => mapStands.some(([a, b]) => (a - x) ** 2 + (b - z) ** 2 < 15 ** 2), standMats = standMaterials(T.crowd, [0x1D4E89, 0x0E7C7B, 0xE2502B, 0x23272F, 0x2E7D4F][N % 5]), roadFrom = (x, z) => { const n = tr.nearestGlobal(x, z, 4); return n.i < 0 ? 1e9 : n.d2; };
  const overWater = (x, z) => (tr.water ?? []).some((w) => !w.pool && inPoly(x, z, w.p)); // (Montreal had one standing in the river)
  function tryStand(i, s, len, rows) {
    const k = sideK(s), D = rows * 0.85, ang = Math.atan2(TX[i], TZ[i]);
    for (const extra of [6, 14, 26, 40]) {
      const o = W[k][i] + extra, cx = X[i] + LX[i] * s * (o + D / 2), cz = Z[i] + LZ[i] * s * (o + D / 2);
      let ok = true;
      for (let a = -0.5; a <= 0.5 && ok; a += 0.05) for (const b of [-0.5, 0, 0.5]) { const px = cx + TX[i] * a * len + LX[i] * s * b * D, pz = cz + TZ[i] * a * len + LZ[i] * s * b * D; if (!clearOfTrack(px, pz, 4) || inKeepOut(px, pz, 4) || byMapStand(px, pz) || overWater(px, pz)) { ok = false; break; } }
      if (!ok) continue;
      { const K = new Kit(), q = (a, b) => [cx + TX[i] * a * len + LX[i] * s * b * D, cz + TZ[i] * a * len + LZ[i] * s * b * D]; stand(K, [q(-0.5, -0.5), q(0.5, -0.5), q(0.5, 0.5), q(-0.5, 0.5)], roadFrom, (x, z) => groundAt(x, z).h, i % 30); K.into(group, standMats); }
      keepOut.push({ x: cx, z: cz, hl: len / 2 + 4, hw: D / 2 + 6, ang });
      return true;
    }
    return false;
  }
  {
    const opp = pit ? -pit.side : -1;
    tryStand(at(-150), opp, 150, 20); // opposite the pits
    const corners = [...tr.corners].sort((a, b) => Math.abs(tr.K[b.i]) - Math.abs(tr.K[a.i]));
    let placed = 0;
    for (const c of corners) { if (placed >= 4) break; const outside = tr.K[c.i] > 0 ? 1 : -1; /* K > 0 turns right: the outside is on the left */ if (tryStand(c.i, outside, 90, 14) || tryStand(at(c.i - 60), outside, 80, 12)) placed++; }
  }

  // ---------- the real surroundings from OpenStreetMap: buildings, water, tunnels, bridges (trackworld.js) ----------
  const mapRes = buildMap({ tr, group, tex, canvas, groundAt, strip, sided, inKeepOut, clearOfPit, clearOfTrack, isNight, dusk: tr.cfg.time === "dusk", sideK, crowd: T.crowd, standMats, roadFrom });
  // ---------- buildings, floodlights, marshals, billboards, bridges, the paddock… (trackprops.js) ----------
  const props = addProps({ mapRes, tr, group, tex, canvas, hAt, sideK, clearOfTrack, inKeepOut, keepOut, groundAt, fenceOff: 2, fo, lit, isNight, lamps, pitInfo });

  // ---------- scenery: trees, palms or bushes depending on the circuit, kept away from the track, the pits,
  // the stands and the buildings (far enough that even the biggest crown stays behind the fence). Grouped in 300 m cells so only what's in view is drawn. ----------
  {
    // how much of what, per kind of place
    const MIX = {
      forest: { fir: 7000 }, alpine: { fir: 4200, leafy: 1400 }, park: { leafy: 4500, fir: 500 }, countryside: { leafy: 1800 },
      plains: { leafy: 900 }, tropical: { palm: 1600, leafy: 2200 }, desert: { palm: 380 }, dunes: { bush: 3000, leafy: 90 },
      city: { palm: tr.cfg.cc === "MC" || tr.cfg.cc === "SG" || tr.cfg.cc === "US" || tr.cfg.cc === "ES" ? 300 : 0, leafy: tr.cfg.cc === "AZ" ? 250 : 120 },
    }[SC] ?? { fir: 4000 };
    // where the map says trees really are (single trees, woods) go first, shared out between the kinds of tree;
    // with plenty of those only a few more are scattered at random
    const spots = mapRes.treeSpots.slice(); for (let i = spots.length - 1; i > 0; i--) { const j = Math.floor(rnd() * (i + 1)); [spots[i], spots[j]] = [spots[j], spots[i]]; }
    const mixTotal = Object.values(MIX).reduce((a, b) => a + (b || 0), 0) || 1; let spotPtr = 0;
    const place = (count, near, far, gap) => {
      const out = []; let tries = 0;
      const share = Math.round((spots.length * count) / mixTotal), end = Math.min(spots.length, spotPtr + share);
      for (; spotPtr < end && out.length < count; spotPtr++) {
        const { x, z } = spots[spotPtr], gd = groundAt(x, z);
        if (gd.d < (gd.flat ?? 0) + gap || inKeepOut(x, z, gap + 3) || !clearOfTrack(x, z, gap + 1) || props.blocked(x, z, gap) || mapRes.blocked(x, z, gap * 0.5)) continue;
        out.push({ x, z, h: gd.h, sc: 0.75 + rnd() * 0.8, yaw: rnd() * 6.283, r: rnd() });
      }
      if (spots.length > 400) count = out.length + Math.round(count * 0.2);
      while (out.length < count && tries++ < count * 12) {
        const i = Math.floor(rnd() * N), s = rnd() < 0.5 ? -1 : 1, off = s * (W[sideK(s)][i] + near + rnd() ** 1.7 * far);
        const x = X[i] + LX[i] * off, z = Z[i] + LZ[i] * off, gd = groundAt(x, z); if (gd.d < (gd.flat ?? 0) + gap || inKeepOut(x, z, gap + 3) || !clearOfTrack(x, z, gap + 1) || props.blocked(x, z, gap) || mapRes.blocked(x, z, gap)) continue;
        out.push({ x, z, h: gd.h, sc: 0.75 + rnd() * 0.8, yaw: rnd() * 6.283, r: rnd() });
      }
      return out;
    };
    const cellsOf = (list, size = 300) => { const cells = new Map(); for (const t of list) { const key = Math.floor(t.x / size) * 10007 + Math.floor(t.z / size); if (!cells.has(key)) cells.set(key, []); cells.get(key).push(t); } return [...cells.values()]; };
    const add = (m, pad = 8) => { if (m.instanceColor) m.instanceColor.needsUpdate = true; m.computeBoundingSphere(); m.boundingSphere.radius += pad; m.userData.tree = true; group.add(m); };
    // (every tree, for the Unity version, which grows its own: [kind 0 fir 1 leafy 2 bush 3 palm, x, ground y, z, height, crown radius, turn, tint 0..1])
    const TREES = (group.userData.trees ??= []);
    const V = new THREE.Vector3(), Sv = new THREE.Vector3(), c = new THREE.Color();
    const trunkM = new THREE.MeshStandardMaterial({ color: 0x4A3826, roughness: 1 });
    // firs
    if (MIX.fir) {
      const mat = new THREE.MeshStandardMaterial({ map: T.needle, roughness: 0.95 }); T.needle.repeat.set(2, 2);
      const tierG = [0, 1, 2].map((t) => new THREE.ConeGeometry(3.4 - t * 0.9, 4.2, 7, 1, true)), trunkG = new THREE.CylinderGeometry(0.25, 0.4, 4, 5, 1, true);
      for (const list of cellsOf(place(MIX.fir, 9, 330, 7))) {
        const tiers = tierG.map((g) => new THREE.InstancedMesh(g, mat, list.length)), trunks = new THREE.InstancedMesh(trunkG, trunkM, list.length);
        list.forEach((t, j) => { TREES.push([0, t.x, t.h, t.z, 11.3 * t.sc, 3.4 * t.sc, t.yaw, t.r]); c.setHSL(0.28 + t.r * 0.06, 0.25 + t.r * 0.15, 0.36 + (1 - t.r) * 0.14); for (let k = 0; k < 3; k++) { q.setFromAxisAngle(up, t.yaw + k); m4.compose(V.set(t.x, t.h + (4 + k * 2.6) * t.sc, t.z), q, Sv.setScalar(t.sc)); tiers[k].setMatrixAt(j, m4); tiers[k].setColorAt(j, c); } m4.compose(V.set(t.x, t.h + 2 * t.sc, t.z), q, Sv.setScalar(t.sc)); trunks.setMatrixAt(j, m4); });
        for (const m of [...tiers, trunks]) add(m);
      }
    }
    // broad-leaved trees and bushes: a trunk and a lumpy round crown
    for (const [kind, count] of [["leafy", MIX.leafy], ["bush", MIX.bush]]) {
      if (!count) continue;
      const bush = kind === "bush", leafM = new THREE.MeshStandardMaterial({ map: T.leaf, roughness: 0.95, flatShading: true });
      const crownG = new THREE.IcosahedronGeometry(1, 1); { const p = crownG.attributes.position; for (let v = 0; v < p.count; v++) { const f = 0.85 + Math.sin(p.getX(v) * 7.1 + p.getZ(v) * 5.3) * 0.12 + Math.cos(p.getY(v) * 6.7) * 0.08; p.setXYZ(v, p.getX(v) * f, p.getY(v) * f * 0.85, p.getZ(v) * f); } crownG.computeVertexNormals(); }
      const trunkG = new THREE.CylinderGeometry(0.22, 0.35, 1, 5, 1, true);
      for (const list of cellsOf(place(count, bush ? 4 : 8, bush ? 160 : 300, bush ? 4.5 : 8))) {
        const crowns = new THREE.InstancedMesh(crownG, leafM, list.length), trunks = bush ? null : new THREE.InstancedMesh(trunkG, trunkM, list.length);
        list.forEach((t, j) => {
          const r = bush ? 1.2 + t.r * 1.4 : 3 + t.r * 2.6, th = bush ? 0 : 2.5 + t.r * 2.5;
          TREES.push([bush ? 2 : 1, t.x, t.h, t.z, bush ? r * 1.5 : th + r * 1.6, r, t.yaw, t.r]);
          c.setHSL(0.22 + t.r * 0.1, sandy ? 0.22 : 0.35, (sandy ? 0.32 : 0.3) + (1 - t.r) * 0.12);
          q.setFromAxisAngle(up, t.yaw); m4.compose(V.set(t.x, t.h + th + r * 0.75, t.z), q, Sv.set(r, r, r)); crowns.setMatrixAt(j, m4); crowns.setColorAt(j, c);
          if (trunks) { m4.compose(V.set(t.x, t.h + th / 2 + 0.3, t.z), q, Sv.set(1, th + 0.6, 1)); trunks.setMatrixAt(j, m4); }
        });
        add(crowns); if (trunks) add(trunks);
      }
    }
    // palms: a tall thin trunk and a crown of drooping fronds
    if (MIX.palm) {
      const frondG = (() => { const parts = []; for (let f = 0; f < 7; f++) { const g = new THREE.ConeGeometry(0.55, 4.2, 3, 1, true); g.translate(0, 2.1, 0); g.rotateX(1.25 + (f % 2) * 0.25); g.rotateY((f / 7) * Math.PI * 2); parts.push(g.toNonIndexed()); } const pos = []; for (const g of parts) pos.push(...g.attributes.position.array); const g = new THREE.BufferGeometry(); g.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); g.computeVertexNormals(); return g; })();
      const palmTrunk = new THREE.CylinderGeometry(0.16, 0.26, 1, 6, 1, true), frondM = new THREE.MeshStandardMaterial({ color: 0xFFFFFF, roughness: 0.9, side: THREE.DoubleSide, flatShading: true }), barkM = new THREE.MeshStandardMaterial({ color: 0x8A7558, roughness: 1 });
      for (const list of cellsOf(place(MIX.palm, SC === "desert" ? 6 : 7, SC === "desert" ? 90 : 220, 6))) {
        const crowns = new THREE.InstancedMesh(frondG, frondM, list.length), trunks = new THREE.InstancedMesh(palmTrunk, barkM, list.length);
        list.forEach((t, j) => { const ht = 7 + t.r * 7; TREES.push([3, t.x, t.h, t.z, ht + 1.5, 4 * (0.9 + t.r * 0.3), t.yaw, t.r]); c.setHSL(0.24 + t.r * 0.06, 0.45, 0.28 + t.r * 0.1); q.setFromAxisAngle(up, t.yaw); m4.compose(V.set(t.x, t.h + ht / 2, t.z), q, Sv.set(1, ht, 1)); trunks.setMatrixAt(j, m4); m4.compose(V.set(t.x, t.h + ht, t.z), q, Sv.setScalar(0.9 + t.r * 0.3)); crowns.setMatrixAt(j, m4); crowns.setColorAt(j, c); });
        add(crowns); add(trunks);
      }
    }
    // (the lawns of the green cities, see the ground above: a tree here and there, in loose groups)
    if (tr.lawn) { const [bx, bz, bw, bd] = tr.lawnBox, palm = tr.cfg.slug === "singapore" ? 0.3 : tr.cfg.slug === "monte-carlo" ? 0.14 : 0.04; let n = 0; for (let k = 0; k < 90000 && n < 5200; k++) {
      const x = bx + rnd() * bw, z = bz + rnd() * bd; if (!tr.lawn(x, z) || Math.sin(x * 0.021 + 1.3 * Math.sin(z * 0.017)) + Math.sin(z * 0.026) < rnd() * 1.6 - 0.9) continue; let d = 1e9; for (let i = 0; i < N; i += 12) d = Math.min(d, (x - X[i]) ** 2 + (z - Z[i]) ** 2); d = Math.sqrt(d); if (d > 420 || d < 16) continue;
      const gd = groundAt(x, z); if (gd.d < (gd.flat ?? 0) + 6 || inKeepOut(x, z, 9) || !clearOfTrack(x, z, 7) || props.blocked(x, z, 6) || mapRes.blocked(x, z, 5)) continue; const q = rnd(), r = 3 + rnd() * 2.8, ht = 8 + rnd() * 6; n++;
      TREES.push(q < palm ? [3, x, gd.h, z, ht + 1.5, 4.2, rnd() * 6.283, rnd()] : q < 0.88 ? [1, x, gd.h, z, 4.5 + r * 1.6, r, rnd() * 6.283, rnd()] : [2, x, gd.h, z, 1.6 + rnd() * 1.4, 1.2 + rnd(), rnd() * 6.283, rnd()]); } }
    // (for the Unity version, which can draw far more of them: the woods near the track filled in properly, a tree every
    // 6 or 7 m as in a real one; only listed, not drawn here. export-track.mjs asks for them)
    if (globalThis.RL_DENSE && mapRes.woods?.length) {
      const all = [], cut = (MIX.fir ?? 0) / ((MIX.fir ?? 0) + (MIX.leafy ?? 0) || 1); let x0 = 1e9, x1 = -1e9, z0 = 1e9, z1 = -1e9; for (let i = 0; i < N; i += 10) { x0 = Math.min(x0, X[i]); x1 = Math.max(x1, X[i]); z0 = Math.min(z0, Z[i]); z1 = Math.max(z1, Z[i]); }
      for (const w of mapRes.woods) { const xs = w.p.map((p) => p[0]), zs = w.p.map((p) => p[1]);
        for (let gx = Math.max(x0 - 230, Math.min(...xs)); gx < Math.min(x1 + 230, Math.max(...xs)); gx += 6.4) for (let gz = Math.max(z0 - 230, Math.min(...zs)); gz < Math.min(z1 + 230, Math.max(...zs)); gz += 6.4) {
          const x = gx + (rnd() - 0.5) * 5.4, z = gz + (rnd() - 0.5) * 5.4; if (!mapRes.inPoly(x, z, w.p)) continue; let d = 1e9; for (let i = 0; i < N; i += 12) d = Math.min(d, (x - X[i]) ** 2 + (z - Z[i]) ** 2); d = Math.sqrt(d); if (d > 230 || (d > 95 && rnd() < 0.55)) continue;
          const gd = groundAt(x, z); if (gd.d < (gd.flat ?? 0) + 6 || inKeepOut(x, z, 9) || !clearOfTrack(x, z, 7) || props.blocked(x, z, 6) || mapRes.blocked(x, z, 5)) continue; all.push([x, gd.h, z, w.k === "scrub"]); } }
      for (let i = all.length - 1; i > 0; i--) { const j = Math.floor(rnd() * (i + 1)); [all[i], all[j]] = [all[j], all[i]]; }
      for (const [x, y, z, scrub] of all.slice(0, 20000)) { const k = scrub && rnd() < 0.7 ? 2 : rnd() < cut ? 0 : 1, sc = 0.95 + rnd() * 0.8, r = 2.6 + rnd() * 2.2; TREES.push(k === 0 ? [0, x, y, z, 11.3 * sc, 3 * sc, rnd() * 6.283, rnd()] : k === 1 ? [1, x, y, z, 5.5 + r * 1.7, r, rnd() * 6.283, rnd()] : [2, x, y, z, 1.6 + rnd() * 1.4, 1.2 + rnd(), rnd() * 6.283, rnd()]); }
    }
  }

  // ---------- the start gantry: a steel truss over the road with the start lights and, beside them, the message screen ----------
  {
    // (its legs behind the barrier on each side; beside the pits, on the pit wall. Three metres from the edge of the road,
    // where they were, was in the pit lane at some circuits.)
    const g8 = at(8), leg = (k) => (WT[k][g8] === 2 ? W[k][g8] + 0.25 : fo(k, g8) + 0.5), oL = leg(0), oR = leg(1);
    const pk = pit ? pit.k : 1, pkS = pk === 0 ? 1 : -1, oP = pk === 0 ? oL : oR, oF = pk === 0 ? oR : oL;
    // The lights hang over the middle of the road, the screen beside them, and the truss stands on a pillar at each end: by the
    // pits on the pit wall, on the other side behind the barrier. Where that barrier is far off across the run-off (Zandvoort:
    // 38 m) the pillar stands in the run-off instead, just past the road's edge, in a block of concrete with tyres in front: a
    // truss all the way over would put the lights nowhere near the road.
    const far = oF > half + 7.5, oE = far ? half + 4.6 : oF, xP = pkS * oP, xE = -pkS * oE, mid = 0, dz = 0.6, dx0 = 0.38; // (along the gantry the drivers' left is +x)
    if (far) tr.gantry = { i: g8, o: -pkS * oE, along: 1.9, across: 0.95 }; // (export-track.mjs makes the block solid)
    const g = new THREE.Group(), w = oP + oE, cen = (xP + xE) / 2, y0 = 6.9, y1 = 8.5;
    const mat = new THREE.MeshStandardMaterial({ name: "rl_steel_gantry", color: 0x9DA3AA, metalness: 0.6, roughness: 0.42 }), box = new THREE.MeshStandardMaterial({ name: "rl_panel_lights", color: 0x101215, roughness: 0.55 });
    const put = (geo, m, x, y, z, rz = 0, rx = 0) => { const q = new THREE.Mesh(geo, m); q.position.set(x, y, z); q.rotation.set(rx, 0, rz); q.castShadow = true; g.add(q); return q; };
    const tube = (x0, a0, z0, x1, a1, z1, r = 0.05) => { const A = new THREE.Vector3(x0, a0, z0), B = new THREE.Vector3(x1, a1, z1), d = B.clone().sub(A), q = new THREE.Mesh(new THREE.CylinderGeometry(r, r, d.length(), 6, 1, true), mat); q.position.copy(A).add(B).multiplyScalar(0.5); q.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), d.normalize()); q.castShadow = true; g.add(q); };
    // the truss: four tubes with a zigzag between them, across the road and down each leg
    const xA = cen - w / 2, xB = cen + w / 2, n = Math.max(6, Math.round(w / 1.7));
    for (const y of [y0, y1]) for (const z of [-dz, dz]) tube(xA - dx0, y, z, xB + dx0, y, z, 0.075);
    for (let k = 0; k < n; k++) { const a = xA + (w * k) / n, b = xA + (w * (k + 1)) / n, u = k % 2; for (const z of [-dz, dz]) { tube(a, u ? y1 : y0, z, b, u ? y0 : y1, z, 0.036); tube(b, y0, z, b, y1, z, 0.03); } for (const y of [y0, y1]) { tube(a, y, u ? -dz : dz, b, y, u ? dz : -dz, 0.03); tube(b, y, -dz, b, y, dz, 0.03); } }
    // the two pillars: four tubes and their bracing all the way up, a brace into the truss, a painted sleeve round the bottom, a foot
    for (const [x, inn] of [[xA, 1], [xB, -1]]) {
      const pit0 = Math.abs(x - xP) < 0.01, base = 0, m = 6;
      for (const dx of [-dx0, dx0]) for (const z of [-dz, dz]) tube(x + dx, base, z, x + dx, y1, z, 0.075);
      for (let k = 0; k < m; k++) { const u = k % 2, a = base + ((y0 - base) * k) / m, b = base + ((y0 - base) * (k + 1)) / m; for (const z of [-dz, dz]) { tube(x + (u ? dx0 : -dx0), a, z, x + (u ? -dx0 : dx0), b, z, 0.034); tube(x - dx0, b, z, x + dx0, b, z, 0.034); } for (const dx of [-dx0, dx0]) { tube(x + dx, a, u ? dz : -dz, x + dx, b, u ? -dz : dz, 0.034); tube(x + dx, b, -dz, x + dx, b, dz, 0.034); } }
      for (const z of [-dz, dz]) { tube(x + inn * dx0, y0 - 1.5, z, x + inn * (dx0 + 1.5), y0, z, 0.06); tube(x - dx0, y1, z, x + dx0, y0, z, 0.036); } for (const dx of [-dx0, dx0]) tube(x + dx, y1, -dz, x + dx, y1, dz, 0.05);
      const sl = new THREE.MeshStandardMaterial({ name: "rl_panel_gantry_leg", color: 0x12383F, roughness: 0.5 }), yl = new THREE.MeshStandardMaterial({ name: "rl_panel_gantry_band", color: 0xF5C518, roughness: 0.5 }); put(new THREE.BoxGeometry(dx0 * 2 + 0.22, 2.3, dz * 2 + 0.22), sl, x, 2.65, 0); for (const y of [1.6, 3.7]) put(new THREE.BoxGeometry(dx0 * 2 + 0.25, 0.16, dz * 2 + 0.25), yl, x, y, 0);
      if (far && !pit0) { const cm = new THREE.MeshStandardMaterial({ name: "rl_conc_gantry", color: 0xB9BCBD, roughness: 0.9 }), rb = new THREE.MeshStandardMaterial({ name: "rl_panel_tyre_stack", color: 0x1B1C1E, roughness: 0.95 }), belt = new THREE.MeshStandardMaterial({ name: "rl_panel_gantry_belt", color: 0xE9EBEC, roughness: 0.6 }); put(new THREE.BoxGeometry(1.7, 1.15, 3.4), cm, x, 0.5, 0); for (let r = 0; r < 3; r++) for (const e of [-0.56, 0, 0.56]) for (let h = 0; h < 4; h++) put(new THREE.CylinderGeometry(0.31, 0.31, 0.25, 14), rb, x + e, 0.1 + h * 0.26, -2.03 - r * 0.6); put(new THREE.BoxGeometry(1.86, 0.5, 0.04), belt, x, 0.62, -3.6); } else put(new THREE.BoxGeometry(1.3, 0.35, 1.9), mat, x, 0.1, 0);
    }
    // (on its other side, for anyone looking back up the road, the race's sponsor right across it)
    { const bw = Math.min(26, w * 0.82, 2 * (oE - 0.5)), bt = tex(canvas(2048, 128, (c, W0, H0) => { c.fillStyle = "#12383F"; c.fillRect(0, 0, W0, H0); c.textAlign = "center"; c.textBaseline = "middle"; for (const [x, wd] of [[200, 330], [W0 - 200, 330]]) { c.fillStyle = "#F5C518"; c.fillRect(x - wd / 2, 14, wd, H0 - 28); c.fillStyle = "#16181D"; c.font = "italic 800 78px BC, sans-serif"; c.fillText("QUILLON", x, H0 / 2 + 5); } c.fillStyle = "#F4F7F7"; c.font = "600 72px BC, sans-serif"; c.fillText("Driven by the next corner", W0 / 2, H0 / 2 + 4); })); put(new THREE.PlaneGeometry(bw, bw / 16), new THREE.MeshStandardMaterial({ name: "rl_tex_gantry", map: bt, roughness: 0.55 }), mid, 7.7, 0.73); put(new THREE.BoxGeometry(bw + 0.1, bw / 16 + 0.1, 0.06), box, mid, 7.7, 0.68); }
    // the lights: five columns, each with two reds at the bottom, a green over them and an amber on top, in deep round hoods,
    // facing the grid. The same again, small, on the pit wall side, low enough to see from the front rows under the halo.
    const hood = new THREE.CylinderGeometry(1, 1.06, 1, 20, 1, true), lens = new THREE.CircleGeometry(1, 24), lights = [];
    const off = { red: 0x2A0507, green: 0x04200F, amber: 0x2A1A03 }, lampM = (k, c) => new THREE.MeshStandardMaterial({ name: "rl_start_" + k, color: off[c], emissive: { red: 0xFF1A1A, green: 0x16E05A, amber: 0xFFA216 }[c], emissiveIntensity: 0, roughness: 0.25 }), RED = [0, 1, 2, 3, 4].map((k) => lampM("red_" + k, "red")), GRN = lampM("green", "green"), AMB = lampM("amber", "amber");
    const panel = (cx, cy, z, sc) => { // (sc 1: lamps 34 cm across)
      put(new THREE.BoxGeometry(4.5 * sc, 2.34 * sc, 0.1), box, cx, cy, z + 0.2 * sc);
      for (let k = 0; k < 5; k++) { const x = cx + (2 - k) * 0.88 * sc; put(new RoundedBoxGeometry(0.74 * sc, 2.2 * sc, 0.34 * sc, 2, 0.06 * sc), box, x, cy, z);
        for (const [m, dy] of [[AMB, 0.8], [GRN, 0.27], [RED[k], -0.27], [RED[k], -0.8]]) { const l = put(lens, m, x, cy + dy * sc, z - 0.176 * sc); l.scale.setScalar(0.19 * sc); l.rotation.y = Math.PI; l.castShadow = false; if (m === RED[k] && sc === 1 && dy === -0.27) lights.push(l); const h = put(hood, box, x, cy + dy * sc, z - 0.27 * sc, 0, Math.PI / 2); h.scale.set(0.215 * sc, 0.24 * sc, 0.215 * sc); } } };
    panel(mid, 7.55, -0.87, 1);
    panel(xP - pkS * 0.05, 4.75, -0.82, 0.42);
    // the message screen, to the right of the lights as the drivers see it (their right is -x here): a black LED board in a frame
    const sx = mid - 4.55, sw = 3.5, sh = 1.75; put(new THREE.BoxGeometry(sw + 0.24, sh + 0.24, 0.3), box, sx, 7.55, -0.81); for (const d of [-1, 1]) tube(sx + d * 1.2, y1, -0.6, sx + d * 1.2, 7.4, -0.65, 0.05);
    const scr = tex(canvas(768, 384, (c, W0, H0) => { c.fillStyle = "#050607"; c.fillRect(0, 0, W0, H0); c.fillStyle = "#FFB52E"; c.font = "700 150px BC, sans-serif"; c.textAlign = "center"; c.textBaseline = "middle"; c.fillText("RACE", W0 / 2, H0 * 0.3); c.fillText("START", W0 / 2, H0 * 0.72); c.fillStyle = "rgba(4,5,6,.72)"; for (let x = 0; x < W0; x += 8) c.fillRect(x, 0, 2.4, H0); for (let y = 0; y < H0; y += 8) c.fillRect(0, y, W0, 2.4); })), sm = new THREE.MeshStandardMaterial({ name: "rl_start_screen", color: 0x050607, emissive: 0xffffff, emissiveMap: scr, emissiveIntensity: 1.4, roughness: 0.4 });
    { const q = put(new THREE.PlaneGeometry(sw, sh), sm, sx, 7.55, -0.985); q.rotation.y = Math.PI; q.castShadow = false; }
    g.position.set(X[g8], Y[g8], Z[g8]); g.rotation.y = Math.atan2(TX[g8], TZ[g8]); group.add(g);
    group.userData.startLights = lights;
  }

  // ---------- brake boards (150 / 100 / 50 m) before the big stops ----------
  if (profile) {
    const boardMat = (n) => new THREE.MeshStandardMaterial({ map: tex(canvas(160, 200, (g) => { g.fillStyle = "#F2F2F2"; g.fillRect(0, 0, 160, 200); g.fillStyle = "#16181C"; g.font = "700 96px BC, sans-serif"; g.textAlign = "center"; g.fillText(String(n), 80, 140); })), roughness: 0.6 });
    const mats = { 150: boardMat(150), 100: boardMat(100), 50: boardMat(50) };
    for (let i = 0; i < N; i++) {
      const v0 = profile[i], v1 = profile[at(i + 1)];
      if (v0 > 70 && v1 < v0 - 0.02 && profile[at(i - 1)] <= v0 + 0.001) {
        let j = i; while (profile[at(j + 1)] < profile[at(j)] && j - i < 600) j++;
        if (v0 - profile[at(j)] < 25) continue;
        const s = Math.sign(tr.K[at(j)]) > 0 ? 1 : -1; // on the outside of the approach
        for (const d of [150, 100, 50]) { const kk = at(j - d); if (d > j - i) { let bend = 0; for (let m = kk; m !== i && bend < 0.5; m = at(m + 1)) bend += Math.abs(tr.K[m]); if (bend > 0.12) continue; } /* (a short stop: its far boards stand where they belong, before the braking starts, if the road is straight there; they all used to stand in one place) */ const kk0 = kk, b = new THREE.Mesh(new THREE.BoxGeometry(1.2, 1.5, 0.08), mats[d]); const o = s * (half + 2.2); if (!clearOfPit(X[kk] + LX[kk] * o, Z[kk] + LZ[kk] * o, 0.3)) continue; b.position.set(X[kk] + LX[kk] * o, hAt(kk, o) + 1.1, Z[kk] + LZ[kk] * o); b.rotation.y = Math.atan2(TX[kk], TZ[kk]) + Math.PI; group.add(b); }
        i = j;
      }
    }
  }

  // ---------- Tecpro reacting to hits: the physics squashes tr.dent where the car goes in; here the
  // modules, spacers and banner nearby are moved to match. They stay that way until the session restarts. ----------
  const foamMeshes = group.children.filter((o) => o.name === "RL_Foam").map((im) => ({ im, B: im.userData.foam.map(([x, y, z, yaw]) => ({ x, y: y + 0.25, z, x0: x, z0: z, y0: y + 0.25, yaw, yaw0: yaw, vx: 0, vy: 0, vz: 0, r: 0, w: 0, on: false })), live: false }));
  const poseFoam = (F) => { const M = new THREE.Matrix4(), e = new THREE.Euler(); F.B.forEach((b, n) => { F.im.setMatrixAt(n, M.makeRotationFromEuler(e.set(b.r, b.yaw, b.r * 0.6)).setPosition(b.x, b.y, b.z)); }); F.im.instanceMatrix.needsUpdate = true; F.im.boundingSphere = null; };
  const barriers = {
    // the foam blocks across an escape road: a car that goes into one sends it flying, and feels nothing
    foam(c, dt) {
      if (!foamMeshes.length) return; const sn = Math.sin(c.yaw), cs = Math.cos(c.yaw), sp = Math.hypot(c.u, c.v);
      for (const F of foamMeshes) {
        if (sp > 0.6) for (const b of F.B) { const dx = b.x - c.x, dz = b.z - c.z; if (dx * dx + dz * dz > 30) continue; const f = dx * sn + dz * cs, l = dx * cs - dz * sn; if (f < -2.4 || f > 3.2 || Math.abs(l) > 1.35 || b.y > c.y + 1) continue; if (b.vx * sn + b.vz * cs > c.u * 0.5 && c.u > 0) continue; const r = Math.abs(Math.sin(b.x * 12.9 + b.z * 78.2)), u = c.u * (0.75 + 0.35 * r), d = Math.sign(l) * sp * 0.18; b.vx = sn * u + cs * d; b.vz = cs * u - sn * d; b.vy = Math.min(7, 0.8 + sp * (0.05 + 0.09 * r)); b.w = (r - 0.5) * Math.min(24, 2 + sp * 0.8); b.on = F.live = true; }
        if (!F.live) continue; F.live = false;
        for (const b of F.B) { if (!b.on) continue; F.live = true; const k = Math.exp(-(0.5 + 0.045 * Math.hypot(b.vx, b.vy, b.vz)) * dt); b.vy = (b.vy - 9.81 * dt) * k; b.vx *= k; b.vz *= k; b.x += b.vx * dt; b.y += b.vy * dt; b.z += b.vz * dt; b.r += b.w * dt; b.yaw += b.w * 0.5 * dt; if (b.y <= b.y0 && b.vy < 0) { b.y = b.y0; b.vy *= -0.35; b.vx *= 0.72; b.vz *= 0.72; b.w *= 0.6; if (Math.hypot(b.vx, b.vy, b.vz) < 0.7) { b.on = false; b.vx = b.vy = b.vz = b.r = 0; } } }
        poseFoam(F);
      }
    },
    hit(h) {
      if (!h || !h.soft) return;
      const d0 = dist[h.idx];
      for (const bl of tec.blocks) {
        if (bl.k !== h.side) continue;
        let dd = bl.d - d0; if (dd > tr.len / 2) dd -= tr.len; if (dd < -tr.len / 2) dd += tr.len;
        if (Math.abs(dd) > 8) continue;
        // a glancing hit drags the modules round a little in the direction the car was going
        const tw = Math.max(-0.28, Math.min(0.28, (0.05 + Math.abs(h.along || 0) * 0.005) * (((bl.d * 7.31 + bl.row * 3.7) % 2) < 1 ? 1 : -1)));
        if (Math.abs(tw) > Math.abs(bl.twist)) bl.twist = tw;
        tec.dirty.add(bl);
      }
      for (const bn of tec.banners) if (bn.k === h.side) bn.dirty = true;
    },
    update() {
      if (tec.dirty.size) { for (const bl of tec.dirty) poseBlock(bl); tec.dirty.clear(); }
      for (const ch of tec.chunks) if (ch.dirty) { ch.mesh.instanceMatrix.needsUpdate = true; ch.spacers.instanceMatrix.needsUpdate = true; ch.dirty = false; }
      for (const bn of tec.banners) if (bn.dirty) {
        const p = bn.mesh.geometry.attributes.position, dent = tr.dent[bn.k];
        bn.idx.forEach((i, n) => { const o = bn.s * (W[bn.k][i] + dent[i] - 0.025); for (const v of [n * 2, n * 2 + 1]) { p.setX(v, X[i] + LX[i] * o); p.setZ(v, Z[i] + LZ[i] * o); } });
        p.needsUpdate = true; bn.dirty = false;
      }
    },
    // only draw barrier sections near the camera (they're small; far away they're just pixels)
    cull(cam) { const r2 = tec.cullR * tec.cullR; for (const ch of tec.chunks) { const v = ch.center.distanceToSquared(cam) < (tec.cullR + ch.radius) ** 2 || ch.center.distanceToSquared(cam) < r2; ch.mesh.visible = ch.spacers.visible = v; } },
    reset() {
      for (const F of foamMeshes) { for (const b of F.B) Object.assign(b, { x: b.x0, y: b.y0, z: b.z0, yaw: b.yaw0, r: 0, on: false, vx: 0, vy: 0, vz: 0 }); F.live = false; poseFoam(F); }
      tr.dent[0].fill(0); tr.dent[1].fill(0);
      for (const bl of tec.blocks) { bl.twist = 0; poseBlock(bl); }
      for (const bn of tec.banners) bn.dirty = true;
      barriers.update();
    },
  };
  return { group, groundAt, barriers, pitInfo };
}
