#!/bin/bash
# Stop — 아트 · UI 파일이 마지막 화면 검증(visual-verifier 가 쓰는 Temp/visual-verify.stamp)보다 새로우면
# 한 번 멈추게 하고 검증을 돌리라고 알린다 (CLAUDE.md 「검증」). 같은 멈춤에서 두 번 막지 않는다(stop_hook_active).
# 스크립트 오류면 막지 않는다 — 알림용.
cd "$CLAUDE_PROJECT_DIR" 2>/dev/null || exit 0
input=$(cat)
active=$(printf '%s' "$input" | python3 -I -c 'import json,sys; print(json.load(sys.stdin).get("stop_hook_active", False))' 2>/dev/null)
[ "$active" = "True" ] && exit 0

STAMP="Temp/visual-verify.stamp"
# 화면에 보이는 것을 만드는 곳 — 그림 · 맵 굽기 · 꾸밈 · UI
changed=$(git status --porcelain -- \
  'Assets/Resources/*.png' 'Assets/Art/**' 'Assets/Scripts/UI/**' 'Assets/Scripts/Art/**' \
  'Assets/Scripts/Editor/MapRender3D*.cs' 'Assets/Scripts/Editor/Art/**' 'Assets/Scripts/Map/LockedSite.cs' \
  'Assets/Scripts/Bunker/*Sprite*.cs' 'Assets/Scripts/Bunker/BunkerScenery.cs' \
  ':(exclude)Assets/Art/CC0_Trial' ':(exclude)Assets/Art/CC0_Trial/**' ':(exclude)Assets/Art/CC0_Trial.meta' \
  2>/dev/null | awk '{print $NF}')
# Assets/Art/CC0_Trial = 받은 3D 팩 시험(커밋에서 늘 빼 둠, 게임에 안 나옴) — 늘 「바뀐 파일」로 남아 알림이 매번 울리던 것을 뺀다
[ -n "$changed" ] || exit 0

newest=""
for f in $changed; do
  [ -e "$f" ] || continue
  if [ ! -f "$STAMP" ] || [ "$f" -nt "$STAMP" ]; then newest="$f"; break; fi
done
[ -n "$newest" ] || exit 0

printf '{"decision": "block", "reason": "[도깨비] 아트 · UI 파일(%s 등)이 마지막 화면 검증 뒤에 바뀌었습니다. 보고 전에 visual-verifier 서브 에이전트에 사용자 요청 원문 · 전/후 같은 자리 사진 · 바꾼 파일을 주고 판정을 받으세요 (CLAUDE.md 「검증」). 이번 턴이 질문 답만이었다면 그대로 마쳐도 됩니다."}\n' "$newest"
exit 0
