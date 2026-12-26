#!/bin/bash
# Runs the simulation tests. Usage: t.sh [filter]
cd "$(dirname "$0")/Tests"; F=(); [ -n "$1" ] && F=(--filter "$1")
dotnet test --nologo -v q "${F[@]}" --logger "console;verbosity=normal" 2>&1 | grep -E "error|Failed|Passed!|Expected|But was|Error Message|line [0-9]+|^  [A-Z].*:|^     [^a].*|Total|^    [0-9A-Za-z].*" | grep -v -E "Stack Trace|^1\)|warning|VSTEST|Test Run|^ *1\)" | awk '!s[$0]++' | head -${LINES_MAX:-60}
