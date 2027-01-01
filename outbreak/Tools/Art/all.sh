#!/bin/bash
# Makes every picture and mesh of the game from nothing and puts them where Unity finds them.
#   all.sh <work dir> [part ...]    parts: plans textures sheets rooms bake things bodies install (all of them if none is named)
# The sheet of signs keeps its places (KEEP= starts it anew; then every level has to be built and baked again).
# Needs python3 with numpy scipy pillow numba scikit-image xatlas embreex pyfqmr (pip install -r requirements.txt) and the dotnet 8 SDK.
set -e; cd "$(dirname "$0")"; W=$(realpath -m "$1"); shift; mkdir -p "$W"; R=../../Assets/OUTBREAK/Resources; PARTS=${*:-plans textures sheets rooms bake things bodies install}; LEVELS=${LEVELS:-site09 lobby training ward under relay bloom quarters core sector12}
want() { [[ " $PARTS " == *" $1 "* ]]; }
if want plans; then (cd ../Sim/Cli && dotnet build --nologo -v q >/dev/null && for l in $LEVELS; do dotnet run --no-build -- export $l "$W/$l.json"; done); fi
if want textures; then python3 textures.py "$W/tex" "$W/cache"; fi
if want sheets; then KEEP=${KEEP-$R/Look} python3 decals.py "$W/tex" $(for l in $LEVELS; do echo "$W/$l.json"; done); python3 sheets.py "$W/tex"; fi
if want rooms; then for l in $LEVELS; do python3 facility.py build "$W/$l.json" "$W/tex" "$W/$l"; done; fi
if want bake; then for l in $LEVELS; do python3 bake.py "$W/$l" "$W/tex" "$W/$l/out" $([ $l = site09 ] && echo 18 2 2 || echo 20 1 2); done; fi
if want things; then rm -rf "$W/things"; python3 things.py $(for l in $LEVELS; do echo "$W/$l.json"; done) "$W/tex" "$W/things"; python3 wear.py "$W/tex" "$W/things"; python3 wands.py "$W/tex" "$W/wands"; cp "$W/wands/"*.obmesh "$W/things/"; fi
if want bodies; then for b in subject stalker howler brute spore warden origin; do python3 bodies.py "$W/bodies" $b & [ "$(jobs -r | wc -l)" -ge 2 ] && wait -n; done; wait; for b in real.py,horse real.py,stag real.py,wolf beasts.py,shade beasts.py,phoenix beasts.py,raven; do python3 ${b%,*} "$W/bodies" ${b#*,} & [ "$(jobs -r | wc -l)" -ge 2 ] && wait -n; done; wait; python3 moves.py "$W/bodies" horse stag wolf raven phoenix; fi
if want install; then
  put() { mkdir -p "$(dirname "$2")"; cmp -s "$1" "$2" || cp "$1" "$2"; }
  for l in $LEVELS; do for f in "$W/$l/out/rooms/"*.obmesh; do put "$f" "$R/Levels/$l/$(basename "$f" .obmesh).bytes"; done; put "$W/$l/out/probes.bytes" "$R/Levels/$l/probes.bytes"; put "$W/$l/out/info.json" "$R/Levels/$l/info.json"; for f in "$W/$l/out/"reflect_*.png; do put "$f" "$R/Levels/$l/$(basename "$f")"; done; python3 pack.py light "$W/$l/out" "$W/$l/light.png"; put "$W/$l/light.png" "$R/Levels/$l/light.png"; done
  for f in "$W/things/"*.obmesh; do put "$f" "$R/Things/$(basename "$f" .obmesh).bytes"; done
  for f in "$W/bodies/"*.obfig; do put "$f" "$R/Bodies/$(basename "$f" .obfig).bytes"; done; for f in "$W/bodies/"*.png; do put "$f" "$R/Bodies/$(basename "$f")"; done
  for f in env_albedo env_surface; do python3 pack.py row "$W/tex/$f.jpg" 4 4 16 "$W/tex/${f}_row.jpg"; put "$W/tex/${f}_row.jpg" "$R/Look/$f.jpg"; done
  for f in decals.png letters.png letters.txt puffs.png; do put "$W/tex/$f" "$R/Look/$f"; done; put "$W/tex/decals.json" "$R/Look/decals.json"; du -sh "$R"
fi
