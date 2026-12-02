#!/bin/bash
# Stop — 메인 맥북(local.conf MACHINE_ROLE=main)에서만, 깃 밖 작업 파일이 마지막 백업보다 새로우면 한 줄 알림 (CLAUDE.md 「두 맥북」).
# 막지 않는다: 늘 exit 0, 출력은 systemMessage 한 줄. 세션당 한 번만.
. "$CLAUDE_PROJECT_DIR/.claude/scripts/lib.sh" 2>/dev/null
[ "${MACHINE_ROLE:-}" = "main" ] || exit 0

sid=$(python3 -I -c 'import json,sys; print(json.load(sys.stdin).get("session_id","x"))' 2>/dev/null || echo x)
seen="${TMPDIR:-/tmp}/dokkaebi-backup-reminded-$sid"
[ -f "$seen" ] && exit 0

ART="${ART_DIR:-$HOME/Dokkaebi-art}"
STAMP="$HOME/.claude/dokkaebi-backup.stamp"   # backup_to_drive.sh 가 끝날 때 쓴다
[ -f "$STAMP" ] || STAMP="$HOME/Desktop/Google Drive/Dokkaebi_백업/마지막_백업.txt"

changed=""
if [ ! -f "$STAMP" ]; then
  changed="백업 기록 없음"
else
  for d in "$ART" "$HOME/.claude/projects/$(echo "$CLAUDE_PROJECT_DIR" | sed 's#[^A-Za-z0-9]#-#g')/memory" "$HOME/.claude/skills/dokkaebi-art" "$HOME/.claude/agents"; do
    [ -d "$d" ] || continue
    f=$(find "$d" \( -name .venv -o -name __pycache__ -o -name .DS_Store -o -name requirements.txt \) -prune -o -type f -newer "$STAMP" -print -quit 2>/dev/null)
    [ -n "$f" ] && { changed="$f"; break; }
  done
fi
[ -n "$changed" ] || exit 0

touch "$seen" 2>/dev/null
printf '{"systemMessage": "[도깨비] 작업 파일이 마지막 백업 뒤에 바뀌었습니다 — 세션을 마치기 전에 ~/Dokkaebi-art/backup_to_drive.sh 를 돌려 주세요."}\n'
exit 0
