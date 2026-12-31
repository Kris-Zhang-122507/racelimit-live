// Turns .ktx2 material scans into .png with three.js in a headless browser: node ktx.mjs <out folder> <file.ktx2> …
// THREE_EX: three r160's examples/jsm folder.
import { chromium } from "playwright"; import { readFileSync, writeFileSync } from "node:fs"; import { basename } from "node:path";
const [out, ...files] = process.argv.slice(2), EX = process.env.THREE_EX, ROOT = new URL("../../../", import.meta.url).pathname;
const b = await chromium.launch({ executablePath: "/opt/pw-browsers/chromium", args: ["--headless=new", "--use-angle=swiftshader", "--enable-unsafe-swiftshader", "--ignore-gpu-blocklist"] }), p = await b.newPage();
p.on("pageerror", (e) => console.log("ERR", e.message));
await p.route("http://x/**", (r) => { const u = decodeURIComponent(new URL(r.request().url()).pathname);
  if (u.startsWith("/f/")) return r.fulfill({ body: readFileSync(files[+u.slice(3)]), contentType: "application/octet-stream" });
  if (u.startsWith("/jsm/")) return r.fulfill({ body: readFileSync(EX + u.slice(4)), contentType: u.endsWith(".wasm") ? "application/wasm" : "text/javascript" });
  if (u === "/three.js") return r.fulfill({ body: readFileSync(ROOT + "public/vendor/three/three.module.min.js"), contentType: "text/javascript" });
  return r.fulfill({ contentType: "text/html", body: `<script type="importmap">{"imports":{"three":"/three.js"}}</script><script type="module">import * as T from "three"; import { KTX2Loader } from "/jsm/loaders/KTX2Loader.js"; window.T=T; window.K=KTX2Loader; window.ok=1</script>` }); });
await p.goto("http://x/"); await p.waitForFunction(() => window.ok);
for (let i = 0; i < files.length; i++) {
  const d = await p.evaluate(async (i) => {
    const R = (window.R ??= new T.WebGLRenderer({ preserveDrawingBuffer: true, alpha: true })); const L = (window.L ??= new K().setTranscoderPath("/jsm/libs/basis/").detectSupport(R));
    const t = await L.loadAsync("/f/" + i); t.colorSpace = T.NoColorSpace; const w = t.image.width, h = t.image.height; R.setPixelRatio(1); R.setSize(w, h); R.outputColorSpace = T.LinearSRGBColorSpace;
    const S = new T.Scene(), m = new T.Mesh(new T.PlaneGeometry(2, 2), new T.MeshBasicMaterial({ map: t, toneMapped: false })); m.scale.y = -1; m.material.side = T.DoubleSide; S.add(m); R.render(S, new T.OrthographicCamera(-1, 1, 1, -1, -1, 1)); return R.domElement.toDataURL("image/png").split(",")[1]; }, i);
  writeFileSync(out + "/" + basename(files[i]).replace(".ktx2", ".png"), Buffer.from(d, "base64"));
}
await b.close();
