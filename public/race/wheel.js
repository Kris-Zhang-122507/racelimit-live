// The steering wheel, in the shape modern F1 teams use: a wide carbon face, flat along the top and the bottom, with moulded
// rubber grips down the sides; the display high in the middle under a strip of shift lights; push buttons either side where the
// thumbs reach, a thumb roller below them, and rotary switches along the bottom. Millimetres in here, x to the driver's right.
import * as THREE from "three";
import { RoundedBoxGeometry } from "three/addons/geometries/RoundedBoxGeometry.js";
import { tex, canvas, carbon, boxUV, tube } from "./car-kit.js?v=my5b59k4";

const mm = (v) => v / 1000, V = (x, y, z) => new THREE.Vector3(mm(x), mm(y), mm(z));
const FX = 150, FY0 = -95, FY1 = 85, PX = 7; // the face's picture: ±150 across, 7 pixels a millimetre
// the display, and the strip of lights over it: one picture, the lights in its top 48 rows (see drawWheelScreen; Unity's
// WheelScreen.cs draws the same)
export const DISP = { x: 48, y0: 1, y1: 57, l0: 63, l1: 69, W: 768, H: 496, L: 48 };
export const BUTTONS = [
  ["AERO", "#1F5FE0", -66, 60], ["N", "#1FA654", -89, 54], ["PIT", "#F0C419", -64, 39], ["RADIO", "#E9EAEC", -88, 31], ["MARK", "#7B3FC4", -65, 18], ["BOX", "#D81E2C", -90, 8],
  ["OT", "#F07A12", 66, 60], ["ACK", "#1FA654", 89, 54], ["PAGE", "#E9EAEC", 64, 39], ["BB+", "#1F5FE0", 88, 31], ["BB-", "#1F5FE0", 65, 18], ["DRINK", "#4FB6E8", 90, 8],
];
// name, x, y, radius, how many positions, which one it's at
const DIALS = [["STRAT", 0, -51, 11.5, 12, 4], ["ENGINE", -47, -46, 9.5, 10, 2], ["DISPLAY", 47, -46, 9.5, 10, 0], ["ENTRY", -31, -17, 6.5, 8, 3], ["MID", 0, -17, 6.5, 8, 5], ["EXIT", 31, -17, 6.5, 8, 2]];
const ROLLERS = [["DIFF", -76, -13], ["BRAKE", 76, -13]];

function face() {
  return canvas(FX * 2 * PX, (FY1 - FY0) * PX, (g, w, h) => {
    const X = (x) => (x + FX) * PX, Y = (y) => (FY1 - y) * PX, R = (r) => r * PX;
    g.fillStyle = "#131416"; g.fillRect(0, 0, w, h);
    // twill weave, faint
    for (let y = 0; y < h; y += 8) for (let x = 0; x < w; x += 8) { const k = (x / 8 + y / 8) % 4; g.fillStyle = k < 2 ? "rgba(255,255,255,.045)" : "rgba(0,0,0,.16)"; g.fillRect(x, y, 8, 8); }
    const txt = (s, x, y, mmSize, col = "#E6E7E9", al = "center") => { g.fillStyle = col; g.font = `700 ${R(mmSize)}px BC`; g.textAlign = al; g.textBaseline = "middle"; g.fillText(s, X(x), Y(y)); };
    const ringed = (x, y, r, col) => { g.beginPath(); g.arc(X(x), Y(y), R(r), 0, 7); g.fillStyle = col; g.fill(); };
    // the display's black glass, with the lights' strip above it
    g.fillStyle = "#050506"; g.beginPath(); g.roundRect(X(-53), Y(72), R(106), R(75), R(4)); g.fill(); g.strokeStyle = "#2b2d31"; g.lineWidth = R(0.5); g.stroke();
    for (const [n, , x, y] of BUTTONS) { ringed(x, y, 8.4, "#060607"); txt(n, x, y - 10.6, 3.5); }
    for (const [n, x, y, r, m] of DIALS) {
      ringed(x, y, r + 6.2, "#08090a"); g.strokeStyle = "#D9DADC"; g.lineWidth = R(0.35);
      for (let k = 0; k < m; k++) { const a = -2.45 + (k / (m - 1)) * 4.9, c = Math.sin(a), s = Math.cos(a); g.beginPath(); g.moveTo(X(x + c * (r + 1)), Y(y + s * (r + 1))); g.lineTo(X(x + c * (r + 2)), Y(y + s * (r + 2))); g.stroke(); txt(String(k + 1), x + c * (r + 4), y + s * (r + 4), r > 8 ? 2.9 : 2.3); }
      txt(n, x, y - r - 3.6, r > 8 ? 3.3 : 2.7, "#F07A12");
    }
    for (const [n, x, y] of ROLLERS) { g.fillStyle = "#050506"; g.beginPath(); g.roundRect(X(x - 6.5), Y(y + 9), R(13), R(18), R(2)); g.fill(); txt("+", x, y + 12, 4); txt("−", x, y - 12, 4); txt(n, x + Math.sign(x) * 13, y, 3); }
    // screws
    for (const [x, y] of [[-108, 66], [108, 66], [-112, -20], [112, -20], [-74, -74], [74, -74], [0, 77]]) { ringed(x, y, 2.3, "#6b6e73"); ringed(x, y, 1.1, "#1a1b1d"); }
    txt("RACELIMIT", 0, -78.5, 4.6, "#F07A12");
  });
}
let faceT = null;

function outline() {
  const s = new THREE.Shape(), H = [ // the right half, from the middle of the top round to the middle of the bottom
    [0, 80], [78, 80], [100, 78], [117, 68], [126, 52], [129, 32], [126, 8], [125, -14], [126, -38], [121, -60], [106, -76], [84, -83], [60, -84], [34, -84], [0, -84]];
  const pts = [...H.map(([x, y]) => new THREE.Vector2(mm(x), mm(y))), ...H.slice(1, -1).reverse().map(([x, y]) => new THREE.Vector2(-mm(x), mm(y)))];
  // straight along the top and bottom, smooth round the sides
  s.moveTo(pts[1].x, pts[1].y); s.splineThru(pts.slice(2, 13)); s.lineTo(-pts[12].x, pts[12].y); const L = pts.slice(15, 27); s.splineThru(L.slice(L.findIndex((p) => p.x <= -pts[12].x) + 1)); s.lineTo(pts[1].x, pts[1].y);
  return s;
}

export function buildWheel(helmet = ["#FFA51F", "#16171B"]) {
  const sw = new THREE.Group();
  if (!faceT) { faceT = tex(face()); faceT.wrapS = faceT.wrapT = THREE.ClampToEdgeWrapping; faceT.anisotropy = 8; }
  const put = (geo, m, x = 0, y = 0, z = 0, rx = 0, ry = 0, rz = 0) => { const o = new THREE.Mesh(geo, m); o.position.set(mm(x), mm(y), mm(z)); o.rotation.set(rx, ry, rz); sw.add(o); return o; };
  // the body
  const geo = new THREE.ExtrudeGeometry(outline(), { depth: 0.016, bevelEnabled: true, bevelSize: 0.003, bevelThickness: 0.0035, bevelSegments: 4, curveSegments: 18 });
  { const uv = geo.attributes.uv, p = geo.attributes.position; for (let i = 0; i < uv.count; i++) uv.setXY(i, (p.getX(i) * 1000 + FX) / (2 * FX), (p.getY(i) * 1000 - FY0) / (FY1 - FY0)); }
  geo.translate(0, 0, -0.008);
  sw.add(new THREE.Mesh(geo, new THREE.MeshPhysicalMaterial({ map: faceT, roughness: 0.42, metalness: 0.05, clearcoat: 0.25, clearcoatRoughness: 0.35 })));
  const FZ = 11.5; // the face's surface
  const rubber = new THREE.MeshStandardMaterial({ color: 0x1C1D20, roughness: 0.92 }), glove = new THREE.MeshStandardMaterial({ color: 0x26282D, roughness: 0.95 }), palmM = new THREE.MeshStandardMaterial({ color: 0x141518, roughness: 1 }), band = new THREE.MeshStandardMaterial({ color: helmet[0], roughness: 0.85 });
  const alu = new THREE.MeshStandardMaterial({ color: 0xA7ABB1, metalness: 0.9, roughness: 0.32 }), blackA = new THREE.MeshStandardMaterial({ color: 0x1B1C1F, metalness: 0.5, roughness: 0.45 });
  for (const s of [-1, 1]) {
    const q = (x, y, z) => V(s * x, y, z);
    // the grip: a thick moulded handle with a rest for the thumb at the top and a flared foot
    sw.add(new THREE.Mesh(tube([q(113, 66, 0), q(124, 50, 0), q(128, 28, 1), q(125, 4, 0), q(124, -18, 0), q(126, -42, 0), q(118, -64, 0), q(103, -77, 0)], (t) => { const w = Math.sin(Math.min(1, Math.min(t, 1 - t) / 0.16) * Math.PI / 2); return [0.0075 + 0.0085 * w + 0.0016 * Math.sin(t * 19), 0.0085 + 0.0105 * w]; }, 72, 20), rubber));
    put(new RoundedBoxGeometry(0.024, 0.013, 0.014, 4, 0.006), rubber, s * 109, 40, 10, 0, 0, s * 0.35);
    // the hand: its back outside the grip, four fingers going round behind, the thumb lying on the face
    sw.add(new THREE.Mesh(tube([q(147, 44, -6), q(152, 26, -7), q(152, 0, -8), q(149, -24, -10), q(148, -44, -12)], (t) => [0.0135 + 0.006 * Math.sin(t * 3.0), 0.021 + 0.006 * Math.sin(t * 3.0)], 26, 18), glove));
    for (let k = 0; k < 4; k++) { const y = 36 - k * 18.5; sw.add(new THREE.Mesh(tube([q(149, y + 2, 4), q(158, y, -10), q(148, y - 2, -27), q(126, y - 3, -31), q(106, y - 3, -24)], (t) => [0.0098 - 0.0016 * t, 0.0096 - 0.0014 * t], 22, 12), glove)); put(new THREE.SphereGeometry(0.0106, 14, 10), palmM, s * 157, y, -9); }
    sw.add(new THREE.Mesh(tube([q(148, 30, 6), q(142, 41, 17), q(128, 48, 24), q(112, 47, 23.5), q(103, 45, 21)], (t) => [0.0122 - 0.0025 * t, 0.0112 - 0.002 * t], 22, 14), glove));
    // the cuff and its strap in the team's colour
    sw.add(new THREE.Mesh(tube([q(148, -40, -12), q(149, -62, -18), q(151, -84, -27)], (t) => [0.0215 + 0.003 * t, 0.026 + 0.003 * t], 14, 18), glove));
    sw.add(new THREE.Mesh(tube([q(148.6, -56, -16), q(149.4, -67, -20)], () => [0.0232, 0.0278], 6, 18), band));
    // gear paddles and, below them, the clutch
    put(boxUV(new RoundedBoxGeometry(0.066, 0.036, 0.003, 2, 0.0014)), carbon, s * 88, 24, -25, 0, s * 0.12, -s * 0.12);
    put(boxUV(new RoundedBoxGeometry(0.058, 0.022, 0.003, 2, 0.0014)), carbon, s * 80, -34, -27, 0, s * 0.12, s * 0.14);
    for (const y of [22, -32]) put(new RoundedBoxGeometry(0.02, 0.012, 0.022, 2, 0.003), blackA, s * 52, y, -18);
  }
  // push buttons: a turned collar and a domed coloured cap
  for (const [, c, x, y] of BUTTONS) {
    put(new THREE.CylinderGeometry(0.0072, 0.0076, 0.004, 28), blackA, x, y, FZ + 1.4, Math.PI / 2);
    const cap = new THREE.LatheGeometry([[0.0055, -0.003], [0.0055, 0], [0.0048, 0.0022], [0.0032, 0.0032], [0, 0.0035]].map(([r, z]) => new THREE.Vector2(r, z)), 26);
    put(cap, new THREE.MeshPhysicalMaterial({ color: c, roughness: 0.38, clearcoat: 0.5 }), x, y, FZ + 4.2, Math.PI / 2);
  }
  // rotary switches: a knurled aluminium knob with a pointer
  for (const [, x, y, r, m, at] of DIALS) {
    const N = 40, sh = []; for (let k = 0; k <= N * 2; k++) { const a = (k / (N * 2)) * Math.PI * 2, rr = mm(r) * (k % 2 ? 0.955 : 1); sh.push(new THREE.Vector2(Math.cos(a) * rr, Math.sin(a) * rr)); }
    const kg = new THREE.ExtrudeGeometry(new THREE.Shape(sh), { depth: 0.007, bevelEnabled: true, bevelSize: 0.0006, bevelThickness: 0.0008, bevelSegments: 1 }); const k = put(kg, r > 11 ? alu : blackA, x, y, FZ + 0.6);
    const a = -(-2.45 + (at / (m - 1)) * 4.9); void k;
    const top = put(new RoundedBoxGeometry(mm(r * 0.42), mm(r * 1.7), 0.006, 3, 0.002), r > 11 ? blackA : alu, x, y, FZ + 10.4); top.rotation.z = a;
    const pt = put(new THREE.BoxGeometry(mm(1.3), mm(r * 0.6), 0.0008), new THREE.MeshStandardMaterial({ color: 0xFFFFFF, roughness: 0.6 }), x - Math.sin(a) * r * 0.5, y + Math.cos(a) * r * 0.5, FZ + 13.5); pt.rotation.z = a;
  }
  // thumb rollers
  for (const [, x, y] of ROLLERS) { const N = 22, sh = []; for (let k = 0; k <= N * 2; k++) { const a = (k / (N * 2)) * Math.PI * 2, rr = k % 2 ? 0.0088 : 0.0098; sh.push(new THREE.Vector2(Math.cos(a) * rr, Math.sin(a) * rr)); } const rg = new THREE.ExtrudeGeometry(new THREE.Shape(sh), { depth: 0.008, bevelEnabled: false }); rg.translate(0, 0, -0.004); put(rg, blackA, x, y, FZ - 4, 0, Math.PI / 2); }
  // the quick-release hub behind, with its anodised collar
  put(new THREE.CylinderGeometry(0.03, 0.034, 0.03, 32), blackA, 0, 4, -23, Math.PI / 2); put(new THREE.CylinderGeometry(0.026, 0.026, 0.012, 32), new THREE.MeshStandardMaterial({ color: 0xB3161C, metalness: 0.75, roughness: 0.38 }), 0, 4, -44, Math.PI / 2); put(new THREE.CylinderGeometry(0.017, 0.017, 0.12, 20), blackA, 0, 4, -108, Math.PI / 2);
  // the display and the lights: two panes sharing one picture
  const c = document.createElement("canvas"); c.width = DISP.W; c.height = DISP.H; const t = tex(c); t.wrapS = t.wrapT = THREE.ClampToEdgeWrapping; t.anisotropy = 8; t.generateMipmaps = true;
  const sg = new THREE.BufferGeometry(), v0 = 1 - DISP.L / DISP.H, z = mm(FZ + 0.4), P = [], U = [], q = (y0, y1, a, b) => { P.push(-mm(DISP.x), mm(y0), z, mm(DISP.x), mm(y0), z, mm(DISP.x), mm(y1), z, -mm(DISP.x), mm(y1), z); U.push(0, a, 1, a, 1, b, 0, b); }; q(DISP.y0, DISP.y1, 0, v0); q(DISP.l0, DISP.l1, v0, 1);
  sg.setAttribute("position", new THREE.Float32BufferAttribute(P, 3)); sg.setAttribute("uv", new THREE.Float32BufferAttribute(U, 2)); sg.setIndex([0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7]); sg.computeVertexNormals();
  const scr = new THREE.Mesh(sg, new THREE.MeshBasicMaterial({ map: t, toneMapped: false })); sw.add(scr);
  sw.userData.screen = { canvas: c, tex: t, mesh: scr }; drawWheelScreen(sw, { rpm: 0, shiftRpm: 11800, gear: "N", kmh: 0, ers: 1 });
  return sw;
}

const fmtLap = (t) => (t == null || !isFinite(t) ? "-:--.---" : `${Math.floor(t / 60)}:${(t % 60).toFixed(3).padStart(6, "0")}`);
// The display: big figures on black, the ones that mean something in solid coloured boxes, the way the real ones do it.
//   lap        lap time          delta (green ahead, red behind)
//   speed      GEAR              battery
//   the four tyres' temperatures                       (or the pit limiter, right across)
export function drawWheelScreen(sw, d) {
  const S = sw?.userData?.screen; if (!S) return;
  const g = S.canvas.getContext("2d"), W = DISP.W, H = DISP.H, L = DISP.L; g.fillStyle = "#000"; g.fillRect(0, 0, W, H);
  // shift lights: green, red, then all blue when it's time to change up (solid colours, never flashing)
  const lit = Math.max(0, Math.min(15, Math.round(((d.rpm - 9400) / (d.shiftRpm - 9400)) * 15))), all = d.rpm >= d.shiftRpm;
  for (let k = 0; k < 15; k++) { const on = all || k < lit; g.fillStyle = !on ? "#1b1c1f" : all || k >= 10 ? "#2F6BFF" : k < 5 ? "#17D65B" : "#FF2A2A"; g.beginPath(); g.roundRect(10 + k * 50, 9, 40, 30, 8); g.fill(); }
  const t = (s, x, y, size, col = "#fff", al = "center") => { g.fillStyle = col; g.font = `700 ${size}px BC`; g.textAlign = al; g.textBaseline = "middle"; g.fillText(s, x, y + L); }, box = (x, y, w, h, col) => { g.fillStyle = col; g.fillRect(x, y + L, w, h); };
  // top row
  t(`LAP ${d.lap ?? 1}`, 16, 38, 46, "#fff", "left"); t(fmtLap(d.lapTime), W / 2, 38, 58);
  if (d.delta != null) { const ok = d.delta < 0; box(W - 186, 6, 180, 64, ok ? "#12B34B" : "#E0262B"); t(`${ok ? "−" : "+"}${Math.abs(d.delta).toFixed(2)}`, W - 96, 39, 58, "#fff"); }
  // speed, gear, battery
  t(String(Math.round(d.kmh)), 118, 176, 128); t("km/h", 118, 258, 34, "#A9ACB2");
  if (d.limiter || d.onPit) { box(262, 84, 244, 252, d.limiter ? "#F0C419" : "#33353A"); t(d.gear, W / 2, 218, 290, d.limiter ? "#000" : "#fff"); } else t(d.gear, W / 2, 214, 300);
  const e = Math.max(0, Math.min(1, d.ers ?? 0)), ec = d.overtake ? "#F07A12" : d.deploy ? "#F0C419" : d.harvest || d.clip ? "#2F6BFF" : "#17D65B";
  t(`${Math.round(e * 100)}`, W - 118, 176, 128); box(W - 218, 236, 200, 40, "#26282C"); box(W - 218, 236, 200 * e, 40, ec); t(d.overtake ? "OVERTAKE" : d.clip ? "CLIP" : d.deploy ? "DEPLOY" : d.harvest ? "CHARGE" : "BATTERY", W - 118, 304, 34, "#A9ACB2");
  if (d.compound) { g.beginPath(); g.arc(118, 304 + L, 20, 0, 7); g.strokeStyle = d.compound.color; g.lineWidth = 7; g.stroke(); t(d.compound.letter, 118, 306, 28, d.compound.color); }
  // bottom row
  if (d.limiter || d.onPit) { box(0, 356, W, 92, d.limiter ? "#F0C419" : "#33353A"); t(d.limiter ? "PIT LIMITER 80" : "PIT LANE", W / 2, 404, 76, d.limiter ? "#000" : "#fff"); }
  else if (d.tyres) d.tyres.forEach((q, k) => { const c = q.temp < 80 ? "#2F6BFF" : q.temp < 112 ? "#12B34B" : q.temp < 125 ? "#F0C419" : "#E0262B", x = [6, 198, 390, 582][k]; box(x, 356, 180, 88, c); t(String(Math.round(q.temp)), x + 118, 402, 66, c === "#F0C419" ? "#000" : "#fff"); t(["FL", "FR", "RL", "RR"][k], x + 40, 402, 36, c === "#F0C419" ? "#000" : "#fff"); });
  S.tex.needsUpdate = true;
}
