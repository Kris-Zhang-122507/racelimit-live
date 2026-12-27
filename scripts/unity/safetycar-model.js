// The safety car for the Unity version: a made-up front-engined grand tourer, the "Vantor GT" (no real make, no real badges).
// The body is one smooth surface: cross-sections whose points run along the car on curves (sill, tucked-in door, haunch,
// shoulder, bonnet), so the wings swell over the wheels and the doors pull in between them. The cabin is a second one.
// Paint, glass, shut lines, grilles and lettering are painted on from each side, like a real wrap; lamps, light bar, wing,
// mirrors, splitter, diffuser, exhausts and wheels are modelled.
// Run in the web game's page by export-safetycar.mjs: buildSafetyCar(THREE) returns the group.
// buildSafetyCar(THREE, "medical") makes the medical car: the four-door of the same family, longer and taller in the back,
// red instead of orange, with the same light bar.
// Names Unity looks for: RL_Wheel_FL/FR/RL/RR (RL_WheelSpin_* inside), the lights' materials:
//   rl_sc_light (orange, steady: the outer ones on the roof and in the wing), rl_sc_light_flash (the middle ones), rl_sc_light_green, rl_sc_light_sc (the glowing SC in the rear side windows), rl_sc_light_plate (the number plate), rl_sc_light_white_l/_r (the
//   bumper's), rl_sc_head_l/_r, rl_sc_tail_l/_r
window.buildSafetyCar = (THREE, kind) => {
  const MED = kind === "medical", WORDS = MED ? "MEDICAL CAR" : "SAFETY CAR";
  const g = new THREE.Group(); g.name = MED ? "RL_MedicalCar" : "RL_SafetyCar";
  const WF = 1.42, WR = -1.36, R = 0.352, ARCH = 0.388, clamp = (v, a, b) => Math.min(b, Math.max(a, v)), mix = (a, b, t) => a + (b - a) * t, ss = (a, b, v) => { const t = clamp((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
  const phys = (name, o) => new THREE.MeshPhysicalMaterial({ name, ...o }), std = (name, o) => new THREE.MeshStandardMaterial({ name, ...o });
  const black = std("rl_sc_trim", { color: 0x0C0D0F, roughness: 0.55, metalness: 0.1 }), dark = std("rl_sc_under", { color: 0x050506, roughness: 0.95, side: THREE.DoubleSide });
  const carbon = phys("rl_sc_carbon", { color: 0x1A1B1E, roughness: 0.32, metalness: 0.25, clearcoat: 0.9, clearcoatRoughness: 0.1, side: THREE.DoubleSide }), chrome = std("rl_sc_metal", { color: 0x8E939B, roughness: 0.22, metalness: 1 });
  const paint = phys("rl_sc_paint", { color: MED ? 0xE4E6E9 : 0xC9CDD3, roughness: 0.28, metalness: 0.55, clearcoat: 1, clearcoatRoughness: 0.04 });
  const lens = phys("rl_sc_glass", { color: 0x07080B, roughness: 0.05, metalness: 0.3, clearcoat: 1, clearcoatRoughness: 0.03 });
  const headOf = (s) => std("rl_sc_head_" + (s > 0 ? "l" : "r"), { color: 0xFFFFFF, emissive: 0xF2F6FF, emissiveIntensity: 1.6, roughness: 0.2 }), tailOf = (s) => std("rl_sc_tail_" + (s > 0 ? "l" : "r"), { color: 0x7A060B, emissive: 0xE01220, emissiveIntensity: 1.1, roughness: 0.25 }), HEAD = { 1: headOf(1), [-1]: headOf(-1) }, TAIL = { 1: tailOf(1), [-1]: tailOf(-1) };
  // an LED module's face: two rows of small round LEDs behind a clear cover
  const ledTex = (hot, mid, back) => { const c = document.createElement("canvas"); c.width = 256; c.height = 96; const x = c.getContext("2d"); x.fillStyle = back; x.fillRect(0, 0, 256, 96); for (let r = 0; r < 2; r++) for (let k = 0; k < 6; k++) { const u = 256 * (k + 0.5) / 6, v = 96 * (r + 0.5) / 2, gr = x.createRadialGradient(u, v, 1, u, v, 24); gr.addColorStop(0, hot); gr.addColorStop(0.42, mid); gr.addColorStop(1, back); x.fillStyle = gr; x.beginPath(); x.arc(u, v, 24, 0, 7); x.fill(); } const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8; return t; };
  const DOTS = ledTex("#FFFFFF", "#FFFFFF", "#8A8A8A"), LENS = ledTex("#FFFFFF", "#D8D8D8", "#5A5A5A");
  const led = (name, col, em, i) => std(name, { color: col, map: LENS, emissive: em, emissiveMap: DOTS, emissiveIntensity: i, roughness: 0.18 });
  const amber = led("rl_sc_light", 0xFFB020, 0xFF8A00, 1.5), flash = led("rl_sc_light_flash", 0xFFB020, 0xFF8A00, 1.5), green = led("rl_sc_light_green", 0x2FD27A, 0x20C060, 0.25), WHITE = { 1: led("rl_sc_light_white_l", 0xFFFFFF, 0xEAF2FF, 1.2), [-1]: led("rl_sc_light_white_r", 0xFFFFFF, 0xEAF2FF, 1.2) };
  const add = (geo, mat, x = 0, y = 0, z = 0, rx = 0, ry = 0, rz = 0) => { const m = new THREE.Mesh(geo, mat); m.position.set(x, y, z); m.rotation.set(rx, ry, rz); g.add(m); return m; };

  // a smooth curve through [z, value] points (monotone between them, so it never overshoots)
  const curve = (pts) => {
    const n = pts.length, d = [], m = []; for (let i = 0; i < n - 1; i++) d.push((pts[i + 1][1] - pts[i][1]) / (pts[i + 1][0] - pts[i][0]));
    m.push(d[0]); for (let i = 1; i < n - 1; i++) m.push(d[i - 1] * d[i] <= 0 ? 0 : 2 * d[i - 1] * d[i] / (d[i - 1] + d[i])); m.push(d[n - 2]);
    return (z) => { if (z <= pts[0][0]) return pts[0][1]; if (z >= pts[n - 1][0]) return pts[n - 1][1]; let i = 0; while (z > pts[i + 1][0]) i++; const h = pts[i + 1][0] - pts[i][0], t = (z - pts[i][0]) / h, t2 = t * t, t3 = t2 * t; return (2 * t3 - 3 * t2 + 1) * pts[i][1] + (t3 - 2 * t2 + t) * h * m[i] + (-2 * t3 + 3 * t2) * pts[i + 1][1] + (t3 - t2) * h * m[i + 1]; };
  };
  // ---- the body's lines, tail to nose ----
  const Z0 = -2.34, Z1 = 2.36;
  const bot = curve([[-2.34, 0.42], [-2.22, 0.31], [-1.9, 0.2], [-1.0, 0.155], [1.0, 0.155], [2.0, 0.165], [2.28, 0.18], [2.36, 0.22]]);
  const sill = curve([[-2.34, 0.7], [-2.2, 0.86], [-1.85, 0.955], [-1.36, 0.985], [-0.85, 0.945], [0.0, 0.92], [0.8, 0.925], [1.42, 0.955], [1.85, 0.92], [2.1, 0.83], [2.26, 0.7], [2.36, 0.5]]);
  const door = curve([[-2.34, 0.74], [-2.2, 0.895], [-1.85, 0.985], [-1.36, 1.0], [-0.85, 0.955], [-0.2, 0.918], [0.5, 0.915], [1.0, 0.945], [1.42, 0.978], [1.85, 0.935], [2.1, 0.85], [2.26, 0.725], [2.36, 0.53]]);
  const belt = curve([[-2.34, 0.755], [-2.2, 0.9], [-1.85, 0.985], [-1.36, 1.0], [-0.85, 0.968], [-0.2, 0.942], [0.5, 0.94], [1.0, 0.957], [1.42, 0.97], [1.85, 0.915], [2.1, 0.82], [2.26, 0.69], [2.36, 0.5]]);
  const beltY = curve([[-2.34, 0.78], [-1.9, 0.79], [-1.36, 0.765], [-0.6, 0.72], [0.4, 0.69], [1.0, 0.68], [1.42, 0.665], [1.9, 0.62], [2.2, 0.55], [2.36, 0.47]]);
  const shW = curve([[-2.34, 0.7], [-2.2, 0.83], [-1.85, 0.875], [-1.36, 0.86], [-0.85, 0.83], [-0.2, 0.815], [0.5, 0.82], [1.0, 0.815], [1.42, 0.8], [1.85, 0.755], [2.1, 0.68], [2.26, 0.58], [2.36, 0.42]]);
  const shY = curve([[-2.34, 0.915], [-2.15, 0.935], [-1.85, 0.94], [-1.36, 0.945], [-0.9, 0.925], [-0.2, 0.885], [0.5, 0.86], [1.0, 0.845], [1.42, 0.82], [1.8, 0.765], [2.1, 0.685], [2.26, 0.61], [2.36, 0.525]]);
  const midY = curve([[-2.34, 0.945], [-2.15, 0.95], [-1.85, 0.935], [-1.36, 0.94], [-0.2, 0.9], [0.9, 0.875], [1.42, 0.83], [1.8, 0.785], [2.1, 0.715], [2.26, 0.64], [2.36, 0.55]]);
  const arch = (z) => { let y = 0; for (const wz of [WF, WR]) { const dz = z - wz; if (Math.abs(dz) < ARCH) y = Math.max(y, R + 0.012 + Math.sqrt(ARCH * ARCH - dz * dz)); } return y; };
  // a section's points, from the sill round to the middle of the top
  const section = (z) => { const yb = bot(z), yB = beltY(z); return [[sill(z) - 0.05, yb], [sill(z), yb + 0.05], [door(z) - 0.012, mix(yb, yB, 0.42)], [door(z), mix(yb, yB, 0.72)], [belt(z), yB], [mix(belt(z), shW(z), 0.42), mix(yB, shY(z), 0.68)], [shW(z), shY(z)], [shW(z) * 0.62, mix(shY(z), midY(z), 0.62) + 0.004], [shW(z) * 0.3, mix(shY(z), midY(z), 0.92) + 0.003], [0, midY(z)]]; };
  const spline = (P) => { const c = new THREE.CatmullRomCurve3(P.map(([x, y]) => new THREE.Vector3(x, y, 0)), false, "centripetal"); return (t) => { const p = c.getPoint(t); return [p.x, p.y]; }; };
  const NT = 64, cache = new Map();
  // a point of the body: z along the car, t from the sill (0) to the middle of the top (1)
  const body = (z, t) => { const k = z.toFixed(4); if (!cache.has(k)) cache.set(k, spline(section(z))); return cache.get(k)(t); };

  // ---- pictures painted on from each side: metres → pixels ----
  const PX = 420, cv = (w, h) => { const c = document.createElement("canvas"); c.width = Math.round(w * PX); c.height = Math.round(h * PX); const x = c.getContext("2d"); x.scale(PX, PX); return [c, x]; };
  const tex = (c) => { const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8; return t; };
  const SILVER = MED ? "#E4E6E9" : "#C9CDD3", ORANGE = MED ? "#C5141F" : "#FF7A18", INK = "#14161A";
  const mesh_ = (x, col, X, Y, W, H, s = 0.022) => { x.save(); x.beginPath(); x.rect(X, Y, W, H); x.clip(); x.fillStyle = "#08090B"; x.fillRect(X, Y, W, H); x.fillStyle = col; for (let r = 0; r * s * 0.86 < H + s; r++) for (let c = -1; c * s < W + s; c++) { x.beginPath(); for (let k = 0; k < 6; k++) { const a = Math.PI / 6 + k * Math.PI / 3; x.lineTo(X + (c + (r % 2) / 2) * s + Math.cos(a) * s * 0.42, Y + r * s * 0.86 + Math.sin(a) * s * 0.42); } x.closePath(); x.lineWidth = s * 0.16; x.strokeStyle = col; x.stroke(); } x.restore(); };
  // the side (z from the nose at the left for the car's left side; mirrored for its right, so the words read properly on both)
  const SW = 4.8, SH = 1.35;
  const side = (left) => {
    const [c, x] = cv(SW, SH), Z = (z) => (left ? 2.4 - z : z + 2.4), Y = (y) => SH - y, line = (pts, w = 0.006, col = "#1B1D21") => { x.beginPath(); pts.forEach(([z, y], i) => (i ? x.lineTo(Z(z), Y(y)) : x.moveTo(Z(z), Y(y)))); x.lineWidth = w; x.strokeStyle = col; x.lineJoin = "round"; x.stroke(); }, fill = (pts, col) => { x.beginPath(); pts.forEach(([z, y], i) => (i ? x.lineTo(Z(z), Y(y)) : x.moveTo(Z(z), Y(y)))); x.closePath(); x.fillStyle = col; x.fill(); };
    x.fillStyle = SILVER; x.fillRect(0, 0, SW, SH);
    // the wrap: an orange band sweeping up over the rear wheel, with a dark edge, and black sills
    x.beginPath(); x.moveTo(Z(2.4), Y(0.42)); x.bezierCurveTo(Z(1.2), Y(0.44), Z(0.2), Y(0.36), Z(-0.7), Y(0.5)); x.bezierCurveTo(Z(-1.3), Y(0.62), Z(-1.8), Y(0.86), Z(-2.4), Y(0.93)); x.lineTo(Z(-2.4), Y(0.72)); x.bezierCurveTo(Z(-1.9), Y(0.66), Z(-1.4), Y(0.42), Z(-0.6), Y(0.34)); x.bezierCurveTo(Z(0.2), Y(0.27), Z(1.2), Y(0.33), Z(2.4), Y(0.33)); x.closePath(); x.fillStyle = ORANGE; x.fill();
    x.beginPath(); x.moveTo(Z(2.4), Y(0.315)); x.bezierCurveTo(Z(1.2), Y(0.315), Z(0.2), Y(0.255), Z(-0.6), Y(0.325)); x.bezierCurveTo(Z(-1.4), Y(0.405), Z(-1.9), Y(0.645), Z(-2.4), Y(0.705)); x.lineWidth = 0.014; x.strokeStyle = INK; x.stroke();
    x.fillStyle = "#0E0F12"; x.fillRect(0, Y(0.225), SW, 0.3); fill([[-1.86, 0.2], [-2.02, 0.33], [-2.2, 0.455], [-2.4, 0.47], [-2.4, 0.1], [-1.86, 0.1]], "#0A0B0D");
    // shut lines: bonnet side, door, filler; the vent behind the front wheel; the handle
    line([[0.93, 0.24], [0.9, 0.5], [0.86, 0.72], [0.84, 0.9]]); if (MED) { line([[0.06, 0.24], [0.05, 0.6], [0.02, 0.96]]); line([[-0.74, 0.24], [-0.8, 0.42], [-0.93, 0.62], [-0.97, 0.8], [-0.95, 0.96]]); line([[0.93, 0.235], [-0.74, 0.235]]); } else { line([[-0.42, 0.24], [-0.47, 0.45], [-0.62, 0.68], [-0.66, 0.96]]); line([[0.93, 0.235], [-0.42, 0.235]]); }
    fill([[1.0, 0.62], [0.965, 0.665], [0.95, 0.4], [0.985, 0.36]], "#08090B"); line([[0.99, 0.6], [0.955, 0.42]], 0.01, "#4A4D53");
    for (const z of MED ? [0.17, -0.76] : [-0.38]) { const y = 0.735; x.beginPath(); x.roundRect(Z(z) - 0.09, Y(y) - 0.012, 0.18, 0.024, 0.011); x.fillStyle = "#A6ABB3"; x.fill(); x.lineWidth = 0.004; x.strokeStyle = "#1B1D21"; x.stroke(); }
    // the words
    x.font = `800 0.165px "Barlow Condensed", Barlow, Arial`; x.textAlign = "center"; x.textBaseline = "middle"; x.fillStyle = INK; x.save(); if (MED) { x.translate(Z(-0.2), Y(0.59)); x.scale(0.86, 1); } else { x.translate(Z(0.24), Y(0.575)); x.scale(1.12, 1); } x.fillText(WORDS, 0, 0); x.restore();
    return tex(c);
  };
  // from above (x across, z along; the nose at the top)
  const TW = 2.1, TL = 4.8;
  const top = () => {
    const [c, x] = cv(TW, TL), X = (v) => v + TW / 2, Z = (z) => 2.4 - z; x.fillStyle = SILVER; x.fillRect(0, 0, TW, TL);
    // two orange stripes over the bonnet and the boot, with dark edges
    for (const s of [-1, 1]) { x.fillStyle = INK; x.fillRect(X(s * 0.2) - 0.125, 0, 0.25, TL); x.fillStyle = ORANGE; x.fillRect(X(s * 0.2) - 0.108, 0, 0.216, TL); }
    const line = (pts, w = 0.007) => { x.beginPath(); pts.forEach(([a, z], i) => (i ? x.lineTo(X(a), Z(z)) : x.moveTo(X(a), Z(z)))); x.lineWidth = w; x.strokeStyle = "#1B1D21"; x.lineJoin = "round"; x.stroke(); };
    line([[-0.42, 2.18], [-0.6, 2.0], [-0.7, 1.5], [-0.74, 0.86], [0.74, 0.86], [0.7, 1.5], [0.6, 2.0], [0.42, 2.18], [-0.42, 2.18]]); // the bonnet
    line([[-0.72, -1.72], [-0.72, -2.24], [0.72, -2.24], [0.72, -1.72]]);                                                             // the boot
    // bonnet vents
    for (const s of [-1, 1]) for (let k = 0; k < 3; k++) { x.save(); x.translate(X(s * 0.47), Z(1.52 - k * 0.075)); x.rotate(-s * 0.28); x.beginPath(); x.roundRect(-0.12, -0.02, 0.24, 0.04, 0.018); x.fillStyle = "#060708"; x.fill(); x.restore(); }
    // the scuttle and wipers' well below the windscreen
    x.fillStyle = "#0B0C0E"; x.beginPath(); x.moveTo(X(-0.76), Z(0.86)); x.quadraticCurveTo(X(0), Z(1.12), X(0.76), Z(0.86)); x.lineTo(X(0.76), Z(0.6)); x.lineTo(X(-0.76), Z(0.6)); x.closePath(); x.fill();
    return tex(c);
  };
  // the nose and the tail, seen square on
  const EW = 2.1, EH = 1.1;
  const nose = () => {
    const [c, x] = cv(EW, EH), X = (v) => EW / 2 - v, Y = (y) => EH - y; x.fillStyle = SILVER; x.fillRect(0, 0, EW, EH);
    for (const s of [-1, 1]) { x.fillStyle = INK; x.fillRect(X(s * 0.2) - 0.125, 0, 0.25, Y(0.535)); x.fillStyle = ORANGE; x.fillRect(X(s * 0.2) - 0.108, 0, 0.216, Y(0.535)); }
    // the grille: wide, narrower at the bottom, with a bright edge; a low intake below; side intakes
    const poly = (p, col) => { x.beginPath(); p.forEach(([a, b], i) => (i ? x.lineTo(X(a), Y(b)) : x.moveTo(X(a), Y(b)))); x.closePath(); if (col) { x.fillStyle = col; x.fill(); } };
    const gr = [[-0.46, 0.515], [0.46, 0.515], [0.5, 0.47], [0.4, 0.335], [-0.4, 0.335], [-0.5, 0.47]]; poly(gr, "#070809"); x.save(); poly(gr); x.clip(); mesh_(x, "#3B3F46", X(0.52), Y(0.53), 1.04, 0.21); x.restore(); poly(gr); x.lineWidth = 0.012; x.strokeStyle = "#6E737B"; x.stroke();
    poly([[-0.62, 0.3], [0.62, 0.3], [0.56, 0.21], [-0.56, 0.21]], "#070809");
    x.fillStyle = ORANGE; for (const s of [-1, 1]) x.fillRect(X(s * 0.8) - 0.25, Y(0.42), 0.5, 0.09);
    for (const s of [-1, 1]) { const p = [[s * 0.6, 0.45], [s * 0.88, 0.47], [s * 0.86, 0.3], [s * 0.68, 0.27]]; poly(p, "#070809"); poly(p); x.lineWidth = 0.008; x.strokeStyle = "#33363C"; x.stroke(); }
    x.font = `800 0.052px Barlow, Arial`; x.textAlign = "center"; x.textBaseline = "middle"; x.fillStyle = "#E9EBEF"; x.fillText(WORDS, X(0), Y(0.425));
    return tex(c);
  };
  const tail = () => {
    const [c, x] = cv(EW, EH), X = (v) => EW / 2 + v, Y = (y) => EH - y; x.fillStyle = SILVER; x.fillRect(0, 0, EW, EH);
    x.fillStyle = "#0A0B0D"; x.fillRect(0, Y(0.47), EW, 0.5); x.fillStyle = ORANGE; x.fillRect(0, Y(0.93), EW, 0.21); x.fillStyle = INK; x.fillRect(0, Y(0.712), EW, 0.014); x.beginPath(); x.roundRect(X(-0.7), Y(0.9), 1.4, 0.15, 0.05); x.fillStyle = "#08090B"; x.fill();
    x.font = `800 0.15px "Barlow Condensed", Barlow, Arial`; x.textAlign = "center"; x.textBaseline = "middle"; x.fillStyle = INK; x.save(); x.translate(X(0), Y(0.6)); x.scale(MED ? 1 : 1.15, 1); x.fillText(WORDS, 0, 0); x.restore();
    mesh_(x, "#2B2E33", X(-0.75), Y(0.45), 1.5, 0.05);
    return tex(c);
  };
  const wrap = (name, map) => phys(name, { map, roughness: 0.28, metalness: 0.5, clearcoat: 1, clearcoatRoughness: 0.04 });
  const M = { L: wrap("rl_sc_wrap_l", side(true)), R: wrap("rl_sc_wrap_r", side(false)), T: wrap("rl_sc_wrap_top", top()), F: wrap("rl_sc_wrap_nose", nose()), B: wrap("rl_sc_wrap_tail", tail()), U: dark };
  // a surface (positions on a grid) split by which way each piece faces, each part with its own picture
  const project = (P, rows, cols, mats) => {
    const geo = new THREE.BufferGeometry(); geo.setAttribute("position", new THREE.Float32BufferAttribute(P.flat(), 3)); const idx = [];
    for (let r = 0; r < rows - 1; r++) for (let c = 0; c < cols - 1; c++) { const a = r * cols + c, b = a + 1, d = a + cols, e = d + 1; idx.push(a, b, d, b, e, d); } geo.setIndex(idx); geo.computeVertexNormals();
    const pa = geo.attributes.position, na = geo.attributes.normal, parts = { L: [], R: [], T: [], F: [], B: [], U: [] };
    for (let q = 0; q < idx.length; q += 3) { let nx = 0, ny = 0, nz = 0; for (let e = 0; e < 3; e++) { nx += na.getX(idx[q + e]); ny += na.getY(idx[q + e]); nz += na.getZ(idx[q + e]); } const ax = Math.abs(nx), k = ax > Math.abs(nz) * 0.9 && ax > ny * 0.75 ? (nx > 0 ? "L" : "R") : -ny > Math.abs(nz) ? "U" : nz > ny * 0.95 && nz > 0 ? "F" : -nz > ny * 0.95 ? "B" : "T"; parts[k].push(idx[q], idx[q + 1], idx[q + 2]); }
    for (const [k, list] of Object.entries(parts)) {
      if (!list.length || !mats[k]) continue; const map = new Map(), pos = [], nor = [], uv = [], ix = [];
      for (const i of list) { if (!map.has(i)) { map.set(i, pos.length / 3); const x = pa.getX(i), y = pa.getY(i), z = pa.getZ(i); pos.push(x, y, z); nor.push(na.getX(i), na.getY(i), na.getZ(i)); uv.push(...(k === "L" ? [(2.4 - z) / SW, y / SH] : k === "R" ? [(z + 2.4) / SW, y / SH] : k === "T" ? [(TW / 2 - x) / TW, 1 - (2.4 - z) / TL] : k === "F" ? [(EW / 2 + x) / EW, y / EH] : [(EW / 2 - x) / EW, y / EH])); } ix.push(map.get(i)); }
      const h = new THREE.BufferGeometry(); h.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); h.setAttribute("normal", new THREE.Float32BufferAttribute(nor, 3)); h.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); h.setIndex(ix); g.add(new THREE.Mesh(h, mats[k]));
    }
  };
  // where to cut the body across: evenly, and closely round the wheel arches' edges
  const zs = new Set(); for (let k = 0; k <= 110; k++) zs.add(+(Z0 + (Z1 - Z0) * k / 110).toFixed(4)); for (const wz of [WF, WR]) for (let k = 0; k <= 56; k++) zs.add(+(wz - ARCH * Math.cos(Math.PI * k / 56)).toFixed(4)); for (const e of [0.004, 0.012, 0.025, 0.045]) { zs.add(+(Z1 - e).toFixed(4)); zs.add(+(Z0 + e).toFixed(4)); }
  const Zs = [...zs].sort((a, b) => a - b), P = [];
  for (const z of Zs) {
    const ya = arch(z), half = []; let t0 = 0; if (ya > 0) { let lo = 0, hi = 0.75; for (let i = 0; i < 22; i++) { const m = (lo + hi) / 2; body(z, m)[1] < ya ? (lo = m) : (hi = m); } t0 = hi; }
    for (let k = 0; k <= NT; k++) half.push(body(z, t0 + (1 - t0) * k / NT));
    const row = []; for (let k = 0; k <= NT; k++) row.push([half[k][0], half[k][1], z]); for (let k = NT - 1; k >= 0; k--) row.push([-half[k][0], half[k][1], z]); row.push([0, half[0][1] + 0.002, z], [half[0][0], half[0][1], z]); P.push(...row);
  }
  // (the ends closed: the last section drawn in to its middle)
  const close = (z, out) => { const rows = []; for (const q of [0.9, 0.7, 0.4, 0.0]) { const row = []; const yc = (bot(z) + midY(z)) / 2; for (let k = 0; k <= NT * 2; k++) { const s = k <= NT ? 1 : -1, [x, y] = body(z, (k <= NT ? k : 2 * NT - k) / NT); row.push([s * x * q, mix(yc, y, q), z + out * 0.03 * (1 - q * q)]); } row.push([0, row[0][1], row[0][2]], [...row[0]]); rows.push(row); } return rows; };
  const front = close(Z1, 1), rear = close(Z0, -1).reverse(); project([...rear.flat(), ...P, ...front.flat()], Zs.length + 8, 2 * NT + 3, M);
  // the dark inside of the arches
  for (const wz of [WF, WR]) for (const s of [-1, 1]) {
    const c = new THREE.CylinderGeometry(ARCH + 0.004, ARCH + 0.004, 0.42, 40, 1, true, -Math.PI / 2 - 0.25, Math.PI + 0.5); c.rotateZ(Math.PI / 2); c.rotateX(0); const m = add(c, dark, s * 0.75, R + 0.012, wz); m.rotation.x = 0;
    add(new THREE.CircleGeometry(ARCH, 40), dark, s * 0.55, R + 0.012, wz, 0, s * Math.PI / 2);
    // the arch's lip: follows the body's edge
    const lip = []; for (let k = 0; k <= 48; k++) { const a = Math.PI * (0.035 + 0.93 * k / 48), z = wz + Math.cos(a) * ARCH, y = R + 0.012 + Math.sin(a) * ARCH; let lo = 0, hi = 0.75; for (let i = 0; i < 20; i++) { const mm = (lo + hi) / 2; body(z, mm)[1] < y ? (lo = mm) : (hi = mm); } lip.push(new THREE.Vector3(s * (body(z, hi)[0] - 0.004), y, z)); }
    g.add(new THREE.Mesh(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(lip), 72, 0.011, 8), carbon));
  }

  // ---- the cabin: windscreen, roof and a fastback, painted with its own glass ----
  const cBase = curve([[-2.02, 0.93], [-1.3, 0.93], [0.4, 0.86], [0.98, 0.862]]), cW = curve([[-2.02, 0.5], [-1.7, 0.63], [-1.2, 0.735], [-0.6, 0.775], [0.0, 0.785], [0.5, 0.775], [0.8, 0.735], [0.98, 0.62]]);
  const cT = curve([[-2.02, 0.945], [-1.7, 1.01], [-1.25, 1.125], [-0.8, 1.222], [-0.35, 1.277], [0.0, 1.282], [0.25, 1.25], [0.6, 1.09], [0.85, 0.95], [0.98, 0.872]]), cR = curve([[-2.02, 0.4], [-1.7, 0.47], [-1.2, 0.525], [-0.6, 0.565], [0.0, 0.58], [0.3, 0.585], [0.7, 0.6], [0.98, 0.52]]);
  const cab = (z) => { const b = cBase(z) - 0.05, y = cT(z), w = cW(z), r = Math.min(cR(z), w * 0.97), h = Math.max(0.01, y - b); return spline([[w + 0.012, b], [mix(w, r, 0.3), b + h * 0.42], [mix(w, r, 0.72), b + h * 0.76], [r * 0.93, b + h * 0.93], [r * 0.62, b + h * 0.985], [0, y]]); };
  const cSide = (left) => {
    const [c, x] = cv(SW, SH), Z = (z) => (left ? 2.4 - z : z + 2.4), Y = (y) => SH - y; x.fillStyle = SILVER; x.fillRect(0, 0, SW, SH);
    // the side glass: one long shape that runs out to a point at the back, black round it, a pillar behind the door
    const shape = (o) => { x.beginPath(); x.moveTo(Z(0.86 + o), Y(0.9 - o)); x.bezierCurveTo(Z(0.62 + o), Y(1.06 + o), Z(0.36), Y(1.205 + o), Z(0.08), Y(1.222 + o)); x.bezierCurveTo(Z(-0.4), Y(1.245 + o), Z(-0.85), Y(1.18 + o), Z(-1.38 - o), Y(1.0)); x.bezierCurveTo(Z(-1.2), Y(0.955 - o), Z(-0.8), Y(0.945 - o), Z(-0.4), Y(0.93 - o)); x.lineTo(Z(0.86 + o), Y(0.895 - o)); x.closePath(); };
    shape(0.016); x.fillStyle = "#0A0B0D"; x.fill(); shape(0); const gr = x.createLinearGradient(0, Y(1.25), 0, Y(0.9)); gr.addColorStop(0, "#11161D"); gr.addColorStop(1, "#1E252E"); x.fillStyle = gr; x.fill();
    x.lineWidth = MED ? 0.05 : 0.034; x.strokeStyle = "#08090B"; x.beginPath(); x.moveTo(Z(MED ? 0.02 : -0.62), Y(0.9)); x.lineTo(Z(MED ? -0.03 : -0.7), Y(1.26)); x.stroke(); if (MED) { x.lineWidth = 0.024; x.beginPath(); x.moveTo(Z(-0.86), Y(0.92)); x.lineTo(Z(-0.8), Y(1.26)); x.stroke(); } x.lineWidth = 0.02; x.beginPath(); x.moveTo(Z(0.56), Y(0.88)); x.lineTo(Z(0.52), Y(1.2)); x.stroke();
    return tex(c);
  };
  const cTop = () => {
    const [c, x] = cv(TW, TL), X = (v) => v + TW / 2, Z = (z) => 2.4 - z; x.fillStyle = "#0B0C0F"; x.fillRect(0, 0, TW, TL); // (a black roof)
    const pane = (p, a, b) => { x.beginPath(); p.forEach(([q, z], i) => (i ? x.lineTo(X(q), Z(z)) : x.moveTo(X(q), Z(z)))); x.closePath(); const gr = x.createLinearGradient(0, Z(p[0][1]), 0, Z(p[2][1])); gr.addColorStop(0, a); gr.addColorStop(1, b); x.fillStyle = gr; x.fill(); };
    x.fillStyle = SILVER; x.fillRect(X(-0.9), Z(1.0), 0.32, 0.72); x.fillRect(X(0.58), Z(1.0), 0.32, 0.72); x.fillRect(X(-0.9), Z(-0.95), 0.36, 1.2); x.fillRect(X(0.54), Z(-0.95), 0.36, 1.2);
    pane([[-0.72, 1.0], [0.72, 1.0], [0.555, 0.31], [-0.555, 0.31]], "#1D242D", "#141920"); pane([[-0.5, -0.82], [0.5, -0.82], [0.4, -1.86], [-0.4, -1.86]], "#12161C", "#1C222B");
    x.font = `800 0.2px "Barlow Condensed", Barlow, Arial`; x.textAlign = "center"; x.textBaseline = "middle"; x.fillStyle = "#E9EBEF"; if (false) { x.save(); x.translate(X(0), Z(-0.42)); x.fillText(WORDS, 0, 0); x.restore(); }
    return tex(c);
  };
  const gl = (name, map) => phys(name, { map, roughness: 0.1, metalness: 0.35, clearcoat: 1, clearcoatRoughness: 0.02 });
  { const zc = []; for (let k = 0; k <= 96; k++) zc.push(mix(-2.02, 0.98, k / 96)); const Q = [], N = 40; for (const z of zc) { const f = cab(z), h = []; for (let k = 0; k <= N; k++) h.push(f(k / N)); for (let k = 0; k <= N; k++) Q.push([h[k][0], h[k][1], z]); for (let k = N - 1; k >= 0; k--) Q.push([-h[k][0], h[k][1], z]); } const T = gl("rl_sc_cabin_top", cTop()); project(Q, zc.length, 2 * N + 1, { L: gl("rl_sc_cabin_l", cSide(true)), R: gl("rl_sc_cabin_r", cSide(false)), T, F: T, B: T }); }
  // (front- and back-facing glass uses the view from above too)

  // ---- the lamps ----
  const on = (z, t, s, o) => { const [x, y] = body(z, t), [x2, y2] = body(z, Math.min(1, t + 0.01)), [x3, y3] = body(z + 0.01 * (z > 0 ? -1 : 1), t); let n = new THREE.Vector3(y2 - y, -(x2 - x), 0).normalize(); const dz = (z > 0 ? 1 : -1) * Math.hypot(x3 - x, y3 - y) / 0.01; n.z = clamp(dz, -2.5, 2.5); n.normalize(); return new THREE.Vector3(s * (x + n.x * o), y + n.y * o, z + n.z * o); };
  const patch = (z0, z1, t0, t1, s, o, mat, inset = () => 0) => { const p = [], ix = [], U = 18, V = 10; for (let i = 0; i <= U; i++) for (let j = 0; j <= V; j++) { const z = mix(z0, z1, i / U), k = inset(i / U), t = mix(t0 + k, t1 - k, j / V), edge = Math.min(1, 4 * Math.min(i / U, 1 - i / U, j / V, 1 - j / V)); const q = on(z, t, s, o * edge - 0.004 * (1 - edge)); p.push(q.x, q.y, q.z); } for (let i = 0; i < U; i++) for (let j = 0; j < V; j++) { const a = i * (V + 1) + j, b = a + V + 1; s > 0 ? ix.push(a, b, a + 1, a + 1, b, b + 1) : ix.push(a, a + 1, b, a + 1, b + 1, b); } const q = new THREE.BufferGeometry(); q.setAttribute("position", new THREE.Float32BufferAttribute(p, 3)); q.setIndex(ix); q.computeVertexNormals(); const m = new THREE.Mesh(q, mat); m.material.side = THREE.DoubleSide; g.add(m); };
  const strip = (pts, r, mat, seg = 40) => g.add(new THREE.Mesh(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(pts), seg, r, 6), mat));
  for (const s of [-1, 1]) {
    // headlamps: a slim dark lens swept back along the wing, a light line along its top and two round lamps in it
    patch(1.86, 2.27, 0.545, 0.665, s, 0.007, lens, (u) => 0.035 * (1 - ss(0, 0.6, u)));
    strip([0, 0.2, 0.4, 0.6, 0.8, 1].map((u) => on(mix(1.89, 2.262, u), mix(0.625, 0.655, u), s, 0.014)), 0.0065, HEAD[s]); strip([0, 0.5, 1].map((u) => on(mix(2.262, 2.268, u), mix(0.655, 0.565, u), s, 0.013)), 0.0065, HEAD[s], 12);
    for (const [z, t] of [[2.2, 0.6], [2.105, 0.605]]) { const q = on(z, t, s, 0.012), n = on(z, t, s, 0.03).sub(q).normalize(), m = new THREE.Mesh(new THREE.CylinderGeometry(0.03, 0.034, 0.014, 24), HEAD[s]); m.position.copy(q); m.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), n); g.add(m); }
    // the tail lamps wrap round from the sides; a thin line joins them across the back
    strip([0, 0.25, 0.5, 0.75, 1].map((u) => on(mix(-2.06, -2.325, u), 0.565, s, 0.006)), 0.011, TAIL[s]);
    // mirrors on thin stalks
    const mr = new THREE.SphereGeometry(1, 24, 16); mr.scale(0.108, 0.05, 0.075); add(mr, paint, s * 1.0, 0.975, 0.52, 0, -s * 0.18); add(new THREE.PlaneGeometry(0.16, 0.075), lens, s * 1.0, 0.975, 0.463, 0, Math.PI - s * 0.18); add(new THREE.BoxGeometry(0.16, 0.014, 0.04), black, s * 0.88, 0.94, 0.53, 0, 0, s * 0.18);
    // sills, front corners' blades
    { const sh = new THREE.Shape(); sh.moveTo(0, 0); sh.lineTo(0.07, 0); sh.lineTo(0.065, 0.018); sh.lineTo(0, 0.03); const e = new THREE.ExtrudeGeometry(sh, { depth: 1.86, bevelEnabled: false }); const m = add(e, carbon, s * 0.885, 0.128, -0.9); if (s < 0) m.scale.x = -1; }
    // exhausts: two a side
    for (const x of [0.56, 0.685]) { const t = new THREE.CylinderGeometry(0.047, 0.047, 0.14, 28, 1, true); t.rotateX(Math.PI / 2); add(t, chrome, s * x, 0.345, -2.29).material.side = THREE.DoubleSide; const d = new THREE.CircleGeometry(0.044, 24); d.rotateY(Math.PI); add(d, black, s * x, 0.345, -2.3); const ring = new THREE.TorusGeometry(0.0475, 0.005, 8, 28); add(ring, chrome, s * x, 0.345, -2.36); }
    // the wing's uprights
    if (!MED) { const sh = new THREE.Shape(); sh.moveTo(-2.24, 0.93); sh.lineTo(-2.02, 0.92); sh.lineTo(-2.12, 1.075); sh.lineTo(-2.2, 1.095); const e = new THREE.ExtrudeGeometry(sh, { depth: 0.012, bevelEnabled: false }); e.rotateY(-Math.PI / 2); add(e, carbon, s * 0.5 + 0.006, 0, 0); }
  }
  for (const s of [-1, 1]) strip([0, 0.25, 0.5, 0.75, 1].map((q) => { const u = s * q; return new THREE.Vector3(u * 0.72, 0.848, -2.372 + 0.045 * u * u); }), 0.0075, TAIL[s]);
  // ---- splitter, diffuser, wing ----
  { const sh = new THREE.Shape(), F = (x) => 2.45 - 0.42 * Math.pow(Math.abs(x) / 0.93, 3.2); sh.moveTo(-0.93, 1.9); for (let k = 0; k <= 32; k++) { const x = -0.93 + 1.86 * k / 32; sh.lineTo(x, F(x)); } sh.lineTo(0.93, 1.9); const e = new THREE.ExtrudeGeometry(sh, { depth: 0.016, bevelEnabled: true, bevelSize: 0.004, bevelThickness: 0.004, bevelSegments: 2 }); e.rotateX(Math.PI / 2); add(e, carbon, 0, 0.165, 0); for (const s of [-1, 1]) add(new THREE.BoxGeometry(0.012, 0.012, 0.16), chrome, s * 0.4, 0.23, 2.36, 0.9); }
  { const e = new THREE.PlaneGeometry(1.42, 0.46, 1, 6); e.rotateX(-Math.PI / 2); const p = e.attributes.position; for (let i = 0; i < p.count; i++) { const t = (0.23 - p.getZ(i)) / 0.46; p.setY(i, 0.15 + 0.16 * t * t); } e.computeVertexNormals(); add(e, carbon, 0, 0, -2.17).material.side = THREE.DoubleSide; for (const x of [-0.46, -0.24, 0, 0.24, 0.46]) { const sh = new THREE.Shape(); sh.moveTo(-1.95, 0.15); sh.lineTo(-2.4, 0.13); sh.lineTo(-2.4, 0.3); const f = new THREE.ExtrudeGeometry(sh, { depth: 0.008, bevelEnabled: false }); f.rotateY(-Math.PI / 2); add(f, carbon, x + 0.004, 0, 0); } }
  if (!MED) { const N = 40, C = 14, p = [], ix = []; for (let i = 0; i <= N; i++) { const x = mix(-0.78, 0.78, i / N), dip = 0.03 * Math.pow(Math.abs(x) / 0.78, 3); for (let j = 0; j < C * 2; j++) { const up = j < C, u = up ? j / C : 1 - (j - C) / C, th = 0.13 * (0.2969 * Math.sqrt(u) - 0.126 * u - 0.3516 * u * u + 0.2843 * u ** 3 - 0.1036 * u ** 4) / 0.2 * 1, y = (up ? th : -th) * 0.24 - 0.05 * 0.24 * 4 * u * (1 - u), zz = -u * 0.24, a = 0.16; p.push(x, 1.095 - dip + y * Math.cos(a) - zz * Math.sin(a), -2.06 + zz * Math.cos(a) + y * Math.sin(a)); } } const S = C * 2; for (let i = 0; i < N; i++) for (let j = 0; j < S; j++) { const a = i * S + j, b = i * S + (j + 1) % S, c = a + S, d = b + S; ix.push(a, b, c, b, d, c); } const q = new THREE.BufferGeometry(); q.setAttribute("position", new THREE.Float32BufferAttribute(p, 3)); q.setIndex(ix); q.computeVertexNormals(); g.add(new THREE.Mesh(q, carbon)); for (const s of [-1, 1]) { const sh = new THREE.Shape(); sh.moveTo(-2.03, 1.015); sh.lineTo(-2.32, 1.02); sh.lineTo(-2.32, 1.135); sh.lineTo(-2.08, 1.1); const f = new THREE.ExtrudeGeometry(sh, { depth: 0.01, bevelEnabled: false }); f.rotateY(-Math.PI / 2); add(f, carbon, s * 0.782 + 0.005, 0, 0); } }
  // wipers
  for (const [x0, x1, z1] of [[-0.42, 0.12, 0.66], [0.14, 0.58, 0.62]]) { const f = (x, z) => { const c = cab(z); let lo = 0, hi = 1; for (let i = 0; i < 20; i++) { const m = (lo + hi) / 2; c(m)[0] > Math.abs(x) ? (lo = m) : (hi = m); } return new THREE.Vector3(x, c(hi)[1] + 0.012, z); }; strip([0, 0.33, 0.66, 1].map((u) => f(mix(x0, x1, u), mix(0.95, z1, u ** 1.5))), 0.0055, black, 16); }
  // ---- the signal lights: flat LED modules, each in a black frame ----
  // (facing +z, or -z for the ones at the back; w wide, h high; tilt leans the face up)
  const module = (x, y, z, w, h, back, mat, tilt = 0, yaw = 0, frame = true) => { const q = new THREE.Group(); q.position.set(x, y, z); q.rotation.set(0, (back ? Math.PI : 0) + yaw, 0); const i = new THREE.Group(); i.rotation.x = -tilt; q.add(i); if (frame) { const f = new THREE.Mesh(new THREE.BoxGeometry(w + 0.012, h + 0.012, 0.016), black); f.position.z = -0.008; i.add(f); } const m = new THREE.Mesh(new THREE.PlaneGeometry(w, h), mat); m.position.z = 0.0012; i.add(m); g.add(q); return q; };
  // (roof: how high the roof is at z; bz: how far back the bar sits)
  const lightBar = (roof, bz) => {
    // on the roof: the light bar, a wide wing on a carbon scoop that lets the air through under it. Front and back alike:
    // the outer ends orange and steady, the middle orange and flashing, green panels between
    const by = roof(bz) + 0.135, HW = 0.60, BD = 0.30, BH = 0.105;
    const cx = (x) => { const u = Math.abs(x) / HW; return { y: by - 0.022 * u * u, z: bz - 0.055 * u * u, d: BD * (1 - 0.30 * Math.pow(u, 5)), h: BH * (1 - 0.34 * Math.pow(u, 7)) }; };
    { const NX = 44, NS = 28, p = [], ix = [], ring = (x, k) => { const c = cx(x); for (let j = 0; j < NS; j++) { const a = j / NS * 2 * Math.PI, e = 0.42, ca = Math.cos(a), sa = Math.sin(a); p.push(x, c.y + k * c.h / 2 * Math.sign(sa) * Math.pow(Math.abs(sa), e), c.z + k * c.d / 2 * Math.sign(ca) * Math.pow(Math.abs(ca), e)); } };
      const xs = []; ring(-HW - 0.012, 0.55); for (let i = 0; i <= NX; i++) ring(mix(-HW, HW, i / NX), 1); ring(HW + 0.012, 0.55); const M3 = NX + 3; for (let i = 0; i < M3 - 1; i++) for (let j = 0; j < NS; j++) { const a = i * NS + j, b = i * NS + (j + 1) % NS; ix.push(a, a + NS, b, b, a + NS, b + NS); }
      for (const [i, o] of [[0, 1], [M3 - 1, -1]]) { const m = p.length / 3, x = i ? HW + 0.012 : -HW - 0.012, c = cx(HW); p.push(x, c.y, c.z); for (let j = 0; j < NS; j++) { const a = i * NS + j, b = i * NS + (j + 1) % NS; o > 0 ? ix.push(m, a, b) : ix.push(m, b, a); } }
      const q = new THREE.BufferGeometry(); q.setAttribute("position", new THREE.Float32BufferAttribute(p, 3)); q.setIndex(ix); q.computeVertexNormals(); const m = new THREE.Mesh(q, carbon); g.add(m); }
    // its lamps: panels lying on the bar's front and back faces, following its sweep
    const panel = (x0, x1, back, mat) => { const N = 8, p = [], uv = [], ix = [], s = back ? -1 : 1, w = Math.abs(x1 - x0); for (let i = 0; i <= N; i++) { const x = mix(x0, x1, i / N), c = cx(x); for (const j of [0, 1]) { p.push(x, c.y + (j - 0.5) * 0.066 * c.h / BH, c.z + s * (c.d / 2 + 0.003)); uv.push(i / N * w / 0.13, j); } if (i) { const a = i * 2 - 2; s > 0 ? ix.push(a, a + 2, a + 1, a + 1, a + 2, a + 3) : ix.push(a, a + 1, a + 2, a + 1, a + 3, a + 2); } } const q = new THREE.BufferGeometry(); q.setAttribute("position", new THREE.Float32BufferAttribute(p, 3)); q.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); q.setIndex(ix); q.computeVertexNormals(); g.add(new THREE.Mesh(q, mat)); };
    for (const back of [false, true]) { for (const s of [-1, 1]) { const o = (a, b) => (s > 0 ? [a, b] : [-b, -a]); panel(...o(0.345, 0.555), back, amber); panel(...o(0.185, 0.330), back, green); panel(...o(0.004, 0.170), back, flash); } }
    // the scoop under it: open at the front, running down into the roof behind
    { const N = 26, M2 = 22, zf = bz + 0.25, zb = bz - 0.45, p = [], ix = [], hgt = (u) => 0.098 * (1 - ss(0.45, 1, u)) + 0.002; for (let i = 0; i <= N; i++) for (let j = 0; j <= M2; j++) { const u = i / N, z = mix(zf, zb, u), a = j / M2 * 2 - 1, w = 0.40 - 0.10 * u, e = Math.pow(Math.max(0, 1 - Math.pow(Math.abs(a), 12)), 0.5); p.push(a * w, roof(z) - 0.012 - 0.018 * a * a + hgt(u) * e, z); }
      for (let i = 0; i < N; i++) for (let j = 0; j < M2; j++) { const a = i * (M2 + 1) + j, b = a + M2 + 1; ix.push(a, b, a + 1, a + 1, b, b + 1); } const q = new THREE.BufferGeometry(); q.setAttribute("position", new THREE.Float32BufferAttribute(p, 3)); q.setIndex(ix); q.computeVertexNormals(); g.add(new THREE.Mesh(q, carbon)); add(new THREE.PlaneGeometry(0.76, 0.085), dark, 0, roof(zf) + 0.03, zf - 0.05); add(new THREE.BoxGeometry(0.012, 0.085, 0.2), carbon, 0, roof(zf) + 0.035, zf - 0.1); }
  };
  if (!MED) {
    // in the wing: a deeper trailing edge and a flap under it, with the modules set in. Orange along the top: the middle
    // seven flash, three either side are steady. Wider green ones along the flap
    const wy = 1.108, wz = -2.312; { const h = new THREE.BoxGeometry(1.52, 0.094, 0.03); add(h, black, 0, wy - 0.006, wz + 0.016); const f = new THREE.BoxGeometry(1.44, 0.012, 0.12); add(f, carbon, 0, wy - 0.056, wz + 0.07, 0.22); }
    for (let k = -6; k <= 6; k++) module(k * 0.112, wy + 0.017, wz - 0.001, 0.098, 0.036, true, Math.abs(k) <= 3 ? flash : amber, 0, 0, false);
    for (const x of [-0.504, -0.168, 0.168, 0.504]) module(x, wy - 0.029, wz - 0.001, 0.29, 0.022, true, green, 0, 0, false);
    lightBar(cT, -0.27);
    // in the bumper: a white strobe and an orange one in each side intake
    for (const s of [-1, 1]) { module(s * 0.36, 0.49, 2.4, 0.13, 0.03, false, amber, 0.12, s * 0.1); module(s * 0.722, 0.385, 2.283, 0.085, 0.032, false, WHITE[s], 0.02, s * 0.72); }
  }
  // SC in lights behind the rear side windows: a small panel lying on the glass
  if (!MED) for (const s of [-1, 1]) {
    const paintSc = (glow) => { const c = document.createElement("canvas"); c.width = 512; c.height = 224; const x = c.getContext("2d"); x.fillStyle = glow ? "#000" : "#0B0D10"; x.fillRect(0, 0, 512, 224); x.font = "800 210px Barlow, Arial"; x.textAlign = "center"; x.textBaseline = "middle"; x.fillStyle = glow ? "#FF9A10" : "#5A3A10"; x.letterSpacing = "14px"; x.fillText("SC", 262, 122);
      x.fillStyle = glow ? "#000" : "#0B0D10"; for (let k = 0; k < 512; k += 14) x.fillRect(k, 0, 3, 224); for (let k = 0; k < 224; k += 14) x.fillRect(0, k, 512, 3); const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; return t; };   // (a grid of LEDs)
    const m = std("rl_sc_light_sc", { map: paintSc(false), emissiveMap: paintSc(true), emissive: 0xFFFFFF, emissiveIntensity: 1.4, roughness: 0.3 }), U = 8, V = 5, p = [], uv = [], ix = [], za = -0.75, zb = -1.0;
    for (let i = 0; i <= U; i++) for (let j = 0; j <= V; j++) { const z = mix(za, zb, i / U), y = mix(0.972, 1.068, j / V), c = cab(z); let lo = 0, hi = 0.95; for (let q = 0; q < 24; q++) { const mm = (lo + hi) / 2; c(mm)[1] < y ? (lo = mm) : (hi = mm); } p.push(s * (c(hi)[0] + 0.006), y + 0.002, z); uv.push(s > 0 ? i / U : 1 - i / U, j / V); }
    for (let i = 0; i < U; i++) for (let j = 0; j < V; j++) { const a = i * (V + 1) + j, b = a + V + 1; s > 0 ? ix.push(a, b, a + 1, a + 1, b, b + 1) : ix.push(a, a + 1, b, a + 1, b + 1, b); }
    const q = new THREE.BufferGeometry(); q.setAttribute("position", new THREE.Float32BufferAttribute(p, 3)); q.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); q.setIndex(ix); q.computeVertexNormals(); m.side = THREE.DoubleSide; g.add(new THREE.Mesh(q, m));
  }
  // the number plate: a panel of LEDs that lights up the car's name for whoever is behind
  { const draw = (glow) => { const c = document.createElement("canvas"); c.width = 768; c.height = 160; const x = c.getContext("2d"); x.fillStyle = glow ? "#000" : "#0A0B0D"; x.fillRect(0, 0, 768, 160); x.font = "800 128px 'Barlow Condensed', Barlow, Arial"; x.textAlign = "center"; x.textBaseline = "middle"; x.fillStyle = glow ? "#FF9410" : "#5A3A10"; x.letterSpacing = "10px"; x.fillText(WORDS, 388, 86); x.fillStyle = glow ? "#000" : "#0A0B0D"; for (let k = 0; k < 768; k += 10) x.fillRect(k, 0, 2.4, 160); for (let k = 0; k < 160; k += 10) x.fillRect(0, k, 768, 2.4); const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; return t; };
    const m = std("rl_sc_light_plate", { map: draw(false), emissiveMap: draw(true), emissive: 0xFFFFFF, emissiveIntensity: 1.4, roughness: 0.3 }); module(0, 0.395, -2.385, 0.56, 0.115, true, m, 0.06); }
  // aerials
  for (const x of [-0.22, 0.22]) add(new THREE.CylinderGeometry(0.0025, 0.004, 0.24, 8), black, x, 1.36, MED ? -0.9 : -0.72, -0.35);

  // ---- the medical car: the same car made longer between the wheels and taller over the back seats ----
  const EXT = 0.34, STRETCH = (z) => z - EXT * clamp((0.30 - z) / 1.05, 0, 1), LIFT = (y, z) => y + ss(0.93, 1.16, y) * (0.035 + 0.075 * Math.exp(-((z + 1.0) ** 2) / 0.42));
  if (MED) {
    // a small lip on the boot
    { const p = [], ix = []; for (let i = 0; i <= 30; i++) { const u = i / 30 * 2 - 1, z = -2.27 + 0.13 * u * u, y = 0.942 - 0.02 * u * u, k = 1 - Math.pow(Math.abs(u), 7); p.push(u * 0.7, y - 0.006, z + 0.12, u * 0.7, y - 0.004 + 0.054 * k, z + 0.03 - 0.065 * k, u * 0.7, y - 0.006 + 0.044 * k, z + 0.03 - 0.072 * k, u * 0.7, y - 0.035, z - 0.004); if (i) for (let j = 0; j < 3; j++) { const a = (i - 1) * 4 + j, b = a + 4; ix.push(a, a + 1, b, a + 1, b + 1, b); } } const q = new THREE.BufferGeometry(); q.setAttribute("position", new THREE.Float32BufferAttribute(p, 3)); q.setIndex(ix); q.computeVertexNormals(); const m = new THREE.Mesh(q, carbon); g.add(m); }
    g.updateMatrixWorld(true); const all = []; g.traverse((o) => { if (o.isMesh) all.push(o); }); g.clear();
    for (const o of all) { const q = o.geometry.clone().applyMatrix4(o.matrixWorld), p = q.attributes.position; for (let i = 0; i < p.count; i++) { const z = p.getZ(i); p.setXYZ(i, p.getX(i), LIFT(p.getY(i), z), STRETCH(z)); } p.needsUpdate = true; g.add(new THREE.Mesh(q, o.material)); }
    // the same light bar as the safety car's, on its higher roof
    lightBar((z) => { const k = 1 + EXT / 1.05, q = z > -0.75 - EXT ? 0.30 - Math.max(0, 0.30 - z) / k + Math.max(0, z - 0.30) : z + EXT; return LIFT(cT(q), q); }, -0.42);
    for (const s of [-1, 1]) {
      module(s * 0.36, 0.49, 2.4, 0.13, 0.03, false, WHITE[s], 0.12, s * 0.1);
      module(s * 0.722, 0.385, 2.283, 0.085, 0.032, false, WHITE[s], 0.02, s * 0.72);
    }
  }

  // ---- wheels: low-profile tyres, ten slim twin spokes, vented discs, orange calipers ----
  const tyreM = std("rl_sc_tyre", { color: 0x131416, roughness: 0.88 }), rimM = std("rl_sc_rim", { color: 0x2A2C31, metalness: 0.9, roughness: 0.3 }), edgeM = std("rl_sc_rim_edge", { color: 0xB9BEC6, metalness: 1, roughness: 0.18 }), discM = std("rl_sc_disc", { color: 0x55524E, metalness: 0.85, roughness: 0.42 }), calM = std("rl_sc_caliper", { color: MED ? 0xC5141F : 0xFF7A18, roughness: 0.35, metalness: 0.2 });
  const RIM = 0.262;
  for (const [x, z, nm, W] of [[0.822, WF, "FL", 0.275], [-0.822, WF, "FR", 0.275], [0.832, MED ? STRETCH(WR) : WR, "RL", 0.315], [-0.832, MED ? STRETCH(WR) : WR, "RR", 0.315]]) {
    const piv = new THREE.Group(); piv.name = "RL_Wheel_" + nm; piv.position.set(x, R, z); g.add(piv); const spin = new THREE.Group(); spin.name = "RL_WheelSpin_" + nm; piv.add(spin); const s = Math.sign(x), h = W / 2;
    const prof = [[RIM - 0.004, -h + 0.018], [RIM + 0.012, -h + 0.004], [RIM + 0.03, -h - 0.002], [R - 0.03, -h + 0.002], [R - 0.012, -h + 0.012], [R - 0.002, -h + 0.035], [R, -h * 0.4], [R, h * 0.4], [R - 0.002, h - 0.035], [R - 0.012, h - 0.012], [R - 0.03, h - 0.002], [RIM + 0.03, h + 0.002], [RIM + 0.012, h - 0.004], [RIM - 0.004, h - 0.018]].map(([r, y]) => new THREE.Vector2(r, y));
    const ty = new THREE.Mesh(new THREE.LatheGeometry(prof, 72), tyreM); ty.rotation.z = Math.PI / 2; spin.add(ty);
    const br = new THREE.Mesh(new THREE.LatheGeometry([[RIM, -h + 0.016], [RIM - 0.012, -h + 0.03], [RIM - 0.03, 0], [RIM - 0.02, h - 0.03], [RIM, h - 0.016]].map(([r, y]) => new THREE.Vector2(r, y)), 64), rimM); br.material.side = THREE.DoubleSide; br.rotation.z = Math.PI / 2; spin.add(br);
    const lp = new THREE.Mesh(new THREE.TorusGeometry(RIM - 0.004, 0.006, 8, 72), edgeM); lp.rotation.y = Math.PI / 2; lp.position.x = s * (h - 0.014); spin.add(lp);
    // one spoke, dished towards the hub, twice round in ten pairs
    const sp = new THREE.Shape(); sp.moveTo(-0.0085, 0.05); sp.lineTo(-0.0115, RIM - 0.012); sp.lineTo(0.0115, RIM - 0.012); sp.lineTo(0.0085, 0.05); const sg = new THREE.ExtrudeGeometry(sp, { depth: 0.018, bevelEnabled: true, bevelSize: 0.0025, bevelThickness: 0.003, bevelSegments: 2, steps: 1 }); { const pp = sg.attributes.position; for (let i = 0; i < pp.count; i++) pp.setZ(i, pp.getZ(i) - 0.022 * (1 - ss(0.04, RIM - 0.03, pp.getY(i)))); sg.computeVertexNormals(); sg.rotateY(s * Math.PI / 2); }
    for (let k = 0; k < 10; k++) for (const o of [-0.115, 0.115]) { const m = new THREE.Mesh(sg, k % 1 ? rimM : rimM); m.rotation.x = (k / 10) * Math.PI * 2 + o; m.position.x = s * (h - 0.04); spin.add(m); }
    const hub = new THREE.Mesh(new THREE.CylinderGeometry(0.05, 0.062, 0.04, 40), rimM); hub.rotation.z = -s * Math.PI / 2; hub.position.x = s * (h - 0.045); spin.add(hub); const nut = new THREE.Mesh(new THREE.CylinderGeometry(0.024, 0.027, 0.022, 6), calM); nut.rotation.z = -s * Math.PI / 2; nut.position.x = s * (h - 0.02); spin.add(nut);
    const disc = new THREE.Mesh(new THREE.CylinderGeometry(0.205, 0.205, 0.032, 56), discM); disc.rotation.z = Math.PI / 2; disc.position.x = s * (h - 0.1); spin.add(disc); const hat = new THREE.Mesh(new THREE.CylinderGeometry(0.1, 0.1, 0.05, 40), black); hat.rotation.z = Math.PI / 2; hat.position.x = s * (h - 0.095); spin.add(hat);
    { const c = new THREE.Shape(); c.absarc(0, 0, 0.222, -0.55, 0.55, false); c.absarc(0, 0, 0.13, 0.5, -0.5, true); const e = new THREE.ExtrudeGeometry(c, { depth: 0.09, bevelEnabled: true, bevelSize: 0.006, bevelThickness: 0.006, bevelSegments: 2 }); e.rotateY(Math.PI / 2); const m = new THREE.Mesh(e, calM); m.position.x = s * (h - 0.1) - 0.045; m.rotation.x = z > 0 ? -2.75 : -0.35; piv.add(m); }
  }
  g.traverse((o) => { if (o.isMesh) { o.castShadow = true; o.receiveShadow = true; } });
  return g;
};
