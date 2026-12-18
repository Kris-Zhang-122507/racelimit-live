// The safety car for the Unity version: a made-up front-engined GT (no real make, no real badges), built from
// cross-sections like the race cars, with arches round the wheels, a glass cabin, lights, an orange stripe and
// "SAFETY CAR" on the doors and the tail, and a light bar on the roof (steady amber and green, nothing flashes).
// Run in the web game's page by export-safetycar.mjs: build(THREE) returns the group.
// Names Unity looks for: RL_Wheel_FL/FR/RL/RR (with RL_WheelSpin_* inside), material rl_sc_light (the bar's lamps).
window.buildSafetyCar = (THREE) => {
  const g = new THREE.Group(); g.name = "RL_SafetyCar";
  const V = (x, y, z) => new THREE.Vector3(x, y, z);
  const paint = new THREE.MeshPhysicalMaterial({ name: "rl_sc_paint", color: 0xE9EBEF, roughness: 0.24, metalness: 0.35, clearcoat: 1, clearcoatRoughness: 0.06 });
  const glass = new THREE.MeshPhysicalMaterial({ name: "rl_sc_glass", color: 0x0B0E14, roughness: 0.04, metalness: 0.6, clearcoat: 1, side: THREE.DoubleSide });
  const black = new THREE.MeshStandardMaterial({ name: "rl_sc_trim", color: 0x111215, roughness: 0.5, metalness: 0.2 });
  const carbon = new THREE.MeshPhysicalMaterial({ name: "rl_sc_carbon", color: 0x17181B, roughness: 0.3, metalness: 0.2, clearcoat: 0.8 });
  const lightW = new THREE.MeshStandardMaterial({ name: "rl_sc_head", color: 0xFFFFFF, emissive: 0xFFF4DE, emissiveIntensity: 1.2, roughness: 0.1 });
  const lightR = new THREE.MeshStandardMaterial({ name: "rl_sc_tail", color: 0x5A0508, emissive: 0xC0101A, emissiveIntensity: 0.9, roughness: 0.2 });
  const amber = new THREE.MeshStandardMaterial({ name: "rl_sc_light", color: 0xFFB020, emissive: 0xFFA000, emissiveIntensity: 1.4, roughness: 0.3 });
  const green = new THREE.MeshStandardMaterial({ name: "rl_sc_light_green", color: 0x2FD27A, emissive: 0x20C060, emissiveIntensity: 1.2, roughness: 0.3 });

  // ---- the body: stations along the car [z, half width, bottom, top]; arches cut round the wheels ----
  const WF = 1.42, WR = -1.38, WY = 0.34, ARCH = 0.405;
  const body = [[-2.34, 0.82, 0.3, 0.74], [-2.26, 0.93, 0.22, 0.9], [-2.05, 0.975, 0.18, 0.97], [-1.7, 0.985, 0.16, 0.985], [-1.2, 0.99, 0.15, 0.975], [-0.6, 0.985, 0.15, 0.965],
    [0.0, 0.98, 0.15, 0.94], [0.55, 0.975, 0.15, 0.88], [1.0, 0.97, 0.15, 0.82], [1.5, 0.955, 0.15, 0.76], [1.9, 0.92, 0.16, 0.7], [2.15, 0.85, 0.18, 0.63], [2.3, 0.72, 0.22, 0.55], [2.36, 0.55, 0.27, 0.48]];
  const lerpSt = (st, z) => { let i = 0; while (i < st.length - 2 && st[i + 1][0] < z) i++; const a = st[i], b = st[i + 1], t = Math.min(1, Math.max(0, (z - a[0]) / (b[0] - a[0]))), s = (t * t * (3 - 2 * t)) * 0.5 + t * 0.5; return a.map((v, k) => v + (b[k] - v) * s); };
  const arch = (z) => { let y = 0; for (const wz of [WF, WR]) { const dz = z - wz; if (Math.abs(dz) < ARCH) y = Math.max(y, WY + Math.sqrt(ARCH * ARCH - dz * dz)); } return y; };
  function loft(stations, { R = 56, steps = 90, n = 4, tumble = 0.1, archCut = false, mat }) {
    const z0 = stations[0][0], z1 = stations[stations.length - 1][0], pos = [], idx = [], uv = [];
    for (let k = 0; k <= steps; k++) {
      const z = z0 + (z1 - z0) * k / steps, [, hw, yb0, yt] = lerpSt(stations, z), yb = archCut ? Math.max(yb0, Math.min(yt - 0.12, arch(z))) : yb0;
      const yc = (yb + yt) / 2, hh = (yt - yb) / 2;
      for (let i = 0; i < R; i++) {
        const t = (i / R) * Math.PI * 2, c = Math.cos(t), s = Math.sin(t);
        let x = hw * Math.sign(c) * Math.abs(c) ** (2 / n), y = yc + hh * Math.sign(s) * Math.abs(s) ** (2 / n);
        x *= 1 - tumble * Math.max(0, (y - yc) / Math.max(hh, 1e-3)) ** 1.5;
        pos.push(x, y, z); uv.push((z - z0) / (z1 - z0), i / R);
      }
    }
    for (let k = 0; k < steps; k++) for (let i = 0; i < R; i++) { const a = k * R + i, b = k * R + (i + 1) % R, c = a + R, d = b + R; idx.push(a, c, b, b, c, d); }
    // the ends closed
    for (const k of [0, steps]) { const cI = pos.length / 3; let cx = 0, cy = 0; for (let i = 0; i < R; i++) { cx += pos[(k * R + i) * 3]; cy += pos[(k * R + i) * 3 + 1]; } pos.push(cx / R, cy / R, pos[k * R * 3 + 2]); uv.push(0, 0); for (let i = 0; i < R; i++) { const a = k * R + i, b = k * R + (i + 1) % R; if (k === 0) idx.push(cI, a, b); else idx.push(cI, b, a); } }
    const geo = new THREE.BufferGeometry(); geo.setAttribute("position", new THREE.Float32BufferAttribute(pos, 3)); geo.setAttribute("uv", new THREE.Float32BufferAttribute(uv, 2)); geo.setIndex(idx); geo.computeVertexNormals();
    const m = new THREE.Mesh(geo, mat); m.castShadow = m.receiveShadow = true; return m;
  }
  g.add(loft(body, { archCut: true, mat: paint, tumble: 0.06 }));
  // the cabin: glass, with a body-coloured roof
  const cabin = [[-1.62, 0.7, 0.9, 0.99], [-1.25, 0.69, 0.92, 1.13], [-0.75, 0.67, 0.92, 1.235], [-0.15, 0.665, 0.91, 1.27], [0.35, 0.68, 0.9, 1.225], [0.75, 0.72, 0.87, 1.05], [1.08, 0.76, 0.83, 0.86]];
  g.add(loft(cabin, { mat: glass, n: 3, tumble: 0.28 }));
  const roof = [[-1.15, 0.5, 1.115, 1.15], [-0.7, 0.56, 1.215, 1.258], [-0.15, 0.57, 1.25, 1.292], [0.3, 0.56, 1.205, 1.245], [0.5, 0.52, 1.16, 1.19]];
  g.add(loft(roof, { mat: paint, n: 6, tumble: 0.02, R: 32, steps: 30 }));
  // sills, splitter, diffuser, grille, a small wing
  const box = (w, h, d, m, x, y, z, rx = 0) => { const b = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), m); b.position.set(x, y, z); b.rotation.x = rx; b.castShadow = true; g.add(b); return b; };
  box(1.5, 0.025, 0.3, carbon, 0, 0.2, 2.24); box(1.1, 0.12, 0.04, black, 0, 0.38, 2.335); box(1.3, 0.06, 0.3, carbon, 0, 0.24, -2.22, 0.3);
  for (const s of [-1, 1]) { box(0.04, 0.05, 1.9, carbon, s * 0.975, 0.17, 0.02); }
  box(1.5, 0.025, 0.22, carbon, 0, 1.02, -2.12); for (const s of [-1, 1]) box(0.03, 0.08, 0.16, carbon, s * 0.6, 0.98, -2.1);
  // lights: headlights (steady white), tail lights (steady red)
  for (const s of [-1, 1]) {
    const hl = box(0.34, 0.045, 0.2, lightW, s * 0.6, 0.575, 2.16); hl.rotation.y = -s * 0.3; hl.rotation.x = 0.45;
    const tl = box(0.42, 0.05, 0.05, lightR, s * 0.6, 0.86, -2.3); tl.rotation.y = s * 0.2;
    // mirrors
    const mr = box(0.15, 0.075, 0.09, paint, s * 0.93, 0.99, 0.72); mr.rotation.y = s * 0.2; box(0.12, 0.02, 0.03, black, s * 0.84, 0.97, 0.73);
  }
  // the light bar on the roof: amber at the ends, green in the middle (steady)
  box(1.22, 0.07, 0.24, black, 0, 1.33, -0.15);
  for (const x of [-0.48, -0.25, 0.25, 0.48]) box(0.19, 0.075, 0.2, Math.abs(x) < 0.3 ? green : amber, x, 1.395, -0.15);
  // the stripe and the writing: decals on the sides and the tail
  const decal = (w, h, draw) => { const c = document.createElement("canvas"); c.width = 1024; c.height = Math.round(1024 * h / w); const x = c.getContext("2d"); draw(x, c.width, c.height); const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8; return new THREE.MeshStandardMaterial({ name: "rl_sc_decal", map: t, transparent: true, roughness: 0.3, polygonOffset: true, polygonOffsetFactor: -4 }); };
  const side = decal(3.9, 0.42, (x, W, H) => {
    x.fillStyle = "#FF8A1F"; x.fillRect(0, H * 0.62, W, H * 0.16); x.fillStyle = "#16181D"; x.fillRect(0, H * 0.8, W, H * 0.06);
    x.font = `800 ${Math.round(H * 0.44)}px Barlow, Arial`; x.textAlign = "center"; x.textBaseline = "middle"; x.fillStyle = "#16181D"; x.fillText("SAFETY CAR", W * 0.47, H * 0.32);
  });
  for (const s of [-1, 1]) { const p = new THREE.Mesh(new THREE.PlaneGeometry(1.9, 0.42 * 1.9 / 3.9), side); p.position.set(s * 0.992, 0.62, 0.0); p.rotation.y = s * Math.PI / 2; g.add(p); }
  const tail = decal(1.3, 0.2, (x, W, H) => { x.font = `800 ${Math.round(H * 0.7)}px Barlow, Arial`; x.textAlign = "center"; x.textBaseline = "middle"; x.fillStyle = "#16181D"; x.fillText("SAFETY CAR", W / 2, H / 2); });
  { const p = new THREE.Mesh(new THREE.PlaneGeometry(1.3, 0.2), tail); p.position.set(0, 0.62, -2.345); p.rotation.y = Math.PI; g.add(p); }
  const hood = decal(1.2, 0.5, (x, W, H) => { x.fillStyle = "#FF8A1F"; x.fillRect(W * 0.38, 0, W * 0.09, H); x.fillRect(W * 0.53, 0, W * 0.09, H); });
  { const p = new THREE.Mesh(new THREE.PlaneGeometry(0.9, 1.4), hood); p.position.set(0, 0.86, 1.45); p.rotation.x = -Math.PI / 2 + 0.1; g.add(p); }

  // ---- wheels: tyres with a rounded shoulder, ten-spoke rims, discs and calipers ----
  const tyreM = new THREE.MeshStandardMaterial({ name: "rl_sc_tyre", color: 0x151618, roughness: 0.85 });
  const rimM = new THREE.MeshStandardMaterial({ name: "rl_sc_rim", color: 0xB8BDC6, metalness: 0.95, roughness: 0.25 });
  const discM = new THREE.MeshStandardMaterial({ name: "rl_sc_disc", color: 0x6A6560, metalness: 0.8, roughness: 0.4 });
  const calM = new THREE.MeshStandardMaterial({ name: "rl_sc_caliper", color: 0xFF8A1F, roughness: 0.35, metalness: 0.3 });
  const R = 0.34, RIM = 0.25, W = 0.28;
  for (const [x, z, nm] of [[0.84, WF, "FL"], [-0.84, WF, "FR"], [0.84, WR, "RL"], [-0.84, WR, "RR"]]) {
    const piv = new THREE.Group(); piv.name = "RL_Wheel_" + nm; piv.position.set(x, R, z); g.add(piv);
    const spin = new THREE.Group(); spin.name = "RL_WheelSpin_" + nm; piv.add(spin);
    const prof = [[RIM, -W / 2 + 0.01], [RIM + 0.03, -W / 2 - 0.005], [R - 0.03, -W / 2], [R - 0.005, -W / 2 + 0.03], [R, 0], [R - 0.005, W / 2 - 0.03], [R - 0.03, W / 2], [RIM + 0.03, W / 2 + 0.005], [RIM, W / 2 - 0.01]].map(([r, y]) => new THREE.Vector2(r, y));
    const ty = new THREE.Mesh(new THREE.LatheGeometry(prof, 64), tyreM); ty.rotation.z = Math.PI / 2; ty.castShadow = true; spin.add(ty);
    const s = Math.sign(x);
    const barrel = new THREE.Mesh(new THREE.CylinderGeometry(RIM, RIM, W * 0.94, 48, 1, true), rimM); barrel.rotation.z = Math.PI / 2; spin.add(barrel);
    for (let k = 0; k < 10; k++) { const a = (k / 10) * Math.PI * 2, sp = new THREE.Mesh(new THREE.BoxGeometry(0.03, RIM * 0.92, 0.04), rimM); sp.position.set(s * (W / 2 - 0.02), Math.cos(a) * RIM * 0.48, Math.sin(a) * RIM * 0.48); sp.rotation.x = -a; spin.add(sp); }
    const hub = new THREE.Mesh(new THREE.CylinderGeometry(0.06, 0.07, 0.05, 6), rimM); hub.rotation.z = Math.PI / 2; hub.position.x = s * (W / 2 - 0.01); spin.add(hub);
    const disc = new THREE.Mesh(new THREE.CylinderGeometry(RIM * 0.86, RIM * 0.86, 0.03, 40), discM); disc.rotation.z = Math.PI / 2; disc.position.x = s * (W / 2 - 0.09); spin.add(disc);
    const cal = new THREE.Mesh(new THREE.BoxGeometry(0.06, 0.16, 0.09), calM); cal.position.set(s * (W / 2 - 0.09), RIM * 0.62, -RIM * 0.2); piv.add(cal);
  }
  g.traverse((o) => { if (o.isMesh) { o.castShadow = true; o.receiveShadow = true; } });
  return g;
};
