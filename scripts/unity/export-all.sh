#!/bin/sh
# Rebuilds every circuit for Unity, two at a time, then puts the car's file back (only export-cars.mjs should change it).
# THREE_EX and GLTFPACK as in export-track.mjs; the local server must be running. About 15 minutes.
cd "$(dirname "$0")"; IDS=${*:-$(node -e "import('../../public/race/trackdata.js').then((m) => console.log(Object.keys(m.CIRCUITS).join(' ')))")}
echo $IDS | tr ' ' '\n' | xargs -P 2 -I{} sh -c 'node export-track.mjs {} 2>&1 | grep -E "glb|ERR|rror|landmarks|yachts|tower"'; git checkout -q ../../unity/com.racelimit.game/Cars/car.glb
(cd trackaudit && python3 under.py $IDS) # (where the road has a roof over it: dry in the rain)
(cd marshals && python3 posts.py $IDS) # (the light panels and marshal posts, at their real places where there is room)
