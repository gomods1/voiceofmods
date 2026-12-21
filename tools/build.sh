#!/bin/sh
# build.sh [Debug|Release] [isle|maiden|beasts ...] : core first, then the games in parallel; each is deployed to its game folder.
cd "$(dirname "$0")/.." || exit 1; c=${1:-Debug}; [ $# -gt 0 ] && shift; only=" ${*:-isle maiden beasts} "
dotnet build src/Core/VoiceOfCards.Core.csproj -c "$c" -v q -nologo | grep -E 'error|rror\(es\)|Error'
t=$(mktemp -d)
while read -r id p; do case "$only" in *" $id "*) ;; *) continue;; esac
  ( dotnet build "src/Games/$p/$p.csproj" -c "$c" -v q -nologo --no-dependencies > "src/Games/$p/build.log" 2>&1 < /dev/null; e=$?; [ $e -ne 0 ] && touch "$t/bad"
    { echo "$id: exit $e"; grep -hE 'error|warning' "src/Games/$p/build.log" | sed -E 's/ \[[^]]*\]$//' | sort -u | head -25; } > "$t/$id" ) &
done < tools/games.txt; wait; cat "$t"/[!b]* "$t"/beasts 2>/dev/null; [ -e "$t/bad" ] && e=1 || e=0; rm -r "$t"; exit $e
