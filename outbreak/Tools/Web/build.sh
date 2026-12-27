#!/bin/bash
# Compiles the game to WebAssembly and puts it into play/_framework. Needs the .NET 8 SDK and once: dotnet workload install wasm-tools
# build.sh          fast code, compiled ahead of time (a few minutes)
# build.sh quick    slow code, for trying things out (seconds)
cd "$(dirname "$0")" || exit 1; C=Release; [ "$1" = quick ] && C=Debug
if ! E=$(dotnet publish -c $C --nologo -v q 2>&1); then echo "$E" | grep -E "error" | sort -u | head -20; exit 1; fi
A=bin/$C/net8.0/browser-wasm/AppBundle/_framework; [ -d $A ] || A=bin/$C/net8.0/browser-wasm/publish/wwwroot/_framework; [ -f $A/dotnet.js ] || { echo "no bundle in $A"; exit 1; }
O=../../play/_framework; mkdir -p $O; (cd "$A" && tar c --exclude='*.map' --exclude='*.symbols' --exclude='*.pdb' .) | tar x -C $O
# Which meshes there are, so that the page does not ask for ones that do not exist.
(cd ../../Assets/OUTBREAK/Resources && ls Things/*.bytes Levels/*/*.bytes) | python3 -c "import sys, json; print(json.dumps([l.strip()[:-6] for l in sys.stdin], separators=(',', ':')))" > ../../play/have.json; 
# Every file the game can ask for, with a mark of what is in it, so that a headset can keep them (play/sw.js).
(cd ../.. && python3 - <<'PY'
import hashlib, json, os
files = {}
for top, keep in (('play', ('.html', '.js', '.json', '.css', '.webmanifest', '.png', '.webp', '.woff2', '.wasm', '.dat', '.bin', '.txt')), ('Assets/OUTBREAK/Resources/Levels', None), ('Assets/OUTBREAK/Resources/Bodies', None), ('Assets/OUTBREAK/Resources/Things', None), ('Assets/OUTBREAK/Resources/Look', None), ('Assets/OUTBREAK/Resources/Nav', None), ('Assets/OUTBREAK/Resources/Sound', None)):
    for at, _, names in os.walk(top):
        for n in names:
            p = os.path.join(at, n).replace(os.sep, '/')
            if n.endswith('.meta') or keep and not n.endswith(keep) or p in ('play/all.json', 'play/sw.js'): continue
            d = open(p, 'rb').read(); files[p] = [hashlib.sha256(d).hexdigest()[:12], len(d)]
json.dump({'files': dict(sorted(files.items()))}, open('play/all.json', 'w'), separators=(',', ':')); print(len(files), 'files', sum(f[1] for f in files.values()) // 1048576, 'MB')
PY
)
du -sh $O | cut -f1
