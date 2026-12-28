#!/bin/sh
# Runs Unity without its window. The editor must be closed. Usage:
#   sh Tools/unity.sh test EditMode | test PlayMode | web
root=$(cd "$(dirname "$0")/.." && pwd -W)
unity="/c/6000.7.1f1/Editor/Unity.exe"
case "$1" in
  test)
    timeout 110 "$unity" -batchmode -projectPath "$root" -runTests -testPlatform "$2" -testResults "$root/Logs/$2.xml" -logFile "$root/Logs/$2.log"
    code=$?
    grep -oE '<test-run [^>]*' "$root/Logs/$2.xml" | grep -oE ' (total|passed|failed)="[0-9]+"'
    grep -E "error CS" "$root/Logs/$2.log" | sort -u
    exit $code ;;
  web) set -- MonkeyHammer.EditorTools.WebBuild.Quick ;;
esac
"$unity" -batchmode -nographics -quit -projectPath "$root" -buildTarget WebGL -executeMethod "$1" -logFile "$root/Logs/unity.log"
code=$?
grep -E "error CS|Exception:|Web build done|setup done|Placed" "$root/Logs/unity.log" | sort -u
exit $code
