using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 【고목 뿌리 굴】 (2026-11-24 · 사용자 「A-a + A-d 진행」) — 소굴 방의 모양 · 막이 · 길. MonoBehaviour 없는 순수 계산이다.
///   · 모양: 고목 밑동 아래 둥글게 파인 굴 — 큰 타원 + 북서 곳간 굴 · 북동 샘 굴 · 남쪽 출발 굴길 · 고목 옆 돌문 홈.
///     가장자리는 사인 몇 겹으로 들쭉날쭉하게(잡음 대신 — 시안 스크립트와 게임이 같은 모양을 그리게)
///   · 막이: 북쪽 고목 밑동 · 뿌리 기둥 넷
///   · 길: 출발 → 스폰 → 고목(영감), 곳간 · 샘 · 돌문 갈래, 서 · 동 단 길 (Catmull-Rom 으로 굽힌다)
/// 바닥 그림(BunkerFloor) · 벽 부딪힘(BunkerHollowRoom) · 소품 자리(BunkerDressPlan) · 건물 자리 검사(BunkerLayout.CanPlace)가 같은 값을 읽는다.
/// 시안: scratchpad bunker_A/spec.py 와 같은 계산.
/// </summary>
public static class BunkerHollow
{
    // ── 모양 ─────────────────────────────────────────────

    /// <summary>방 모양의 부호 거리 (m) — 안이 음수. 막이(고목 · 기둥)는 넣지 않는다.</summary>
    public static float RoomSd(Vector2 p)
    {
        float r = Ellipse(p, 0f, -0.5f, 20.5f, 13.5f);
        r = SMin(r, Ellipse(p, -14.5f, 10.0f, 3.4f, 2.6f), 1.5f);                              // 북서 — 곳간 굴
        r = SMin(r, Ellipse(p, 12.8f, 8.8f, 4.6f, 3.3f), 1.5f);                                // 북동 — 샘 굴
        r = SMin(r, Capsule(p, new Vector2(0f, -12.5f), new Vector2(0f, -15.8f), 1.9f), 1.2f);  // 남 — 출발 굴길
        r = SMin(r, Capsule(p, new Vector2(5.0f, 10.0f), new Vector2(5.6f, 13.2f), 1.4f), 1.0f); // 북 — 돌문 홈
        r += Wobble(p);
        // 판(44 × 32) 밖으로는 나가지 않는다 — 출발 굴길 끝이 판 가장자리 0.3m 앞에서 막힌다 (벽 칸 · 윤곽이 닫히게)
        return Mathf.Max(r, Mathf.Max(Mathf.Abs(p.x) - (BunkerLayout.RoomWidth * 0.5f - 0.3f), Mathf.Abs(p.y) - (BunkerLayout.RoomDepth * 0.5f - 0.3f)));
    }

    /// <summary>고목 밑동 (북쪽, 막힘).</summary>
    public static readonly Vector2 TrunkCenter = new(0f, 12.6f);
    public static readonly Vector2 TrunkRadii = new(6.0f, 3.2f);

    public static float TrunkSd(Vector2 p)
        => Ellipse(p, TrunkCenter.x, TrunkCenter.y, TrunkRadii.x, TrunkRadii.y) + 0.35f * Mathf.Sin(1.3f * p.x + 0.4f);

    /// <summary>뿌리 기둥 넷 (x, z, 반지름).</summary>
    public static readonly Vector3[] Pillars =
    {
        new(-8.2f, 3.6f, 1.3f), new(8.8f, 1.6f, 1.2f), new(-4.2f, -8.8f, 1.0f), new(13.2f, -6.5f, 1.0f),
    };

    /// <summary>막이(고목 · 기둥)까지의 부호 거리.</summary>
    public static float BlockSd(Vector2 p)
    {
        float b = TrunkSd(p);
        foreach (Vector3 c in Pillars)
            b = Mathf.Min(b, Vector2.Distance(p, new Vector2(c.x, c.y)) - c.z);
        return b;
    }

    /// <summary>걸을 수 있는 땅의 부호 거리 — 방 안이고 막이 밖.</summary>
    public static float WalkSd(Vector2 p) => Mathf.Max(RoomSd(p), -BlockSd(p));

    public static bool Walkable(Vector2 p, float margin = 0f) => WalkSd(p) < -margin;

    /// <summary>
    /// 자리(건물 · 고정 자리)가 굴 안인가 — 가운데와 앞쪽(남) 가장자리 세 점을 본다.
    /// 뒤쪽은 뿌리벽에 조금 박혀도 된다(굴 벽에 기대 지은 모양).
    /// </summary>
    public static bool RectInside(Rect r)
    {
        float cx = r.center.x, w = r.width;
        return Walkable(new Vector2(cx, r.center.y)) && Walkable(new Vector2(cx, r.yMin))
            && Walkable(new Vector2(cx - w * 0.25f, r.yMin)) && Walkable(new Vector2(cx + w * 0.25f, r.yMin));
    }

    // ── 샘 · 물줄기 ───────────────────────────────────────

    /// <summary>샘물 웅덩이 반지름 (옆으로 긴 타원).</summary>
    public static readonly Vector2 SpringRadii = new(2.7f, 1.8f);

    /// <summary>샘 가운데에서 잰 타원 거리 — 1 이면 물가.</summary>
    public static float SpringQ(Vector2 p)
    {
        Vector2 s = new(BunkerLayout.SpringPosition.x, BunkerLayout.SpringPosition.z);
        return new Vector2((p.x - s.x) / SpringRadii.x, (p.y - s.y) / SpringRadii.y).magnitude;
    }

    /// <summary>샘에서 흘러내리는 가는 물줄기 (A-d).</summary>
    public static readonly Vector2[] TrickleControls = { new(10.4f, 8.0f), new(9.6f, 7.2f), new(8.4f, 6.9f) };

    private static Vector2[] trickle;
    public static Vector2[] Trickle => trickle ??= Smooth(TrickleControls, 12);

    public static float TrickleDistance(Vector2 p) => LineDistance(p, Trickle);

    // ── 길 ─────────────────────────────────────────────

    private static readonly Vector2[][] PathControls =
    {
        new Vector2[] { new(0f, -15.0f), new(-0.9f, -10.5f), new(0.9f, -6.0f), new(0f, -3.0f), new(-1.3f, 1.5f), new(1.0f, 5.4f), new(-1.4f, 8.4f) },   // 출발 → 스폰 → 고목(영감)
        new Vector2[] { new(-1.2f, 2.6f), new(-5.0f, 5.6f), new(-10.2f, 7.0f), new(-13.2f, 8.0f) },                                                     // 곳간
        new Vector2[] { new(0.9f, 4.2f), new(5.0f, 5.0f), new(9.2f, 5.6f), new(11.0f, 6.4f) },                                                          // 샘
        new Vector2[] { new(1.0f, 6.4f), new(3.6f, 8.6f), new(5.3f, 11.6f) },                                                                           // 돌문
        new Vector2[] { new(-0.4f, -9.8f), new(-5.5f, -10.6f), new(-10.0f, -9.6f), new(-14.6f, -5.6f), new(-16.0f, -1.6f) },                            // 서쪽 (작업대 · 대장간)
        new Vector2[] { new(0.4f, -9.8f), new(5.5f, -10.6f), new(10.0f, -9.6f), new(14.6f, -5.6f), new(15.6f, -1.2f) },                                 // 동쪽 (잡화 · 장부방)
    };

    private static List<Vector2[]> paths;

    public static IReadOnlyList<Vector2[]> Paths
    {
        get
        {
            if (paths != null) return paths;
            paths = new List<Vector2[]>();
            foreach (Vector2[] c in PathControls) paths.Add(Smooth(c, 12));
            return paths;
        }
    }

    public static float PathDistance(Vector2 p)
    {
        float best = float.MaxValue;
        foreach (Vector2[] line in Paths) best = Mathf.Min(best, LineDistance(p, line));
        return best;
    }

    // ── 벽 부딪힘 칸 ─────────────────────────────────────

    /// <summary>
    /// 벽 칸 — step 간격 격자에서 「방 밖인데 이웃(상하좌우)에 방 안 칸이 있는」 칸의 가운데. 부딪힘 상자를 이 칸마다 하나 둔다.
    /// 광선으로 윤곽을 따면 굴길 · 홈 같은 오목한 곳을 가로지르는 판이 생겨 칸으로 한다.
    /// </summary>
    public static List<Vector2> WallCells(float step = 0.5f)
        => EdgeCells(step, p => RoomSd(p) >= 0f, p => RoomSd(p) < 0f);

    /// <summary>고목 밑동 칸 — 밑동 안인데 이웃에 걸을 땅이 있는 칸.</summary>
    public static List<Vector2> TrunkCells(float step = 0.5f)
        => EdgeCells(step, p => TrunkSd(p) < 0f && RoomSd(p) < 0.5f, p => TrunkSd(p) >= 0f && RoomSd(p) < 0f);

    private static List<Vector2> EdgeCells(float step, System.Func<Vector2, bool> solid, System.Func<Vector2, bool> open)
    {
        var cells = new List<Vector2>();
        float hx = BunkerLayout.RoomWidth * 0.5f, hz = BunkerLayout.RoomDepth * 0.5f;
        for (float z = -hz + step * 0.5f; z < hz; z += step)
        for (float x = -hx + step * 0.5f; x < hx; x += step)
        {
            var p = new Vector2(x, z);
            if (!solid(p)) continue;
            if (open(p + new Vector2(step, 0f)) || open(p - new Vector2(step, 0f)) || open(p + new Vector2(0f, step)) || open(p - new Vector2(0f, step)))
                cells.Add(p);
        }
        return cells;
    }

    // ── 벽 윤곽 (3D 뿌리벽용) ──────────────────────────────

    private static List<Vector2> outline;

    /// <summary>
    /// 굴 벽 윤곽 한 바퀴 — 0.25m 격자의 마칭 스퀘어로 RoomSd = 0 선을 잇고, 가장 긴 고리를 spacing 간격으로 다시 짚는다.
    /// 3D 뿌리벽(BunkerHollowMesh)이 이 선을 따라 선다.
    /// </summary>
    public static List<Vector2> OutlineLoop(float spacing = 0.5f)
    {
        if (outline != null && Mathf.Approximately(outlineSpacing, spacing)) return outline;
        const float s = 0.25f;
        float x0 = -BunkerLayout.RoomWidth * 0.5f, z0 = -BunkerLayout.RoomDepth * 0.5f;
        int nx = Mathf.RoundToInt(BunkerLayout.RoomWidth / s), nz = Mathf.RoundToInt(BunkerLayout.RoomDepth / s);
        var f = new float[nx + 1, nz + 1];
        for (int i = 0; i <= nx; i++)
        for (int j = 0; j <= nz; j++)
            f[i, j] = RoomSd(new Vector2(x0 + i * s, z0 + j * s));

        // 모서리 번호: 가로 (i,j)-(i+1,j) = 2·(j·(nx+1)+i), 세로 (i,j)-(i,j+1) = 2·(j·(nx+1)+i)+1
        int H(int i, int j) => 2 * (j * (nx + 1) + i);
        int V(int i, int j) => 2 * (j * (nx + 1) + i) + 1;
        var point = new Dictionary<int, Vector2>();
        var links = new Dictionary<int, List<int>>();
        Vector2 Cross(int i0, int j0, int i1, int j1)
        {
            float a0 = f[i0, j0], a1 = f[i1, j1];
            float t = Mathf.Abs(a1 - a0) < 1e-6f ? 0.5f : a0 / (a0 - a1);
            return new Vector2(x0 + Mathf.Lerp(i0, i1, t) * s, z0 + Mathf.Lerp(j0, j1, t) * s);
        }
        void Link(int e0, int e1)
        {
            if (!links.TryGetValue(e0, out var l0)) links[e0] = l0 = new List<int>();
            if (!links.TryGetValue(e1, out var l1)) links[e1] = l1 = new List<int>();
            l0.Add(e1); l1.Add(e0);
        }
        var hit = new List<int>(4);
        for (int i = 0; i < nx; i++)
        for (int j = 0; j < nz; j++)
        {
            hit.Clear();
            if ((f[i, j] < 0f) != (f[i + 1, j] < 0f)) { int e = H(i, j); point[e] = Cross(i, j, i + 1, j); hit.Add(e); }
            if ((f[i + 1, j] < 0f) != (f[i + 1, j + 1] < 0f)) { int e = V(i + 1, j); point[e] = Cross(i + 1, j, i + 1, j + 1); hit.Add(e); }
            if ((f[i, j + 1] < 0f) != (f[i + 1, j + 1] < 0f)) { int e = H(i, j + 1); point[e] = Cross(i, j + 1, i + 1, j + 1); hit.Add(e); }
            if ((f[i, j] < 0f) != (f[i, j + 1] < 0f)) { int e = V(i, j); point[e] = Cross(i, j, i, j + 1); hit.Add(e); }
            if (hit.Count == 2) Link(hit[0], hit[1]);
            else if (hit.Count == 4) { Link(hit[0], hit[1]); Link(hit[2], hit[3]); }
        }

        // 고리 잇기 — 가장 긴 것
        var used = new HashSet<int>();
        List<Vector2> best = new();
        foreach (int start in links.Keys)
        {
            if (used.Contains(start)) continue;
            var loop = new List<Vector2>();
            int prev = -1, cur = start;
            while (cur >= 0 && used.Add(cur))
            {
                loop.Add(point[cur]);
                int next = -1;
                foreach (int nb in links[cur]) if (nb != prev && !used.Contains(nb)) { next = nb; break; }
                prev = cur; cur = next;
            }
            if (loop.Count > best.Count) best = loop;
        }

        // 고르게 다시 짚기
        var res = new List<Vector2>();
        if (best.Count > 2)
        {
            best.Add(best[0]);
            float carry = 0f;
            res.Add(best[0]);
            for (int k = 1; k < best.Count; k++)
            {
                Vector2 a = best[k - 1], b = best[k];
                float len = Vector2.Distance(a, b), t = spacing - carry;
                while (t <= len) { res.Add(Vector2.Lerp(a, b, t / len)); t += spacing; }
                carry = len - (t - spacing);
            }
            if (res.Count > 1 && Vector2.Distance(res[res.Count - 1], res[0]) < spacing * 0.5f) res.RemoveAt(res.Count - 1);
        }
        outline = res;
        outlineSpacing = spacing;
        return outline;
    }

    private static float outlineSpacing;

    /// <summary>방 벽의 바깥 방향 (RoomSd 기울기).</summary>
    public static Vector2 Outward(Vector2 p)
    {
        const float e = 0.05f;
        var g = new Vector2(RoomSd(p + new Vector2(e, 0f)) - RoomSd(p - new Vector2(e, 0f)), RoomSd(p + new Vector2(0f, e)) - RoomSd(p - new Vector2(0f, e)));
        return g.sqrMagnitude < 1e-8f ? Vector2.up : g.normalized;
    }

    // ── 도구 ─────────────────────────────────────────────

    private static float Wobble(Vector2 p)
        => 0.42f * Mathf.Sin(0.33f * p.x + 1.1f) * Mathf.Cos(0.29f * p.y + 0.4f)
         + 0.26f * Mathf.Sin(0.21f * p.x - 0.37f * p.y + 2.3f)
         + 0.12f * Mathf.Sin(0.9f * p.x + 0.7f * p.y + 0.5f);

    private static float Ellipse(Vector2 p, float cx, float cz, float rx, float rz)
        => (new Vector2((p.x - cx) / rx, (p.y - cz) / rz).magnitude - 1f) * Mathf.Min(rx, rz);

    private static float Capsule(Vector2 p, Vector2 a, Vector2 b, float r) => Segment(p, a, b) - r;

    private static float SMin(float a, float b, float k)
    {
        float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
        return b * (1f - h) + a * h - k * h * (1f - h);
    }

    public static float Segment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float k = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * k);
    }

    public static float LineDistance(Vector2 p, Vector2[] line)
    {
        float best = float.MaxValue;
        for (int i = 0; i < line.Length - 1; i++) best = Mathf.Min(best, Segment(p, line[i], line[i + 1]));
        return best;
    }

    /// <summary>조절점을 Catmull-Rom 으로 촘촘히.</summary>
    public static Vector2[] Smooth(Vector2[] c, int per)
    {
        var pts = new List<Vector2>();
        for (int i = 0; i < c.Length - 1; i++)
        {
            Vector2 p0 = c[Mathf.Max(0, i - 1)], p1 = c[i], p2 = c[i + 1], p3 = c[Mathf.Min(c.Length - 1, i + 2)];
            for (int k = 0; k < per; k++)
            {
                float t = k / (float)per, t2 = t * t, t3 = t2 * t;
                pts.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
            }
        }
        pts.Add(c[c.Length - 1]);
        return pts.ToArray();
    }
}
