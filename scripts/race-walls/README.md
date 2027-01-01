# Where the barriers, run-off and kerbs really are

`gen.py` writes the key `real` into `public/data/race-world/<circuit>.json`: how far the barrier stands from the middle of the
road on each side for every metre of the lap, what lies in between (grass, tarmac, gravel), the paint on it, and where the kerbs
are. `computeWalls` in `public/race/trackdata.js` uses it, and `public/race/trackmesh.js` draws the paint.

    pip install numpy scipy
    git clone https://github.com/linuz90/f1-telemetry-viewer
    python3 gen.py [circuit ...]     # the paths are at the top of fit.py and gen.py

Their lap is matched to ours by the road's shape (`warp.py`), so an opening lands at the same corner even where the two maps
differ by a few metres. 24 of our 25 circuits are covered: not Sepang, which keeps the formula in `computeWalls`.

## Credit

The measurements come from **f1-telemetry-viewer** by linuz90 (https://github.com/linuz90/f1-telemetry-viewer),
`src/assets/cockpit/*.json`, used under the MIT licence:

> MIT License
>
> Copyright (c) 2025 linuz90
>
> Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation
> files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy,
> modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software
> is furnished to do so, subject to the following conditions:
>
> The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.
>
> THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE
> WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR
> COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE,
> ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

## Put right by hand

`hand` in the same files (kept by `race-align.mjs`), so far only Monaco's Nouvelle Chicane, from photographs and the map: `line` the
road's middle over a stretch, `open` ground beside the track with a barrier that runs its own way (a line of points) and what's
painted on it, `flats` buildings drawn with balconies.

The escape roads at Monza's two first chicanes and Suzuka's last one are `open` ground too, set out by `escape.py`: `ground` what it all
lies on, `areas` the road, gravel and paint on it (each a strip between two lines), `foam` the rows of blocks across it (they fly off
when they're hit: `RLFoam.cs`, and `barriers.foam` in `trackmesh.js`). `surf` overrides what the run-off is made of (Montreal's turns 8
and 9: tarmac now), `noPaint` leaves measured paint out. `chx.py` plots a chicane: our barriers against the measured ground.
