#!/bin/sh
# Builds once, then runs the test classes side by side. Usage: t.sh [class ...]
cd "$(dirname "$0")/Tests" || exit 1
dotnet build --nologo -v q 2>&1 | grep -E " error |error MSB" | sort -u && exit 1
[ $# -gt 0 ] || set -- $(ls ../../../Assets/OUTBREAK/Tests/EditMode/*Tests.cs | xargs -n1 basename | sed 's/\.cs//')
for c in "$@"; do
  ( dotnet test --nologo --no-build --filter "FullyQualifiedName~$c" --logger "console;verbosity=normal" > "/tmp/outbreak-$c.txt" 2>&1; echo "$c: $(grep -E '^ +Passed:|^ +Failed:|Total time' "/tmp/outbreak-$c.txt" | tr -s ' ' | tr '\n' ' ')"; grep -E "^ +Failed |Expected|But was|Error Message|cs:line" -A0 "/tmp/outbreak-$c.txt" | head -24 ) &
done; wait
