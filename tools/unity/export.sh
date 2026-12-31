#!/bin/bash
# Makes everything in unity/Assets/LongNight/{Art,World} again.   tools/unity/export.sh <folder of raw exports>
set -euo pipefail
cd "$(dirname "$0")/../.."
export TLN_SOURCE="${1:?folder of raw exports}" TLN_TMP="${TLN_TMP:-$(mktemp -d)}"
PY="${PYTHON:-python3}"
npx tsx tools/unity/meshes.ts
rm -rf unity/Assets/LongNight/World/Terrain
npx tsx tools/unity/world.ts
npx tsx tools/unity/streets/ground.ts
npx tsx tools/unity/shops/rules.ts
# Solids that fit the meshes, which the rules and World/colliders.json then take over.
"$PY" unity/Tools/ClipAudit/fit.py
npx tsx tools/unity/dressing/rules.ts
npx tsx tools/unity/world.ts
"$PY" tools/unity/detail/litter.py
npx tsx tools/unity/detail/life.ts
# Doors, windows and stalls, read back from the houses as they are now.
"$PY" tools/unity/doors.py
"$PY" tools/unity/town-parts.py
npx tsx tools/unity/detail/day.ts
"$PY" tools/unity/detail/day.py > /dev/null
npx tsx tools/unity/motion.ts
"$PY" tools/unity/characters.py
"$PY" tools/unity/professor.py
"$PY" tools/unity/fiends.py
"$PY" tools/unity/veteran.py
"$PY" tools/unity/gear.py
"$PY" tools/unity/veteran_gear.py
"$PY" tools/unity/life/gear.py
npx tsx tools/unity/textures.ts
npx tsx tools/unity/dressing/decals.ts
npx tsx tools/unity/detail/walls.ts
npx tsx tools/unity/materials.ts
"$PY" tools/unity/check.py
