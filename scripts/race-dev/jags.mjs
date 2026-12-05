// Zigzags left in each circuit's centre line (a sample turning one way and the next the other, sharply).
//   node scripts/race-dev/jags.mjs spa miami …     (needs the local server)
import { chromium } from "playwright";
const BASE = process.env.BASE || "http://localhost:8791/", b = await chromium.launch();
for (const id of process.argv.slice(2)) {
  const p = await b.newPage();
  await p.goto(`${BASE}race/index.html?track=${id}&place=0&speed=0&cam=chase`);
  await p.waitForFunction(() => window.__race && document.getElementById("loading").hidden, null, { timeout: 240000 });
  console.log(id, await p.evaluate(() => {
    const { X, Z, N } = window.__race.tr, w = (i) => ((i % N) + N) % N, t = [];
    for (let i = 0; i < N; i++) { const a = w(i - 1), c = w(i + 1); let d = Math.atan2(X[c] - X[i], Z[c] - Z[i]) - Math.atan2(X[i] - X[a], Z[i] - Z[a]); while (d > Math.PI) d -= 2 * Math.PI; while (d < -Math.PI) d += 2 * Math.PI; t.push(d); }
    const j = []; for (let i = 0; i < N; i++) { const n = t[w(i + 1)]; if (Math.abs(t[i]) > 0.06 && Math.sign(n) !== Math.sign(t[i]) && Math.abs(n) > 0.03) j.push(i); }
    return "jags " + j.length + " " + j.slice(0, 10).join(",") + "  max turn/m " + (Math.max(...t.map(Math.abs)) * 57.3).toFixed(1) + "°";
  }));
  await p.close();
}
await b.close();
