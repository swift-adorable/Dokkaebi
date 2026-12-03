#!/usr/bin/env python3 -I
"""한국어 강제 (CLAUDE.md 「말」 · 사용자 2026-12-03 「무조건 한글로 말해」 「반드시 지켜야 하는 하네스로 적용해」).

  python3 -I korean-guard.py stop   — Stop: 이번 턴에 사용자에게 쓴 글(진행 한 줄 포함)에 영어 문장이 있으면 멈추고 다시 쓰게 한다.
  python3 -I korean-guard.py tool   — PreToolUse: 화면에 보이는 칸(다음 단계 상자 · 파일 설명 · 명령 한 줄 설명 · 질문 상자 · 장 제목)에
                                       영어 문장이 있으면 그 호출을 막는다 (exit 2).
  python3 -I korean-guard.py test   — 판정 시험 (훅 아님).

영어 문장 = 코드 · 경로 · 명령 · 주소 · `…` 를 뺀 뒤, 한글 없이 영어 낱말이 4개 넘게 이어지거나,
           한글이 하나도 없는데 영어 낱말이 2개 이상인 글. 짧은 이름(Unity · PixelLab · EditMode 등)은 괜찮다.
"""
import json, re, sys

FIELDS = ("description", "caption", "recap", "ask", "label", "question", "header", "title", "summary")
HANGUL = re.compile(r"[가-힣ㄱ-ㆎ]")
WORD = re.compile(r"[A-Za-z][A-Za-z'’]*")


def strip(t):
    t = re.sub(r"```.*?```", " ", t, flags=re.S)            # 코드 덩어리
    t = re.sub(r"`[^`\n]*`", " ", t)                         # `…`
    t = re.sub(r"\]\([^)]*\)", "]", t)                        # 마크다운 링크 주소
    t = re.sub(r"https?://\S+", " ", t)
    t = re.sub(r"\S*[/\\_]\S*", " ", t)                      # 경로 · 밑줄 이름
    t = re.sub(r"\S+\.(cs|png|md|sh|py|json|asset|unity|meta|txt|log|jpg|mp4|mov)\b\S*", " ", t)
    t = re.sub(r"\b[A-Za-z]+\.[A-Za-z]+(\.[A-Za-z]+)*\b", " ", t)   # Class.Method
    return t


def english(text):
    """영어 문장이면 그 조각을, 아니면 None."""
    t = strip(text or "")
    for line in t.splitlines():
        for seg in HANGUL.split(line):   # 한글로 끊긴 조각마다 — 한글 사이의 짧은 영어 이름은 괜찮다
            words = WORD.findall(seg)
            if len(words) >= 5 and len(" ".join(words)) >= 20:
                return seg.strip()[:80]
    words = WORD.findall(t)
    if not HANGUL.search(t) and len(words) >= 2:
        return t.strip()[:80]
    return None


def texts_of_fields(v):
    if isinstance(v, list):
        for x in v: yield from texts_of_fields(x)
    elif isinstance(v, dict):
        for k, x in v.items():
            if k in FIELDS and isinstance(x, str): yield x
            elif isinstance(x, (list, dict)): yield from texts_of_fields(x)


def tool(inp):
    name = inp.get("tool_name", "")
    if not (name.startswith("mcp__ccd_") or name in ("Bash", "SendUserFile", "AskUserQuestion", "Agent")):
        return 0
    ti = inp.get("tool_input") or {}
    if name == "Agent":   # 서브 에이전트 지시문은 사용자에게 안 보인다 — 한 줄 설명만
        ti = {"description": ti.get("description", "")}
    for s in texts_of_fields(ti):
        bad = english(s)
        if bad:
            sys.stderr.write(f"[도깨비] 사용자에게 보이는 칸에 영어 문장이 있어 막았습니다 (CLAUDE.md 「말」): 「{bad}」 — 한국어 존댓말로 다시 쓰세요. 코드 · 경로 · 명령만 원문.\n")
            return 2
    return 0


def turn_texts(path, last_only):
    rows = []
    with open(path, encoding="utf-8") as f:
        for line in f:
            try: rows.append(json.loads(line))
            except Exception: pass
    out = []
    for r in reversed(rows):
        if r.get("type") == "user":
            c = (r.get("message") or {}).get("content")
            real = isinstance(c, str) or (isinstance(c, list) and any(isinstance(x, dict) and x.get("type") == "text" for x in c)
                                          and not any(isinstance(x, dict) and x.get("type") == "tool_result" for x in c))
            if real and not r.get("isMeta"): break
        if r.get("type") == "assistant":
            for x in reversed((r.get("message") or {}).get("content") or []):
                if isinstance(x, dict) and x.get("type") == "text" and x.get("text", "").strip():
                    out.append(x["text"])
                    if last_only: return out
    return out


def stop(inp):
    active = inp.get("stop_hook_active", False)
    path = inp.get("transcript_path")
    if not path: return 0
    # 한 번 막은 뒤에는 마지막 글만 본다 — 고쳐 쓴 글이 한국어면 끝
    for t in turn_texts(path, last_only=active):
        bad = english(t)
        if bad:
            print(json.dumps({"decision": "block", "reason":
                f"[도깨비] 이번 턴에 사용자에게 쓴 글에 영어 문장이 있습니다 (CLAUDE.md 「말」 · 사용자 「무조건 한글로 말해」): 「{bad}」 — 같은 내용을 한국어 존댓말로 다시 써서 마치세요. 코드 · 경로 · 명령만 원문."},
                ensure_ascii=False))
            return 0
    return 0


def test():
    bad = ["Second round fixed: the dots on the pyeongsang boards are gone.", "Tool loaded.",
           "I'm taking the after photos of the third revision.", "Waiting for the third verdict."]
    ok = ["평상 그림을 PixelLab 으로 다시 돌립니다.", "[확인됨] 시험 1121/1121 통과.", "`git add -A` 는 쓰지 않습니다.",
          "Unity 에디터 열기", "EditMode 시험을 돌립니다.", "visual-verifier 판정을 기다리고 있습니다.",
          "`ArtCatalog.CardFootOffset` 이 카드 밑동을 옮깁니다 — Assets/Scripts/Art/Dress/ArtCatalog.cs",
          "```\nfoo bar baz qux quux corge\n```\n코드 덩어리입니다.", "Play mode 로 들어갑니다.",
          "이 메뉴는 Dokkaebi/Debug/네모 소품 3D 굽기 입니다.", "Image.NEAREST 로 확대합니다.",
          "PixelLab image to pixelart 정확 모드를 씁니다."]
    fails = [s for s in bad if not english(s)] + [s for s in ok if english(s)]
    for s in fails: print("틀림:", s, "→", english(s))
    print("판정 시험", "통과" if not fails else f"실패 {len(fails)}")
    return 1 if fails else 0


if __name__ == "__main__":
    mode = sys.argv[1] if len(sys.argv) > 1 else ""
    if mode == "test": sys.exit(test())
    inp = {}
    try:
        inp = json.load(sys.stdin)
        sys.exit(tool(inp) if mode == "tool" else stop(inp))
    except SystemExit:
        raise
    except Exception as e:   # 막는 훅 — 내부 오류에도 막는다 (.claude/rules/harness.md)
        if mode == "tool":
            sys.stderr.write(f"korean-guard 내부 오류 — 호출을 멈췄습니다 (.claude/hooks/korean-guard.py): {e}\n"); sys.exit(2)
        if not (isinstance(inp, dict) and inp.get("stop_hook_active")):
            print(json.dumps({"decision": "block", "reason": f"korean-guard 내부 오류 (.claude/hooks/korean-guard.py): {e} — 고친 뒤 마치세요."}, ensure_ascii=False))
        sys.exit(0)
