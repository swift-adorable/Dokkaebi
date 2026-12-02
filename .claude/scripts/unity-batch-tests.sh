#!/bin/bash
# 에디터가 꺼져 있을 때 EditMode 테스트를 Unity batchmode 로 돌리고 unity-tests.sh 로 판정한다.
#   unity-batch-tests.sh [--dry-run] [초=1800]
# 에디터가 켜져 있으면 쓰지 않는다 (같은 프로젝트를 두 Unity 가 열 수 없다) → mcp run_tests + unity-wait.sh tests.
# 종료: 0 성공 · 1 실패 · 124 시간 초과. 판정은 Unity 종료 코드가 아니라 TestResults.xml 로.
. "$(dirname "$0")/lib.sh"
dry=0; [ "${1:-}" = "--dry-run" ] && { dry=1; shift; }
limit="${1:-1800}"
LOG="${TMPDIR:-/tmp}/dokkaebi-batch-tests.log"

[ -n "${UNITY_APP:-}" ] && [ -x "$UNITY_APP" ] || { echo "실패: local.conf 의 UNITY_APP 이 없거나 실행 파일이 아닙니다 (${UNITY_APP:-비어 있음})"; exit 1; }
cmd=("$UNITY_APP" -batchmode -nographics -projectPath "$HARNESS_ROOT" -runTests -testPlatform EditMode -testResults "$TEST_XML" -logFile "$LOG")

if [ "$dry" = 1 ]; then printf '실행할 명령:'; printf ' %q' "${cmd[@]}"; echo; exit 0; fi
if pgrep -x Unity >/dev/null; then echo "실패: Unity 에디터가 켜져 있습니다 — mcp run_tests 로 돌리고 unity-wait.sh tests 로 확인하세요"; exit 1; fi

mkdir -p "$(dirname "$TEST_XML")"
start=$(date +%s)
"${cmd[@]}" >/dev/null 2>&1 &
pid=$!
while kill -0 "$pid" 2>/dev/null; do
  if [ $(( $(date +%s) - start )) -ge "$limit" ]; then
    kill "$pid" 2>/dev/null; sleep 5; kill -9 "$pid" 2>/dev/null
    echo "시간 초과: ${limit}초 안에 테스트가 끝나지 않았습니다 · log: $LOG"; exit 124
  fi
  sleep 5
done
wait "$pid" 2>/dev/null

if [ "$(mtime "$TEST_XML")" -lt "$start" ]; then
  echo "실패: 새 테스트 결과가 써지지 않았습니다 (컴파일 오류 · 라이선스 확인) · log: $LOG"
  grep -aE 'error CS[0-9]+|Aborting batchmode' "$LOG" 2>/dev/null | sort -u | head -5
  exit 1
fi
exec "$(dirname "$0")/unity-tests.sh"
