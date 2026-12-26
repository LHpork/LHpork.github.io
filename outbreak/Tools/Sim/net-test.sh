#!/bin/bash
# Eight processes on this machine play together over UDP; after a while the host is killed without warning and somebody else has to take over.
cd "$(dirname "$0")/Cli" || exit 1; O=${TMPDIR:-/tmp}/outbreak-net; mkdir -p "$O"; rm -f "$O"/*.log; X="dotnet bin/Debug/net8.0/outbreak-cli.dll net"; T=${1:-55}; K=${2:-32}
$X host 47909 TEST99 $T > "$O/HOST.log" 2>&1 & H=$!; sleep 1.5
for n in ANNA BEN CARL DORA EMIL FAY GUS; do $X join 127.0.0.1:47909 TEST99 $n $((T-2)) > "$O/$n.log" 2>&1 & done
sleep "$K"; kill -9 $H; echo "host killed at $K s"; wait 2>/dev/null
for f in "$O"/*.log; do echo "== $(basename "$f")"; grep -E "match|Online|Recon|Migr|Ended|end:|clock" "$f" | tail -"${3:-14}"; done
