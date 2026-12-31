// A circuit as RLLook.cs dresses it in Unity, near enough to judge the materials: loads the exported .glb in three.js, puts
// the RL_HD pictures on by the same rules and lights it like RLLook.Atmosphere.
//   THREE_EX=… node preview.mjs <Tracks folder> <RL_HD folder> <old|new> <slug> <out> 'name|track sample[@m left]|height|back|ahead[|fov]' …
import { chromium } from "playwright"; import { readFileSync, existsSync, mkdirSync } from "node:fs";
const [TR, HD, mode, slug, out, ...cams] = process.argv.slice(2), EX = process.env.THREE_EX, ROOT = new URL("../../../", import.meta.url).pathname; mkdirSync(out, { recursive: true });
const W = +(process.env.W || 1280), H = +(process.env.H || 720), night = process.env.NIGHT ? 1 : 0;
const b = await chromium.launch({ executablePath: "/opt/pw-browsers/chromium", args: ["--headless=new", "--use-angle=swiftshader", "--enable-unsafe-swiftshader", "--ignore-gpu-blocklist"] }), p = await b.newPage({ viewport: { width: W, height: H } });
p.on("pageerror", (e) => console.log("ERR", e.message)); p.on("console", (m) => { if (m.type() === "error" || m.type() === "log") console.log(m.text().slice(0, 300)); });
const js = "text/javascript";
await p.route("http://x/**", (r) => { const u = decodeURIComponent(new URL(r.request().url()).pathname);
  if (u === "/t.glb") return r.fulfill({ body: readFileSync(`${TR}/${slug}/${slug}.glb`), contentType: "model/gltf-binary" });
  if (u === "/t.json") return r.fulfill({ body: readFileSync(`${TR}/${slug}/${slug}.track.json`), contentType: "application/json" });
  if (u.startsWith("/hd/")) { const f = HD + "/" + u.slice(4); return existsSync(f) ? r.fulfill({ body: readFileSync(f), contentType: f.endsWith("png") ? "image/png" : "image/jpeg" }) : r.fulfill({ status: 404, body: "" }); }
  if (u.startsWith("/jsm/")) return r.fulfill({ body: readFileSync(EX + u.slice(4)), contentType: js });
  if (u === "/three.js") return r.fulfill({ body: readFileSync(ROOT + "public/vendor/three/three.module.min.js"), contentType: js });
  return r.fulfill({ contentType: "text/html", body: `<body style="margin:0"><script type="importmap">{"imports":{"three":"/three.js"}}</script><script type="module">
import * as T from "three"; import { GLTFLoader } from "/jsm/loaders/GLTFLoader.js"; import { Sky } from "/jsm/objects/Sky.js";
const mode = "${mode}", night = ${night}, sandy = ["zandvoort", "lusail", "sakhir", "jeddah"].includes("${slug}");
const R = new T.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true }); R.setSize(${W}, ${H}); document.body.append(R.domElement); R.toneMapping = T.ACESFilmicToneMapping; R.toneMappingExposure = night ? 1 : .92; R.shadowMap.enabled = true; R.shadowMap.type = T.PCFSoftShadowMap;
const S = new T.Scene(), cam = new T.PerspectiveCamera(60, ${W / H}, .1, 6000), sunDir = new T.Vector3(-.45, .72, -.53).normalize();
if (night) { S.background = new T.Color(0x070A14); S.fog = new T.FogExp2(0x070A14, .0006); }
else { const sky = new Sky(); sky.scale.setScalar(5000); const u = sky.material.uniforms; u.turbidity.value = 2.5; u.rayleigh.value = 1.1; u.mieCoefficient.value = .004; u.mieDirectionalG.value = .8; u.sunPosition.value.copy(sunDir); const pm = new T.PMREMGenerator(R); const es = new T.Scene(); es.add(sky); R.toneMappingExposure = .35; S.environment = pm.fromScene(es, 0, .1, 9000).texture; R.toneMappingExposure = .92; S.background = new T.Color(0xA9C4E0); S.fog = new T.FogExp2(0xB4C6DC, .00055); }
const sun = new T.DirectionalLight(night ? 0x9FB4D8 : 0xFFF3E2, night ? .8 : 3.6); sun.castShadow = !night; sun.shadow.mapSize.set(4096, 4096); const sc = sun.shadow.camera; sc.left = sc.bottom = -140; sc.right = sc.top = 140; sc.far = 900; sun.shadow.normalBias = .25; S.add(sun, sun.target, new T.HemisphereLight(0xCFE0F4, 0x5E5E58, night ? .5 : .55));
const L = new T.TextureLoader(), cache = {}; const tex = async (n, col) => cache[n + col] ??= await L.loadAsync("/hd/" + n).then((t) => { t.wrapS = t.wrapT = T.RepeatWrapping; t.anisotropy = 8; if (col) t.colorSpace = T.SRGBColorSpace; t.flipY = false; return t; }).catch(() => null);
const NEW = [["rl_ground_track", "asphalt", "asphalt", 28, 2.4, .9, .8, .3], ["rl_ground_apron", "apron", "apron", 26, 2.6, .8, .7, .26], ["rl_ground_runoff", "runoff", "apron", 26, 2.6, .8, .6, .28, [.88, .94, 1.04]], ["rl_ground_escape", "runoff", "apron", 26, 2.6, .8, .6, .28], ["rl_ground_street", "runoff", "apron", 26, 2.6, .8, .6, .28], ["rl_ground_grass", sandy ? "sand" : "grass", sandy ? "sand" : "grass", sandy ? 40 : 34, sandy ? 2.2 : 1.7, .9, .9, .06], ["rl_ground_terrain_paved", "paving", "paving", 24, 4, .8, .7, .16], ["rl_ground_terrain", sandy ? "sand" : "terrain", sandy ? "sand" : "terrain", sandy ? 40 : 64, 2.4, .8, .8, .05], ["rl_ground_gravel", "gravel", "gravel", 20, 1.5, 1, 1.2, .12], ["rl_concrete", "concrete", "concrete", 12, 3, .9, .6, .2]];
const OLD = [["rl_ground_track", "asphalt", 0, 4, 0, 0, .9, .32], ["rl_ground_apron", "apron", 0, 4, 0, 0, .8, .28], ["rl_ground_runoff", "runoff", 0, 4, 0, 0, .7, .3, [.86, .93, 1.05]], ["rl_ground_escape", "runoff", 0, 4, 0, 0, .7, .3], ["rl_ground_grass", sandy ? "sand" : "grass", 0, 5, 0, 0, 1, .06], ["rl_ground_terrain", sandy ? "sand" : "terrain", 0, 11, 0, 0, .9, .05], ["rl_ground_gravel", "gravel", 0, 2.5, 0, 0, 1.2, .12]];
const D = await (await fetch("/t.json")).json(), G = (await new GLTFLoader().loadAsync("/t.glb")).scene; S.add(G); G.updateMatrixWorld(true);
const mats = new Map();
for (const o of (() => { const l = []; G.traverse((q) => q.isMesh && l.push(q)); return l; })()) {
  const mn = o.material.name ?? ""; o.receiveShadow = true; o.castShadow = !mn.startsWith("rl_ground") && !mn.startsWith("rl_fence");
  if (mode === "new" && /^rl_(facade_|roof|ground_kerb)/.test(mn)) {
    if (!mats.has(o.material)) { const m = o.material.clone(), k = mn.startsWith("rl_facade_") ? mn.slice(3) : mn === "rl_roof" ? "roof" : "kerb"; m.map = await tex(k + "_a.jpg", 1); if (k.startsWith("facade")) { m.normalMap = await tex(k + "_n.jpg", 0); m.roughnessMap = m.metalnessMap = await tex(k + "_m.jpg", 0); m.roughness = m.metalness = 1; if (night) m.emissiveMap = await tex(k + "_e.jpg", 1); } mats.set(o.material, m); }
    o.material = mats.get(o.material); continue; }
  const s = (mode === "new" ? NEW : OLD).find((q) => mn.startsWith(q[0])); if (!s) continue; const lamps = night && !mn.startsWith("rl_concrete"); if (mode !== "new" && night) continue;
  const [, tx, det, tile0, close, strong, bump, smooth, tint] = s, tile = lamps ? Math.min(tile0, 9) : tile0, g = o.geometry = o.geometry.clone(), P = g.attributes.position, Nn = g.attributes.normal, uv = new Float32Array(P.count * 2), v = new T.Vector3(), n = new T.Vector3(), wall = mn.startsWith("rl_concrete");
  for (let i = 0; i < P.count; i++) { v.fromBufferAttribute(P, i).applyMatrix4(o.matrixWorld); uv[2 * i] = v.x / tile; uv[2 * i + 1] = v.z / tile; if (wall) { n.fromBufferAttribute(Nn, i).transformDirection(o.matrixWorld); const ax = Math.abs(n.x), az = Math.abs(n.z); if (Math.abs(n.y) < Math.max(ax, az)) { uv[2 * i] = (ax > az ? v.z : v.x) / tile; uv[2 * i + 1] = v.y / tile; } } }
  g.setAttribute("uv", new T.BufferAttribute(uv, 2));
  if (!mats.has(mn)) { const ext = mode === "new" ? ".jpg" : ".png"; let m;
    if (lamps) { m = o.material.clone(); m.map = await tex(tx + "_a" + ext, 1); m.color.multiplyScalar(tx === "asphalt" ? 1.75 : tx === "paving" ? .7 : 1); }
    else { m = new T.MeshStandardMaterial({ map: await tex(tx + "_a" + ext, 1), color: tint ? new T.Color(...tint) : 0xffffff, roughness: 1 - smooth, side: o.material.side });
      const nt = await tex(det ? det + "_dn.jpg" : tx + "_n.png", 0); if (nt) { m.normalMap = det ? nt.clone() : nt; if (det) m.normalMap.repeat.setScalar(tile / close); m.normalScale.set(bump, bump); }
      if (det) { const d = await tex(det + "_d.jpg", 0), k = (tile / close).toFixed(3); m.onBeforeCompile = (sh) => { sh.uniforms.dMap = { value: d }; sh.fragmentShader = sh.fragmentShader.replace("#include <common>", "#include <common>\\nuniform sampler2D dMap;").replace("#include <map_fragment>", "#include <map_fragment>\\ndiffuseColor.rgb *= mix(1., 2. * texture2D(dMap, vMapUv * " + k + ").r, " + strong.toFixed(2) + ");"); }; m.customProgramCacheKey = () => "d" + k + strong; } }
    m.name = mn; mats.set(mn, m); }
  o.material = mats.get(mn);
}
window.shot = (i, off, h, back, ahead, fov) => { const n = D.n, w = (q) => ((q % n) + n) % n; i = w(i); const a = w(i - 1), c = w(i + 1); let tx = D.x[c] - D.x[a], tz = D.z[c] - D.z[a]; const l = Math.hypot(tx, tz); tx /= l; tz /= l; const x = D.x[i] + tz * off, z = D.z[i] - tx * off, y = D.y[i];
  cam.fov = fov; cam.updateProjectionMatrix(); cam.position.set(x - tx * back, y + h, z - tz * back); cam.lookAt(x + tx * (ahead || .5), y + (ahead ? Math.min(h, 1.6) : 0), z + tz * (ahead || .5)); sun.target.position.set(x + tx * 40, y, z + tz * 40); sun.position.copy(sun.target.position).addScaledVector(sunDir, 400); sun.target.updateMatrixWorld(); R.render(S, cam); return R.info.render.triangles; };
window.ok = 1;</script>` }); });
await p.goto("http://x/"); await p.waitForFunction(() => window.ok, null, { timeout: 240000 });
for (const c of cams) { const [name, where, h = "1.6", back = "0", ahead = "40", fov = "60"] = c.split("|"), [i, o = "0"] = where.split("@"); await p.evaluate((a) => window.shot(...a), [+i, +o, +h, +back, +ahead, +fov]); await p.screenshot({ path: `${out}/${name}.jpg`, type: "jpeg", quality: 91, timeout: 200000 }); }
await b.close();
