using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 【점검】 잔교 둘레 그림 — Play 중 0장 잔교 셋(PixelDress.Chapter0Docks) 둘레를 여러 자리에서 찍는다 (Temp/screens/dock_{n}_{자리}.png).
/// 잔교 18m 안의 키 큰 렌더러(나무 등)와 잔교 3m 안의 가는 것(기둥 등)을 이름 · 자리 · 크기로 남긴다.
/// 할 일 메모 「잔교 둘레 붉은 줄기 나무 줄 · 북쪽 잔교 기둥 둘」을 사진 · 수치로 보려고.
/// </summary>
public static class DockSurroundProbe
{
    private static readonly List<(string name, Vector2 at)> spots = new();
    private static int step, phase;
    private static double at;
    private static Rigidbody body;
    private static DokkaebiController ctrl;

    [MenuItem("Dokkaebi/Debug/잔교 둘레 보기 (Play)")]
    public static void Run()
    {
        if (!EditorApplication.isPlaying) return;
        var move = Object.FindAnyObjectByType<PlayerMovement>();
        if (move == null) { Debug.LogWarning("[DockSurroundProbe] 주인공 없음"); return; }
        body = move.GetComponent<Rigidbody>();
        ctrl = move.GetComponent<DokkaebiController>();
        if (ctrl != null) ctrl.enabled = false;
        move.SetInput(Vector2.zero);
        System.IO.Directory.CreateDirectory("Temp/screens");
        NamhaeTourProbe.Bright();

        spots.Clear();
        Renderer[] all = Object.FindObjectsByType<Renderer>();
        int n = 0;
        foreach (Vector4 d in PixelDress.Chapter0Docks)
        {
            n++;
            var shore = new Vector2(d.x, d.y); var dir = new Vector2(d.z, d.w); var side = new Vector2(-dir.y, dir.x);
            spots.Add(($"dock{n}_land", shore - dir * 6f));
            spots.Add(($"dock{n}_mid", shore + dir * 4f));
            spots.Add(($"dock{n}_left", shore + side * 12f));
            spots.Add(($"dock{n}_right", shore - side * 12f));
            var tall = new List<string>(); var thin = new List<string>();
            foreach (Renderer r in all)
            {
                Vector3 c = r.bounds.center; var q = new Vector2(c.x, c.z);
                Vector2 rel = q - shore; float along = Vector2.Dot(rel, dir), across = Vector2.Dot(rel, side);
                string label = $"{r.name}<{(r.transform.parent != null ? r.transform.parent.name : "-")}>({c.x:0.0},{c.z:0.0}) 앞{along:0.0} 옆{across:0.0} 크기 {r.bounds.size.x:0.0}×{r.bounds.size.y:0.0}×{r.bounds.size.z:0.0}";
                if (r.bounds.size.x > 30f || r.bounds.size.z > 30f) continue;
                if (rel.magnitude < 18f && r.bounds.size.y > 2f) tall.Add(label);
                else if (along > -3f && along < 12f && Mathf.Abs(across) < 3.5f && r.bounds.size.x < 0.6f && r.bounds.size.z < 0.6f) thin.Add(label);
            }
            Debug.Log($"[DockSurroundProbe] 잔교{n} ({d.x:0.0},{d.y:0.0}) 키 큰 것 {tall.Count}: {string.Join(" | ", tall)}");
            Debug.Log($"[DockSurroundProbe] 잔교{n} 가는 것 {thin.Count}: {string.Join(" | ", thin)}");
        }
        step = 0; phase = 0;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
        double now = EditorApplication.timeSinceStartup;
        if (step >= spots.Count)
        {
            if (ctrl != null) ctrl.enabled = true;
            EditorApplication.update -= Tick;
            Debug.Log($"[DockSurroundProbe] 끝 — {spots.Count}장");
            return;
        }
        if (phase == 0)
        {
            var p = new Vector3(spots[step].at.x, body.position.y, spots[step].at.y);
            body.position = p; body.transform.position = p; body.linearVelocity = Vector3.zero;
            at = now + 1.5; phase = 1; return;
        }
        if (phase == 1)
        {
            if (now < at) return;
            ScreenCapture.CaptureScreenshot($"Temp/screens/dock_{spots[step].name}.png", 2);
            at = now + 0.6; phase = 2; return;
        }
        if (now < at) return;
        step++; phase = 0;
    }
}
