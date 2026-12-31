// The real skyline round each circuit, for the Unity version: every tall or large building in the OpenStreetMap data
// (data/race-osm) that race-align.mjs left out for being too far off, with its real outline, height, parts and colour, in the
// track's own coordinates. Also the numbers that turn a latitude and longitude into those coordinates, for the landmarks
// (public/race/landmarks.js), worked out from the buildings that are in both files.
// Writes public/data/race-skyline/<slug>.json. Run: node scripts/race-skyline.mjs [slugs…]    © OpenStreetMap contributors, ODbL.
import { readFileSync, writeFileSync, mkdirSync, readdirSync } from "node:fs";
import { shores } from "./race-water.mjs";
const ROOT = new URL("../", import.meta.url).pathname, OUT = ROOT + "public/data/race-skyline/"; mkdirSync(OUT, { recursive: true });
const { CIRCUITS, buildTrack } = await import(ROOT + "public/race/trackdata.js"), only = process.argv.slice(2), r1 = (v) => Math.round(v * 10) / 10;
const area = (P) => { let a = 0; for (let i = 0, j = P.length - 1; i < P.length; j = i++) a += (P[j][0] + P[i][0]) * (P[j][1] - P[i][1]); return Math.abs(a / 2); }, mid = (P) => [P.reduce((s, p) => s + p[0], 0) / P.length, P.reduce((s, p) => s + p[1], 0) / P.length];
const inside = (x, y, P) => { let q = false; for (let i = 0, j = P.length - 1; i < P.length; j = i++) { const [a, b] = P[i], [c, d] = P[j]; if (b > y !== d > y && x < ((c - a) * (y - b)) / (d - b) + a) q = !q; } return q; };
const H = { house: 7, detached: 7, semidetached_house: 7, terrace: 9, bungalow: 4.5, apartments: 21, residential: 15, commercial: 16, office: 26, retail: 9, supermarket: 8, industrial: 10, warehouse: 11, hotel: 32, hospital: 24, school: 10, university: 16, church: 16, stadium: 28, grandstand: 14, roof: 5, garage: 3, garages: 3, shed: 3 };
for (const cfg of Object.values(CIRCUITS)) {
  const slug = cfg.slug; if (only.length && !only.includes(slug)) continue;
  const osm = JSON.parse(readFileSync(`${ROOT}data/race-osm/${slug}.json`)), world = JSON.parse(readFileSync(`${ROOT}public/data/race-world/${slug}.json`)); let real = null; try { real = JSON.parse(readFileSync(`${ROOT}public/data/race/${slug}.json`)); } catch {}
  const tr = buildTrack(JSON.parse(readFileSync(`${ROOT}public/data/tracks/${slug}.json`)), { ...cfg, noEscape: true }, real);
  // the fit: rotation and scale are written down; the shift is where most of the buildings in both files agree
  let th = (world.fit.rot * Math.PI) / 180, s = world.fit.scale; const rot = ([e, n], a = th, k = s) => { const c = Math.cos(a), q = Math.sin(a), v = -n; return [k * (c * e - q * v), k * (q * e + c * v)]; };
  const bySig = new Map(); for (const b of osm.buildings) { const k = b.p.length; (bySig.get(k) ?? bySig.set(k, []).get(k)).push([area(b.p), b]); }
  const pairs = []; for (const w of world.buildings) { const a = area(w.p) / (s * s); if (a < 150) continue; const c = (bySig.get(w.p.length) ?? []).filter(([q]) => Math.abs(q - a) < a * .004); if (c.length === 1) pairs.push([mid(c[0][1].p), mid(w.p)]); }
  const shifts = pairs.map(([o, w]) => { const r = rot(o); return [w[0] - r[0], w[1] - r[1]]; }), med = (l) => l.slice().sort((a, b) => a - b)[l.length >> 1]; let tx = med(shifts.map((q) => q[0])), tz = med(shifts.map((q) => q[1]));
  // (then all of it once more from the pairs that agree: the written rotation is rounded)
  const good = pairs.filter((p, i) => Math.hypot(shifts[i][0] - tx, shifts[i][1] - tz) < 12); if (good.length > 5) { const A = good.map((g) => g[1]), B = good.map(([o]) => [o[0], -o[1]]), ma = mid(A), mb = mid(B); let xx = 0, xy = 0, ss = 0; A.forEach((a, i) => { const bx = B[i][0] - mb[0], by = B[i][1] - mb[1], ax = a[0] - ma[0], ay = a[1] - ma[1]; xx += bx * ax + by * ay; xy += bx * ay - by * ax; ss += bx * bx + by * by; }); th = Math.atan2(xy, xx); s = Math.hypot(xx, xy) / ss; const r = rot([mb[0], -mb[1]]); tx = ma[0] - r[0]; tz = ma[1] - r[1]; }
  const W = (p) => { const r = rot(p); return [r[0] + tx, r[1] + tz]; }, err = good.length ? med(good.map(([o, w]) => { const q = W(o); return Math.hypot(q[0] - w[0], q[1] - w[1]); })) : NaN;
  const P = []; for (let i = 0; i < tr.N; i += 8) P.push([tr.X[i], tr.Z[i]]); const dist = (x, z) => { let d = 1e18; for (const [a, b] of P) d = Math.min(d, (a - x) ** 2 + (b - z) ** 2); return Math.sqrt(d); };
  const have = world.buildings.map((b) => mid(b.p)), cell = new Map(); for (const c of have) { const k = Math.floor(c[0] / 20) + "," + Math.floor(c[1] / 20); (cell.get(k) ?? cell.set(k, []).get(k)).push(c); }
  const known = (x, z) => { for (let a = -1; a <= 1; a++) for (let b = -1; b <= 1; b++) for (const c of cell.get(Math.floor(x / 20) + a + "," + (Math.floor(z / 20) + b)) ?? []) if (Math.hypot(c[0] - x, c[1] - z) < 6) return true; return false; };
  // an outline that's drawn again in parts (a tower on its base) goes, and its parts stay
  const parts = osm.buildings.filter((b) => b.part), L = [], names = {};
  for (const b of osm.buildings) {
    const a = area(b.p), m = mid(b.p), c = W(m); if (b.name && (a > 300 || b.h)) names[b.name] ??= { p: b.p.map((q) => W(q).map(r1)), h: b.h ?? null }; if (a < 40) continue;
    const d = dist(c[0], c[1]); if (d < 70 || known(c[0], c[1])) continue;
    if (!b.part && parts.length) { let q = 0; for (const p of parts) { const pm = mid(p.p); if (Math.abs(pm[0] - m[0]) < 200 && Math.abs(pm[1] - m[1]) < 200 && inside(pm[0], pm[1], b.p)) q += area(p.p); } if (q > a * .4) continue; }
    const v = Math.abs(Math.sin(m[0] * 12.9898 + m[1] * 78.233) * 43758.5453) % 1, h = b.h ?? (H[b.b] ?? (a < 80 ? 4 : a < 350 ? 8 : 13)) * (.8 + v * .4), score = ((h - (b.mh ?? 0)) * Math.sqrt(a)) / (d + 150); if (h < 5 && d > 250) continue;
    const o = { p: b.p.map((q) => W(q).map(r1)), h: r1(h) }; if (b.mh) o.mh = r1(b.mh); if (b.c) o.c = b.c; if (b.roof && b.roof !== "flat") o.r = b.roof; if (b.b) o.b = b.b; if (b.name) o.n = b.name; L.push([score + (h > 60 ? 9 : 0), o]);
  }
  L.sort((a, b) => b[0] - a[0]); const out = { slug, center: osm.center, fit: [th, s, tx, tz], buildings: L.slice(0, 2400).map((q) => q[1]), names, ...(slug === "monza" ? { banking: osm.roads.filter((r) => /Sopraelevata/.test(r.name ?? "")).map((r) => r.p.map((q) => W(q).map(r1))) } : {}), attribution: osm.attribution };
  writeFileSync(`${OUT}${slug}.json`, JSON.stringify(out));
  // the water traced by hand (race-water.mjs) goes into the circuit's own map, in the track's coordinates, once it's sure to be clear of the track
  const hand = shores(slug).map((w) => { const k = Math.cos((osm.center[0] * Math.PI) / 180) * 111320, p = w.ll.map(([la, lo]) => W([(lo - osm.center[1]) * k, (la - osm.center[0]) * 110574]).map(r1)); let d = 1e9; for (const [x, z] of P) { if (inside(x, z, p)) throw new Error(slug + ": the track is in the water"); for (let i = 0, j = p.length - 1; i < p.length; j = i++) { const [a, b] = p[j], ex = p[i][0] - a, ez = p[i][1] - b, t = Math.max(0, Math.min(1, ((x - a) * ex + (z - b) * ez) / (ex * ex + ez * ez || 1))); d = Math.min(d, Math.hypot(a + ex * t - x, b + ez * t - z)); } } console.log("   water", Math.round(area(p) / 1e4), "ha,", d.toFixed(0), "m from the middle of the track"); return { k: "water", hand: w.far ? 2 : 1, p }; });
  if (hand.length || world.areas.some((a) => a.hand)) { world.areas = world.areas.filter((a) => !a.hand).concat(hand); writeFileSync(`${ROOT}public/data/race-world/${slug}.json`, JSON.stringify(world)); }
  console.log(slug.padEnd(20), "pairs", good.length, "off by", err.toFixed(2), "m |", L.length, "->", out.buildings.length, "buildings", (JSON.stringify(out).length / 1e3).toFixed(0) + " kB");
}
