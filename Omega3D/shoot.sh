#!/bin/bash
# usage: shoot.sh "name x y yaw pitch h" ...   (starts playtest if not running)
cd "$(dirname "$0")"
if ! grep ENEMYDUMP claude_log.txt | tail -1 >/dev/null || [ "$(find claude_log.txt -mmin -0.2)" = "" ]; then :; fi
echo stop > test_command.txt; echo stop > claude_cmd.txt; sleep 4
echo playtest > test_command.txt
for i in $(seq 1 45); do sleep 3; l=$(grep ENEMYDUMP claude_log.txt | tail -1 | grep -o "state=[a-z]* ch=[0-9]"); [ "$l" = "state=play ch=1" ] && break; done
echo freezebot > claude_cmd.txt; sleep 3; echo fullbright > claude_cmd.txt; sleep 3
for s in "$@"; do echo "tpshot $s" > claude_cmd.txt; sleep 5; done
