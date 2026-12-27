// Exports the safety car (scripts/unity/safetycar-model.js) for the Unity version:
//   unity/com.racelimit.game/Runtime/Resources/RL_SafetyCar.glb and RL_MedicalCar.glb   (RaceDirector loads them by name)
// and a picture of it to check: PREVIEW=/path/to/file.jpg
// Needs the local server (cd public && python3 -m http.server 8791) and THREE_EX as for export-track.mjs.
import { chromium } from "playwright";
import { readFileSync, writeFileSync } from "node:fs";
const ROOT = new URL("../../", import.meta.url).pathname, BASE = process.env.BASE || "http://localhost:8791/", THREE_EX = process.env.THREE_EX;
const b = await chromium.launch({ executablePath: process.env.CHROMIUM || "/opt/pw-browsers/chromium", args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader", "--ignore-gpu-blocklist"] });
const p = await b.newPage({ viewport: { width: 1200, height: 700 } });
p.on("pageerror", (e) => console.log("ERR", e.message));
await p.route("**/vendor/three/addons/exporters/GLTFExporter.js", (r) => r.fulfill({ contentType: "text/javascript", body: readFileSync(THREE_EX + "/exporters/GLTFExporter.js") }));
await p.route("**/vendor/three/addons/environments/RoomEnvironment.js", (r) => r.fulfill({ contentType: "text/javascript", body: readFileSync(THREE_EX + "/environments/RoomEnvironment.js") }));
await p.route("**/vendor/three/addons/utils/TextureUtils.js", (r) => r.fulfill({ contentType: "text/javascript", body: readFileSync(THREE_EX + "/utils/TextureUtils.js") }));
await p.goto(`${BASE}race/index.html?track=monza&place=0&speed=0&cam=chase`);
await p.waitForFunction(() => window.__race && document.getElementById("loading").hidden, null, { timeout: 240000 });
await p.addScriptTag({ content: readFileSync(ROOT + "scripts/unity/safetycar-model.js", "utf8") });
for (const kind of ["safety", "medical"]) {
const res = await p.evaluate(async ([preview, camAt, kind]) => {
  const THREE = await import("three"), { GLTFExporter } = await import("three/addons/exporters/GLTFExporter.js");
  const car = window.buildSafetyCar(THREE, kind);
  const glb = await new GLTFExporter().parseAsync(car, { binary: true, onlyVisible: true, maxTextureSize: 2048 });
  const u = new Uint8Array(glb); let s = ""; for (let i = 0; i < u.length; i += 0x8000) s += String.fromCharCode.apply(null, u.subarray(i, i + 0x8000));
  let shot = null;
  if (preview) {
    const r = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true }); r.setSize(1200, 700); r.toneMapping = THREE.ACESFilmicToneMapping; r.shadowMap.enabled = true;
    const sc = new THREE.Scene(); sc.background = new THREE.Color(0xBFD3E6);
    const { RoomEnvironment } = await import("three/addons/environments/RoomEnvironment.js"); const pm = new THREE.PMREMGenerator(r); sc.environment = pm.fromScene(new RoomEnvironment(), 0.04).texture;
    const sun = new THREE.DirectionalLight(0xffffff, 2.2); sun.position.set(4, 8, 5); sun.castShadow = true; sc.add(sun, new THREE.HemisphereLight(0xdfe8f2, 0x404040, 0.6));
    const gnd = new THREE.Mesh(new THREE.PlaneGeometry(40, 40), new THREE.MeshStandardMaterial({ color: 0x3A3C40, roughness: 0.9 })); gnd.rotation.x = -Math.PI / 2; gnd.receiveShadow = true; sc.add(gnd);
    const c1 = car.clone(); c1.position.set(-1.4, 0, 0); c1.rotation.y = 0.9; sc.add(c1); const c2 = car.clone(); c2.position.set(2.1, 0, -1.5); c2.rotation.y = -2.5; sc.add(c2);
    const cam = new THREE.PerspectiveCamera(34, 1200 / 700, 0.1, 100); cam.position.set(...camAt.split(",").map(Number)); cam.lookAt(0.3, 0.6, -0.4);
    r.render(sc, cam); shot = r.domElement.toDataURL("image/jpeg", 0.9).split(",")[1];
  }
  return { glb: btoa(s), shot };
}, [!!process.env.PREVIEW, process.env.CAM || "0.5,2.6,8.5", kind]);
writeFileSync(ROOT + "unity/com.racelimit.game/Runtime/Resources/" + (kind === "medical" ? "RL_MedicalCar.glb" : "RL_SafetyCar.glb"), Buffer.from(res.glb, "base64"));
if (res.shot) writeFileSync(process.env.PREVIEW.replace(".", "-" + kind + "."), Buffer.from(res.shot, "base64"));
console.log(kind + " car", (res.glb.length * 0.75 / 1e6).toFixed(2), "MB");
}
await b.close();
