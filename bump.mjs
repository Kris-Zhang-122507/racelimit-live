// Run `npm run bump` before pushing a new version: it stamps every file reference
// with a new ?v= number so browsers load the new files instead of cached old ones.
import { readFileSync, writeFileSync } from "node:fs";
const v = Date.now().toString(36);
for (const f of ["public/index.html", "public/app.js", "public/strategy.js", "public/compare.js", "public/rewind.js", "public/driver.js", "public/player.js", "public/schedule.js", "public/track.js", "public/race/trackworld.js", "public/race/pits.js", "public/race/landmarks.js", "public/race/stands.js", "public/race/teamhouses.js", "public/race/pitstyles.js", "public/race/trackprops.js", "public/standings.js", "public/news.js", "public/lib/race.js", "public/technical.js", "public/dash.js", "public/telemetry.js", "public/racecalls.js", "public/transcribe.js", "public/quali.js", "public/h2h.js", "public/games/index.html", "public/games/games.js", "public/games/lights.js", "public/games/track-guess.js", "public/games/pitstop.js", "public/games/sfx.js", "public/race/index.html", "public/race/main.js", "public/race/car.js", "public/race/wheel.js", "public/race/audio.js", "public/race/hud.js", "public/race/menu.js", "public/race/trackmesh.js", "public/race/trackprops.js"]) {
  const s = readFileSync(f, "utf8").replace(/\?v=[\w]+/g, `?v=${v}`);
  writeFileSync(f, s);
}
console.log(`Stamped version ${v}`);
