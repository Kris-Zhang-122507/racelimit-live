// A circuit as the game builds it, in Node: const tr = await track("monte-carlo")
import { readFileSync } from "node:fs";
const ROOT = new URL("../../", import.meta.url).pathname, R = ROOT + "public/race/", D = ROOT + "public/data/";
const read = (f) => { try { return JSON.parse(readFileSync(f, "utf8")); } catch { return null; } };
export const { CIRCUITS, buildTrack } = await import(R + "trackdata.js?" + Date.now());
export const track = (id, cfg = CIRCUITS[id]) => buildTrack(read(D + "tracks/" + cfg.slug + ".json"), cfg, read(D + "race/" + cfg.slug + ".json"), read(D + "race-world/" + cfg.slug + ".json"));
