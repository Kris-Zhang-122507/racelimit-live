// Several pictures of a circuit from one load: node look.mjs <id> 'name|where|height|back|ahead' …
// where = "p:<pit road sample>[@offset]" or "t:<track sample>[@metres to the left]". "ahead" 0 looks straight down.
import { chromium } from "playwright";
const O = process.env.OUT || "shots"; (await import("node:fs")).mkdirSync(O, { recursive: true });
const [id, ...specs] = process.argv.slice(2);
const b = await chromium.launch({ executablePath: process.env.CHROMIUM || "/opt/pw-browsers/chromium", args: ["--headless=new", "--use-angle=swiftshader", "--enable-unsafe-swiftshader", "--ignore-gpu-blocklist"] });
const p = await b.newPage({ viewport: { width: +(process.env.W || 1120), height: +(process.env.H || 630) } });
p.on("pageerror", (e) => console.log("ERR", e.message));
await p.goto(`${process.env.BASE || "http://localhost:8791/"}race/index.html?track=${id}&place=0&speed=0&cam=chase&eye=0,5,0,0,0`);
await p.waitForFunction(() => window.__race && document.getElementById("loading").hidden, null, { timeout: 240000 });
await p.addStyleTag({ content: "body > *:not(canvas) { visibility: hidden !important } canvas { visibility: visible !important }" });
for (const spec of specs) {
  const [name, where, h = "6", back = "20", ahead = "30"] = spec.split("|");
  await p.evaluate(([where, h, bk, ah]) => {
    const { c, tr } = window.__race, P = where[0] === "p" ? tr.pitRoad : tr, [ti, lo = "0"] = where.slice(2).split("@"), i = P.wrap(+ti), o = +lo;
    const x = P.X[i] + P.LX[i] * o, y = P.Y[i], z = P.Z[i] + P.LZ[i] * o, tx = P.TX[i], tz = P.TZ[i];
    const cx = x - tx * bk, cz = z - tz * bk, f = ah || 0.5; window.__eye = [cx - c.x, y + h - c.y, cz - c.z, x + tx * f - c.x, z + tz * f - c.z];
  }, [where, +h, +back, +ahead]);
  const f0 = await p.evaluate(() => window.__race.frames ?? 0), tw = Date.now();
  while ((await p.evaluate(() => window.__race.frames ?? 0)) < f0 + 3 && Date.now() - tw < 60000) await p.waitForTimeout(200);
  await p.screenshot({ path: `${O}/${name}.jpg`, type: "jpeg", quality: 88, timeout: 240000 }); console.log(name);
}
await b.close();
