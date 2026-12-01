#!/bin/bash
# Fragman sahnelerini sırayla kaydeder: ./record_all.sh opening typing ...
cd /c/Oyunlar/KelimeOyunu
for shot in "$@"; do
  unity command editor.playmode set_run_in_background --enabled true >/dev/null 2>&1
  unity command script run --file Tools/Trailer/TrailerRecord.cs --entry TrailerRecord.Start --args "[\"$shot\"]" 2>&1 | grep result
  sleep 6; unity command editor.playmode set_run_in_background --enabled true >/dev/null 2>&1
  for i in $(seq 1 200); do
    r=$(unity command script run --file Tools/Trailer/TrailerRecord.cs --entry TrailerRecord.Status 2>&1 | grep result)
    if echo "$r" | grep -qE "(done|error).*playing=False"; then echo "$shot: $r"; break; fi
    sleep 4
  done
  sleep 4
done
