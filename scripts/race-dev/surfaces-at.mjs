// Which pieces of the web game's circuit lie under a point, and at what height (finds overlapping surfaces).
//   node scripts/race-dev/surfaces-at.mjs spa x,z [x,z ...]     (needs the local server, as for the Unity export)
import { chromium } from "playwright";
const [id, ...pts] = process.argv.slice(2), BASE = process.env.BASE || "http://localhost:8791/";
const b = await chromium.launch(), p = await b.newPage();
await p.goto(`${BASE}race/index.html?track=${id}&place=0&speed=0&cam=chase`);
await p.waitForFunction(() => window.__race && window.__circuit && document.getElementById("loading").hidden, null, { timeout: 240000 });
const out = await p.evaluate(async (pts) => {
  const THREE = await import("three"), G = window.__circuit, rc = new THREE.Raycaster(); G.updateMatrixWorld(true);
  return pts.map((s) => { const [x, z] = s.split(",").map(Number); rc.set(new THREE.Vector3(x, 200, z), new THREE.Vector3(0, -1, 0));
    return s + ": " + rc.intersectObject(G, true).filter((h) => (h.object.material?.name || "").startsWith("rl_ground")).map((h) => `${h.point.y.toFixed(2)} ${h.object.material.name} ${h.object.name || "(unnamed)"} ${h.object.geometry.userData?.what ?? ""}`).join(" | "); });
}, pts);
console.log(out.join("\n")); await b.close();
