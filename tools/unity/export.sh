#!/bin/bash
# Makes everything in unity/Assets/LongNight/{Art,World} again.   tools/unity/export.sh <folder of raw exports>
set -euo pipefail
cd "$(dirname "$0")/../.."
export TLN_SOURCE="${1:?folder of raw exports}" TLN_TMP="${TLN_TMP:-$(mktemp -d)}"
PY="${PYTHON:-python3}"
npx tsx tools/unity/meshes.ts
npx tsx tools/unity/world.ts
npx tsx tools/unity/motion.ts
"$PY" tools/unity/characters.py
npx tsx tools/unity/textures.ts
npx tsx tools/unity/materials.ts
"$PY" tools/unity/check.py
