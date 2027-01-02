// Where each team's stand on the pit wall is, for Unity: into <circuit>.track.json as "stands", 6 numbers a team (cm, and the
// way it faces in hundredths of a radian): x, y, z, ry, how high the wall is (0: no wall there, so no stand), and how far trackaudit/stands.py moved it. Run: node scripts/unity/stands.mjs [circuits…]
import { readFileSync, writeFileSync, existsSync } from "node:fs";
const ROOT = new URL("../../", import.meta.url).pathname, D = ROOT + "public/data/"; const { CIRCUITS, buildTrack } = await import(ROOT + "public/race/trackdata.js");
const J = (f) => { try { return JSON.parse(readFileSync(f)); } catch { return null; } };
for (const id of process.argv.slice(2).length ? process.argv.slice(2) : Object.keys(CIRCUITS)) {
  const cfg = CIRCUITS[id], f = `${ROOT}unity/com.racelimit.game/Tracks/${cfg.slug}/${cfg.slug}.track.json`; if (!existsSync(f)) { console.log("no file", f); continue; }
  const text = readFileSync(f, "utf8"), d = JSON.parse(text), tr = buildTrack(J(D + "tracks/" + cfg.slug + ".json"), cfg, J(D + "race/" + cfg.slug + ".json"), J(D + "map/" + cfg.slug + ".json")), R = tr.pitRoad; if (!R || !d.boxes) { console.log(cfg.slug, "no pits"); continue; }
  const out = []; let none = 0, far = 0; const garTrack = (cfg.garages ?? cfg.pit?.garages) === "track";
  for (const b of d.boxes) {
    let i = 0, bd = 1e9; for (let k = 0; k < R.X.length; k++) { const q = (R.X[k] - b.x) ** 2 + (R.Z[k] - b.z) ** 2; if (q < bd) { bd = q; i = k; } }
    const g = Math.sign((b.x - R.X[i]) * R.LX[i] + (b.z - R.Z[i]) * R.LZ[i]); let o = garTrack ? -g * R.wall[R.gk][i] : -g * R.hw[i], has = garTrack || R.bar[i]; if (!has) none++; far = Math.max(far, Math.sqrt(bd));
    const x = R.X[i] + R.LX[i] * o, z = R.Z[i] + R.LZ[i] * o, ry = Math.atan2(g * R.LX[i], g * R.LZ[i]); out.push(Math.round(x * 100), Math.round(R.Y[i] * 100), Math.round(z * 100), Math.round(ry * 100), has ? (garTrack ? 100 : 110) : 0, 0);
  }
  console.log(cfg.slug.padEnd(20), garTrack ? "garages on the track side" : "", "without a wall:", none, " box to the lane's middle:", far.toFixed(1), " hw", [...new Set(d.boxes.map((b) => 0))].length && R.hw[Math.floor(R.hw.length / 2)]);
  const rest = text.replace(/,"stands":\[[^\]]*\]/, ""); writeFileSync(f, rest.replace(/\}\s*$/, `,"stands":[${out.join(",")}]}`));
}
