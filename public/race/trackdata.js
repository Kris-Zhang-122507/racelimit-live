// Track data for the racing game: turns a circuit into a smooth centre line with one sample per
// metre, plus height, direction, curvature, distance, walls and the pit lane. Pure maths, no
// three.js, so the physics and tests can use it too.
//
// Where we have it (public/data/race/<slug>.json, fetched by scripts/race-tracks.mjs), the shape is
// the official track map, the heights are where real cars went on their fastest laps, and the pit
// lane follows real cars through a real pit stop. Otherwise the outline the timing pages use is
// scaled to the official length, with a rough height profile.

// Every circuit the game can build. lengthM and laps are the official figures. half = half the track
// width (m; was: what it was before it was put right); run = run-off before the barriers on a permanent circuit; street = walls right by the
// track. scenery and time pick the surroundings and the light (the night races are lit).
// names: what the corners are called (corner number → name), where they're well known.
// runoff: what's beyond the kerbs on a permanent circuit — "mixed" (the default: gravel traps on the
// outside of the fast corners, tarmac elsewhere), "gravel" (gravel on the outside of most corners) or
// "tarmac" (big painted tarmac run-offs). bank: banked corners, by corner number (c) or metres from the
// line (at), in degrees. tunnel: the circuit has a tunnel (where it is comes from the map data).
// garages: "track" where the garages stand between the track and the pit lane (Monaco: cars go into the
// pit lane with the garages on their left — motorsport.com, "New pits for an old track").
// pitExitLine: once past the end of the speed limit there's only a painted line between the pit exit and the track, no
// wall (Monaco: the yellow line down to Sainte Dévote).
export const CIRCUITS = {
  melbourne: { slug: "melbourne", name: "Albert Park", short: "Melbourne", country: "Australia", cc: "AU", lengthM: 5278, laps: 58, half: 6.2, run: 6, street: true, runoff: "gravel", scenery: "park", time: "day" },
  shanghai: { slug: "shanghai", garageMid: 148, name: "Shanghai International Circuit", short: "Shanghai", country: "China", cc: "CN", lengthM: 5451, laps: 56, half: 6.8, was: 7.5, run: 16.7, scenery: "plains", time: "day", runoff: "tarmac",
    // F1's position data has no positions in this pit lane, so it's laid out by hand: on the right, in
    // after the last corner, out before Turn 1
    pit: { side: "right", entry: -300, lane: [-230, 300], exit: [330, 400], garages: [-150, 150], limit: [-240, 300] } },
  suzuka: { slug: "suzuka", name: "Suzuka", short: "Suzuka", country: "Japan", cc: "JP", lengthM: 5807, laps: 53, half: 5.4, was: 6, run: 9.6, scenery: "park", time: "day", runoff: "gravel",
    names: { 3: "S Curves", 7: "Dunlop", 8: "Degner 1", 9: "Degner 2", 11: "Hairpin", 13: "Spoon", 15: "130R", 16: "Casio Triangle" } },
  miami: { slug: "miami", name: "Miami International Autodrome", short: "Miami", country: "USA", cc: "US", lengthM: 5412, laps: 57, half: 6.5, run: 4, street: true, scenery: "tropical", time: "day", runoff: "tarmac" },
  montreal: { slug: "montreal", name: "Circuit Gilles Villeneuve", short: "Montreal", country: "Canada", cc: "CA", lengthM: 4361, laps: 70, half: 5.8, run: 4, street: true, scenery: "park", time: "day", runoff: "gravel",
    names: { 1: "Virage Senna", 10: "L'Épingle", 14: "Wall of Champions" } },
  "monte-carlo": { slug: "monte-carlo", name: "Circuit de Monaco", short: "Monaco", country: "Monaco", cc: "MC", lengthM: 3337, laps: 78, half: 4.6, run: 1.6, street: true, scenery: "city", time: "day", tunnel: true, tunnelOpen: "left", garages: "track", pitExitLine: true,
    names: { 1: "Sainte Dévote", 3: "Massenet", 4: "Casino", 5: "Mirabeau", 6: "Grand Hotel Hairpin", 8: "Portier", 9: "Tunnel", 10: "Nouvelle Chicane", 12: "Tabac", 13: "Swimming Pool", 17: "La Rascasse", 19: "Anthony Noghès" } },
  catalunya: { slug: "catalunya", name: "Circuit de Barcelona-Catalunya", short: "Barcelona", country: "Spain", cc: "ES", lengthM: 4657, laps: 66, half: 5.8, was: 6.5, run: 14.7, scenery: "plains", time: "day" },
  spielberg: { slug: "spielberg", name: "Red Bull Ring", short: "Spielberg", country: "Austria", cc: "AT", lengthM: 4318, laps: 71, half: 6.3, was: 7, run: 14.7, scenery: "alpine", time: "day", names: { 1: "Niki Lauda" } },
  silverstone: { slug: "silverstone", name: "Silverstone", short: "Silverstone", country: "Great Britain", cc: "GB", lengthM: 5891, laps: 52, half: 7.5, run: 16, scenery: "countryside", time: "day",
    names: { 1: "Abbey", 2: "Farm", 3: "Village", 4: "The Loop", 5: "Aintree", 6: "Brooklands", 7: "Luffield", 8: "Woodcote", 9: "Copse", 10: "Maggotts", 11: "Becketts", 13: "Chapel", 15: "Stowe", 16: "Vale", 18: "Club" } },
  spa: { slug: "spa-francorchamps", name: "Spa-Francorchamps", short: "Spa", country: "Belgium", cc: "BE", lengthM: 7004, laps: 44, half: 5.6, was: 7.5, run: 14.9, scenery: "forest", time: "day",
    elev: [[0, 0], [1, 3], [2, -19], [3, -4], [4, 16], [5, 40], [8, 20], [10, -8], [12, -24], [14, -60], [15, -63], [17, -40], [18, -6]],
    names: { 1: "La Source", 2: "Eau Rouge", 3: "Raidillon", 5: "Les Combes", 8: "Bruxelles", 10: "Pouhon", 12: "Fagnes", 14: "Stavelot", 17: "Blanchimont", 18: "Bus Stop" },
    sectors: [0.32, 0.71], steepen: [[2, 4, 0.175]],
    // used only if the real pit lane data is missing: the entry leaves the Bus Stop in the middle,
    // the exit goes round the inside of La Source and joins on the way down to Eau Rouge
    pit: { side: "right", entry: -248, lane: [-175, 285], apex: [325, 415], exit: [520, 640], garages: [-150, 150], limit: [-195, 285] } },
  hungaroring: { slug: "hungaroring", name: "Hungaroring", short: "Hungaroring", country: "Hungary", cc: "HU", lengthM: 4381, laps: 70, half: 6, run: 10, scenery: "countryside", time: "day" },
  zandvoort: { slug: "zandvoort", name: "Zandvoort", short: "Zandvoort", country: "Netherlands", cc: "NL", lengthM: 4259, laps: 72, half: 5.5, run: 8, scenery: "dunes", time: "day", runoff: "gravel",
    // the banked corners: Hugenholtz (Turn 3, 19°) and Arie Luyendyk (Turn 14, 18°)
    bank: [{ c: 3, deg: 19 }, { c: 14, deg: 18 }],
    names: { 1: "Tarzan", 3: "Hugenholtz", 7: "Scheivlak", 14: "Arie Luyendyk" } },
  monza: { slug: "monza", name: "Monza", short: "Monza", country: "Italy", cc: "IT", lengthM: 5793, laps: 53, half: 5.6, was: 6.5, run: 12.9, scenery: "park", time: "day",
    names: { 1: "Variante del Rettifilo", 3: "Curva Grande", 4: "Variante della Roggia", 6: "Lesmo 1", 7: "Lesmo 2", 8: "Variante Ascari", 11: "Parabolica" } },
  madring: { slug: "madring", name: "Madring", short: "Madrid", country: "Spain", cc: "ES", lengthM: 5416, laps: 57, half: 6.5, run: 4, street: true, scenery: "city", time: "day", runoff: "tarmac",
    // La Monumental (Turn 12): 550 m, about 270°, banked up to a 24% gradient (13.5°)
    bank: [{ at: 2745, deg: 13.5 }] },
  baku: { slug: "baku", name: "Baku City Circuit", short: "Baku", country: "Azerbaijan", cc: "AZ", lengthM: 6003, laps: 51, half: 5.5, run: 2.5, street: true, scenery: "city", time: "day", names: { 8: "Castle" } },
  "kuala-lumpur": { slug: "kuala-lumpur", name: "Sepang International Circuit", short: "Sepang", country: "Malaysia", cc: "MY", lengthM: 5543, laps: 56, half: 8, run: 16, scenery: "tropical", time: "day", runoff: "tarmac" },
  singapore: { slug: "singapore", name: "Marina Bay", short: "Singapore", country: "Singapore", cc: "SG", lengthM: 4940, laps: 62, half: 5.5, run: 2.5, street: true, scenery: "city", time: "night" },
  austin: { slug: "austin", name: "Circuit of the Americas", short: "Austin", country: "USA", cc: "US", lengthM: 5513, laps: 56, half: 7.5, run: 16, scenery: "plains", time: "day", runoff: "tarmac" },
  "mexico-city": { slug: "mexico-city", name: "Autódromo Hermanos Rodríguez", short: "Mexico City", country: "Mexico", cc: "MX", lengthM: 4304, laps: 71, half: 6.5, run: 10, scenery: "park", time: "day", altitude: 2240, names: { 12: "Foro Sol", 17: "Peraltada" } },
  interlagos: { slug: "interlagos", name: "Interlagos", short: "São Paulo", country: "Brazil", cc: "BR", lengthM: 4309, laps: 71, half: 6, run: 9, scenery: "park", time: "day",
    names: { 1: "Senna S", 3: "Curva do Sol", 4: "Descida do Lago", 6: "Ferradura", 8: "Laranjinha", 9: "Pinheirinho", 10: "Bico de Pato", 11: "Mergulho", 12: "Junção", 15: "Arquibancadas" } },
  "las-vegas": { slug: "las-vegas", name: "Las Vegas Strip Circuit", short: "Las Vegas", country: "USA", cc: "US", lengthM: 6201, laps: 50, half: 6.5, run: 3, street: true, scenery: "city", time: "night" },
  lusail: { slug: "lusail", name: "Lusail International Circuit", short: "Lusail", country: "Qatar", cc: "QA", lengthM: 5419, laps: 57, half: 6.5, run: 16, scenery: "desert", time: "night" },
  "yas-marina-circuit": { slug: "yas-marina-circuit", name: "Yas Marina", short: "Abu Dhabi", country: "UAE", cc: "AE", lengthM: 5281, laps: 58, half: 7.5, run: 14, scenery: "desert", time: "dusk", runoff: "tarmac" },
  sakhir: { slug: "sakhir", name: "Bahrain International Circuit", short: "Bahrain", country: "Bahrain", cc: "BH", lengthM: 5412, laps: 57, half: 7.5, run: 16, scenery: "desert", time: "night", runoff: "tarmac" },
  jeddah: { slug: "jeddah", name: "Jeddah Corniche Circuit", short: "Jeddah", country: "Saudi Arabia", cc: "SA", lengthM: 6174, laps: 50, half: 6, run: 2.5, street: true, scenery: "desert", time: "night" },
};

const wrap = (i, n) => ((i % n) + n) % n;

// centripetal Catmull–Rom through a closed list of 2D points
function catmull(points, perSeg = 12) {
  const n = points.length, out = [];
  for (let i = 0; i < n; i++) {
    const p0 = points[wrap(i - 1, n)], p1 = points[i], p2 = points[wrap(i + 1, n)], p3 = points[wrap(i + 2, n)];
    const tj = (ti, a, b) => ti + Math.max(1e-4, Math.hypot(b[0] - a[0], b[1] - a[1]) ** 0.5);
    const t0 = 0, t1 = tj(t0, p0, p1), t2 = tj(t1, p1, p2), t3 = tj(t2, p2, p3);
    for (let k = 0; k < perSeg; k++) {
      const t = t1 + ((t2 - t1) * k) / perSeg;
      const L = (a, b, ta, tb) => [((tb - t) * a[0] + (t - ta) * b[0]) / (tb - ta), ((tb - t) * a[1] + (t - ta) * b[1]) / (tb - ta)];
      const A1 = L(p0, p1, t0, t1), A2 = L(p1, p2, t1, t2), A3 = L(p2, p3, t2, t3);
      const B1 = L(A1, A2, t0, t2), B2 = L(A2, A3, t1, t3);
      out.push(L(B1, B2, t1, t2));
    }
  }
  return out;
}

// moving average over a closed loop of 2D points
function smoothLoop(pts, r) {
  const n = pts.length, out = [];
  for (let i = 0; i < n; i++) { let x = 0, y = 0; for (let k = -r; k <= r; k++) { const p = pts[wrap(i + k, n)]; x += p[0]; y += p[1]; } out.push([x / (2 * r + 1), y / (2 * r + 1)]); }
  return out;
}

// No zigzags in the centre line. Snapping onto the map's road can leave a kink one way and straight back the other
// (a metre long, up to 45°) where another road joins it, usually the pit exit: the track's cross-sections there
// twisted into each other, a bump of up to a third of a metre. Such samples are pulled into line with their
// neighbours; real corners (turning the same way sample after sample) are left alone.
// Two parts of the lap side by side need room for both roads and a barrier each. Baku's run along the avenue: our lines
// for the two carriageways lay 9 m apart, so with 11 m of road on each they overlapped and each had the other's barrier
// standing in it. They're eased apart, half each. (Only where they run alongside: a crossover's legs meet at an angle.)
function spreadLegs(X, Z, N, half) {
  const need = 2 * half + 4.2;
  for (let pass = 0; pass < 6; pass++) {
    const mx = new Float32Array(N), mz = new Float32Array(N); let any = false;
    const cell = 30, grid = new Map(), key = (a, b) => a * 100003 + b;
    for (let i = 0; i < N; i++) { const k = key(Math.floor(X[i] / cell), Math.floor(Z[i] / cell)); if (!grid.has(k)) grid.set(k, []); grid.get(k).push(i); }
    for (let i = 0; i < N; i++) {
      const gx = Math.floor(X[i] / cell), gz = Math.floor(Z[i] / cell); let b = -1, bd = need * need;
      for (let a = -1; a <= 1; a++) for (let c = -1; c <= 1; c++) for (const j of grid.get(key(gx + a, gz + c)) ?? []) { const g = Math.abs(i - j); if (Math.min(g, N - g) < 150) continue; const d = (X[i] - X[j]) ** 2 + (Z[i] - Z[j]) ** 2; if (d < bd) { bd = d; b = j; } }
      if (b < 0) continue;
      const t = (q) => { const p = wrap(q - 2, N), n = wrap(q + 2, N), x = X[n] - X[p], z = Z[n] - Z[p], l = Math.hypot(x, z) || 1; return [x / l, z / l]; }, [ax, az] = t(i), [bx, bz] = t(b);
      if (Math.abs(ax * bx + az * bz) < 0.94) continue;
      const d = Math.sqrt(bd) || 0.1, by = (need - d) / 2; mx[i] = ((X[i] - X[b]) / d) * by; mz[i] = ((Z[i] - Z[b]) / d) * by; any = any || by > 0.05;
    }
    if (!any) return;
    // (in and out of it over about 60 m, so the road has no kink)
    for (const m of [mx, mz]) for (let q = 0; q < 3; q++) { const c = Float32Array.from(m); let a = 0; for (let d = -20; d <= 20; d++) a += c[wrap(d, N)]; for (let i = 0; i < N; i++) { m[i] = a / 41; a += c[wrap(i + 21, N)] - c[wrap(i - 20, N)]; } }
    for (let i = 0; i < N; i++) { X[i] += mx[i]; Z[i] += mz[i]; }
  }
}
function dejag(X, Z, N) {
  const turn = new Float32Array(N), w = (i) => wrap(i, N);
  for (let pass = 0; pass < 40; pass++) {
    for (let i = 0; i < N; i++) {
      const a = w(i - 1), b = w(i + 1), h1 = Math.atan2(X[i] - X[a], Z[i] - Z[a]), h2 = Math.atan2(X[b] - X[i], Z[b] - Z[i]);
      let t = h2 - h1; while (t > Math.PI) t -= 2 * Math.PI; while (t < -Math.PI) t += 2 * Math.PI; turn[i] = t;
    }
    const bad = new Uint8Array(N); let any = 0;
    for (let i = 0; i < N; i++) {
      const t = turn[i], tn = turn[w(i + 1)], tp = turn[w(i - 1)];
      if (Math.abs(t) > 0.05 && ((Math.sign(tn) !== Math.sign(t) && Math.abs(tn) > 0.025) || (Math.sign(tp) !== Math.sign(t) && Math.abs(tp) > 0.025))) { any++; for (let d = -3; d <= 3; d++) bad[w(i + d)] = 1; }
    }
    if (!any) break;
    const x0 = Float32Array.from(X), z0 = Float32Array.from(Z);
    for (let i = 0; i < N; i++) if (bad[i]) { let sx = 0, sz = 0; for (let d = -2; d <= 2; d++) { sx += x0[w(i + d)]; sz += z0[w(i + d)]; } X[i] = sx / 5; Z[i] = sz / 5; }
  }
}

// resample a closed polyline to `n` points evenly spaced by length
function resample(pts, n) {
  const m = pts.length, cum = [0];
  for (let i = 0; i < m; i++) { const a = pts[i], b = pts[(i + 1) % m]; cum.push(cum[i] + Math.hypot(b[0] - a[0], b[1] - a[1])); }
  const total = cum[m], out = [];
  let j = 0;
  for (let k = 0; k < n; k++) {
    const s = (k / n) * total;
    while (cum[j + 1] < s) j++;
    const a = pts[j], b = pts[(j + 1) % m], t = (s - cum[j]) / Math.max(1e-9, cum[j + 1] - cum[j]);
    out.push([a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t]);
  }
  return out;
}

// Pull the centre line onto the real road where the map has the circuit itself (OpenStreetMap's raceway, already
// lined up with this track by race-align): F1's map line is traced from car positions, so it rounds off corners,
// cuts chicanes and comes out a little short on the straights. Where the map's raceway runs alongside (within
// 12 m, the same way) the line moves onto it; the shift is smoothed along the lap and fades out where the map
// has nothing, so no kinks. Returns the new points (same count) and, for every old sample, where it is now (in
// samples) — the map's own per-sample data (tunnels, run-off…) was made for the old line.
function snapToRaceway(pts, race, cars = [], half = 6, pits = []) {
  const n = pts.length, C = 20, cells = new Map(), segs = [];
  for (const r of race) for (let i = 1; i < r.length; i++) {
    const [x0, z0] = r[i - 1], [x1, z1] = r[i], L = Math.hypot(x1 - x0, z1 - z0); if (L < 0.01) continue;
    const s = { x0, z0, dx: (x1 - x0) / L, dz: (z1 - z0) / L, L }, si = segs.push(s) - 1;
    for (let gx = Math.floor((Math.min(x0, x1) - 14) / C); gx <= Math.floor((Math.max(x0, x1) + 14) / C); gx++) for (let gz = Math.floor((Math.min(z0, z1) - 14) / C); gz <= Math.floor((Math.max(z0, z1) + 14) / C); gz++) { const k = gx * 100003 + gz; if (!cells.has(k)) cells.set(k, []); cells.get(k).push(si); }
  }
  if (!segs.length) return null;
  // the old line's direction and left normal
  const TXo = new Float32Array(n), TZo = new Float32Array(n);
  for (let i = 0; i < n; i++) { const a = pts[wrap(i - 2, n)], b = pts[wrap(i + 2, n)], tl = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1; TXo[i] = (b[0] - a[0]) / tl; TZo[i] = (b[1] - a[1]) / tl; }
  // how far to the side (+ = left) the real road's middle is, where the map has it
  const DL = new Float32Array(n), ok = new Float32Array(n);
  for (let i = 0; i < n; i++) {
    const [px, pz] = pts[i], tx = TXo[i], tz = TZo[i];
    let bd = 12 * 12, best = null;
    for (const si of cells.get(Math.floor(px / C) * 100003 + Math.floor(pz / C)) ?? []) {
      const sg = segs[si]; if (Math.abs(sg.dx * tx + sg.dz * tz) < 0.9) continue;
      const t = Math.max(0, Math.min(sg.L, (px - sg.x0) * sg.dx + (pz - sg.z0) * sg.dz)), qx = sg.x0 + sg.dx * t, qz = sg.z0 + sg.dz * t, d = (qx - px) ** 2 + (qz - pz) ** 2;
      if (d < bd) { bd = d; best = (qx - px) * tz + (qz - pz) * -tx; }
    }
    if (best != null) { DL[i] = best; ok[i] = 1; }
  }
  // (a lone match far from what its neighbours say is another road — a pit lane, an old layout — not this one)
  for (let i = 0; i < n; i++) if (ok[i]) { const near = []; for (let d = -25; d <= 25; d += 5) { const j = wrap(i + d, n); if (ok[j]) near.push(DL[j]); } near.sort((p, q) => p - q); if (Math.abs(DL[i] - near[near.length >> 1]) > 4) ok[i] = 0; }
  // F1's line is where the cars really drove: the road has to stay wide enough for that. So a match that would
  // leave their path off the road is some other road (the far carriageway, a service road…), and the shift is held
  // back wherever it would leave their path closer than 0.3 m to the edge.
  const lo = new Float32Array(n).fill(-1e9), hi = new Float32Array(n).fill(1e9);
  if (cars.length) {
    const G = new Map(), gk = (x, z) => Math.floor(x / 25) * 100003 + Math.floor(z / 25);
    for (let i = 0; i < n; i += 2) { const k = gk(pts[i][0], pts[i][1]); if (!G.has(k)) G.set(k, []); G.get(k).push(i); }
    const room = half - 0.3;
    const mark = (x, z) => {
      let bi = -1, bd = 400; for (let a = -1; a <= 1; a++) for (let b = -1; b <= 1; b++) for (const i of G.get(gk(x, z) + a * 100003 + b) ?? []) { const d = (pts[i][0] - x) ** 2 + (pts[i][1] - z) ** 2; if (d < bd) { bd = d; bi = i; } }
      if (bi < 0) return;
      const lat = (x - pts[bi][0]) * TZo[bi] + (z - pts[bi][1]) * -TXo[bi]; // (+ = left)
      for (let d = -2; d <= 2; d++) { const j = wrap(bi + d, n); lo[j] = Math.max(lo[j], lat - room); hi[j] = Math.min(hi[j], lat + room); }
    };
    // (the cars' positions come a few times a second, tens of metres apart at speed: filled in between)
    for (const lap of cars) for (let k = 1; k < lap.length; k++) { const [x0, z0] = lap[k - 1], [x1, z1] = lap[k], L = Math.hypot(x1 - x0, z1 - z0); if (L > 60) continue; const m = Math.max(1, Math.ceil(L)); for (let q = 0; q < m; q++) mark(x0 + ((x1 - x0) * q) / m, z0 + ((z1 - z0) * q) / m); }
    // and the track mustn't move over the pit lane (where it's a lane of its own, clear of the track)
    for (const lane of pits) for (const [x, z] of lane) {
      let bi = -1, bd = 900; for (let a = -1; a <= 1; a++) for (let b = -1; b <= 1; b++) for (const i of G.get(gk(x, z) + a * 100003 + b) ?? []) { const d = (pts[i][0] - x) ** 2 + (pts[i][1] - z) ** 2; if (d < bd) { bd = d; bi = i; } }
      if (bi < 0) continue;
      const lat = (x - pts[bi][0]) * TZo[bi] + (z - pts[bi][1]) * -TXo[bi]; if (Math.abs(lat) < half + 4) continue;
      for (let d = -6; d <= 6; d++) { const j = wrap(bi + d, n); if (lat > 0) hi[j] = Math.min(hi[j], lat - (half + 4.2)); else lo[j] = Math.max(lo[j], lat + half + 4.2); }
    }
    for (let i = 0; i < n; i++) if (ok[i] && lo[i] <= hi[i] && (DL[i] < lo[i] - 1.5 || DL[i] > hi[i] + 1.5)) ok[i] = 0;
  }
  let cover = 0; for (let i = 0; i < n; i++) cover += ok[i];
  if (cover < n * 0.06) return null;
  // a smooth shift, weighted by where there's a match, fading to nothing where there isn't (the map's line is
  // hand-drawn: right on average, a little wobbly metre to metre)
  const W = 54, sig = 18, wt = []; for (let d = -W; d <= W; d++) wt.push(Math.exp(-(d * d) / (2 * sig * sig)));
  const blur = (v, mask) => { const o = new Float32Array(n); for (let i = 0; i < n; i++) { let sx = 0, sw = 0, tw = 0; for (let d = -W; d <= W; d++) { const j = wrap(i + d, n), w = wt[d + W]; tw += w; if (!mask || mask[j]) { sx += w * v[j]; sw += w; } } const conf = mask ? Math.min(1, (sw / tw) * 1.6) : 1; o[i] = sw > 0 ? (sx / sw) * conf * conf * (3 - 2 * conf) : 0; } return o; };
  const sh = blur(DL, ok);
  for (let pass = 0; pass < 3; pass++) {
    for (let i = 0; i < n; i++) if (lo[i] <= hi[i]) sh[i] = Math.max(lo[i], Math.min(hi[i], sh[i]));
    if (pass < 2) { const c = Float32Array.from(sh); for (let i = 0; i < n; i++) { let a = 0; for (let d = -8; d <= 8; d++) a += c[wrap(i + d, n)]; sh[i] = a / 17; } }
  }
  const out = pts.map(([x, z], i) => [x + TZo[i] * sh[i], z - TXo[i] * sh[i]]);
  // evenly spaced again; where every old sample went
  const cum = new Float64Array(n + 1); for (let i = 0; i < n; i++) { const a = out[i], b = out[(i + 1) % n]; cum[i + 1] = cum[i] + Math.hypot(b[0] - a[0], b[1] - a[1]); }
  const step = cum[n] / n, o2n = new Float32Array(n); for (let i = 0; i < n; i++) o2n[i] = cum[i] / step;
  return { pts: resample(out, n), o2n, cover: cover / n };
}
// the map's per-sample data moved onto the snapped line
function remapMap(map, o2n, N) {
  const at = (i) => Math.min(N - 1, Math.round(o2n[Math.max(0, Math.min(N - 1, i))]));
  const m = { ...map };
  m.tunnels = (map.tunnels ?? []).map(([a, b]) => [at(a), at(b)]);
  m.bridges = (map.bridges ?? []).map(([a, b]) => [at(a), at(b)]);
  m.crossings = (map.crossings ?? []).map((c) => ({ ...c, i: at(c.i) }));
  if (map.runoff) m.runoff = map.runoff.map((rle) => rle.map(([a, len, ...rest]) => { const na = at(a), ne = a + len >= N ? N : at(a + len); return [na, Math.max(0, ne - na), ...rest]; }).filter((e) => e[1] > 0));
  return m;
}

// Build the track. `raw` is the outline file ({ points, corners }), `cfg` an entry of CIRCUITS, `real`
// the real data file (or null).
// `map`: the circuit's surroundings from OpenStreetMap, lined up with this track (public/data/race-world/,
// see scripts/race-align.mjs), or null. From it come the real gravel traps and run-off widths, tunnels
// and bridges; trackmesh.js builds the buildings, water and the rest.
export function buildTrack(raw, cfg, real = null, map = null) {
  const N = Math.round(cfg.lengthM); // one sample per metre
  // no official map line (a brand-new circuit)? Then the shape comes from where the cars went
  if (real && !(real.map?.x?.length > 50) && real.laps?.length) {
    const lap = real.laps.reduce((a, b) => (b.pts.length > a.pts.length ? b : a));
    const pts = lap.pts.filter((p) => p[3] >= (lap.startAt ?? 0) && p[3] <= (lap.startAt ?? 0) + lap.time);
    real = { ...real, map: { x: pts.map((p) => p[0]), y: pts.map((p) => p[1]), corners: [] }, fromLap: true };
  }
  const useReal = !!(real?.map?.x?.length > 50 && real.laps?.length);
  let pts, S, cx, cy, toPlane; // toPlane: source x, y → this track's ground plane (before scaling)
  if (useReal) {
    // F1 coordinates have y pointing "north"; the ground plane here has z pointing the other way
    toPlane = (x, y) => [x, -y];
    let P = real.map.x.map((x, i) => toPlane(x, real.map.y[i]));
    if (Math.hypot(P[0][0] - P[P.length - 1][0], P[0][1] - P[P.length - 1][1]) < 5) P.pop();
    // the lap starts at the timing line, and runs the way the cars go
    const lap = real.laps[0], at = (t) => { const L = lap.pts; let k = 0; while (k < L.length - 2 && L[k + 1][3] < t) k++; const a = L[k], b = L[k + 1], f = Math.max(0, Math.min(1, (t - a[3]) / Math.max(1e-3, b[3] - a[3]))); return toPlane(a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f); };
    const near = (q) => { let bi = 0, bd = Infinity; P.forEach((p, i) => { const d = (p[0] - q[0]) ** 2 + (p[1] - q[1]) ** 2; if (d < bd) { bd = d; bi = i; } }); return bi; };
    const s0 = at(lap.startAt ?? 0), n0 = near(s0), n1 = near(at((lap.startAt ?? 0) + 5));
    if (((n1 - n0 + P.length) % P.length) > P.length / 2) P.reverse();
    const m0 = near(s0); P = [...P.slice(m0), ...P.slice(0, m0)];
    const dense = catmull(smoothLoop(P, 1), 6);
    let per = 0; for (let i = 0; i < dense.length; i++) { const a = dense[i], b = dense[(i + 1) % dense.length]; per += Math.hypot(b[0] - a[0], b[1] - a[1]); }
    S = cfg.lengthM / per;
    pts = resample(dense, N);
    // start exactly at the line
    let bi = 0, bd = Infinity; pts.forEach((p, i) => { const d = (p[0] - s0[0]) ** 2 + (p[1] - s0[1]) ** 2; if (d < bd) { bd = d; bi = i; } }); pts = [...pts.slice(bi), ...pts.slice(0, bi)];
    cx = pts.reduce((a, p) => a + p[0], 0) / N; cy = pts.reduce((a, p) => a + p[1], 0) / N;
    pts = smoothLoop(pts.map(([x, y]) => [(x - cx) * S, (y - cy) * S]), 2);
  } else {
    const pts0 = smoothLoop(raw.points.map((p) => [p[0], p[1]]), 1);
    const dense = catmull(pts0, 12);
    let per = 0; for (let i = 0; i < dense.length; i++) { const a = dense[i], b = dense[(i + 1) % dense.length]; per += Math.hypot(b[0] - a[0], b[1] - a[1]); }
    S = cfg.lengthM / per;
    pts = resample(dense, N);
    cx = pts.reduce((a, p) => a + p[0], 0) / N; cy = pts.reduce((a, p) => a + p[1], 0) / N;
    pts = smoothLoop(smoothLoop(pts.map(([x, y]) => [(x - cx) * S, (y - cy) * S]), 4), 4); // remove the pixel steps of the outline
  }
  // onto the real road, where the map has it (not when lining the map up in the first place: race-align passes no map)
  if (map?.good && map.race?.length && !cfg.noSnap) {
    const cars = useReal ? (real.laps ?? []).map((lap) => lap.pts.map((p) => { const [a, b] = toPlane(p[0], p[1]); return [(a - cx) * S, (b - cy) * S]; })) : [];
    const pits = useReal ? (real.pits ?? []).map((ps) => ps.pts.map((p) => { const [a, b] = toPlane(p[0], p[1]); return [(a - cx) * S, (b - cy) * S]; })) : [];
    const sn = snapToRaceway(pts, map.race, cars, cfg.half ?? 7.5, pits); if (sn) { pts = sn.pts; map = remapMap(map, sn.o2n, N); }
  }
  const X = new Float32Array(N), Z = new Float32Array(N), Y = new Float32Array(N), tr0 = {};
  for (let i = 0; i < N; i++) { X[i] = pts[i][0]; Z[i] = pts[i][1]; }
  dejag(X, Z, N);
  spreadLegs(X, Z, N, cfg.half ?? 7.5);
  // (a stretch put right by hand where the source is too soft: Monaco's Nouvelle Chicane, which turns nearly square across the road)
  if (map?.hand?.flats) map = { ...map, buildings: map.buildings.filter((_, i) => !map.hand.flats.some((f) => f.i === i)) }; // (drawn on their own: trackmesh.js)
  if (map?.hand?.line) { const [i0, L] = map.hand.line; L.forEach(([x, z], k) => { const i = wrap(i0 + k, N); X[i] = x; Z[i] = z; }); }
  const world = useReal ? (x, y) => { const [a, b] = toPlane(x, y); return [(a - cx) * S, (b - cy) * S]; } : null;

  // spatial grid for fast "where am I" lookups (rebuilt by geometry() if the line moves)
  const CELL = 25, grid = new Map(), key = (gx, gz) => gx * 100003 + gz;
  const nearestGlobal = (x, z, r = 2) => { const gx = Math.floor(x / CELL), gz = Math.floor(z / CELL); let best = -1, bd = Infinity; for (let a = -r; a <= r; a++) for (let b = -r; b <= r; b++) for (const i of grid.get(key(gx + a, gz + b)) ?? []) { const d = (X[i] - x) ** 2 + (Z[i] - z) ** 2; if (d < bd) { bd = d; best = i; } } return { i: best, d2: bd }; };
  const TX = new Float32Array(N), TZ = new Float32Array(N), LX = new Float32Array(N), LZ = new Float32Array(N), K = new Float32Array(N), slope = new Float32Array(N), kerb = new Uint8Array(N), dist = new Float32Array(N);
  let len = 0;
  // direction (unit, in the ground plane), left normal, distance, curvature (1/m, + = turning right), kerbs
  function geometry() {
    grid.clear(); for (let i = 0; i < N; i += 2) { const k = key(Math.floor(X[i] / CELL), Math.floor(Z[i] / CELL)); if (!grid.has(k)) grid.set(k, []); grid.get(k).push(i); }
    for (let i = 0; i < N; i++) {
      const a = wrap(i - 1, N), b = wrap(i + 1, N), dx = X[b] - X[a], dz = Z[b] - Z[a], l = Math.hypot(dx, dz) || 1;
      TX[i] = dx / l; TZ[i] = dz / l; LX[i] = TZ[i]; LZ[i] = -TX[i];
      slope[i] = (Y[b] - Y[a]) / l;
    }
    for (let i = 0; i < N; i++) {
      const w = 8, a = wrap(i - w, N), b = wrap(i + w, N);
      K[i] = Math.atan2(TX[a] * TZ[b] - TZ[a] * TX[b], TX[a] * TX[b] + TZ[a] * TZ[b]) / (2 * w);
    }
    // kerbs through the corners, both sides (bit 1 = left, bit 2 = right)
    kerb.fill(0);
    for (let k = 0; k < N;) {
      if (Math.abs(K[k]) > 0.006) { let e = k; while (e < k + N && Math.abs(K[wrap(e, N)]) > 0.004) e++; if (e - k > 12) for (let j = k - 20; j <= e + 20; j++) kerb[wrap(j, N)] = 3; k = e + 1; } else k++;
    }
    dist[0] = 0; for (let i = 1; i < N; i++) dist[i] = dist[i - 1] + Math.hypot(X[i] - X[i - 1], Z[i] - Z[i - 1]);
    len = dist[N - 1] + Math.hypot(X[0] - X[N - 1], Z[0] - Z[N - 1]);
  }
  geometry();

  // corners
  let corners;
  if (useReal && real.map.corners?.length) corners = real.map.corners.map((c) => { const [x, z] = world(c.x, c.y), n = nearestGlobal(x, z, 3); return { n: c.n, l: c.l, i: n.i, name: cfg.names?.[c.n] ?? `Turn ${c.n}${c.l || ""}` }; }).filter((c) => c.i >= 0);
  else if (!useReal) {
    const xs = raw.points.map((p) => p[0]), ys = raw.points.map((p) => p[1]);
    const minX = Math.min(...xs), minY = Math.min(...ys), size = Math.max(Math.max(...xs) - minX, Math.max(...ys) - minY);
    corners = (raw.corners ?? []).map((c) => {
      const ux = ((minX + (c.p[0] / 1000) * size) - cx) * S, uz = ((minY + (c.p[1] / 1000) * size) - cy) * S;
      let best = 0, bd = Infinity; for (let i = 0; i < N; i++) { const d = (X[i] - ux) ** 2 + (Z[i] - uz) ** 2; if (d < bd) { bd = d; best = i; } }
      return { n: c.n, i: best, name: cfg.names?.[c.n] ?? `Turn ${c.n}` };
    });
  } else corners = [];
  const cIdx = Object.fromEntries(corners.map((c) => [c.n, c.i]));

  // height. Real: where the cars went on their fastest laps (averaged over the laps, smoothed).
  // Otherwise: smooth steps between known corner heights.
  if (useReal) {
    const sum = new Float64Array(N), cnt = new Uint16Array(N);
    // (each lap is followed along the track, not matched to whatever part of the track is nearest: where the
    // track crosses over itself, like Suzuka's bridge, the two levels mustn't get mixed up)
    for (const lap of real.laps) {
      let prev = -1;
      for (const [x, y, z] of lap.pts) {
        const [wx, wz] = world(x, y); let bi = -1, bd = Infinity;
        if (prev < 0) { const n = nearestGlobal(wx, wz, 2); bi = n.i; bd = n.d2; }
        else for (let d = -15; d <= 90; d++) { const j = wrap(prev + d, N), q = (X[j] - wx) ** 2 + (Z[j] - wz) ** 2; if (q < bd) { bd = q; bi = j; } }
        if (bi < 0 || bd > 400) { prev = -1; continue; }
        prev = bi; for (let d = -3; d <= 3; d++) { const j = wrap(bi + d, N); sum[j] += z * S; cnt[j]++; }
      }
    }
    const have = []; for (let i = 0; i < N; i++) if (cnt[i]) { Y[i] = sum[i] / cnt[i]; have.push(i); }
    if (have.length) for (let h = 0; h < have.length; h++) { const a = have[h], b = have[(h + 1) % have.length], gap = wrap(b - a, N); for (let d = 1; d < gap; d++) Y[wrap(a + d, N)] = Y[a] + (Y[b] - Y[a]) * (d / gap); }
    for (let pass = 0; pass < 3; pass++) { const c = Float32Array.from(Y); for (let i = 0; i < N; i++) { let a = 0; for (let k = -25; k <= 25; k++) a += c[wrap(i + k, N)]; Y[i] = a / 51; } }
    // Climbs the cars' position data rounds off (cfg.steepen: [from corner, to corner, steepest slope]): the slope is
    // made steeper in the first half of the stretch and gentler in the second, so the heights at both ends stay as
    // they are. Spa: Raidillon is about 17–18 % at its steepest; the data gives 14 %.
    for (const [c0, c1, peak] of cfg.steepen ?? []) {
      if (cIdx[c0] == null || cIdx[c1] == null) continue;
      const a = cIdx[c0] - 40, L = cIdx[c1] + 80 - a; if (a < 0 || L < 100 || a + L + 20 >= N) continue;
      const base = Float32Array.from(Y), steepest = (k) => { let g = 0; for (let i = a; i < a + L; i++) { const u0 = (i - a) / L, u1 = Math.min(1, (i + 20 - a) / L), d = k * L / (2 * Math.PI) * (Math.cos(2 * Math.PI * u0) - Math.cos(2 * Math.PI * u1)); g = Math.max(g, (base[i + 20] - base[i] + d) / 20); } return g; };
      if (steepest(0) >= peak) continue;
      let lo = 0, hi = 0.2; for (let it = 0; it < 30; it++) { const k = (lo + hi) / 2; if (steepest(k) < peak) lo = k; else hi = k; }
      for (let i = a; i <= a + L; i++) Y[i] = base[i] + lo * L / (2 * Math.PI) * (1 - Math.cos(2 * Math.PI * (i - a) / L));
    }
    const y0 = Y[0]; for (let i = 0; i < N; i++) Y[i] -= y0;
  } else if (cfg.elev) {
    const knots = cfg.elev.map(([n, h]) => [n === 0 ? 0 : cIdx[n], h]).filter(([i]) => i != null).sort((a, b) => a[0] - b[0]);
    knots.push([N, knots[0][1]]);
    for (let i = 0; i < N; i++) { let k = 0; while (k < knots.length - 2 && knots[k + 1][0] <= i) k++; const [i0, h0] = knots[k], [i1, h1] = knots[k + 1], t = (i - i0) / Math.max(1, i1 - i0), s = t * t * (3 - 2 * t); Y[i] = h0 + (h1 - h0) * s; }
    for (let pass = 0; pass < 3; pass++) { const c = Float32Array.from(Y); for (let i = 0; i < N; i++) { let a = 0; for (let k = -40; k <= 40; k++) a += c[wrap(i + k, N)]; Y[i] = a / 81; } }
  }
  // where the track crosses over itself (Suzuka), make sure there's room for a bridge: the smoothing of the
  // heights rounds off the real climb, so the two levels can end up too close. Push them apart gently.
  {
    const CLEAR = 7.2, done = new Set();
    for (let i = 0; i < N; i += 2) {
      const n = nearestGlobal(X[i], Z[i], 1); if (n.i < 0) continue;
      for (let j = 0; j < N; j += 2) {
        const g = Math.min(Math.abs(i - j), N - Math.abs(i - j)); if (g < 200 || (X[i] - X[j]) ** 2 + (Z[i] - Z[j]) ** 2 > 9) continue;
        const key = Math.min(i, j) + "," + Math.max(i, j); if (done.has(key) || [...done].some((k) => { const [a, b] = k.split(",").map(Number); return Math.abs(a - Math.min(i, j)) < 60 && Math.abs(b - Math.max(i, j)) < 60; })) continue;
        done.add(key);
        const [up, lo] = Y[i] >= Y[j] ? [i, j] : [j, i], gap = Y[up] - Y[lo];
        if (gap >= CLEAR) continue;
        const need = CLEAR - gap; (tr0.crossings ??= []).push({ up, lo });
        for (let d = -260; d <= 260; d++) { const w = Math.exp(-((d / 110) ** 2)); Y[wrap(up + d, N)] += need * 0.55 * w; Y[wrap(lo + d, N)] -= need * 0.45 * w; }
      }
    }
  }
  geometry(); // slopes need the heights

  // banked corners: the cross-slope (radians, + = the left side higher) — see computeBank
  // across the track the banking is a straight slope; past the edge it carries on into the run-off and
  // flattens out over about 10 m (no crease, no step)
  const bank = new Float32Array(N), BE = (cfg.half ?? 7.5) + 1, BR = 10;
  const bankF = (o) => { const a = Math.abs(o); return a <= BE ? o : Math.sign(o) * (BE + BR * (1 - Math.exp(-(a - BE) / BR))); };
  const bankDF = (o) => { const a = Math.abs(o); return a <= BE ? 1 : Math.exp(-(a - BE) / BR); };
  const bankH = (i, o) => (bank[i] ? Math.tan(bank[i]) * bankF(o) : 0); // height at offset o (+ = left)
  // local search from a known index (fast, for cars that move a few metres per frame)
  // (it walks along the track from the last known spot while that gets closer, instead of taking the
  // closest point anywhere nearby: in a hairpin the other side of the corner can be just as close, and
  // jumping between the two made the car's height flicker — it looked like porpoising)
  const nearestFrom = (x, z, i0, span = 40) => {
    const d2 = (i) => (X[i] - x) ** 2 + (Z[i] - z) ** 2;
    let best = wrap(i0, N), bd = d2(best);
    for (let it = 0; it < span * 2; it++) { let moved = false; for (const st of [1, -1, 2, -2, 4, -4]) { const j = wrap(best + st, N), q = d2(j); if (q < bd) { bd = q; best = j; moved = true; break; } } if (!moved) break; }
    return best;
  };
  // signed sideways offset from the centre line (+ = left) and height at a point near sample i
  // (blended with the next sample by where the point really is between the two — measured from both — so
  // height, offset and banking change smoothly from one sample to the next, even round a tight corner)
  const frame = (x, z, i) => {
    const dx = x - X[i], dz = z - Z[i], along = dx * TX[i] + dz * TZ[i];
    const k = along >= 0 ? wrap(i + 1, N) : wrap(i - 1, N), ak = (x - X[k]) * TX[k] + (z - Z[k]) * TZ[k], den = along - ak;
    const t = den > 1e-6 || den < -1e-6 ? Math.max(0, Math.min(1, along / den)) : 0;
    const lat = (dx * LX[i] + dz * LZ[i]) * (1 - t) + ((x - X[k]) * LX[k] + (z - Z[k]) * LZ[k]) * t;
    const b = bank[i] * (1 - t) + bank[k] * t, y = Y[i] + (Y[k] - Y[i]) * t + (b ? Math.tan(b) * bankF(lat) : 0);
    return { lat, along, y, s: dist[i] + along };
  };

  const tr = { cfg, N, len, X, Y, Z, TX, TZ, LX, LZ, K, slope, dist, kerb, corners, cIdx, half: cfg.half ?? 7.5, run: cfg.run ?? 13, street: !!cfg.street, nearestGlobal, nearestFrom, frame, wrap: (i) => wrap(i, N), real: useReal, world, S, bank, bankH, bankSlope: (i, o) => (bank[i] ? Math.atan(Math.tan(bank[i]) * bankDF(o)) : 0), yAt: (i, o) => Y[i] + bankH(i, o), crossings: tr0.crossings ?? [], map: map?.good ? map : null };
  // tunnels (from the map): per metre, 1 inside, easing to 0 over 20 m outside the portals (for the light)
  tr.tunnel = new Float32Array(N);
  for (const [a, b] of tr.map?.tunnels ?? []) for (let d = a - 20; d <= b + 20; d++) { const f = d < a ? 1 - (a - d) / 20 : d > b ? 1 - (d - b) / 20 : 1; const j = wrap(d, N); tr.tunnel[j] = Math.max(tr.tunnel[j], f); }
  // thinner air at altitude (Mexico City): less downforce and drag
  tr.rho = cfg.altitude ? Math.exp(-cfg.altitude / 8400) : 1;
  let pitCfg = useReal && real.pits?.length ? derivePit(tr, real) : null;
  if (pitCfg) {
    // The real "centre line" is where the cars drove, which on the pit straight can hug the pit wall.
    // Slide the track over (smoothly) where it would overlap the pit wall; the pit lane stays put.
    const sd = pitCfg.side === "left" ? 1 : -1, HW = 3.2, WALL = 0.45, need = new Float32Array(N);
    const offAt = knotFn(pitCfg.knots);
    for (let j = Math.ceil(pitCfg.lane[0]); j <= pitCfg.lane[1]; j++) need[wrap(j, N)] = Math.max(0, tr.half + 1.4 + HW + WALL - offAt(j));
    const shift = new Float32Array(N); for (let i = 0; i < N; i++) { let m = 0; for (let d = -90; d <= 90; d += 3) m = Math.max(m, need[wrap(i + d, N)] * (1 - Math.abs(d) / 110)); shift[i] = m; }
    for (let pass = 0; pass < 3; pass++) { const c = Float32Array.from(shift); for (let i = 0; i < N; i++) { let a = 0; for (let d = -20; d <= 20; d++) a += c[wrap(i + d, N)]; shift[i] = a / 41; } }
    if (shift.some((v) => v > 0.05)) {
      for (let i = 0; i < N; i++) { X[i] -= sd * shift[i] * LX[i]; Z[i] -= sd * shift[i] * LZ[i]; }
      pitCfg.knots = pitCfg.knots.map(([j, o]) => [j, o + shift[wrap(Math.round(j), N)]]);
      pitCfg.box.o += shift[wrap(Math.round(pitCfg.box.j), N)]; pitCfg.garageFront += Math.max(...pitCfg.knots.map(([j]) => shift[wrap(Math.round(j), N)]));
      geometry(); tr.len = len;
    }
  }
  tr.len = len;
  computeBank(tr);
  computeWalls(tr);
  pitCfg ??= cfg.pit;
  if (pitCfg) { if (cfg.garages) pitCfg = { ...pitCfg, garageSide: cfg.garages }; tr.pitCfg = pitCfg; buildPitRoad(tr, pitCfg); }
  return tr;
}
// nearest track sample to (x, z), searching only a little back and further forward from i0: a pit lane
// runs the same way as the track, so this never jumps to the other leg of a hairpin or chicane
function nearestAhead(tr, x, z, i0, back, ahead) { let best = i0, bd = Infinity; for (let d = -back; d <= ahead; d++) { const i = tr.wrap(i0 + d), q = (tr.X[i] - x) ** 2 + (tr.Z[i] - z) ** 2; if (q < bd) { bd = q; best = i; } } return best; }
const knotFn = (K) => (j) => { if (j <= K[0][0]) return K[0][1]; if (j >= K[K.length - 1][0]) return K[K.length - 1][1]; let n = 0; while (n < K.length - 2 && j > K[n + 1][0]) n++; const [j0, o0] = K[n], [j1, o1] = K[n + 1]; return o0 + (o1 - o0) * ((j - j0) / Math.max(1e-6, j1 - j0)); };

// The pit lane from real pit stops: which side it's on, where it leaves and rejoins the track, how far
// from the track it runs, where the speed limit starts and ends (where the cars slow down to the limit
// and speed up again) and where the garages are (around where the cars stopped).
function derivePit(tr, real) {
  const { N, X, Z, LX, LZ, half } = tr, stops = [], why = [];
  for (const ps of real.pits) {
    const P = [];
    // which bit of track each sample is beside: searched along from the previous one (like the car does),
    // so in a chicane it doesn't jump to the other half of the corner
    let prevJ = -1;
    for (const [x, y, , t] of ps.pts) {
      const [wx, wz] = tr.world(x, y); let j;
      if (prevJ < 0) { const n = tr.nearestGlobal(wx, wz, 5); if (n.i < 0 || n.d2 > 150 * 150) continue; j = n.i; } else j = nearestAhead(tr, wx, wz, prevJ, 1, 160);
      const d2 = (wx - X[j]) ** 2 + (wz - Z[j]) ** 2; if (d2 > 150 * 150) { prevJ = -1; continue; }
      prevJ = j; P.push({ x: wx, z: wz, t, j, lat: (wx - X[j]) * LX[j] + (wz - Z[j]) * LZ[j] });
    }
    if (P.length < 40) { why.push("few points"); continue; }
    P[0].J = P[0].j;
    for (let k = 1; k < P.length; k++) { let d = P[k].j - P[k - 1].j; if (d > N / 2) d -= N; if (d < -N / 2) d += N; P[k].J = P[k - 1].J + d; }
    // speed over a couple of seconds (single samples are too jittery)
    for (let k = 0; k < P.length; k++) { const a = P[Math.max(0, k - 4)], b = P[Math.min(P.length - 1, k + 4)]; P[k].v = Math.hypot(b.x - a.x, b.z - a.z) / Math.max(0.2, b.t - a.t); }
    // the stop itself: the slowest moment while the car was in the pit lane
    for (let k = 0; k < P.length; k++) { const a = P[Math.max(0, k - 1)], b = P[Math.min(P.length - 1, k + 1)]; P[k].v1 = Math.hypot(b.x - a.x, b.z - a.z) / Math.max(0.1, b.t - a.t); }
    let sk = -1; for (let k = 2; k < P.length - 2; k++) if (Math.abs(P[k].lat) > 4 && (sk < 0 || P[k].v1 < P[sk].v1)) sk = k;
    if (sk < 0 || P[sk].v1 > 4) { why.push(`no stop (${sk < 0 ? "no samples" : P[sk].v1.toFixed(1) + " m/s"})`); continue; }
    const side = Math.sign(P[sk].lat) || 1; for (const p of P) p.o = side * p.lat;
    if (P[sk].o < 4) { why.push("box on track?"); continue; }
    const edge = Math.min(half - 1.5, P[sk].o * 0.5);
    let a = sk; while (a > 0 && P[a - 1].o > edge) a--;
    let b = sk; while (b < P.length - 1 && P[b + 1].o > edge) b++;
    if (a === 0 || b === P.length - 1) { why.push("ends not seen"); continue; }
    // speed-limit zone: slowed to the limit (≤ 85 km/h) before the box, sped up after it
    const fast = (k) => P[k].v > 25.5 && (P[k + 1]?.v ?? 99) > 25.5 && (P[k - 1]?.v ?? 99) > 25.5; // over ~92 km/h for a while
    let la = sk; while (la > a && !fast(la - 1)) la--;
    let lb = sk; while (lb < b && !fast(lb + 1)) lb++;
    const base = P[sk].J;
    // the road itself: where the car went, from a little before it left the track to a little after it
    // rejoined, without the swerve into and out of its box
    const a2 = a, b2 = b, path = [];
    for (let k = a2; k <= b2; k++) if (k === a2 || k === b2 || (Math.hypot(P[k].x - P[sk].x, P[k].z - P[sk].z) > 22 && P[k].v1 > 12)) path.push([P[k].x, P[k].z]);
    let gaps = 0; for (let k = a2 + 1; k <= b2; k++) gaps = Math.max(gaps, Math.hypot(P[k].x - P[k - 1].x, P[k].z - P[k - 1].z));
    stops.push({ side, P: P.slice(a, b + 1).map((p) => ({ J: p.J - base, o: p.o })), entry: P[a].J - base, exit: P[b].J - base, limit: [P[la].J - base, P[lb].J - base], box: { o: P[sk].o, x: P[sk].x, z: P[sk].z }, at: P[sk].j, path: path.filter(Boolean), gaps, n: b2 - a2 });
  }
  if (!stops.length) { tr.pitWhy = why; return null; }
  // the stops agree on the side; take middle values
  const side = Math.sign(stops.reduce((a, s) => a + s.side, 0)) || 1, good = stops.filter((s) => s.side === side);
  const med = (xs) => xs.slice().sort((p, q) => p - q)[Math.floor(xs.length / 2)];
  const ref = good[0], shift = (s) => { let d = s.at - ref.at; if (d > N / 2) d -= N; if (d < -N / 2) d += N; return d; }; // relative to the first stop's box
  const bins = new Map();
  for (const s of good) { const sh = shift(s); for (const p of s.P) { const bin = Math.round((p.J + sh) / 4) * 4; if (!bins.has(bin)) bins.set(bin, []); bins.get(bin).push(p.o); } }
  let K = [...bins.entries()].sort((p, q) => p[0] - q[0]).map(([J, os]) => [J, med(os)]);
  // smooth it, and don't let it swing sideways faster than a road would (no kinks a car can't follow)
  for (let pass = 0; pass < 3; pass++) K = K.map(([J], i) => { let a = 0, n = 0; for (let d = -3; d <= 3; d++) { const k = K[i + d]; if (k) { a += k[1]; n++; } } return [J, a / n]; });
  for (let pass = 0; pass < 4; pass++) for (let i = 1; i < K.length; i++) { const dj = K[i][0] - K[i - 1][0], lim = 0.3 * dj; if (K[i][1] - K[i - 1][1] > lim) K[i][1] = K[i - 1][1] + lim; if (K[i - 1][1] - K[i][1] > lim) K[i - 1][1] = K[i][1] + lim; }
  const entry = med(good.map((s) => s.entry + shift(s))), exit = med(good.map((s) => s.exit + shift(s)));
  const limit = [med(good.map((s) => s.limit[0] + shift(s))), med(good.map((s) => s.limit[1] + shift(s)))];
  const boxes = good.map((s) => shift(s)), boxO = med(good.map((s) => s.box.o));
  // in metres from the start line, the way the lap runs (the box between −N/2 and N/2)
  let base = ref.at; if (base > N / 2) base -= N;
  const abs = (J) => J + base;
  K = K.filter(([J]) => J >= entry && J <= exit).map(([J, o]) => [abs(J), o]);
  K.unshift([abs(entry) - 30, half - 2.5]); K.push([abs(exit) + 30, half - 2.5]);
  const lane = K.filter(([, o]) => o > half + 3.6), fast = med(lane.map(([, o]) => o)) ?? half + 6.7;
  // garages: centred on where the cars stopped, along the speed-limited part
  const lim = [abs(limit[0]), abs(limit[1])], mid = abs(med(boxes)), half2 = Math.max(110, Math.min(170, (lim[1] - lim[0]) / 2 - 15));
  let gar = [Math.max(abs(entry) + 70, mid - half2), Math.min(abs(exit) - 70, mid + half2)];
  if (gar[1] < gar[0] + 120) gar = [mid - 90, mid + 90];
  // the road follows the stop with the most even position data
  const best = good.slice().sort((p, q) => p.gaps - q.gaps)[0];
  return {
    side: side > 0 ? "left" : "right", entry: abs(entry) - 30, exit: [abs(exit), abs(exit) + 30], lane: [lane[0]?.[0] ?? abs(entry), lane[lane.length - 1]?.[0] ?? abs(exit)],
    limit: lim, garages: gar, knots: K, box: { j: base, o: boxO, x: best.box.x, z: best.box.z }, garageFront: Math.max(boxO + 3.4, fast + 3.2 + 4), fromData: true,
    path: best.path, boxFromLane: Math.max(4.5, boxO - fast), boxO, fast,
  };
}

// Banked corners (cfg.bank): the track tilts across, the outside of the corner higher. Each one reaches
// along the corner as far as it keeps turning, easing in and out over the last 40 m.
function computeBank(tr) {
  const { N, K, bank } = tr; bank.fill(0);
  const Kav = (i, r) => { let a = 0; for (let d = -r; d <= r; d++) a += K[tr.wrap(i + d)]; return a / (2 * r + 1); };
  for (const b of tr.cfg.bank ?? []) {
    let apex = b.c != null ? tr.cIdx[b.c] : b.at; if (apex == null) continue;
    // the middle of the corner can be a little off the corner's marker: take the tightest point nearby
    let best = apex; for (let d = -80; d <= 80; d += 2) if (Math.abs(Kav(apex + d, 10)) > Math.abs(Kav(best, 10))) best = tr.wrap(apex + d);
    apex = best; const sg = Math.sign(Kav(apex, 10)) || 1, rad = (b.deg * Math.PI) / 180, kPeak = Math.abs(Kav(apex, 10)); // K > 0 turns right: the left (outside) goes up
    let a = 0; while (a < 600 && sg * Kav(apex - a, 12) > kPeak * 0.12) a++;
    let e = 0; while (e < 600 && sg * Kav(apex + e, 12) > kPeak * 0.12) e++;
    // the banking follows how hard the corner turns (full where it's tight, building up as it tightens), then
    // gets smoothed over ±45 m so it rolls in and out over 100 m or more
    const prof = new Float32Array(a + e + 241);
    for (let d = -a; d <= e; d++) { const t = Math.max(0, Math.min(1, (sg * Kav(apex + d, 15) / kPeak - 0.1) / 0.55)); prof[d + a + 120] = rad * t * t * (3 - 2 * t); } // (flat beyond the corner)
    for (let pass = 0; pass < 3; pass++) { const c = Float32Array.from(prof); for (let n = 0; n < prof.length; n++) { let s = 0, m = 0; for (let q = -45; q <= 45; q += 3) { const v = c[n + q]; if (v !== undefined) { s += v; m++; } } prof[n] = s / m; } }
    const pk = Math.max(...prof) || 1; for (let n = 0; n < prof.length; n++) prof[n] *= rad / pk; // (the steepest part is the real figure)
    for (let d = -a - 120; d <= e + 120; d++) { const j = tr.wrap(apex + d), v = sg * prof[d + a + 120]; if (Math.abs(v) > Math.abs(bank[j])) bank[j] = v; }
  }
}

// What's beside the track on each side, per metre: the barrier's distance from the centre line, what kind
// it is (0 = armco, 1 = Tecpro blocks (soft), 2 = pit wall, 3 = concrete street wall), and the run-off
// before it: a tarmac apron (m beyond the white line) then the main surface (0 = grass, 1 = tarmac,
// 2 = gravel, 3 = street). On a permanent circuit the run-off gets wider on the outside of the fast
// corners (where a car would really go off). Where two parts of the track run close together the
// barrier sits half-way between them, and on the inside of tight corners it stays close enough that it
// can't fold over onto the track.
export const SURF = ["grass", "tarmac", "gravel", "street"];
const ENV_ROUGH = { a0: 17.5, a1: 0.00606, vmax: 95, brake: (v) => 16.5 + 0.0078 * v * v, accel: (v) => Math.max(0.5, Math.min(10.5 + 0.002 * v * v, 690 / Math.max(v, 1)) - 0.0008 * v * v - 0.12) };
const pointIn = (x, z, P) => { let c = false; for (let i = 0, j = P.length - 1; i < P.length; j = i++) { const [xi, zi] = P[i], [xj, zj] = P[j]; if (zi > z !== zj > z && x < ((xj - xi) * (z - zi)) / (zj - zi) + xi) c = !c; } return c; };
function computeWalls(tr) {
  const { N, X, Z, LX, LZ, kerb, K } = tr, half = tr.half, cfg = tr.cfg, style = cfg.runoff ?? "mixed", street = tr.street;
  const wrapI = tr.wrap, vp = speedProfile(tr, ENV_ROUGH, 0.95);
  // for every metre: is it at a corner, which side is the outside, and how fast the cars come through
  const outside = new Int8Array(N), corner = new Uint8Array(N), vz = new Float32Array(N), kmax = new Float32Array(N);
  for (let i = 0; i < N; i++) {
    let sumK = 0, near = false; for (let k = -60; k <= 60; k += 6) { const j = wrapI(i + k); if (kerb[j]) near = true; sumK += K[j]; }
    corner[i] = near ? 1 : 0; outside[i] = sumK > 0.01 ? 0 : sumK < -0.01 ? 1 : -1; // K > 0 turns right: the outside is the left (0)
    let v = 0; for (let k = -90; k <= 20; k += 5) v = Math.max(v, vp[wrapI(i + k)]); vz[i] = v * 3.6;
    let km = 0; for (let k = -14; k <= 14; k += 2) km = Math.max(km, Math.abs(K[wrapI(i + k)])); kmax[i] = km;
  }
  const want = [new Float32Array(N), new Float32Array(N)], apron = [new Float32Array(N), new Float32Array(N)], surf = [new Uint8Array(N), new Uint8Array(N)];
  for (let i = 0; i < N; i++) for (const k of [0, 1]) {
    const out = corner[i] && outside[i] === k, inn = corner[i] && outside[i] === 1 - k, fast = vz[i] > 170;
    let extra = 0, ap = 1, su = 0;
    if (street) {
      su = 3; ap = 0;
      if (style === "gravel" && out && fast) { su = 2; ap = 1.5; extra = Math.min(10, (vz[i] - 150) * 0.08); }
    } else {
      if (out) extra = Math.max(0, Math.min(28, (vz[i] - 120) * 0.17));
      if (style === "tarmac") { su = out || inn ? 1 : 0; ap = out ? 3 : inn ? 2 : 3; }
      else if (style === "gravel") { su = out ? 2 : 0; ap = out ? 2.5 : inn ? 1.5 : 1; }
      else { su = out && fast ? 2 : out ? 1 : 0; ap = out ? 3 : inn ? 1.5 : 1; }
    }
    want[k][i] = half + tr.run + extra + 0.6; apron[k][i] = ap; surf[k][i] = su;
  }
  // the real run-off where the map has it: gravel traps where they really are (and as wide as they are),
  // tarmac or grass elsewhere
  const ro = tr.map?.runoff;
  if (ro) for (const k of [0, 1]) for (const [a, n, code, ap, fr] of ro[k]) for (let i = a; i < a + n && i < N; i++) {
    if (code === 255) continue;
    if (street && code === 0) continue; // (a street circuit's walls stay where they are)
    surf[k][i] = code === 2 ? 2 : code === 1 ? 1 : street ? 3 : 0; apron[k][i] = code === 2 ? ap : surf[k][i] === 0 ? 1 : 2;
    if (code === 2 || code === 1) want[k][i] = Math.max(want[k][i], Math.min(half + tr.run + 40, fr + 1.5));
  }
  // The real barriers, where they've been measured (scripts/race-walls: 24 of the 25 circuits): how far each stands from the
  // middle of the road, metre by metre, and whether grass, tarmac or gravel lies in between. The openings at chicanes and the
  // escape roads are in there, so nothing further down guesses them. (Never closer than our own kerbs and cars need.)
  const R8 = tr.map?.real?.n === N ? tr.map.real : null;
  if (R8?.kL) { kerb.fill(0); for (const k of [0, 1]) for (const [a, n] of R8["k" + "LR"[k]]) for (let i = a; i < a + n && i < N; i++) kerb[i] |= k === 0 ? 1 : 2; } // (and the kerbs only where the real ones are)
  if (R8) for (const k of [0, 1]) {
    const Q = R8["LR"[k]]; for (let q = 0; q < Q.length; q++) { const [a, wa] = Q[q], [b, wb] = Q[q + 1] ?? [N, Q[0][1]]; for (let i = a; i < b && i < N; i++) want[k][i] = wa + ((wb - wa) * (i - a)) / Math.max(1, b - a); }
    for (let i = 0; i < N; i++) { let kb = false; for (let d = -6; d <= 6 && !kb; d++) kb = !!(kerb[wrapI(i + d)] & (k === 0 ? 1 : 2)); want[k][i] = Math.max(want[k][i], half + (street ? (kb ? 1.35 : 0.9) : kb ? 2.2 : 1.5)); }
    // (gravel that's on the map stays where the measurements say nothing but grass)
    for (const [a, n, c, ap] of R8["s" + "LR"[k]]) for (let i = a; i < a + n && i < N; i++) { const osm = surf[k][i] === 2 && ro; if (c === 0 && osm) continue; surf[k][i] = c === 2 ? 2 : c === 1 ? (street ? 3 : 1) : street && style !== "gravel" ? 3 : 0; apron[k][i] = surf[k][i] === 3 ? 0 : ap; }
  }
  // (where the measurements have run-off the map still calls something else: [side, from, how long, surface, tarmac first])
  for (const [k, a, n, c, ap] of tr.map?.hand?.surf ?? []) for (let i = a; i < a + n; i++) { surf[k][wrapI(i)] = c; apron[k][wrapI(i)] = ap; }
  // in a tunnel: no run-off, the tunnel walls
  for (let i = 0; i < N; i++) if (tr.tunnel[i] > 0.99) for (const k of [0, 1]) { want[k][i] = Math.min(want[k][i], half + 1.4); surf[k][i] = 3; apron[k][i] = 0; }
  // the run-off widens and narrows gradually
  if (R8) for (const w of want) for (let pass = 0; pass < 2; pass++) for (let i = pass ? 2 * N : 0; pass ? i > 0 : i < 2 * N; i += pass ? -1 : 1) { const a = wrapI(i), b = wrapI(i + (pass ? 1 : -1)); if (w[a] > w[b] + 1.8) w[a] = w[b] + 1.8; } // (as steep as the real openings, no steeper than a wall can be built)
  else for (const w of want) {
    const m = Float32Array.from(w); for (let i = 0; i < N; i++) { let v = m[i]; for (let k = -40; k <= 40; k += 2) v = Math.max(v, m[wrapI(i + k)] - Math.abs(k) * 0.12); w[i] = v; }
    for (let pass = 0; pass < 2; pass++) { const c = Float32Array.from(w); for (let i = 0; i < N; i++) { let a = 0; for (let k = -15; k <= 15; k++) a += c[wrapI(i + k)]; w[i] = a / 31; } }
  }
  // escape roads: at the end of every fast straight with a big stop at the end, a road straight on from where the
  // cars turn in, for the ones that miss their braking point (Monza's first chicane, Baku's 90° corners, Monaco's
  // Ste Dévote and Nouvelle Chicane…). The barrier on the outside moves out to the far side of that road; it's
  // cut short where a real building stands in the way (from the map).
  const escIn = [new Float32Array(N), new Float32Array(N)], escAt = [new Uint8Array(N), new Uint8Array(N)];
  if (!cfg.noEscape && !R8) {
    const blds = (tr.map?.buildings ?? []).map((b) => { const P = b.p; if (!P || P.length < 3) return null; let x0 = Infinity, x1 = -Infinity, z0 = Infinity, z1 = -Infinity; for (const [x, z] of P) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); z0 = Math.min(z0, z); z1 = Math.max(z1, z); } return { P, x0, x1, z0, z1 }; }).filter(Boolean);
    const inBuilding = (x, z) => blds.some((b) => x > b.x0 && x < b.x1 && z > b.z0 && z < b.z1 && pointIn(x, z, b.P));
    const done = new Uint8Array(N);
    for (let i = 0; i < N; i++) {
      if (done[i]) continue;
      const v = vp[i]; let isMin = true; for (let d = -60; d <= 60 && isMin; d += 3) if (vp[wrapI(i + d)] < v - 0.01) isMin = false;
      if (!isMin) continue;
      let vA = 0; for (let d = -500; d <= 0; d += 5) vA = Math.max(vA, vp[wrapI(i + d)]);
      // (street circuits: every big stop; elsewhere, where the run-off is wide anyway, only the hairpins and chicanes at the end of the long straights)
      if (street ? vA * 3.6 < 170 || (vA - v) * 3.6 < 75 : vA * 3.6 < 230 || (vA - v) * 3.6 < 120) continue;
      for (let d = -80; d <= 80; d++) done[wrapI(i + d)] = 1;
      // where the cars turn in: back from the slowest point to where the track is still straight
      let b = -1; for (let d = 0; d < 260 && b < 0; d++) { const j = wrapI(i - d); let km = 0; for (let e = -4; e <= 4; e++) km = Math.max(km, Math.abs(K[wrapI(j + e)])); if (km < 0.0045) b = j; }
      if (b < 0) continue;
      // which side of the track straight on is: wherever the line from the turn-in point first gets clear of it
      // (for a chicane that's the outside of its first part)
      const cross = (j, px, pz, dx, dz) => { const ex = X[j] - px, ez = Z[j] - pz, det = -dx * LZ[j] + LX[j] * dz; return Math.abs(det) < 0.25 ? null : { t: (ex * -LZ[j] + LX[j] * ez) / det, o: (dx * ez - dz * ex) / det }; };
      let sgn = 0; for (let d = 1; d < 200 && !sgn; d++) { const q = cross(wrapI(b + d), X[b], Z[b], tr.TX[b], tr.TZ[b]); if (!q) break; if (Math.abs(q.o) > 2) sgn = Math.sign(q.o); }
      if (!sgn) continue;
      const k = sgn > 0 ? 0 : 1;
      // (the road carries on from where the car is when it turns in: out by the outside edge)
      const w = street ? 9 : 13, cap = street ? 34 : 75, dx = tr.TX[b], dz = tr.TZ[b], nx = LX[b] * sgn, nz = LZ[b] * sgn, px = X[b] + nx * (half - 1), pz = Z[b] + nz * (half - 1);
      let L = Math.min(street ? 95 : 170, Math.max(55, (vA - v) * 3.6 * 0.9));
      // (only as far as it's clear of buildings)
      for (let t = 0; t <= L; t += 4) { let hit = false; for (const off of [-w / 2, 0, w / 2]) if (inBuilding(px + dx * t + nx * off, pz + dz * t + nz * off)) hit = true; if (hit) { L = t - 6; break; } }
      if (L < 30) continue;
      for (let d = 0; d < 420; d++) {
        // the escape road's middle crosses this sample's cross-section t metres along it, o metres to the side
        const j = wrapI(b + d), q = cross(j, px, pz, dx, dz); if (!q) break; // (the track has turned square to the escape road)
        const { t, o } = q;
        if (t > L) break;
        if (o * sgn < -1) break;
        const far = Math.abs(o) + w / 2 + 1.5; if (far > half + cap) break;
        want[k][j] = Math.max(want[k][j], far + 1.5); escIn[k][j] = Math.max(escIn[k][j], Math.max(half + 1.2, Math.abs(o) - w / 2)); escAt[k][j] = 1;
      }
    }
  }
  // limits: other parts of the track nearby, and the inside of tight corners
  const lim = [new Float32Array(N).fill(1e9), new Float32Array(N).fill(1e9)], tight = [new Uint8Array(N), new Uint8Array(N)]; // (tight: no room behind the barrier for more than a wall)
  const lapGap = (a, b) => { const d = Math.abs(a - b); return Math.min(d, N - d); };
  for (let i = 0; i < N; i += 2) {
    for (const [k, s] of [[0, 1], [1, -1]]) {
      for (let o = half + 2; o < want[k][i] * 2 + half; o += 1.5) {
        const n = tr.nearestGlobal(X[i] + LX[i] * o * s, Z[i] + LZ[i] * o * s, 1);
        if (n.i >= 0 && lapGap(n.i, i) > 120 && n.d2 < half * half) { lim[k][i] = Math.max(half + 1.1, (o + half) / 2 - 0.9); if ((o + half) / 2 - lim[k][i] < 2.6) tight[k][i] = 1; break; }
      }
      // the inside of a bend (K > 0 turns right: the inside is the right, k = 1)
      const ins = K[i] > 0 ? 1 : 0;
      if (R8) { let km = 0; for (let d = -5; d <= 5; d++) { const q = K[wrapI(i + d)]; if (q > 0 === (k === 1)) km = Math.max(km, Math.abs(q)); } if (km > 0.01) lim[k][i] = Math.min(lim[k][i], Math.max(half + 0.9, 0.85 / km - 0.6)); if (0.82 / Math.max(1e-6, km) < half + 5) tight[k][i] = 1;
        // (never past the line halfway to the rest of the bend: two walls round the inside of a hairpin would cross over each other)
        let mid = 1e9; const vx = LX[i] * s, vz = LZ[i] * s; for (let d = 8; d <= 320; d += 2) for (const j of [wrapI(i + d), wrapI(i - d)]) { const dx = X[i] - X[j], dz = Z[i] - Z[j], q = -2 * (vx * dx + vz * dz); if (q > 0.01) mid = Math.min(mid, (dx * dx + dz * dz) / q); }
        if (mid - 1.3 < want[k][i]) { lim[k][i] = Math.min(lim[k][i], Math.max(half + 0.9, mid - 1.3)); if (mid < half + 6) tight[k][i] = 1; } if (i + 1 < N) { lim[k][i + 1] = lim[k][i]; tight[k][i + 1] = tight[k][i]; } continue; }
      if (k === ins && kmax[i] > 0.004) lim[k][i] = Math.min(lim[k][i], Math.max(Math.min(half + tr.run + 0.6, half + 2.2), 0.8 / kmax[i] - 3.5));
      // (a corner tighter than the barrier's distance, Monaco's hairpin: the barrier comes in to the kerb and is a plain wall;
      // Tecpro's rows and the fence behind them crossed over each other and stuck up in spikes at the apex)
      if (k === ins && 0.82 / Math.max(1e-6, kmax[i]) < half + 5) { lim[k][i] = Math.min(lim[k][i], Math.max(half + 0.8, 0.82 / kmax[i] - 0.9)); tight[k][i] = 1; }
      if (i + 1 < N) { lim[k][i + 1] = lim[k][i]; tight[k][i + 1] = tight[k][i]; }
    }
  }
  for (const l of lim) { const m = Float32Array.from(l); for (let i = 0; i < N; i++) { let v = m[i]; for (let k = R8 ? -6 : -25; k <= (R8 ? 6 : 25); k++) v = Math.min(v, m[wrapI(i + k)]); l[i] = v; } }
  if (R8) for (const l of lim) { const m = Float32Array.from(l); for (let i = 0; i < N; i++) { let a = 0; for (let k = -6; k <= 6; k++) a += m[wrapI(i + k)]; l[i] = a / 13; } }
  const wall = [new Float32Array(N), new Float32Array(N)];
  for (const k of [0, 1]) {
    const w = wall[k]; for (let i = 0; i < N; i++) w[i] = Math.min(want[k][i], lim[k][i]);
    for (let pass = 0; pass < 2; pass++) { const c = Float32Array.from(w); for (let i = 0; i < N; i++) { let a = 0; for (let d = R8 ? -2 : -12; d <= (R8 ? 2 : 12); d++) a += c[wrapI(i + d)]; w[i] = Math.min(c[i], a / (R8 ? 5 : 25)); } }
    // the apron and the surface beyond it have to fit before the barrier; very short patches of a surface
    // are merged into what's around them
    // (an escape road only where the barrier really ended up beyond it)
    for (let i = 0; i < N; i++) if (escIn[k][i] && w[i] - escIn[k][i] < (street ? 5.5 : 7.5)) escIn[k][i] = 0;
    for (let i = 0; i < N; i++) { apron[k][i] = Math.min(apron[k][i], Math.max(0, w[i] - half - 1.6), escIn[k][i] ? Math.max(0, escIn[k][i] - half - 0.6) : 99); if (w[i] - half - apron[k][i] < 2.5 && surf[k][i] === 2) surf[k][i] = 1; }
    // (on a street circuit, where the barrier stands well back there's a run-off: painted, so it reads as one)
    if (street) for (let i = 0; i < N; i++) if (surf[k][i] === 3 && w[i] - half > 4.5) surf[k][i] = 1;
    const sf = surf[k]; for (let pass = 0; pass < 2; pass++) for (let i = 0; i < N;) { let e = i; while (e < i + N && sf[wrapI(e)] === sf[i]) e++; if (e - i < 25) { const prev = sf[wrapI(i - 1)]; for (let j = i; j < e; j++) sf[wrapI(j)] = prev; } i = e; }
    { const c = Float32Array.from(apron[k]); for (let i = 0; i < N; i++) { let a = 0; for (let d = -10; d <= 10; d++) a += c[wrapI(i + d)]; apron[k][i] = Math.min(Math.max(0, w[i] - half - 1.6), a / 21); } }
  }
  // what the barriers are. Permanent circuits: Tecpro where a car would go off (within 60 m of a kerbed
  // corner), armco on the straights. Street circuits: concrete walls, with Tecpro only on the outside of
  // the corners.
  const type = [new Uint8Array(N), new Uint8Array(N)];
  for (let i = 0; i < N; i++) {
    let near = false, outL = false, outR = false;
    for (let k = -60; k <= 60; k += 10) { const j = wrapI(i + k); if (kerb[j] || (R8 && Math.abs(K[j]) > 0.006)) { near = true; if (K[j] > 0.004) outL = true; if (K[j] < -0.004) outR = true; } }
    if (street) { type[0][i] = near && outL ? 1 : 3; type[1][i] = near && outR ? 1 : 3; if (R8) for (const k of [0, 1]) if (wall[k][i] > half + 3.2) type[k][i] = 1; } // (and round the back of every run-off)
    else if (near) type[0][i] = type[1][i] = 1;
    if (tr.tunnel[i] > 0.99) type[0][i] = type[1][i] = 3; // tunnel walls
    for (const k of [0, 1]) if (tight[k][i] && wall[k][i] < half + 3) type[k][i] = 3; // (two roads side by side: a concrete wall between them, Tecpro would stick out into the other)
    for (const k of [0, 1]) if (escAt[k][i] && !tight[k][i]) type[k][i] = 1; // (Tecpro across the end of an escape road)
  }
  // open ground beside the track with a barrier of its own (tr.map.hand.open): the barrier doesn't follow the track there, it
  // runs along a line across the ground. Per sample: how far it is straight out to that line; its type is 2, so nothing is
  // drawn along the track (trackmesh.js draws the line, the ground up to it and what's painted on it)
  tr.open = [];
  for (const q of tr.map?.hand?.open ?? []) {
    const s = q.k ? -1 : 1, P = q.p.map((v) => [...v]), [ax, az] = P[0], [bx, bz] = P[P.length - 1], D = Math.hypot(bx - ax, bz - az), ux = (bx - ax) / D, uz = (bz - az) / D, along = (x, z) => (x - ax) * ux + (z - az) * uz;
    const near = (x, z) => { let b = 0, bd = 1e9; for (let i = 0; i < N; i++) { const d = (X[i] - LX[i] * -s * wall[q.k][i] - x) ** 2 + (Z[i] - LZ[i] * -s * wall[q.k][i] - z) ** 2; if (d < bd) { bd = d; b = i; } } return b; }, a = near(ax, az), b = near(bx, bz);
    for (const [m, i] of [[0, a], [P.length - 1, b]]) P[m] = [X[i] + LX[i] * s * wall[q.k][i], Z[i] + LZ[i] * s * wall[q.k][i]]; // (joined to the track's own barrier at both ends)
    for (let i = a + 1; i < b; i++) {
      let w = 1e9; for (let m = 0; m + 1 < P.length; m++) { const ex = P[m + 1][0] - P[m][0], ez = P[m + 1][1] - P[m][1], dx = LX[i] * s, dz = LZ[i] * s, det = dx * -ez + ex * dz; if (Math.abs(det) < 1e-6) continue; const px = P[m][0] - X[i], pz = P[m][1] - Z[i], t = (px * -ez + ex * pz) / det, f = (dx * pz - dz * px) / det; if (t > half && f >= -0.02 && f <= 1.02) w = Math.min(w, t); }
      wall[q.k][i] = Math.min(w, 70); type[q.k][i] = 2; surf[q.k][i] = 3; apron[q.k][i] = 0; if (tight) tight[q.k][i] = 0;
    }
    for (let d = 0; d <= 45; d++) for (const i of [wrapI(a - d), wrapI(b + d)]) if (type[q.k][i] === 1) type[q.k][i] = 3; // (the same plain barrier leading into it, in one line)
    if (q.noKerb) for (let i = a - 70; i <= b + 20; i++) kerb[wrapI(i)] &= ~(q.k ? 2 : 1); // (its kerbs are drawn along with it)
    if (q.noLine === 1) q.noLine = [-1e9, 1e9]; if (q.kerb) { const bit = q.k ? 2 : 1; for (let i = q.kerb[0] - 60; i <= q.kerb[1] + 60; i++) kerb[wrapI(i)] &= ~bit; for (let i = q.kerb[0]; i <= q.kerb[1]; i++) kerb[wrapI(i)] |= bit; }
    // (an escape road: what the ground is made of, place by place; the last area a point is in counts, the rest is what it all lies on)
    const inside = (Q, x, z) => { let c = false; for (let m = 0, l = Q.length - 1; m < Q.length; l = m++) { const [x0, z0] = Q[m], [x1, z1] = Q[l]; if (z0 > z !== z1 > z && x < ((x1 - x0) * (z - z0)) / (z1 - z0) + x0) c = !c; } return c; };
    // (shapes measured when the road was drawn wider, `was` its half width then: what ran along its edge comes in with it)
    if (cfg.was && q.areas) { const inn = cfg.was - half, pull = ([x, z]) => { let m = 0, bd = 1e9; for (let i = a - 30; i <= b + 30; i++) { const j = wrapI(i), d = (X[j] - x) ** 2 + (Z[j] - z) ** 2; if (d < bd) { bd = d; m = j; } } const l = ((x - X[m]) * LX[m] + (z - Z[m]) * LZ[m]) * s; return l > cfg.was - 0.4 && l < cfg.was + 1.1 ? [x - LX[m] * s * inn, z - LZ[m] * s * inn] : [x, z]; }; q.areas = q.areas.map((A) => (A.c[0] === "#" ? A : { ...A, l: A.l.map(pull), r: A.r.map(pull) })); }
    const rings = (q.areas ?? []).filter((A) => A.c[0] !== "#").map((A) => ({ c: A.c === "gravel" || A.c === "grass" ? A.c : "tarmac", Q: [...A.l, ...[...A.r].reverse()] })), base = q.ground ?? "tarmac";
    const made = (x, z) => { let c = base; for (const r of rings) if (inside(r.Q, x, z)) c = r.c; return c; };
    tr.open.push({ ...q, p: P, s, a, b, along, len: D, made });
  }
  tr.openMade = (k, i, x, z) => { for (const q of tr.open) if (q.k === k && i > q.a && i < q.b) return q.made(x, z); return null; };
  tr.wall = wall; tr.wallType = type; tr.apron = apron; tr.surf = surf; tr.esc = escIn;
  tr.wallAt = (i, lat) => wall[lat >= 0 ? 0 : 1][i];
}

// The pit lane is a road of its own: a line of samples one metre apart with its own walls. From real
// data it follows where a car really went through the pit lane; otherwise it's laid out as an offset
// from the track's centre line. Where it meets the track at each end there's no wall between them, so a
// car can drive from one onto the other; along the rest a concrete pit wall separates them (which also
// becomes the track's wall on that side).
function buildPitRoad(tr, P0) {
  let P = P0;
  const { N, X, Y, Z, LX, LZ, half } = tr, s = P.side === "left" ? 1 : -1, k = s > 0 ? 0 : 1;
  const HW = 3.2, WALL = 0.45; // half the fast lane; pit wall thickness
  const sm = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
  const apex = P.apex ?? [Infinity, -Infinity];
  let pts;
  if (P.path?.length > 8) {
    // real: smooth the car's path (a curve through the points, then a gentle average), then one point a metre
    // lead in from the track and out onto it again, following the track for a bit so the road joins smoothly
    const lead = (q, dir) => {
      const n = tr.nearestGlobal(q[0], q[1], 6).i, o0 = s * ((q[0] - X[n]) * LX[n] + (q[1] - Z[n]) * LZ[n]), out = [], m0 = half - 2.5;
      for (const d of [70, 56, 42, 28, 14]) { const j = wrap(n + dir * d, N), f = (70 - d) / 70, o = s * (m0 + (o0 - m0) * f * f * (3 - 2 * f)); out.push([X[j] + LX[j] * o, Z[j] + LZ[j] * o]); }
      return dir < 0 ? out : out.reverse();
    };
    const src = [...lead(P.path[0], -1), ...P.path, ...lead(P.path[P.path.length - 1], 1)], open = [src[0], ...src, src[src.length - 1]], dense = [];
    for (let i = 1; i < open.length - 2; i++) {
      const p0 = open[i - 1], p1 = open[i], p2 = open[i + 1], p3 = open[i + 2];
      for (let t = 0; t < 1; t += 0.1) { const t2 = t * t, t3 = t2 * t; dense.push([0.5 * (2 * p1[0] + (-p0[0] + p2[0]) * t + (2 * p0[0] - 5 * p1[0] + 4 * p2[0] - p3[0]) * t2 + (-p0[0] + 3 * p1[0] - 3 * p2[0] + p3[0]) * t3), 0.5 * (2 * p1[1] + (-p0[1] + p2[1]) * t + (2 * p0[1] - 5 * p1[1] + 4 * p2[1] - p3[1]) * t2 + (-p0[1] + 3 * p1[1] - 3 * p2[1] + p3[1]) * t3)]); }
    }
    dense.push(src[src.length - 1]);
    const one = [dense[0]]; let acc = 0; for (let n = 1; n < dense.length; n++) { acc += Math.hypot(dense[n][0] - dense[n - 1][0], dense[n][1] - dense[n - 1][1]); if (acc >= 1) { one.push(dense[n]); acc = 0; } }
    let sm2 = one; for (let pass = 0; pass < 4; pass++) sm2 = sm2.map((p, i) => { if (i < 3 || i > sm2.length - 4) return p; let x = 0, z = 0; for (let d = -3; d <= 3; d++) { x += sm2[i + d][0]; z += sm2[i + d][1]; } return [x / 7, z / 7]; });
    // which bit of track each point is beside, counted continuously from the start line
    let prev = null; pts = sm2.map(([x, z]) => { let j = prev == null ? tr.nearestGlobal(x, z, 6).i : nearestAhead(tr, x, z, wrap(Math.round(prev), N), 0, 150); if (prev != null) { let d = j - wrap(Math.round(prev), N); if (d > N / 2) d -= N; if (d < -N / 2) d += N; j = prev + d; } else if (j > N / 2) j -= N; prev = j; return { x, z, j }; });
    for (const p of pts) { const i = wrap(Math.round(p.j), N); p.y = Y[i]; p.o = s * ((p.x - X[i]) * LX[i] + (p.z - Z[i]) * LZ[i]); }
    // Between where it leaves the track and where it joins again, the lane keeps clear of the track (room for a wall):
    // the real cars' path can lie on our track surface where the real track is narrower than ours, e.g. the exit
    // round the inside of La Source at Spa, which then joined the track at the apex instead of after the hairpin.
    {
      const minO = half + WALL + HW + 0.8, L = pts.length; let moved = false;
      for (let n = 0; n < L; n++) {
        const p = pts[n], dEnd = Math.min(n, L - 1 - n), need = minO * sm(45, 115, dEnd);
        if (dEnd > 45 && p.o < need && p.o > -half) { const i = wrap(Math.round(p.j), N), add = need - p.o; p.x += s * LX[i] * add; p.z += s * LZ[i] * add; p.o = need; moved = true; }
      }
      if (moved) {
        for (let pass = 0; pass < 3; pass++) { const c = pts.map((p) => [p.x, p.z]); for (let n = 4; n < L - 4; n++) { let x = 0, z = 0; for (let d = -4; d <= 4; d++) { x += c[n + d][0]; z += c[n + d][1]; } pts[n].x = x / 9; pts[n].z = z / 9; } }
        // one point a metre again (round the inside of a hairpin they bunch up)
        const out = [pts[0]]; for (let n = 1; n < L; n++) { const q = out[out.length - 1]; if (Math.hypot(pts[n].x - q.x, pts[n].z - q.z) >= 0.9 || n === L - 1) out.push(pts[n]); }
        pts = out;
        for (const p of pts) { const i = wrap(Math.round(p.j), N); p.o = s * ((p.x - X[i]) * LX[i] + (p.z - Z[i]) * LZ[i]); }
      }
    }
  } else {
    // drawn by hand (round the inside of a hairpin the lane narrows a little so its wall can stay clear of the kerb)
    const HWA = 2.3, laneC = half + 3 + WALL + HW, apexO = half + 3.0 + WALL + HWA, mergeO = half - 1.5;
    // (no hairpin on the way: those two knots drop out — left in at ±Infinity they kept the lane from ever rejoining the track)
    const knots = P.knots ?? [[P.entry, mergeO], [P.lane[0], laneC], [P.lane[1], laneC], [apex[0], apexO], [apex[1], apexO], [P.exit[0], laneC], [P.exit[1], mergeO]].filter(([j]) => Number.isFinite(j));
    const offAt = (j) => { let n = 0; while (n < knots.length - 2 && j > knots[n + 1][0]) n++; const [j0, o0] = knots[n], [j1, o1] = knots[n + 1]; return o0 + (o1 - o0) * sm(j0, j1, j); };
    const raw = [];
    for (let j = P.entry; j <= P.exit[1]; j += 0.25) {
      const i0 = wrap(Math.floor(j), N), i1 = wrap(i0 + 1, N), f = j - Math.floor(j), o = offAt(j) * s;
      raw.push({ x: X[i0] + (X[i1] - X[i0]) * f + (LX[i0] + (LX[i1] - LX[i0]) * f) * o, z: Z[i0] + (Z[i1] - Z[i0]) * f + (LZ[i0] + (LZ[i1] - LZ[i0]) * f) * o, j, y: Y[i0] + (Y[i1] - Y[i0]) * f, o: offAt(j), hw: P.apex ? HW - (HW - HWA) * sm(apex[0] - 50, apex[0], j) * (1 - sm(apex[1], apex[1] + 50, j)) : HW });
    }
    pts = [raw[0]]; let acc = 0;
    for (let n = 1; n < raw.length; n++) { acc += Math.hypot(raw[n].x - raw[n - 1].x, raw[n].z - raw[n - 1].z); if (acc >= 1) { pts.push(raw[n]); acc = 0; } }
  }
  const M = pts.length, PX = new Float32Array(M), PY = new Float32Array(M), PZ = new Float32Array(M), mj = new Float32Array(M), PO = new Float32Array(M);
  pts.forEach((p, n) => { PX[n] = p.x; PY[n] = p.y; PZ[n] = p.z; mj[n] = p.j; PO[n] = p.o; });
  { const c = Float32Array.from(PY); for (let i = 0; i < M; i++) { let a = 0, n = 0; for (let d = -10; d <= 10; d++) { const q = i + d; if (q >= 0 && q < M) { a += c[q]; n++; } } PY[i] = a / n; } }
  // Where the pit road lies on the track's own tarmac (the entry and the exit), it takes the track's height exactly,
  // easing over to its own smoothed height as it moves away: otherwise the smoothing above leaves a step of up to
  // half a metre where the two meet on a slope (a bump you drive over going in and coming out).
  {
    const mix = new Float32Array(M).fill(1), ty = new Float32Array(M), offA = new Float32Array(M).fill(99);
    for (let i = 0; i < M; i++) {
      let j = -1, bd = Infinity;                                                       // the nearest bit of track, looking only along the stretch this part of the pit road runs beside
      for (let d = -80; d <= 80; d++) { const q = wrap(Math.round(mj[i]) + d, N), dd = (X[q] - PX[i]) ** 2 + (Z[q] - PZ[i]) ** 2; if (dd < bd) { bd = dd; j = q; } }
      if (!(j >= 0)) continue;
      const o = (PX[i] - X[j]) * LX[j] + (PZ[i] - Z[j]) * LZ[j], al = (PX[i] - X[j]) * tr.TX[j] + (PZ[i] - Z[j]) * tr.TZ[j];
      const j2 = wrap(j + (al >= 0 ? 1 : -1), N), ds = Math.hypot(X[j2] - X[j], Z[j2] - Z[j]) || 1, f = Math.min(1, Math.abs(al) / ds);
      const y = tr.yAt(j, o) * (1 - f) + tr.yAt(j2, o) * f;                             // (between the track's own points, not stepping from one to the next)
      if (!Number.isFinite(y) || Math.abs(y - PY[i]) > 3) continue;                    // (another level of the track: leave it)
      const a = Math.min(1, Math.max(0, (Math.abs(o) - (half + 2.5)) / 8)); mix[i] = a * a * (3 - 2 * a); ty[i] = y; offA[i] = Math.abs(o);
    }
    for (let i = 0; i < M; i++) if (mix[i] < 1) PY[i] = ty[i] * (1 - mix[i]) + PY[i] * mix[i];
    const c = Float32Array.from(PY);                                                    // tidy the join, only off the track
    for (let i = 0; i < M; i++) { if (mix[i] <= 0) continue; let a = 0, n = 0; for (let d = -5; d <= 5; d++) { const q = i + d; if (q >= 0 && q < M) { a += c[q]; n++; } } PY[i] = c[i] + (a / n - c[i]) * mix[i]; }
    for (let it = 0; it < 120; it++) for (let i = 1; i < M - 1; i++) if (offA[i] > half + 2.2) PY[i] += ((PY[i - 1] + PY[i + 1]) / 2 - PY[i]) * 0.5 * Math.min(1, mix[i] * 12 + 0.3);
  }
  const cl = (i) => Math.max(0, Math.min(M - 1, i));
  const TX = new Float32Array(M), TZ = new Float32Array(M), PLX = new Float32Array(M), PLZ = new Float32Array(M), K = new Float32Array(M), slope = new Float32Array(M), dist = new Float32Array(M);
  for (let i = 0; i < M; i++) { const a = cl(i - 1), b = cl(i + 1), dx = PX[b] - PX[a], dz = PZ[b] - PZ[a], l = Math.hypot(dx, dz) || 1; TX[i] = dx / l; TZ[i] = dz / l; PLX[i] = TZ[i]; PLZ[i] = -TX[i]; slope[i] = (PY[b] - PY[a]) / l; if (i) dist[i] = dist[i - 1] + Math.hypot(PX[i] - PX[i - 1], PZ[i] - PZ[i - 1]); }
  for (let i = 0; i < M; i++) { const a = cl(i - 6), b = cl(i + 6); K[i] = Math.atan2(TX[a] * TZ[b] - TZ[a] * TX[b], TX[a] * TX[b] + TZ[a] * TZ[b]) / Math.max(1, dist[b] - dist[a]); }
  const distAtMain = (j) => { let best = 0, bd = Infinity; for (let i = 0; i < M; i++) { const q = Math.abs(mj[i] - j); if (q < bd) { bd = q; best = i; } } return dist[best]; };
  const limitFrom = distAtMain(P.limit[0]), limitTo = distAtMain(P.limit[1]);
  // The garages: one straight row, all of it inside the speed limit (with room to pull in and out at the
  // ends), on the straightest part of the pit lane, and as close as that allows to where the real cars stopped.
  {
    // (the longest row, up to 320 m, that turns less than about 6° end to end; a shorter one where the lane bends)
    const room = 28, span = limitTo - limitFrom - 2 * room;
    const boxD = P.box ? distAtMain(P.box.j) : (distAtMain(P.garages[0]) + distAtMain(P.garages[1])) / 2;
    const at = (d) => { let i = 0; while (i < M - 1 && dist[i] < d) i++; return i; };
    let pick = null;
    // (garages between the track and the lane, Monaco: one straight building has to stand clear of both, all along it and
    // past each end, where race control is. Where the lane swings back to the track it stuck 5 m out into the road.)
    const between = P.garageSide === "track", tsg = s > 0 ? -1 : 1;
    const fits = (a, b) => {
      if (!between) return true;
      const D = HW + 5.5, ax = PX[a] + PLX[a] * tsg * D, az = PZ[a] + PLZ[a] * tsg * D, bx = PX[b] + PLX[b] * tsg * D, bz = PZ[b] + PLZ[b] * tsg * D, L = Math.hypot(bx - ax, bz - az), ux = (bx - ax) / L, uz = (bz - az) / L;
      let nx = uz, nz = -ux; if (nx * PLX[a] * tsg + nz * PLZ[a] * tsg < 0) { nx = -nx; nz = -nz; }
      for (let t = -17; t <= L + 17; t += 3) { const x = ax + ux * t + nx * 9, z = az + uz * t + nz * 9, n = tr.nearestGlobal(x, z, 3); if (n.i >= 0 && Math.sqrt(n.d2) < half + 3) return false; }
      for (let i = a; i <= b; i += 3) if (Math.abs((PX[i] - ax) * nx + (PZ[i] - az) * nz) < HW + 3) return false;
      return true;
    };
    for (const L of [320, 290, 260, 230, 200, 175, 150, 130]) {
      const Lg = Math.max(110, Math.min(L, span)); let best = null;
      for (let d0 = limitFrom + room; d0 + Lg <= Math.max(limitFrom + room + Lg, limitTo - room) + 0.01; d0 += 4) {
        const a = at(d0), b = at(d0 + Lg); if (!fits(a, b)) continue; let turn = 0, kk = 0, km = 0; for (let i = a; i <= b; i++) { turn += K[i] * (i > a ? dist[i] - dist[i - 1] : 0); kk = Math.max(kk, Math.abs(K[i])); km += Math.abs(tr.K[wrap(Math.round(mj[i]), N)]); }
        // (and beside a straight bit of the track, so they don't look like they're round a corner from the car)
        const score = Math.abs(turn) * 60 + kk * 400 + km * 25 + Math.abs(d0 + Lg / 2 - boxD) / 80;
        if (!best || score < best.score) best = { score, a, b, turn: Math.abs(turn) + km * 0.5 };
      }
      if (best && (!pick || best.turn < pick.turn)) pick = best;
      if (pick && pick.turn < 0.1) break;
    }
    // (where the real building's outline is known better than from where the cars stopped: cfg.garageMid, metres after the line)
    if (tr.cfg?.garageMid != null) { const L = Math.min(320, span), d0 = Math.max(limitFrom + 10, Math.min(limitTo - 10 - L, distAtMain(tr.cfg.garageMid) - L / 2)); pick = { a: at(d0), b: at(d0 + L) }; }
    if (pick) P = { ...P, garages: [mj[pick.a], mj[pick.b]] };
  }
  // walls, as distances from the pit road's middle: tk = the side facing the track, gk = the garages' side
  const tk = s > 0 ? 1 : 0, gk = 1 - tk, inG = (j) => j >= P.garages[0] - 24 && j <= P.garages[1] + 24; // (the wall ramps in beyond the garages, not in front of them)
  const gWall = P.path ? HW + (P.boxFromLane ?? 6) + 3.4 : null; // garage doors from the lane's middle (real)
  // Most circuits: track | pit wall | pit lane | garages. Monaco (cfg.garages "track"): track | garages | pit lane |
  // barrier — the garages stand between the track and the pit lane, so cars go in with them on their left.
  const garTrack = P.garageSide === "track", doorsT = HW + 5.5;
  const bar = new Uint8Array(M), hws = new Float32Array(M), wall = [new Float32Array(M), new Float32Array(M)], type = [new Uint8Array(M).fill(2), new Uint8Array(M).fill(2)];
  const lane0 = P.lane?.[0] ?? -Infinity, lane1 = P.lane?.[1] ?? Infinity;
  for (let i = 0; i < M; i++) {
    const o = PO[i], hw = pts[i].hw ?? HW; hws[i] = hw;
    // a pit wall where there's room for one: along the pit lane proper, beside a straight, from half a metre clear of the
    // track's edge (Monaco's start straight); beside a corner only with room to run wide (2.4 m); where the lane is
    // still leaving or joining the track only once it's well clear (a painted line until then)
    const inLane = mj[i] >= lane0 && mj[i] <= lane1, jt = Math.round(mj[i]);
    let km = 0; for (let d = -30; d <= 30; d += 5) km = Math.max(km, Math.abs(tr.K[wrap(jt + d, N)]));
    bar[i] = o - hw - WALL - half >= (inLane ? (km < 0.011 ? 0.5 : 2.4) : 3) || (garTrack && inG(mj[i])) ? 1 : 0;
  }
  if (tr.cfg.pitExitLine) for (let i = 0; i < M; i++) if (dist[i] > limitTo + 3) bar[i] = 0;
  // (no short scraps of wall, and no short gaps in one)
  // (a gap is only filled where a wall fits)
  for (const want of [1, 0]) for (let i = 0; i < M;) { let e = i; while (e < M && bar[e] === bar[i]) e++; if (bar[i] === want && e - i < 30 && i > 0 && e < M) { let fits = true; if (want === 0) for (let q = i; q < e; q++) if (PO[q] - (pts[q].hw ?? HW) - WALL - half < 0.3) fits = false; if (fits) bar.fill(1 - want, i, e); } i = e; }
  for (let i = 0; i < M; i++) {
    const hw = hws[i], tight = Math.abs(K[i]) > 0.06 || (mj[i] > apex[0] - 40 && mj[i] < apex[1] + 40);
    if (garTrack) { wall[tk][i] = inG(mj[i]) ? doorsT : bar[i] ? hw : 40; wall[gk][i] = tight ? hw + 4.2 : hw + 1.6; }
    else { wall[tk][i] = bar[i] ? hw : 40; wall[gk][i] = inG(mj[i]) ? (gWall ?? half + 17 - PO[i]) : tight ? hw + 4.2 : hw + 1.6; }
  }
  { // ramps, not steps
    const ramp = (w) => { const m = Float32Array.from(w); for (let i = 0; i < M; i++) { if (m[i] >= 40) continue; let v = m[i]; for (let d = -10; d <= 10; d++) if (m[cl(i + d)] < 40) v = Math.min(v, m[cl(i + d)]); w[i] = v; }
      for (let pass = 0; pass < 2; pass++) { const c = Float32Array.from(w); for (let i = 0; i < M; i++) { if (c[i] >= 40) continue; let a = 0, n = 0; for (let d = -8; d <= 8; d++) { const v = c[cl(i + d)]; if (v < 40) { a += v; n++; } } w[i] = Math.min(c[i], a / n); } } };
    ramp(wall[gk]); if (garTrack) ramp(wall[tk]);
  }
  // what that does to the track: the pit wall (or the pit road's outer wall, where they merge) becomes
  // the track's wall on that side, for every metre of track beside the pit road
  const fromMain = new Int32Array(N).fill(-1);
  const j0 = Math.ceil(Math.min(...mj)), j1 = Math.floor(Math.max(...mj));
  for (let j = j0, p = 0; j <= j1; j++) {
    let bp = 0, bd = Infinity; for (let q = Math.max(0, p - 40); q < Math.min(M, p + 400); q++) { const d = Math.abs(mj[q] - j); if (d < bd) { bd = d; bp = q; } } p = bp;
    if (bd > 3) continue;
    const wj = wrap(j, N);
    fromMain[wj] = p;
    // (where there's no pit wall yet the track is open on that side right out to the pit road's far wall —
    // keeping the track's own barrier there made an invisible wall across the pit entry)
    if (garTrack && inG(mj[p])) { tr.wall[k][wj] = Math.max(half + 1.5, Math.min(tr.wall[k][wj], PO[p] - doorsT - 9)); tr.wallType[k][wj] = 3; } // (the garages' backs are behind the track's own barrier)
    else { tr.wall[k][wj] = bar[p] ? PO[p] - hws[p] - WALL : Math.max(half + 1.5, PO[p] + wall[gk][p]); tr.wallType[k][wj] = 2; }
    tr.apron[k][wj] = 0; tr.surf[k][wj] = tr.street ? 3 : 1; tr.esc[k][wj] = 0;
  }
  // (Where the lane cuts the inside of a corner, some metres of track have no bit of lane beside them. Left alone, each
  // kept the track's own barrier: a tangle of short pieces across the lane at Montreal's and Spielberg's pit entry.)
  for (let j = j0; j <= j1;) {
    if (fromMain[wrap(j, N)] >= 0) { j++; continue; }
    let e = j; while (e <= j1 && fromMain[wrap(e, N)] < 0) e++;
    if (j > j0 && e <= j1 && e - j <= 32) {
      const a = wrap(j - 1, N), b = wrap(e, N);
      for (let q = j; q < e; q++) { const w = wrap(q, N), f = (q - j + 1) / (e - j + 1); fromMain[w] = Math.round(fromMain[a] + (fromMain[b] - fromMain[a]) * f); tr.wall[k][w] = tr.wall[k][a] + (tr.wall[k][b] - tr.wall[k][a]) * f; tr.wallType[k][w] = 2; tr.apron[k][w] = 0; tr.surf[k][w] = tr.street ? 3 : 1; tr.esc[k][w] = 0; }
    }
    j = e;
  }
  // no kerb on the pit side where the cars cross between the track and the pit lane (they'd have to drive
  // over it), from a little before the pit lane leaves the track to a little after it joins again
  const kb = k === 0 ? 1 : 2;
  for (let j = j0 - 40; j <= j1 + 40; j++) { const wj = wrap(j, N), p = fromMain[wj]; if (p < 0 || !bar[p] || j < j0 + 60 || j > j1 - 60) tr.kerb[wj] &= ~kb; }
  const frame = (x, z, i) => {
    const dx = x - PX[i], dz = z - PZ[i], along = dx * TX[i] + dz * TZ[i], j = cl(along >= 0 ? i + 1 : i - 1);
    const aj = (x - PX[j]) * TX[j] + (z - PZ[j]) * TZ[j], den = along - aj, t = j !== i && (den > 1e-6 || den < -1e-6) ? Math.max(0, Math.min(1, along / den)) : 0;
    return { lat: (dx * PLX[i] + dz * PLZ[i]) * (1 - t) + ((x - PX[j]) * PLX[j] + (z - PZ[j]) * PLZ[j]) * t, along, y: PY[i] + (PY[j] - PY[i]) * t, s: dist[i] + along };
  };
  const nearestFrom = (x, z, i0, span = 30) => { let best = cl(i0), bd = Infinity; for (let d = -span; d <= span; d++) { const i = cl(i0 + d), q = (PX[i] - x) ** 2 + (PZ[i] - z) ** 2; if (q < bd) { bd = q; best = i; } } return best; };
  const laneOut = gWall != null ? null : half + 17;
  tr.pitRoad = {
    N: M, X: PX, Y: PY, Z: PZ, TX, TZ, LX: PLX, LZ: PLZ, K, slope, dist, len: dist[M - 1], mj, off: PO, bar, hw: hws, wall, wallType: type, kerb: new Uint8Array(M),
    half: 40, run: 0, HW, WALL, side: s, k, tk, gk, fromMain, frame, nearestFrom, wrap: cl,
    limitFrom, limitTo, garages: P.garages, garTrack, doorsT, box: P.box ?? null, fromData: !!P.path,
  };
  // The pit road's surface height at offset o across it (its own left/right, + = left) beside sample i. Its own
  // height, except where it lies over the track's own ground (the tarmac and run-off out to the barrier, at the
  // entry and the exit), where it takes that ground's height exactly, easing back over 6 m beyond. One flat height
  // across the whole width left steps of up to 60 cm where the pit road crossed the track's sloping run-off: in Unity,
  // whose wheels ride whichever surface is higher, a bump going in and a kick coming out.
  {
    const own = Float32Array.from(PY), zone = half + 0.6, ease = 9;
    // (the bits of track near the pit road, in lap order: the pit road may pass more than one part of the track —
    // Spa's pit exit loops round the inside of La Source — and it blends between all of them, so it never jumps)
    const near = []; for (let j = 0; j < N; j++) { for (let i = 0; i < M; i += 3) if ((X[j] - PX[i]) ** 2 + (Z[j] - PZ[i]) ** 2 < 45 * 45) { near.push(j); break; } }
    let dbg = null;
    const rawY = (i, o) => {
      const x = PX[i] + PLX[i] * o, z = PZ[i] + PLZ[i] * o;
      let sw = 0, sy = 0, keep = 1, top = 0;
      const legDone = (b) => {
        if (!b) return;
        const j = b.j, ot = (x - X[j]) * LX[j] + (z - Z[j]) * LZ[j], al = (x - X[j]) * tr.TX[j] + (z - Z[j]) * tr.TZ[j];
        const j2 = wrap(j + (al >= 0 ? 1 : -1), N), ds = Math.hypot(X[j2] - X[j], Z[j2] - Z[j]) || 1, f = Math.min(1, Math.abs(al) / ds);
        const oc = Math.sign(ot) * Math.min(Math.abs(ot), zone), ty = tr.yAt(j, oc) * (1 - f) + tr.yAt(j2, oc) * f;
        if (!Number.isFinite(ty) || Math.abs(ty - own[i]) > 3) return;                  // (another level of the track, e.g. over a bridge)
        const a = Math.min(1, Math.max(0, (Math.abs(ot) - zone) / ease)), w = 1 - a * a * (3 - 2 * a);
        const wt = w / (1.02 - w); sw += wt; sy += wt * ty; keep *= 1 - w; top = Math.max(top, w);
        if (dbg) dbg.push({ j, ot, al, f, ty, w });           // (on a leg's tarmac (w = 1) that leg's height wins outright)
      };
      // each part of the track it passes: the nearest point of each stretch where the distance dips (both legs of a hairpin)
      const lim = (zone + ease + 2) ** 2, cand = [];
      for (let n = 0; n < near.length; n++) {
        const j = near[n], d = (X[j] - x) ** 2 + (Z[j] - z) ** 2;
        const dp = n > 0 && near[n - 1] === j - 1 ? (X[j - 1] - x) ** 2 + (Z[j - 1] - z) ** 2 : Infinity;
        const dn = n + 1 < near.length && near[n + 1] === j + 1 ? (X[j + 1] - x) ** 2 + (Z[j + 1] - z) ** 2 : Infinity;
        if (d < lim && d <= dp && d < dn) cand.push({ j, d });
      }
      // (two dips a few metres apart are the same bit of track — its line wobbles round the inside of a bend —
      // and counting it twice made the height jump between them: only the nearer is kept)
      for (const c of cand) if (!cand.some((e) => e !== c && Math.abs(e.j - c.j) < 25 && (e.d < c.d || (e.d === c.d && e.j < c.j)))) legDone(c);
      cand.length = 0;
      // (between the legs, the one it's on wins outright; between the track and its own height, an even blend: the
      // own height counts for (1 - w) of each leg, so a ramp down to a lower track spreads over the whole 9 m)
      if (sw <= 0) return [own[i], 0];
      return [(sy / sw) * (1 - keep) + own[i] * keep, top];
    };
    // Then smoothed along the pit road (±8 samples), except on the track's own tarmac, where it must stay exactly the
    // track's height: where the pit road comes down to (or up from) a track at another height, the blend above bent
    // the surface sharply at either end of the ramp (Spa's exit: a 15% drop between two flat bits, a jolt at 80 km/h).
    // Worked out on a grid across the road (every 0.5 m) the first time each sample is asked for.
    const OS = 0.5, OMAX = 60, NO = Math.round((2 * OMAX) / OS) + 1, SM = 8, rows = new Array(M), cells = new Array(M);
    const row = (i) => rows[i] ?? (rows[i] = (() => { const a = new Float32Array(NO * 2); for (let n = 0; n < NO; n++) { const [y, w] = rawY(i, -OMAX + n * OS); a[2 * n] = y; a[2 * n + 1] = w; } return a; })());
    const cell = (i) => cells[i] ?? (cells[i] = (() => {
      const out = new Float32Array(NO), r0 = row(i), nb = []; for (let d = -SM; d <= SM; d++) if (i + d >= 0 && i + d < M) nb.push([row(i + d), SM + 1 - Math.abs(d)]);
      for (let n = 0; n < NO; n++) {
        let sm = 0, sw = 0; for (const [r, wt] of nb) { sm += wt * r[2 * n]; sw += wt; } sm /= sw;
        const q = Math.min(1, Math.max(0, (r0[2 * n + 1] - 0.97) / 0.03)), qq = q * q * (3 - 2 * q);
        out[n] = sm + (r0[2 * n] - sm) * qq;
      }
      return out;
    })());
    const groundY = (i, o) => {
      i = cl(Math.round(i)); const f = (Math.max(-OMAX, Math.min(OMAX, o)) + OMAX) / OS, n0 = Math.min(NO - 2, Math.floor(f)), t = f - n0, c = cell(i);
      return c[n0] + (c[n0 + 1] - c[n0]) * t;
    };
    tr.pitRoad.groundY = groundY;
    tr.pitRoad._raw = (i, o) => { dbg = []; const r = rawY(i, o); const d = dbg; dbg = null; return { r, legs: d }; }; // (for checking: scripts/race-dev)
    for (let i = 0; i < M; i++) PY[i] = groundY(i, 0);
    for (let i = 0; i < M; i++) { const a = cl(i - 1), b = cl(i + 1); slope[i] = (PY[b] - PY[a]) / Math.max(0.1, dist[b] - dist[a]); }
  }
  // No other part of the track's barriers may stand in the pit lane: at the end of an escape road or a wide run-off the
  // barrier ran straight across the lane (Montreal and Spielberg, on the way in). There it comes in to this side of it.
  for (const kk of [0, 1]) {
    const lim = new Float32Array(N).fill(1e9), sg = kk === 0 ? 1 : -1; let any = false;
    for (let i = 0; i < N; i++) {
      if (kk === k && fromMain[i] >= 0) continue;
      for (let o = half + 1; o < tr.wall[kk][i] + 1.6; o += 0.5) {
        const x = X[i] + LX[i] * o * sg, z = Z[i] + LZ[i] * o * sg; let hit = false;
        for (let p = 0; p < M && !hit; p++) { const dx = PX[p] - x, dz = PZ[p] - z; if (dx * dx + dz * dz < (hws[p] + 1.2) ** 2 && Math.abs(PY[p] - Y[i]) < 3) hit = true; else { const d = Math.sqrt(dx * dx + dz * dz); if (d > 12) p += Math.floor(d - 10); } }
        if (hit) { lim[i] = Math.max(half + 1.1, o - 1.2); any = true; break; }
      }
    }
    if (!any) continue;
    const w = tr.wall[kk]; for (let i = 0; i < N; i++) { let v = w[i]; for (let d = -30; d <= 30; d++) v = Math.min(v, lim[wrap(i + d, N)] + Math.abs(d) * 0.7); if (v < w[i]) { w[i] = v; tr.apron[kk][i] = Math.min(tr.apron[kk][i], Math.max(0, v - half - 1.6)); if (tr.esc[kk][i] && v - tr.esc[kk][i] < 5.5) tr.esc[kk][i] = 0; } }
  }
  // the simple description scenery placement uses (how far out from the track the pit buildings reach)
  let reach = 0; for (let i = 0; i < M; i++) if (inG(mj[i])) reach = Math.max(reach, PO[i] + wall[gk][i]);
  tr.pit = { side: s, k, from: Math.min(...mj), to: Math.max(...mj), garages: P.garages, wallOff: half + 3, laneIn: half + 3 + WALL, laneOut: laneOut ?? (reach || half + 17) };
}

// The fastest speed (m/s) the car can take at each sample, from the corner's curvature and the car's
// grip envelope (lateral = a0 + a1·v²), then limited by how hard it can accelerate and brake.
// Used by the AI drivers and the lap simulator.
export function speedProfile(tr, env, margin = 0.92) {
  const { N, K } = tr, v = new Float32Array(N);
  for (let i = 0; i < N; i++) {
    let kk = 0; for (let w = -6; w <= 6; w++) kk = Math.max(kk, Math.abs(K[tr.wrap(i + w)]));
    const den = kk - margin * env.a1;
    v[i] = den <= 0 ? env.vmax : Math.min(env.vmax, Math.sqrt((margin * env.a0) / den));
  }
  const step = (i) => tr.dist[(i + 1) % N] - tr.dist[i] + (i === N - 1 ? tr.len : 0) || 1;
  for (let pass = 0; pass < 3; pass++) {
    for (let i = 1; i <= N; i++) { const j = i % N, k = i - 1; v[j] = Math.min(v[j], Math.sqrt(v[k] ** 2 + 2 * env.accel(v[k]) * step(k))); }
    for (let i = N - 1; i >= 0; i--) { const j = (i + 1) % N; v[i] = Math.min(v[i], Math.sqrt(v[j] ** 2 + 2 * env.brake(v[j]) * margin * step(i))); }
  }
  return v;
}

// A racing line: bend a flexible strip as little as possible inside the track edges (the
// minimum-curvature line drivers use: wide on entry, clip the apex, wide on exit).
export function racingLine(tr, margin = 1.3) {
  const { N, X, Z, LX, LZ } = tr, lim = tr.half - margin, off = new Float32Array(N);
  const qx = new Float32Array(N), qz = new Float32Array(N);
  const upd = () => { for (let i = 0; i < N; i++) { qx[i] = X[i] + LX[i] * off[i]; qz[i] = Z[i] + LZ[i] * off[i]; } };
  // The line that bends the least: the sum of (bend² × length) over the lap, as small as the road's width allows. It goes in wide, clips the
  // inside and runs out wide. First with few points far apart, then with more and more between them. (The bend is measured over the line's own
  // length: round a hairpin the inside is far shorter than the middle of the road, and a line that hugged it used to pass for a good one.)
  for (const [s, iters] of [[32, 500], [16, 400], [8, 300], [4, 160]]) {
    const M = Math.round(N / s), at = Array.from({ length: M }, (_, k) => Math.round((k * N) / M) % N), o = Float64Array.from(at, (i) => off[i]), x = new Float64Array(M), z = new Float64Array(M);
    for (let k = 0; k < M; k++) { x[k] = X[at[k]] + LX[at[k]] * o[k]; z[k] = Z[at[k]] + LZ[at[k]] * o[k]; }
    // the vector of the bend at b (between a and c), times the root of the length it stands for
    const B = [0, 0], bend = (a, b, c) => { const ax = x[b] - x[a], az = z[b] - z[a], cx = x[c] - x[b], cz = z[c] - z[b], la = Math.sqrt(ax * ax + az * az) + 1e-3, lc = Math.sqrt(cx * cx + cz * cz) + 1e-3, w = Math.sqrt(2 / (la + lc)); B[0] = (cx / lc - ax / la) * w; B[1] = (cz / lc - az / la) * w; };
    for (let it = 0; it < iters; it++) for (let q = 0; q < M; q++) {
      const k = it % 2 ? M - 1 - q : q, a = (k + M - 1) % M, a2 = (k + M - 2) % M, c = (k + 1) % M, c2 = (k + 2) % M, i = at[k], h = 0.05, x0 = x[k], z0 = z[k]; let g = 0, H = 1e-9;
      for (const [p, b, n] of [[a2, a, k], [a, k, c], [k, c, c2]]) { bend(p, b, n); const e0 = B[0], e1 = B[1]; x[k] = x0 + LX[i] * h; z[k] = z0 + LZ[i] * h; bend(p, b, n); x[k] = x0; z[k] = z0; const d0 = (B[0] - e0) / h, d1 = (B[1] - e1) / h; g += e0 * d0 + e1 * d1; H += d0 * d0 + d1 * d1; }
      o[k] = Math.max(-lim, Math.min(lim, o[k] - Math.max(-1, Math.min(1, (1.5 * g) / H)))); x[k] = X[i] + LX[i] * o[k]; z[k] = Z[i] + LZ[i] * o[k];
    }
    // the points between: a smooth curve through them
    for (let k = 0; k < M; k++) { const i0 = at[k], n = (at[(k + 1) % M] - i0 + N) % N || N, p0 = o[(k + M - 1) % M], p1 = o[k], p2 = o[(k + 1) % M], p3 = o[(k + 2) % M]; for (let m = 0; m < n; m++) { const t = m / n, v = 0.5 * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t * t * t); off[(i0 + m) % N] = Math.max(-lim, Math.min(lim, v)); } }
  }
  // light smoothing so the line has no kinks
  for (let pass = 0; pass < 2; pass++) { const c = Float32Array.from(off); for (let i = 0; i < N; i++) { let a = 0; for (let k = -2; k <= 2; k++) a += c[tr.wrap(i + k)]; off[i] = Math.max(-lim, Math.min(lim, a / 5)); } }
  upd();
  const K = new Float32Array(N);
  for (let i = 0; i < N; i++) {
    const w = 8, a = tr.wrap(i - w), b = tr.wrap(i + w), c = i;
    const t1x = qx[c] - qx[a], t1z = qz[c] - qz[a], t2x = qx[b] - qx[c], t2z = qz[b] - qz[c];
    K[i] = Math.atan2(t1x * t2z - t1z * t2x, t1x * t2x + t1z * t2z) / (Math.hypot(t1x, t1z) / 2 + Math.hypot(t2x, t2z) / 2);
  }
  return { off, x: qx, z: qz, K };
}
