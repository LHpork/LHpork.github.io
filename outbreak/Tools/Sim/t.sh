#!/bin/bash
# Builds once, then runs the tests side by side, each part with a time limit.
# Usage: t.sh [name ...]   a name is a test class or a single test. Without names: everything, the slow classes test by test.
cd "$(dirname "$0")/Tests" || exit 1
E=$(dotnet build --nologo -v q 2>&1 | grep -E " error |error MSB" | sort -u); [ -n "$E" ] && echo "$E" && exit 1
export OUT=${TMPDIR:-/tmp}/outbreak-tests; mkdir -p "$OUT"; DIR=../../../Assets/OUTBREAK/Tests/EditMode
one() {
  timeout "${LIMIT:-90}" dotnet test --nologo --no-build --filter "FullyQualifiedName~$1" --logger "console;verbosity=normal" > "$OUT/$1.txt" 2>&1; local r=$?
  echo "$1: $([ $r = 124 ] && echo 'TIME LIMIT ')$(grep -E '^ +Passed:|^ +Failed:|Total time' "$OUT/$1.txt" | tr -s ' ' | tr '\n' ' ')"; grep -E "^ +Failed |Expected|But was|Error Message|cs:line" -A1 "$OUT/$1.txt" | grep -v '^--' | awk '!s[$0]++' | head -24
}; export -f one
tests() { grep -oP '^\s*\[Test.*public void \K\w+' "$DIR/$1.cs"; }
names=(); if [ $# -gt 0 ]; then names=("$@"); else for f in "$DIR"/*Tests.cs; do names+=("$(basename "$f" .cs)"); done; fi
for n in "${names[@]}"; do case $n in MatchTests|NetTests|SoundTests|PlayerTests|GameTests|StageTests|DeskTests|SoloTests|DescentTests) tests "$n";; *) echo "$n";; esac; done | xargs -P "${JOBS:-4}" -I{} bash -c 'one {}'
