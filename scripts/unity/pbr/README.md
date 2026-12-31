# The circuits' surfaces, skies and plants

Everything here is made from CC0 photographs and scans (Poly Haven, ambientCG), so nothing needs crediting or paying for.
The full-size ones come from github.com/zuujis-cc0 (clone without blobs, then check out only the folders you need).

| Script | Makes | From |
| --- | --- | --- |
| `sky.py <skies> <RL_Sky>` | the ten skies and `skies.json` (sun, light, haze) | `polyhaven-hdris-pure-skies` |
| `ground.py [name …]` | asphalt, grass, terrain, gravel, concrete, panels, steel, water… (`RL_HD`) | `polyhaven-textures-*`, ambientCG |
| `plants.py <clones> [name …]` | leaves, spruce branches, palm fronds, grass tufts, bark (`RL_HD`) | `ambientcg-atlases`, bark scans |
| `facades.py` | building fronts | |
| `preview.mjs` + `preview-page.js` | a picture of a circuit as Unity shows it, by the rules read out of `RLLook.cs` | the exported circuits |

`_a` colour, `_d` close-up light and dark, `_dn` its relief, `_s` how smooth from place to place, `_n` relief, `_e` lit windows.
`ULTRA=1` in the preview adds the moving cloud (from the game's own `RLClouds.hlsl`) and the gravel's bumps.
