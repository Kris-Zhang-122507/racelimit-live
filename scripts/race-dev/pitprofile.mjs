// How sharply the pit road's surface bends up or down along it (the web game's tr.pitRoad.groundY), on every
// circuit: the biggest change of slope between neighbouring samples, as cm over half a metre (as groundprobe.py
// reports bumps). Over ~4 cm a car feels it; over 8 it can be thrown.
//   node scripts/race-dev/pitprofile.mjs [ids…]     (needs the local server)
import { chromium } from "playwright";
import { readFileSync } from "node:fs";
const BASE = process.env.BASE || "http://localhost:8791/";
const all = ["spa","monza","silverstone","monte-carlo","suzuka","zandvoort","melbourne","shanghai","miami","montreal","catalunya","spielberg","hungaroring","madring","baku","kuala-lumpur","singapore","austin","mexico-city","interlagos","las-vegas","lusail","yas-marina-circuit","sakhir","jeddah"];
const ids = process.argv.slice(2).length ? process.argv.slice(2) : all, b = await chromium.launch();
let worst = 0;
for (const id of ids) {
  const p = await b.newPage();
  await p.goto(`${BASE}race/index.html?track=${id}&place=0&speed=0&cam=chase`);
  await p.waitForFunction(() => window.__race && document.getElementById("loading").hidden, null, { timeout: 240000 });
  const r = await p.evaluate(() => {
    const R = window.__race.tr.pitRoad; if (!R?.groundY) return null;
    let best = { c: 0 };
    for (const o of [-1.5, 0, 1.5]) for (let i = 1; i < R.N - 1; i++) {
      const d0 = R.dist[i] - R.dist[i - 1], d1 = R.dist[i + 1] - R.dist[i]; if (d0 < 0.05 || d1 < 0.05) continue;
      const a = R.groundY(i - 1, o), m = R.groundY(i, o), c = R.groundY(i + 1, o), k = ((c - m) / d1 - (m - a) / d0) * 0.5 * 100;
      if (Math.abs(k) > Math.abs(best.c)) best = { c: k, at: R.dist[i], o, of: R.len };
    }
    return best;
  });
  await p.close();
  if (!r) { console.log(id.padEnd(20), "no pit road"); continue; }
  worst = Math.max(worst, Math.abs(r.c));
  console.log(id.padEnd(20), "sharpest bend", r.c.toFixed(1).padStart(5), "cm at", r.at.toFixed(0), "m of", r.of.toFixed(0), "offset", r.o);
}
console.log("worst", worst.toFixed(1), "cm"); await b.close();
