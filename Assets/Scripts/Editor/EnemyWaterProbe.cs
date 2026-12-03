using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 【점검】 결정 2-180 ⑦ — Play 중 적 하나를 물 건너편에 세우고 주인공을 맞은편 물가에 둔다 (조종은 끄고 체력은 계속 채운다).
/// 적이 주인공에게 다가오려다 물에 들어가는지 8초 동안 매 틱 센다. 그 사이 맵의 모든 적도 물 칸에 선 틱을 함께 센다.
/// 끝 장면은 Temp/screens/enemy_{이름}.png. 할 일 「적이 물가에서 멈추는지 Play 확인」(12-03).
/// </summary>
public static class EnemyWaterProbe
{
    /// <summary>(이름, 주인공 자리, 적 자리) — 둘 사이에 물이 있다</summary>
    private static readonly List<(string name, Vector2 player, Vector2 enemy)> Cases = new();

    private static void Plan(ChapterMap map)
    {
        Cases.Clear();
        // 저수지 — 동쪽 물가에 주인공, 북쪽 물가에 적 (WaterWalkProbe 와 같은 자리)
        Cases.Add(("reservoir", new Vector2(-122f, 38f), new Vector2(-146f, 52f)));
        // 냇물 — 가운데 선 한 점의 양옆 7m
        for (int k = 0; k < map.Streams.Length; k++)
        {
            Vector2[] line = map.Streams[k].Line;
            int i = line.Length / 2;
            Vector2 along = (line[i + 1] - line[i - 1]).normalized, side = new(-along.y, along.x);
            Cases.Add(($"stream{k}", line[i] + side * 3f, line[i] - side * 3f));
        }
        // 잔교 — 주인공은 잔교 끝, 적은 잔교 옆 뭍 (잔교로 돌아와야 하고 바다로 곧장 오면 안 된다)
        int n = 0;
        foreach (Vector4 d in PixelDress.Chapter0Docks)
        {
            if (n++ >= 2) break;
            var shore = new Vector2(d.x, d.y); var dir = new Vector2(d.z, d.w); var side = new Vector2(-dir.y, dir.x);
            Cases.Add(($"dock{n}", shore + dir * 6f, shore - dir * 1f + side * 5f));
        }
    }

    private static int step, phase;
    private static double phaseAt;
    private static int wetTicks, ticks, allWet, allTicks;
    private static readonly HashSet<string> wetNames = new();
    private static readonly HashSet<int> wasWet = new();
    private static float maxDepth; private static string maxDepthAt = "-"; private static int deepTicks;

    /// <summary>가장 가까운 마른 땅까지 거리 (0.1m 씩 · 32방향 · 12m 까지)</summary>
    private static float Depth(ChapterMap map, Vector3 p)
    {
        for (float r = 0.1f; r <= 12f; r += 0.1f)
            for (int a = 0; a < 32; a++)
            {
                float t = a * Mathf.PI / 16f;
                if (!WaterWalk.Blocks(map, p + new Vector3(Mathf.Cos(t), 0f, Mathf.Sin(t)) * r)) return r;
            }
        return 12f;
    }
    private static readonly Dictionary<int, (Vector3 p, double t)> lastDry = new();
    private static float closest, moved;
    private static Vector3 enemyStart;
    private static EnemyMovement enemy;
    private static Rigidbody playerBody;
    private static Health playerHealth;
    private static DokkaebiController ctrl;
    private static readonly List<string> report = new();

    [MenuItem("Dokkaebi/Debug/적이 물을 건너오나 보기 (Play)")]
    public static void Run()
    {
        if (!EditorApplication.isPlaying) return;
        var move = Object.FindAnyObjectByType<PlayerMovement>();
        if (move == null) { Debug.LogWarning("[EnemyWaterProbe] 주인공 없음"); return; }
        playerBody = move.GetComponent<Rigidbody>();
        playerHealth = move.GetComponent<Health>();
        ctrl = move.GetComponent<DokkaebiController>();
        if (ctrl != null) ctrl.enabled = false;
        move.SetInput(Vector2.zero);
        System.IO.Directory.CreateDirectory("Temp/screens");
        NamhaeTourProbe.Bright();
        Plan(ZoneMap.Current.Map);
        step = 0; phase = 0; report.Clear(); allWet = 0; allTicks = 0; wetNames.Clear(); wasWet.Clear(); lastDry.Clear(); maxDepth = 0f; maxDepthAt = "-"; deepTicks = 0;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
    }

    /// <summary>물 밖으로 물러난 뒤 물가에서 3m 더 — 둘 다 물가 가까이에 선다</summary>
    private static Vector2 Dry(ChapterMap map, Vector2 p, Vector2 away)
    {
        int k = 0;
        for (; k < 80 && WaterWalk.Blocks(map, new Vector3(p.x, 0f, p.y)); k++) p += away * 0.5f;
        return k > 0 ? p + away * 3f : p;   // 처음부터 마른 땅(잔교 위 등)이면 그대로
    }

    /// <summary>p 에서 to 쪽으로 걸어 처음 물 칸까지 거리 (없으면 -1)</summary>
    private static float ToWater(ChapterMap map, Vector3 p, Vector3 to)
    {
        Vector3 d = to - p; d.y = 0f; float len = d.magnitude; if (len < 0.01f) return -1f; d /= len;
        for (float t = 0f; t < len; t += 0.25f) if (WaterWalk.Blocks(map, p + d * t)) return t;
        return -1f;
    }

    private static void Put(Rigidbody body, Vector2 p)
    {
        var at = new Vector3(p.x, body.position.y, p.y);
        body.position = at; body.transform.position = at; body.linearVelocity = Vector3.zero;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
        ChapterMap map = ZoneMap.Current != null ? ZoneMap.Current.Map : null;
        if (map == null) return;
        double now = EditorApplication.timeSinceStartup;
        if (playerHealth != null) playerHealth.Heal(100000);

        // 맵의 모든 적 — 물 칸에 선 틱
        foreach (EnemyMovement e in Object.FindObjectsByType<EnemyMovement>())
        {
            if (!e.isActiveAndEnabled) continue;
            allTicks++;
            Vector3 ep = e.transform.position;
            int id = e.GetInstanceID();
            bool wet = WaterWalk.Blocks(map, ep);
            if (wet)
            {
                allWet++;
                float depth = Depth(map, ep);
                if (depth > maxDepth) { maxDepth = depth; maxDepthAt = $"{e.name}@({ep.x:0.0},{ep.z:0.0})"; }
                if (depth > 0.5f) deepTicks++;
                wetNames.Add($"{e.name}@({ep.x:0},{ep.z:0})");
                if (!wasWet.Contains(id))
                {
                    wasWet.Add(id);
                    var rb = e.GetComponent<Rigidbody>();
                    string from = lastDry.TryGetValue(id, out var ld) ? $"직전 마른 자리 ({ld.p.x:0.0},{ld.p.z:0.0}) {now - ld.t:0.00}초 전" : "처음 본 때부터 물 안";
                    var aggro = e.GetComponent<EnemyAggro>();
                    Debug.Log($"[EnemyWaterProbe] 물에 듦 {e.name}#{id} ({ep.x:0.0},{ep.z:0.0}) · {from} · 속도 ({(rb != null ? rb.linearVelocity.x : 0):0.0},{(rb != null ? rb.linearVelocity.z : 0):0.0}) · 운동학 {(rb != null && rb.isKinematic)} · 대상 {(aggro != null && aggro.Target != null ? aggro.Target.name : "-")} · 멈춤 {e.IsHalted} · 건너는곳 {WaterWalk.OnCrossing(map, new Vector2(ep.x, ep.z))}");
                }
            }
            else { lastDry[id] = (ep, now); wasWet.Remove(id); }
        }

        if (step >= Cases.Count)
        {
            if (ctrl != null) ctrl.enabled = true;
            EditorApplication.update -= Tick;
            foreach (string r in report) Debug.Log(r);
            Debug.Log($"[EnemyWaterProbe] 맵 전체 적 — 물 칸 틱 {allWet}/{allTicks} · 0.5m 넘게 깊이 {deepTicks} · 가장 깊이 {maxDepth:0.00}m {maxDepthAt}" + (wetNames.Count > 0 ? " · " + string.Join(" ", wetNames) : ""));
            Debug.Log($"[EnemyWaterProbe] 끝 — {Cases.Count}곳");
            return;
        }
        var c = Cases[step];
        if (phase == 0)
        {
            Vector2 toEnemy = (c.enemy - c.player).normalized;
            Vector2 pp = Dry(map, c.player, -toEnemy), ep = Dry(map, c.enemy, toEnemy);
            // 주인공 가까이의 산 적 하나를 데려온다 — 없으면 아무 적이나
            enemy = null; float best = float.MaxValue;
            foreach (EnemyMovement e in Object.FindObjectsByType<EnemyMovement>())
            {
                if (!e.isActiveAndEnabled) continue;
                var atk = e.GetComponent<EnemyAttack>();
                if (atk != null && atk.Kind != EnemyAttackKind.Melee) continue;   // 근접만 — 원거리는 거리를 두고 멈춘다
                var h = e.GetComponent<Health>();
                if (h != null && h.Current <= 0) continue;
                float dd = (e.transform.position - playerBody.position).sqrMagnitude;
                if (dd < best) { best = dd; enemy = e; }
            }
            if (enemy == null) { report.Add($"[EnemyWaterProbe] {c.name} 적 없음"); step++; return; }
            Put(playerBody, pp);
            Put(enemy.GetComponent<Rigidbody>(), ep);
            wetTicks = 0; ticks = 0; closest = float.MaxValue; moved = 0f;
            enemyStart = enemy.transform.position;
            phaseAt = now + 8.0; phase = 1;
            return;
        }
        if (phase == 1)
        {
            if (enemy == null || !enemy.isActiveAndEnabled) { report.Add($"[EnemyWaterProbe] {c.name} 적이 사라짐 (틱 {ticks})"); phase = 2; phaseAt = now; return; }
            ticks++;
            Vector3 ep = enemy.transform.position;
            if (WaterWalk.Blocks(map, ep)) wetTicks++;
            moved = Mathf.Max(moved, Vector2.Distance(new Vector2(ep.x, ep.z), new Vector2(enemyStart.x, enemyStart.z)));
            closest = Mathf.Min(closest, Vector3.Distance(new Vector3(ep.x, 0f, ep.z), new Vector3(playerBody.position.x, 0f, playerBody.position.z)));
            if (now < phaseAt) return;
            Vector3 pp = playerBody.position;
            report.Add($"[EnemyWaterProbe] {c.name} {enemy.name} · 물 안 틱 {wetTicks}/{ticks} · 끝 자리 물 {(WaterWalk.Blocks(map, ep) ? "예" : "아니오")} · 적 끝 ({ep.x:0.0},{ep.z:0.0}) · 주인공 ({pp.x:0.0},{pp.z:0.0}) · 가장 가까이 {closest:0.0}m · 대상 거리 {enemy.DistanceToTarget:0.0} · 출발 ({enemyStart.x:0.0},{enemyStart.z:0.0}) · 가장 멀리 {moved:0.0}m 움직임 · 출발→물가 {ToWater(map, enemyStart, pp):0.0}m · 끝→물가 {ToWater(map, ep, pp):0.0}m");
            ScreenCapture.CaptureScreenshot($"Temp/screens/enemy_{c.name}.png", 2);
            phaseAt = now + 0.6; phase = 2;
            return;
        }
        if (now < phaseAt) return;
        step++; phase = 0;
    }
}
