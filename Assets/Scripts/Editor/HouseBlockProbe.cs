using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 【점검 · Play · 0장】 집 · 담이 보이는데 막히지 않는 곳을 찾는다 (사용자 11-30 「못들어가는 집이 통과되는 경우도 있고, 담벼락은 짓다 말은곳도」).
/// 담 · 벽 · 닫힌 한옥 그림(렌더러)마다 그 자리에 막는 콜라이더가 있는지 본다 → Temp/house_block.txt
/// </summary>
public static class HouseBlockProbe
{
    [MenuItem("Dokkaebi/Debug/집 · 담 막힘 점검 (Play · 0장)")]
    public static void Run()
    {
        if (!EditorApplication.isPlaying) { Debug.LogWarning("[HouseBlock] Play 중에만"); return; }
        var lines = new List<string>();
        int checkedN = 0, open = 0;
        string[] wallNames = { "Dam", "DamTop", "Ssari", "SsariTop", "Wall", "Stone" };
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
        {
            string n = r.gameObject.name;
            bool closed = r.GetComponentInParent<Transform>().root.name == "ClosedHanok";
            if (!closed && !wallNames.Any(w => n.StartsWith(w))) continue;
            if (r.GetComponentInParent<LockedSite>() == null && !closed) continue;
            Bounds b = r.bounds;
            if (b.size.y < 0.5f || b.min.y > 1.2f) continue;   // 지붕 · 갓 · 높은 것은 빼고 땅에 선 몸만
            checkedN++;
            // 몸 가운데 높이 0.3 ~ 1.2m 를 조금 줄인 상자 — 그 안에 막는 콜라이더(트리거 아님)가 있나
            Vector3 c = new(b.center.x, 0.75f, b.center.z), half = new(Mathf.Max(0.05f, b.extents.x * 0.6f), 0.4f, Mathf.Max(0.05f, b.extents.z * 0.6f));
            var hits = Physics.OverlapBox(c, half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore).Where(h => h.GetComponent<Renderer>() != r || true).ToArray();
            bool blocked = hits.Any(h => !h.isTrigger && h.gameObject.layer != LayerMask.NameToLayer("Ground") && !h.GetComponentInParent<PlayerMovement>());
            if (!blocked)
            {
                open++;
                string site = r.GetComponentInParent<LockedSite>() is LockedSite ls ? ls.name : "ClosedHanok";
                lines.Add($"막힘 없음 {site} / {Path(r.transform)} 자리 {b.center.x:0.0},{b.center.z:0.0} 크기 {b.size.x:0.0}×{b.size.z:0.0}");
            }
        }
        // 닫힌 한옥 · 집터 담 — 막는 콜라이더가 있나 (몸 가운데 · 담 줄 위 점)
        GameObject closedRoot = GameObject.Find("ClosedHanok");
        if (closedRoot != null)
            foreach (Transform c in closedRoot.transform)
            {
                Bounds b = new(c.position, Vector3.zero);
                foreach (Renderer r in c.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                int hit = 0, n = 0;
                for (float fx = -0.35f; fx <= 0.36f; fx += 0.35f)
                for (float fz = -0.35f; fz <= 0.36f; fz += 0.35f)
                {
                    n++;
                    Vector3 q = new(b.center.x + fx * b.size.x, 0.9f, b.center.z + fz * b.size.z);
                    if (Physics.CheckSphere(q, 0.25f, ~0, QueryTriggerInteraction.Ignore)) hit++;
                }
                lines.Add($"닫힌 한옥 {c.name} 막힘 {hit}/{n} 자리 {b.center.x:0.0},{b.center.z:0.0} 크기 {b.size.x:0.0}×{b.size.z:0.0}");
            }
        foreach (LockedSite ls in Object.FindObjectsByType<LockedSite>(FindObjectsInactive.Exclude))
        {
            int fence = 0, wall = 0;
            foreach (Transform t in ls.GetComponentsInChildren<Transform>()) { if (t.name == "FenceBlock") fence++; if (t.name == "WallBlock") wall++; }
            lines.Add($"집터 {ls.name} 담 막힘 {fence} · 벽 막힘 {wall}");
        }
        var names = new Dictionary<string, int>();
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            if (r.GetComponentInParent<LockedSite>() != null || r.transform.root.name == "ClosedHanok")
            { string k = (r.transform.root.name == "ClosedHanok" ? "C:" : "L:") + r.gameObject.name + " ← " + (r.transform.parent ? r.transform.parent.name : ""); names.TryGetValue(k, out int c); names[k] = c + 1; }
        foreach (var kv in names.OrderByDescending(x => x.Value).Take(60)) lines.Add($"이름 {kv.Value} {kv.Key}");
        lines.Insert(0, $"점검 {checkedN} · 막힘 없음 {open}");
        System.IO.File.WriteAllLines("Temp/house_block.txt", lines);
        Debug.Log($"[HouseBlock] 점검 {checkedN} · 막힘 없음 {open} → Temp/house_block.txt");
    }

    private static string Path(Transform t) { var s = t.name; for (int i = 0; i < 3 && t.parent != null; i++) { t = t.parent; s = t.name + "/" + s; } return s; }
}
