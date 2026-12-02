using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 【점검】 결정 2-180 — Play 중 주인공을 물가에 세우고 물 쪽으로 3초 걷게 한다 (조종은 잠시 끈다).
/// 매 물리 틱마다 물 칸 지도(WaterWalk.Blocks)에 들어갔는지 세고, 끝 장면을 Temp/screens/walk_{이름}.png 로 찍는다.
/// 사용자 11-30 「저수지는 물 위로 걸어지고」를 사진 · 수치로 확인하려고.
/// </summary>
public static class WaterWalkProbe
{
    /// <summary>(이름, 출발, 걷는 방향 끝, 물에 닿아야 하나 — 잔교는 위로 올라서야 한다)</summary>
    private static readonly List<(string name, Vector2 from, Vector2 toward, bool dock)> Cases = new();

    private static void Plan(ChapterMap map)
    {
        Cases.Clear();
        Cases.Add(("reservoir_east", new Vector2(-122f, 38f), new Vector2(-146f, 36f), false));
        Cases.Add(("reservoir_north", new Vector2(-146f, 52f), new Vector2(-146f, 34f), false));
        // 냇물 — 가운데 선 한 점의 옆 8m 에서 가운데로
        for (int k = 0; k < map.Streams.Length; k++)
        {
            Vector2[] line = map.Streams[k].Line;
            int i = line.Length / 2;
            Vector2 along = (line[i + 1] - line[i - 1]).normalized, side = new(-along.y, along.x);
            Cases.Add(($"stream{k}", line[i] + side * 8f, line[i], false));
        }
        // 잔교 — 뭍 4m 뒤에서 잔교를 따라 바다로 (판 위로 올라서 끝까지 가야 한다), 잔교 옆 6m 는 바다로 (물가에서 멈춰야 한다)
        int n = 0;
        foreach (Vector4 d in PixelDress.Chapter0Docks)
        {
            if (n++ >= 2) break;
            var shore = new Vector2(d.x, d.y); var dir = new Vector2(d.z, d.w); var side = new Vector2(-dir.y, dir.x);
            Cases.Add(($"dock{n}_deck", shore - dir * 4f, shore + dir * 20f, true));
            Cases.Add(($"dock{n}_sea", shore - dir * 4f + side * 6f, shore + dir * 20f + side * 6f, false));
        }
    }

    private static int step;
    private static double phaseAt;
    private static int phase;
    private static int wetTicks, ticks;
    private static Vector3 startPos;
    private static Rigidbody body;
    private static PlayerMovement move;
    private static DokkaebiController ctrl;
    private static readonly List<string> report = new();

    [MenuItem("Dokkaebi/Debug/물가로 걸어 들어가 보기 (Play)")]
    public static void Run()
    {
        if (!EditorApplication.isPlaying) return;
        move = Object.FindAnyObjectByType<PlayerMovement>();
        if (move == null) { Debug.LogWarning("[WaterWalkProbe] 주인공 없음"); return; }
        body = move.GetComponent<Rigidbody>();
        ctrl = move.GetComponent<DokkaebiController>();
        System.IO.Directory.CreateDirectory("Temp/screens");
        NamhaeTourProbe.Bright();
        Plan(ZoneMap.Current.Map);
        step = 0; phase = 0; report.Clear();
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
        ChapterMap map = ZoneMap.Current != null ? ZoneMap.Current.Map : null;
        if (map == null) return;
        double now = EditorApplication.timeSinceStartup;
        if (step >= Cases.Count)
        {
            if (ctrl != null) ctrl.enabled = true;
            move.SetInput(Vector2.zero);
            EditorApplication.update -= Tick;
            foreach (string r in report) Debug.Log(r);
            Debug.Log($"[WaterWalkProbe] 끝 — {Cases.Count}곳");
            return;
        }
        var c = Cases[step];
        if (phase == 0)
        {
            // 걸을 수 있는 땅에 세운다 — from 에서 물 반대쪽으로 물러나며 찾는다
            Vector2 dir = (c.toward - c.from).normalized;
            Vector2 p = c.from;
            for (int k = 0; k < 80 && WaterWalk.Blocks(map, new Vector3(p.x, 0f, p.y)); k++) p -= dir * 0.5f;
            if (ctrl != null) ctrl.enabled = false;
            startPos = new Vector3(p.x, body.position.y, p.y);
            body.position = startPos; move.transform.position = startPos;
            body.linearVelocity = Vector3.zero;
            Camera cam = Camera.main;
            float yaw = cam != null ? cam.transform.eulerAngles.y : 0f;
            Vector3 local = Quaternion.Euler(0f, -yaw, 0f) * new Vector3(dir.x, 0f, dir.y);
            move.SetInput(new Vector2(local.x, local.z));
            wetTicks = 0; ticks = 0;
            phaseAt = now + 6.0; phase = 1;
            return;
        }
        if (phase == 1)
        {
            ticks++;
            if (WaterWalk.Blocks(map, body.position)) wetTicks++;
            if (now < phaseAt) return;
            move.SetInput(Vector2.zero);
            Vector3 end = body.position;
            float moved = Vector2.Distance(new Vector2(startPos.x, startPos.z), new Vector2(end.x, end.z));
            Vector2 dir = (c.toward - c.from).normalized;
            float into = Vector2.Dot(new Vector2(end.x - startPos.x, end.z - startPos.z), dir);
            bool touched = WaterWalk.IsWet(map, new Vector2(end.x, end.z) + dir * (WaterWalk.Look + 0.3f));
            bool onDeck = WaterWalk.IsWet(map, new Vector2(end.x, end.z)) && WaterWalk.OnCrossing(map, new Vector2(end.x, end.z));
            report.Add($"[WaterWalkProbe] {c.name} {(c.dock ? (onDeck ? "잔교 위에 섬" : "잔교에 못 오름") : (touched ? "물가에서 멈춤" : "물에 안 닿음"))} · 출발 ({startPos.x:0.0},{startPos.z:0.0}) → 끝 ({end.x:0.0},{end.z:0.0}) · 움직임 {moved:0.0}m · 물 쪽으로 {into:0.0}m · 물 안 틱 {wetTicks}/{ticks} · 끝 자리 물 {(WaterWalk.Blocks(map, end) ? "예" : "아니오")}");
            // 왜 멈췄나 — 앞 물 판정 · 곁 충돌체
            var ahead = new Vector3(dir.x, 0f, dir.y);
            string why = $"앞 0.45m 물막힘 {WaterWalk.Blocks(map, end + ahead * WaterWalk.Look)} · 앞 1m {WaterWalk.Blocks(map, end + ahead)}";
            foreach (Collider col in Physics.OverlapSphere(end + ahead * 0.5f, 0.6f))
                if (col.attachedRigidbody != body) why += $" · 충돌체 {col.name}({col.GetType().Name}, 부모 {(col.transform.parent != null ? col.transform.parent.name : "-")})";
            report.Add($"[WaterWalkProbe]   └ {why}");
            ScreenCapture.CaptureScreenshot($"Temp/screens/walk_{c.name}.png", 2);
            phaseAt = now + 0.6; phase = 2;
            return;
        }
        if (now < phaseAt) return;
        step++; phase = 0;
    }
}
