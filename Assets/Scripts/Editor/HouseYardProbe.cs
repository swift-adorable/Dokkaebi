using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 【점검】 사용자 12-03 「한옥 지붕 찌그러지고 소품 배치도 엉망이야」(볏가리 · 수레가 집 문 앞) —
/// Play 중 집마다 실제로 세운 집(렌더러 묶음)의 땅 위 네모와 표의 Footprint 를 비교하고,
/// 그 네모 + 1m 안에 놓인 맵 굽기 소품 카드(Prop_*)를 뽑는다. 주인공을 집 앞(남쪽 3m)에 세워 Temp/screens/house_{id}.png 로 찍는다.
/// </summary>
public static class HouseYardProbe
{
    private static readonly List<LockedSite> sites = new();
    private static readonly List<(string name, Rect r)> closed = new();
    private static readonly List<(string id, Vector2 at)> roofShots = new();

    private static Rect BuiltOf(Transform t)
    {
        bool any = false; Bounds b = default;
        foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true)) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
        return any ? Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z) : new Rect(t.position.x, t.position.z, 0f, 0f);
    }
    private static int step, phase;
    private static double at;
    private static Rigidbody body;
    private static DokkaebiController ctrl;

    [MenuItem("Dokkaebi/Debug/집 둘레 소품 · 지붕 보기 (Play)")]
    public static void Run()
    {
        if (!EditorApplication.isPlaying) return;
        var move = Object.FindAnyObjectByType<PlayerMovement>();
        if (move == null) { Debug.LogWarning("[HouseYardProbe] 주인공 없음"); return; }
        body = move.GetComponent<Rigidbody>();
        ctrl = move.GetComponent<DokkaebiController>();
        if (ctrl != null) ctrl.enabled = false;
        move.SetInput(Vector2.zero);
        System.IO.Directory.CreateDirectory("Temp/screens");
        NamhaeTourProbe.Bright();

        sites.Clear(); roofShots.Clear();
        var props = new List<Transform>();
        foreach (Transform t in Object.FindObjectsByType<Transform>())
            if (t.name.StartsWith("Prop_")) props.Add(t);
        foreach (LockedSite s in Object.FindObjectsByType<LockedSite>())
        {
            if (s.Site == null) continue;
            Rect built = Built(s);
            Rect fp = s.Site.Footprint;
            var near = new List<string>();
            foreach (Transform p in props)
            {
                var q = new Vector2(p.position.x, p.position.z);
                if (q.x > built.xMin - 1f && q.x < built.xMax + 1f && q.y > built.yMin - 1f && q.y < built.yMax + 1f)
                    near.Add($"{p.name.Substring(5)}({q.x:0.0},{q.y:0.0}){(fp.Contains(q) ? "·표 안" : "")}");
            }
            // 지붕마다 땅 위 크기 — 긴 변 : 짧은 변 < 1.43 이면 HipRoof 의 용마루 최소 길이(12-03)가 모양을 바꾼다
            foreach (Transform t in s.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "Roof") continue;
                Bounds rb = default; bool got = false;
                foreach (MeshRenderer r in t.GetComponentsInChildren<MeshRenderer>(true)) { if (!got) { rb = r.bounds; got = true; } else rb.Encapsulate(r.bounds); }
                if (!got) continue;
                float lo = Mathf.Min(rb.size.x, rb.size.z), hi = Mathf.Max(rb.size.x, rb.size.z);
                if (hi / Mathf.Max(0.01f, lo) < 1.43f) { Debug.Log($"[HouseYardProbe]   지붕 {s.Site.Id} ({rb.center.x:0.0},{rb.center.z:0.0}) {rb.size.x:0.0}×{rb.size.z:0.0} 비 {hi / lo:0.00} — 이번 고침 영향"); roofShots.Add((s.Site.Id, new Vector2(rb.center.x, s.Site.Footprint.yMax + 4f))); }   // 담 밖 북쪽 — 담 안이면 지붕이 걷힌다
            }
            Debug.Log($"[HouseYardProbe] {s.Site.Id} {s.Plan?.Variant} · 표 {Fmt(fp)} · 세운 것 {Fmt(built)} · 둘레 1m 안 소품 {near.Count}: {string.Join(" ", near)}");
            sites.Add(s);
        }
        // 닫힌 한옥(0장 헛간 · 방앗간) — 둘레 2.5m 안의 모든 렌더러 (집 자신 · 넓은 바닥 빼고)
        closed.Clear();
        foreach (Transform t in Object.FindObjectsByType<Transform>())
        {
            if (!t.name.StartsWith("ClosedHanok_")) continue;
            Rect built = BuiltOf(t);
            var near = new List<string>();
            foreach (Renderer r in Object.FindObjectsByType<Renderer>())
            {
                if (r.transform.IsChildOf(t) || r.bounds.size.x > 6f || r.bounds.size.z > 6f) continue;
                Vector3 c = r.bounds.center;
                if (c.x > built.xMin - 2.5f && c.x < built.xMax + 2.5f && c.z > built.yMin - 2.5f && c.z < built.yMax + 2.5f)
                    near.Add($"{r.name}<{(r.transform.parent != null ? r.transform.parent.name : "-")}>({c.x:0.0},{c.z:0.0}) 크기 {r.bounds.size.x:0.0}×{r.bounds.size.y:0.0}×{r.bounds.size.z:0.0}");
            }
            Debug.Log($"[HouseYardProbe] {t.name} · 세운 것 {Fmt(built)} · 둘레 2.5m 안 {near.Count}: {string.Join(" | ", near)}");
            closed.Add((t.name, built));
            roofShots.Add((t.name.Replace("ClosedHanok_", "closed_"), new Vector2(built.center.x, built.yMax + 4f)));   // 닫힌 집 지붕 전체
        }
        // 줍는 상자 — 종류마다 하나씩 곁(남쪽 2m)에서 찍는다 (그림 크기 · 결 확인, 결정 2-183)
        var seen = new HashSet<string>();
        foreach (Transform t in Object.FindObjectsByType<Transform>())
            if (t.name.StartsWith("LootBox_") && (seen.Add(t.name) || t.name.Contains("광주리")))   // 광주리는 새 그림이라 전부
                { roofShots.Add((t.name.Replace(" ", ""), new Vector2(t.position.x, t.position.z - 2f))); Debug.Log($"[HouseYardProbe] 상자 {t.name} ({t.position.x:0.0},{t.position.z:0.0}) 처마밑·문앞 {LootBox.BeforeDoor(ZoneMap.Current.Map, t.position)} 대문길 {LockedSite.OnGatePath(t.position)}"); }
        step = 0; phase = 0;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
    }

    private static string Fmt(Rect r) => $"({r.xMin:0.0}~{r.xMax:0.0}, {r.yMin:0.0}~{r.yMax:0.0}) {r.width:0.0}×{r.height:0.0}";

    /// <summary>집 아래 렌더러를 모은 땅 위 네모 — 그림 카드(나무 등)는 뺀다</summary>
    private static Rect Built(LockedSite s)
    {
        bool any = false; Bounds b = default;
        foreach (MeshRenderer r in s.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.sharedMaterial != null && r.sharedMaterial.name.Contains("Card")) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        return any ? Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z) : s.Site.Footprint;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
        double now = EditorApplication.timeSinceStartup;
        if (step >= sites.Count + closed.Count + roofShots.Count)
        {
            if (ctrl != null) ctrl.enabled = true;
            EditorApplication.update -= Tick;
            Debug.Log($"[HouseYardProbe] 끝 — {sites.Count}채 + 닫힌 {closed.Count}채");
            return;
        }
        bool isRoof = step >= sites.Count + closed.Count;
        bool isClosed = !isRoof && step >= sites.Count;
        Rect fp = isRoof ? default : isClosed ? closed[step - sites.Count].r : sites[step].Site.Footprint;
        string shot = isRoof ? $"roof_{roofShots[step - sites.Count - closed.Count].id}_{step}" : isClosed ? $"closed{step - sites.Count}" : sites[step].Site.Id;
        if (phase == 0)
        {
            // 지붕 사진은 그 채 북쪽 2m 에 선다 — 집 밖이라 지붕이 걷히지 않고, 화면 아래쪽에 지붕이 들어온다
            var p = isRoof ? new Vector3(roofShots[step - sites.Count - closed.Count].at.x, body.position.y, roofShots[step - sites.Count - closed.Count].at.y)
                           : new Vector3(fp.center.x, body.position.y, fp.yMin - 3f);
            body.position = p; body.transform.position = p; body.linearVelocity = Vector3.zero;
            at = now + 1.5; phase = 1; return;
        }
        if (phase == 1)
        {
            if (now < at) return;
            ScreenCapture.CaptureScreenshot($"Temp/screens/house_{shot}.png", 2);
            at = now + 0.6; phase = 2; return;
        }
        if (now < at) return;
        step++; phase = 0;
    }
}
