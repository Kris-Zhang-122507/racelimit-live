// A circuit as it looks in Unity, near enough to judge the pictures by: loads the exported .glb in three.js, puts the RL_HD
// pictures on by the rules read out of RLLook.cs, the circuit's RL_Sky sky with its light, and the trees and grass that
// RLTrees and RLGrass grow (preview-page.js).
//   THREE_EX=… node preview.mjs <Tracks folder> <package's Runtime folder> <slug> <out> 'name|track sample[@m left]|height|back|ahead[|fov[|m left it looks at|height it looks at]]' …
//   WX=<file> weather, VEL=x,y,z how fast the camera goes (m/s), for the rain
//   NIGHT=1 the night · ULTRA=1 moving cloud and bumpy gravel · SKY=<name> another sky · PLANTS=0 no trees or grass · W, H the size
import { chromium } from "playwright"; import { readFileSync, existsSync, mkdirSync } from "node:fs";
const [TR, RT, slug, out, ...cams] = process.argv.slice(2), EX = process.env.THREE_EX, ROOT = new URL("../../../", import.meta.url).pathname, HD = RT + "/Resources/RL_HD"; mkdirSync(out, { recursive: true });
const W = +(process.env.W || 1280), H = +(process.env.H || 720), night = process.env.NIGHT ? 1 : 0, f = "text/javascript";
// ---- what RLLook, RLSky, RLTrees and RLGrass say ----
const src = (n) => readFileSync(`${RT}/${n}.cs`, "utf8"), look = src("RLLook"), skyCs = src("RLSky"), num = (s) => +s.replace("f", ""), col = (s) => { const m = /new Color\(([^)]*)\)/.exec(s); return m ? m[1].split(",").map(num).slice(0, 3) : [1, 1, 1]; };
const cols = (t, re) => { const m = re.exec(t); return [...m[1].matchAll(/new Color\([^)]*\)/g)].map((q) => col(q[0])); };
const surfaces = [];
for (const line of look.split("\n")) { const names = [...line.matchAll(/mat\.StartsWith\("([^"]+)"\)/g)].map((m) => m[1]); if (!names.length || !line.includes("new Surf(")) continue;
  const S = [...line.matchAll(/new Surf\("(\w+)", "(\w+)", ([\d.]+)f, ([\d.]+)f, ([\d.]+)f, ([\d.]+)f, ([\d.]+)f, ((?:w|new Color\([^)]*\)|sandy \? new Color\([^)]*\)))/g)].map((m) => ({ tex: m[1], det: m[2], tile: +m[3], close: +m[4], strong: +m[5], bump: +m[6], smooth: +m[7], tint: m[8].startsWith("sandy") && !["zandvoort", "lusail", "sakhir", "jeddah"].includes(slug) ? [1, 1, 1] : col(m[8]), shine: existsSync(`${HD}/${m[1]}_s.png`), wall: line.includes("s.wall = true"), own: line.includes("s.own = true"), metal: +(/s\.metal = ([\d.]+)f/.exec(line)?.[1] ?? 0) }));
  for (const mat of names) if (S.length === 2) surfaces.push({ mat, sandy: true, ...S[0] }, { mat, sandy: false, ...S[1] }); else surfaces.push({ mat, ...S[0] }); }
const pairs = Object.fromEntries([...skyCs.split("Night = new")[night].matchAll(/\{ "([\w-]+)", "(\w+)" \}/g)].map((m) => [m[1], m[2]])), skies = JSON.parse(readFileSync(`${RT}/Resources/RL_Sky/skies.json`)).skies, name = process.env.SKY || pairs[slug] || (night ? "night_clear" : "cumulus");
const trees = src("RLTrees"), grass = src("RLGrass"), greens = /Color\[\] greens = sandy \? new\[\] \{(.*?)\} : new\[\] \{(.*?)\};/, G = greens.exec(trees), T3 = (s) => [...s.matchAll(/new Color\([^)]*\)/g)].map((q) => col(q[0])), tc = /Color c = dune \? (new Color\([^)]*\)) : (new Color\([^)]*\))/.exec(grass);
const ghosts = [...src("RLLights").matchAll(/new Ghost\(([^)]*)\)/g)].map((m) => m[1].split(",").map(parseFloat));
const rules = { ghosts, surfaces, sky: skies.find((s) => s.name === name), exposure: num(/postExposure\.Override\(([\d.-]+f)\)/.exec(look)[1]), greensSandy: T3(G[1]), greens: T3(G[2]), firs: cols(trees, /Color\[\] firs = \{(.*?)\};/), tuftDune: col(tc[1]), tuft: col(tc[2]), grassDensity: +/g == 2 \? ([\d.]+)f : [\d.]+f\) \* \(dune/.exec(grass)[1], tuftHeight: +/HEIGHT = ([\d.]+)f/.exec(grass)[1], fronds: +/far \? 7 : (\d+);/.exec(trees)[1] };
const b = await chromium.launch({ executablePath: "/opt/pw-browsers/chromium", args: ["--headless=new", "--use-angle=swiftshader", "--enable-unsafe-swiftshader", "--ignore-gpu-blocklist"] }), p = await b.newPage({ viewport: { width: W, height: H } });
p.on("pageerror", (e) => console.log("ERR", e.message)); p.on("console", (m) => { if (m.type() === "error" || m.type() === "log") console.log(m.text().slice(0, 300)); });
await p.route("http://x/**", (r) => { const u = decodeURIComponent(new URL(r.request().url()).pathname), file = (n, t) => existsSync(n) ? r.fulfill({ body: readFileSync(n), contentType: t }) : r.fulfill({ status: 404, body: "" });
  if (u === "/t.glb") return file(`${TR}/${slug}/${slug}.glb`, "model/gltf-binary");
  if (u === "/t.json") return file(`${TR}/${slug}/${slug}.track.json`, "application/json");
  if (u === "/look.json") return r.fulfill({ body: JSON.stringify(rules), contentType: "application/json" });
  if (u.startsWith("/car/")) return file(existsSync(`${RT}/../Cars/${u.slice(5)}`) ? `${RT}/../Cars/${u.slice(5)}` : `${RT}/Resources/${u.slice(5)}`, "model/gltf-binary");
  if (u.startsWith("/livery/")) return file(`${RT}/Resources/RL_Liveries/${u.slice(8)}`, "image/png");
  if (u.startsWith("/tyre/")) return file(`${RT}/Resources/RL_Tyres/${u.slice(6)}`, "image/png");
  if (u === "/clouds") return file(`${RT}/Resources/RL_Shaders/RLClouds.hlsl`, "text/plain");
  if (u === "/sky.jpg") return file(`${RT}/Resources/RL_Sky/${name}.jpg`, "image/jpeg");
  if (u === "/start.png") return file((process.env.START || "").split("|")[3] || "", "image/png"); // (START="reds|green 0/1|amber 0/1|picture for the screen")
  if (u === "/lines") return file(process.env.LINES, "application/json");
  if (u === "/wx") return file(process.env.WX, "application/json");
  if (u.startsWith("/wxn/")) return file(`${RT}/Resources/RL_Weather/${u.slice(5)}`, "application/octet-stream");
  if (u === "/mirror.hlsl") return file(`${RT}/Resources/RL_Shaders/RLMirror.hlsl`, "text/plain");
  if (u === "/view.hlsl") return file(`${RT}/Resources/RL_Shaders/RLCloudView.hlsl`, "text/plain");
  if (u === "/weather.js") return file(ROOT + "scripts/unity/pbr/preview-weather.js", f);
  if (u === "/storm.hlsl") return file(`${RT}/Resources/RL_Shaders/RLStorm.hlsl`, "text/plain");
  if (u === "/film.hlsl") return file(`${RT}/Resources/RL_Shaders/RLWetFilm.hlsl`, "text/plain");
  if (u.startsWith("/marshals/")) return file(process.env.MARSHALS.replace("%d", u.slice(10)), "application/json");
  if (u === "/film.js") return file(process.env.FILMJS, f);
  if (u.startsWith("/filmdata/")) return file(process.env.FILMDATA + "/" + u.slice(10), "application/json");
  if (u === "/board.png") return file(process.env.SCREENS.replace("screens", "board"), "image/png");
  if (u === "/screens.png") return file(process.env.SCREENS, "image/png");
  if (u === "/marshals") return file(process.env.MARSHALS.replace("%d", "0"), "application/json");
  if (u === "/panels") return file(process.env.PANELS, "application/json");
  if (u === "/panelface.hlsl") return file(`${RT}/Resources/RL_Shaders/RLPanelFace.hlsl`, "text/plain");
  if (u === "/puffs") return file(process.env.PUFFS, "application/json");
  if (u === "/tec") return file(process.env.TEC, "application/json");
  if (u.startsWith("/res/")) return file(`${RT}/Resources/${u.slice(5)}`, "image/png");
  if (u === "/stars") return file(`${RT}/Resources/RL_Sky/stars.txt`, "text/plain");
  if (u.startsWith("/hd/")) return file(HD + "/" + u.slice(4), u.endsWith("png") ? "image/png" : "image/jpeg");
  if (u.startsWith("/jsm/")) return file(EX + u.slice(4), f);
  if (u === "/three.js") return file(ROOT + "public/vendor/three/three.module.min.js", f);
  if (u === "/page.js") return file(ROOT + "scripts/unity/pbr/preview-page.js", f);
  return r.fulfill({ contentType: "text/html", body: `<body style="margin:0"><script type="importmap">{"imports":{"three":"/three.js"}}</script><script>window.P=${JSON.stringify({ screens: !!process.env.SCREENS, slug, night, w: W, h: H, plants: process.env.PLANTS !== "0", cars: (process.env.CARS || "").split(";").filter(Boolean), ultra: !!process.env.ULTRA, fx: process.env.FX, start: process.env.START, tec: !!process.env.TEC, lines: !!process.env.LINES, puffs: !!process.env.PUFFS, wx: !!process.env.WX, film: !!process.env.FILMJS, panels: process.env.PANELS || "", marshals: !!process.env.MARSHALS, show: process.env.SHOW || "9", vel: (process.env.VEL || "0,0,0").split(",").map(Number), walls: !!process.env.WALLS, eyes: !!process.env.EYES, clock: +(process.env.CLOCK || 40), time: !!process.env.TIME, shadow: +(process.env.SHADOW || 4096) })}</script><script type="module" src="/page.js"></script>` }); });
await p.goto("https://x/".replace("s", "")); await p.waitForFunction(() => window.ok, null, { timeout: 280000 });
const SK = existsSync(`${ROOT}public/data/race-skyline/${slug}.json`) ? JSON.parse(readFileSync(`${ROOT}public/data/race-skyline/${slug}.json`)) : null, at = (t) => { if (t[0] === "=") return t.slice(1).split(",").map(Number); /* (straight in the circuit's own metres: @=x,z) */ const [la, lo] = t.split(",").map(Number), [c0, c1] = SK.center, [th, s, tx, tz] = SK.fit, e = (lo - c1) * Math.cos((c0 * Math.PI) / 180) * 111320, v = -(la - c0) * 110574; return [s * (Math.cos(th) * e - Math.sin(th) * v) + tx, s * (Math.sin(th) * e + Math.cos(th) * v) + tz]; };
// (FILMJS=module FILMDATA=folder FROM= TO=: a moving shot, each frame set by the module: <out>/00000.jpg …)
if (process.env.FILMJS) { for (let k = +(process.env.FROM || 0); k < +process.env.TO; k += +(process.env.STEP || 1)) { await p.evaluate((k) => window.film_(k), k); await p.screenshot({ path: `${out}/${String(k).padStart(5, "0")}.jpg`, type: "jpeg", quality: 92, timeout: 250000 }); } await b.close(); process.exit(0); }
const film = +(process.env.FILM || 0), fps = +(process.env.FPS || 20.4); // (FILM=frames: each picture that many times, <name>-000.jpg …, with MARSHALS=folder/%d.json for each)
for (const c of cams) { if (c.split("|")[1].startsWith("@")) { const [n, a, h, b, h2, fov = "50"] = c.split("|"); await p.evaluate((q) => window.view(...q), [...at(a.slice(1)), +h, ...at(b), +h2, +fov]); await p.screenshot({ path: `${out}/${n}.jpg`, type: "jpeg", quality: 92, timeout: 250000 }); continue; }
  const [n, where, h = "1.6", back = "0", ahead = "40", fov = "60", lo = "", lh = "0.5"] = c.split("|"), [i, o = "0"] = where.split("@"); for (let k = 0; k < film; k++) { await p.evaluate(([k, t]) => window.at_(k, t), [k, k / fps]); await p.evaluate((a) => window.shot(...a), [+i, +o, +h, +back, +ahead, +fov, lo === "" ? null : +lo, +lh]); await p.screenshot({ path: `${out}/${n}-${String(k).padStart(3, "0")}.jpg`, type: "jpeg", quality: 92, timeout: 250000 }); } if (film) continue; await p.evaluate((a) => window.shot(...a), [+i, +o, +h, +back, +ahead, +fov, lo === "" ? null : +lo, +lh]); await p.screenshot({ path: `${out}/${n}.jpg`, type: "jpeg", quality: 92, timeout: 250000 }); }
await b.close();
