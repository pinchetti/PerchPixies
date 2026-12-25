#!/bin/bash
# Every test test.cmd runs, side by side. Shows only failures and a total; the full lines are in build/test-*.txt. Usage: tests/run.sh
cd "$(dirname "$0")/.."; rm -f build/test-*.txt; OUT=build cmd //c '.\build.cmd' || exit 1
build/tests.exe > build/test-rules.txt & 
for p in cast bodies sides figure clips virgo taurus going-johnny going-virgo going-taurus strike calendars; do build/windows-tests.exe --only $p > build/test-$p.txt & done; wait
build/windows-tests.exe --only list > build/test-list.txt # timed, so on its own
grep -h -A3 "FAIL" build/test-*.txt; tail -n1 -q build/test-*.txt | sort | uniq -c; [ "$(grep -l "windows tests passed" build/test-*.txt | wc -l)" = 13 ] && ! grep -q FAIL build/test-*.txt
