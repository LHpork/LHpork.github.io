#!/bin/bash
# Compiles the game to WebAssembly and puts it into play/_framework. Needs the .NET 8 SDK and once: dotnet workload install wasm-tools
# build.sh          fast code, compiled ahead of time (a few minutes)
# build.sh quick    slow code, for trying things out (seconds)
cd "$(dirname "$0")" || exit 1; C=Release; [ "$1" = quick ] && C=Debug
if ! E=$(dotnet publish -c $C --nologo -v q 2>&1); then echo "$E" | grep -E "error" | sort -u | head -20; exit 1; fi
A=bin/$C/net8.0/browser-wasm/AppBundle/_framework; [ -d $A ] || A=bin/$C/net8.0/browser-wasm/publish/wwwroot/_framework; [ -f $A/dotnet.js ] || { echo "no bundle in $A"; exit 1; }
O=../../play/_framework; mkdir -p $O; (cd "$A" && tar c --exclude='*.map' --exclude='*.symbols' --exclude='*.pdb' .) | tar x -C $O
# Which meshes there are, so that the page does not ask for ones that do not exist.
(cd ../../Assets/OUTBREAK/Resources && ls Things/*.bytes Levels/*/*.bytes) | python3 -c "import sys, json; print(json.dumps([l.strip()[:-6] for l in sys.stdin], separators=(',', ':')))" > ../../play/have.json; du -sh $O | cut -f1
