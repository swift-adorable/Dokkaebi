using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

/// <summary>
/// 【지도 잔 디테일】 (2026-11-24 사용자 「디테일들이 너무 다르잖아. 소품들도 마찬가지고」 — 덕코프 제로존 지도 · 낚시터 화면과 비교)
/// 지도 굽기 전용(게임 씬은 그대로). 맵 표 · 꾸밈 자리에서 읽어 작은 입체 · 바닥 무늬를 더한다:
///   · 바다 — 해안선(ZoneMapTable.CoastOf)으로 땅 · 바다를 갈라 바닷가에 얕은 물빛 띠 · 물보라 · 반짝임을 두고 멀리서 검게 잠긴다
///   · 땅 — 풀 포기 · 들꽃 · 마을 · 갈림길 둘레 흙마당(가장자리가 해진) · 집 앞에서 길로 난 오솔길 · 고랑 진 밭
///   · 물 — 냇물 다리(큰길) · 징검돌(곁길) · 둑의 갈대 · 마을 가까운 만에 나루(잔교 · 나룻배 · 독 · 궤짝)
///   · 소품 — 길가 소달구지 · 손수레 · 장작 · 볏가리 · 고추 말리는 시렁, 갈림길 장승, 마을마다 장독대 · 헛간 · 뒷간 · 우물 · 돌담 · 밭 울타리
///   · 나무 — 솔(층진 갓) · 감나무(주황 감) 섞기
/// 걷기와는 상관없다 — 작고 낮게만 세운다(막는 것처럼 보이지 않게).
/// </summary>
public sealed partial class MapRender3D
{
    private static readonly Color PineLeaf = Hex(0x3E5E3A), PineLeaf2 = Hex(0x47683F);
    private static readonly Color Wood = Hex(0x7A5634), WoodDark = Hex(0x5A3E26), Straw = Hex(0xC8A55E), StoneWall = Hex(0x8C877A);
    private static readonly Color JarColor = Hex(0x4A3020), Persimmon = Hex(0xE07A2A), Thatch = Hex(0xB59A5E), Pepper = Hex(0xB8402E);
    private static readonly Color SeaShallow = Hex(0x4E7C88), SeaDeep = Hex(0x23405A), Foam = Hex(0xC9D6CF), Sand = Hex(0xB7A37A);
    private static readonly Color SoilDark = Hex(0x6E5434), SoilLight = Hex(0x8C6B45), Sprout = Hex(0x6F8A3A), Reed = Hex(0x8E9550), ReedTan = Hex(0xB3A56C);

    // ── 땅 · 바다 ─────────────────────────────────────────────────

    private bool[] land;        // 바닥 그림 화소마다 땅인가 (해안선 없으면 null = 다 땅)
    private float[] seaDist;    // 1m 칸 · 땅에서 떨어진 거리 (땅이면 0)

    /// <summary>해안선 다각형을 칸에 채운다 (가로줄마다 교차점 사이).</summary>
    private static bool[] Fill(Vector2[] poly, int w, int h, System.Func<int, float> rowZ, System.Func<float, float> colOf)
    {
        var m = new bool[w * h];
        var xs = new List<float>();
        for (int y = 0; y < h; y++)
        {
            float z = rowZ(y);
            xs.Clear();
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[i], b = poly[j];
                if ((a.y > z) != (b.y > z))
                    xs.Add(a.x + (z - a.y) / (b.y - a.y) * (b.x - a.x));
            }
            xs.Sort();
            for (int k = 0; k + 1 < xs.Count; k += 2)
            {
                int x0 = Mathf.Max(0, Mathf.CeilToInt(colOf(xs[k]))), x1 = Mathf.Min(w - 1, Mathf.FloorToInt(colOf(xs[k + 1])));
                for (int x = x0; x <= x1; x++) m[y * w + x] = true;
            }
        }
        return m;
    }

    private void BuildLand()
    {
        Vector2[] coast = ZoneMapTable.CoastOf(map.Chapter);
        if (coast == null || coast.Length < 3) return;
        land = Fill(coast, F.W, F.H, y => F.World(0, y).y, wx => (wx + map.HalfSize.x) * F.Ppm - 0.5f);
        // 1m 칸 — 땅에서의 거리 (모따기 두 번 훑기)
        int w = Mathf.CeilToInt(map.HalfSize.x * 2f), h = Mathf.CeilToInt(map.HalfSize.y * 2f);
        bool[] l1 = Fill(coast, w, h, y => y + 0.5f - map.HalfSize.y, wx => wx + map.HalfSize.x - 0.5f);
        var d = new float[w * h];
        for (int i = 0; i < d.Length; i++) d[i] = l1[i] ? 0f : 1e6f;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x; float v = d[i];
                if (x > 0) v = Mathf.Min(v, d[i - 1] + 1f);
                if (y > 0) v = Mathf.Min(v, d[i - w] + 1f);
                if (x > 0 && y > 0) v = Mathf.Min(v, d[i - w - 1] + 1.414f);
                if (x < w - 1 && y > 0) v = Mathf.Min(v, d[i - w + 1] + 1.414f);
                d[i] = v;
            }
        for (int y = h - 1; y >= 0; y--)
            for (int x = w - 1; x >= 0; x--)
            {
                int i = y * w + x; float v = d[i];
                if (x < w - 1) v = Mathf.Min(v, d[i + 1] + 1f);
                if (y < h - 1) v = Mathf.Min(v, d[i + w] + 1f);
                if (x < w - 1 && y < h - 1) v = Mathf.Min(v, d[i + w + 1] + 1.414f);
                if (x > 0 && y < h - 1) v = Mathf.Min(v, d[i + w - 1] + 1.414f);
                d[i] = v;
            }
        ExactSeaDist(coast, l1, d, w, h);
        seaDist = d;
    }

    /// <summary>
    /// 결정 2-185 (할 일 「해안선 곧은 모서리」) — 모따기 거리(8방향)는 등고선이 팔각형 곧은 변으로 꺾이고, 땅 칸이 모두 0 이라
    /// 물가 선이 1m 칸 줄을 따라 각졌다. 바닷가 45m 안은 해안선을 두 번 깎아 다듬은 곡선까지의 실제 거리로 바꾸고, 땅 안은 음수로 둔다.
    /// 해안선 자체(땅 · 바다 가름 · 물 칸 지도 · 도트 바닥)는 그대로다.
    /// </summary>
    private void ExactSeaDist(Vector2[] coast, bool[] land1, float[] d, int w, int h)
    {
        // 다듬은 해안선 (Chaikin 두 번, 닫힌 선)
        var pts = new List<Vector2>(coast);
        for (int it = 0; it < 2; it++)
        {
            var nx = new List<Vector2>(pts.Count * 2);
            for (int k = 0; k < pts.Count; k++)
            {
                Vector2 a = pts[k], b = pts[(k + 1) % pts.Count];
                nx.Add(Vector2.Lerp(a, b, 0.25f)); nx.Add(Vector2.Lerp(a, b, 0.75f));
            }
            pts = nx;
        }
        // 8m 바구니
        const float B = 8f;
        int bw = Mathf.CeilToInt(w / B) + 1, bh = Mathf.CeilToInt(h / B) + 1;
        var buckets = new List<int>[bw * bh];
        float ox = map.HalfSize.x, oz = map.HalfSize.y;
        for (int k = 0; k < pts.Count; k++)
        {
            Vector2 a = pts[k], b = pts[(k + 1) % pts.Count];
            int x0 = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(a.x, b.x) + ox) / B), 0, bw - 1), x1 = Mathf.Clamp(Mathf.FloorToInt((Mathf.Max(a.x, b.x) + ox) / B), 0, bw - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(a.y, b.y) + oz) / B), 0, bh - 1), z1 = Mathf.Clamp(Mathf.FloorToInt((Mathf.Max(a.y, b.y) + oz) / B), 0, bh - 1);
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) (buckets[z * bw + x] ??= new List<int>()).Add(k);
        }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                bool isLand = land1[i];
                float reach = isLand ? 6f : 45f;
                if (!isLand && d[i] > reach) continue;
                var p = new Vector2(x + 0.5f - ox, y + 0.5f - oz);
                int bx = Mathf.FloorToInt((p.x + ox) / B), bz = Mathf.FloorToInt((p.y + oz) / B), r = Mathf.CeilToInt(reach / B);
                float best = reach * reach;
                for (int z = Mathf.Max(0, bz - r); z <= Mathf.Min(bh - 1, bz + r); z++)
                    for (int xx = Mathf.Max(0, bx - r); xx <= Mathf.Min(bw - 1, bx + r); xx++)
                    {
                        List<int> lst = buckets[z * bw + xx];
                        if (lst == null) continue;
                        foreach (int k in lst)
                        {
                            Vector2 a = pts[k], ab = pts[(k + 1) % pts.Count] - a;
                            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                            float dd = (a + ab * t - p).sqrMagnitude;
                            if (dd < best) best = dd;
                        }
                    }
                float dist = Mathf.Sqrt(best);
                d[i] = isLand ? -dist : dist;
            }
    }

    /// <summary>땅에서 떨어진 거리(m) — 해안선이 없으면 늘 0.</summary>
    public float SeaDist(Vector2 p)
    {
        if (seaDist == null) return 0f;
        int w = Mathf.CeilToInt(map.HalfSize.x * 2f), h = Mathf.CeilToInt(map.HalfSize.y * 2f);
        float fx = p.x + map.HalfSize.x - 0.5f, fy = p.y + map.HalfSize.y - 0.5f;
        int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, w - 1), y0 = Mathf.Clamp(Mathf.FloorToInt(fy), 0, h - 1);
        int x1 = Mathf.Min(x0 + 1, w - 1), y1 = Mathf.Min(y0 + 1, h - 1);
        float tx = Mathf.Clamp01(fx - x0), ty = Mathf.Clamp01(fy - y0);
        return Mathf.Lerp(Mathf.Lerp(seaDist[y0 * w + x0], seaDist[y0 * w + x1], tx), Mathf.Lerp(seaDist[y1 * w + x0], seaDist[y1 * w + x1], tx), ty);
    }

    private bool IsSea(Vector2 p) => seaDist != null && SeaDist(p) > 0.5f;

    /// <summary>바다 화소의 빛깔 — 물가 물보라 · 얕은 물빛 · 깊은 물 · 반짝임.</summary>
    private Color SeaColor(Vector2 q, int x, int y)
    {
        float sd = SeaDist(q) + (Mathf.PerlinNoise(q.x * 0.3f + 11f, q.y * 0.3f + 4f) - 0.5f) * 1.4f;
        Color c = Color.Lerp(SeaShallow, SeaDeep, Ss(1.5f, 12f, sd));
        c *= 1f + (Mathf.PerlinNoise(q.x * 0.12f + 70f, q.y * 0.5f + 3f) - 0.5f) * 0.14f;   // 물결 줄
        c = Color.Lerp(c, Sand, Ss(1.1f, 0.2f, sd) * 0.55f);                               // 물가 모래빛
        float foam = Ss(1.6f, 0.9f, sd) * Ss(0.35f, 0.9f, sd) * Mathf.PerlinNoise(q.x * 0.9f + 5f, q.y * 0.9f + 50f);
        c = Color.Lerp(c, Foam, foam * 0.8f);                                                 // 물보라 띠
        if (Hash(x * 3 + 1, y * 5 + 7) > 0.992f && Mathf.PerlinNoise(q.x * 0.25f + 9f, q.y * 0.25f) > 0.5f)
            c = Color.Lerp(c, Color.white, 0.75f);                                            // 반짝임
        return c;
    }

    // ── 바닥 무늬 계획 ─────────────────────────────────────────────

    private float[] extraE;   // 흙마당 · 오솔길 (안이 음수) — 길 마당(PathE)에 더한다
    private int[] fieldId;    // 밭 (-1 = 아님)
    private readonly List<(Vector2 c, Vector2 size, bool alongX)> fields = new();
    private readonly List<Vector2> junctions = new();
    private readonly List<Rect> houseRects = new();
    private readonly List<(Vector2 a, Vector2 b)> lanes = new();
    private readonly List<Vector2[]> laneLines = new();
    private Vector2[][] roads;
    private float[] roadHw;

    private int Idx(Vector2 p) => F.Index(p);

    // 0장 밭 표는 PixelDress.Chapter0Fields (게임 바닥 · 꾸밈과 같이 쓴다)
    private bool OnLand(Vector2 p) => land == null || land[Idx(p)];

    /// <summary>작은 것을 세워도 되는 땅 — 섬 안 · 막힘 · 길 · 물 · 집터 밖.</summary>
    private bool Open(Vector2 p, float r)
    {
        int i = Idx(p);
        return OnLand(p) && F.Block[i] < -r && F.Water[i] > r && F.PathE[i] > r * 0.6f && !F.InPatch(p, r) && Darkness(p) < 0.3f;
    }

    private void PlanDetails()
    {
        BuildLand();
        roads = PixelDress.Paths(map.Chapter);
        roadHw = new float[roads.Length];
        for (int k = 0; k < roads.Length; k++)
            roadHw[k] = map.Chapter == 0 && k < PixelDress.Chapter0PathHalfWidths.Length ? PixelDress.Chapter0PathHalfWidths[k] : DressPlan.PathHalfWidth;
        junctions.AddRange(DressPlan.Junctions(roads));
        foreach (ZoneArea a in map.Areas)
            foreach (LockSite s in LockSiteTable.OpenHouses(map, a.ZoneId))
                houseRects.Add(s.Footprint);

        int w = F.W, h = F.H;
        extraE = new float[w * h];
        for (int i = 0; i < extraE.Length; i++) extraE[i] = 99f;
        fieldId = new int[w * h];
        for (int i = 0; i < fieldId.Length; i++) fieldId[i] = -1;

        void Stamp(Vector2 lo, Vector2 hi, System.Func<Vector2, float> e)
        {
            for (int y = Mathf.Max(0, F.Py(lo.y)); y <= Mathf.Min(h - 1, F.Py(hi.y)); y++)
                for (int x = Mathf.Max(0, F.Px(lo.x)); x <= Mathf.Min(w - 1, F.Px(hi.x)); x++)
                {
                    int i = y * w + x;
                    float v = e(F.World(x, y));
                    if (v < extraE[i]) extraE[i] = v;
                }
        }
        // 흙마당 — 마을 가운데 · 갈림길 · 집 앞 (윤곽을 각도 노이즈로 들쭉날쭉)
        var spots = new List<(Vector2 c, float r)>();
        // v5 (2026-11-24 사용자 「집 앞 동그랗게 한 부분들 … 좀 더 작게하거나 없애서」) — 마을 마당은 작게(8m), 집 앞 둥근 마당은 없애고
        //   대문 앞에 밟혀 닳은 낮고 넓적한 자리만 (아래 apron). 갈림길에는 흙마당을 두지 않는다.
        foreach (MapAnchor an in map.Anchors)
            if (an.Kind == MapAnchorKind.Landmark) spots.Add((new Vector2(an.Position.x, an.Position.z), 8f));
        // 집 앞 흙 자리는 집(LockedSite.GatePath)이 대문부터 그린다 (결정 2-166) — 지도는 그 집을 그대로 찍는다
        foreach (var (c, r) in spots)
        {
            float seed = c.x * 0.13f + c.y * 0.07f;
            Stamp(c - Vector2.one * r * 1.5f, c + Vector2.one * r * 1.5f, q =>
            {
                Vector2 v = q - c;
                float ang = Mathf.Atan2(v.y, v.x);
                float rr = r * (0.7f + 0.6f * Mathf.PerlinNoise(Mathf.Cos(ang) * 1.3f + seed, Mathf.Sin(ang) * 1.3f + seed));
                return v.magnitude - rr;
            });
        }
        // 집 앞 → 가까운 길로 난 오솔길
        foreach (Rect r in houseRects)
        {
            var door = new Vector2(r.center.x, r.yMin - 2f);
            Vector2 best = door; float bd = float.MaxValue;
            foreach (Vector2[] line in roads)
                foreach (Vector2 p in line)
                {
                    float dd = (p - door).sqrMagnitude;
                    if (dd < bd) { bd = dd; best = p; }
                }
            if (bd > 70f * 70f || bd < 9f) continue;
            // 결정 2-166 — 돌담은 실제 집 앞 길(게임 길 자료) 곁에만: 이 집터 남쪽 가운데 앞에서 시작하는 길을 찾는다 (곧은 가상선 곁에 서면 길과 엇갈렸다)
            foreach (Vector2[] line in roads)
                if (line.Length > 1 && Mathf.Abs(line[0].x - r.center.x) < 3f && line[0].y < r.yMin && line[0].y > r.yMin - 12f)
                    laneLines.Add(line);
            continue;   // v5: 칠하지 않는다 — 집 앞 길은 게임 길 자료(lane)에 이미 있어 겹쳐 꼬투리가 생겼다
#pragma warning disable CS0162
            Vector2 a0 = door, ab = best - door;
            Stamp(Vector2.Min(door, best) - Vector2.one * 3f, Vector2.Max(door, best) + Vector2.one * 3f, q =>
            {
                float t = Mathf.Clamp01(Vector2.Dot(q - a0, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                float wob = (Mathf.PerlinNoise(q.x * 0.2f + 31f, q.y * 0.2f) - 0.5f) * 1.6f;
                return (q - (a0 + ab * t + new Vector2(-ab.y, ab.x).normalized * wob)).magnitude - 1.0f;
            });
#pragma warning restore CS0162
        }
        // 밭 — v5 (2026-11-24 사용자 「밭 … 너무 뜬금없이 배치하지마」): 마을에서 15 ~ 55m 안 길가에만, 길 가장자리에서 2.5 ~ 4m 옆으로,
        //   길 방향으로 길게 — 들 한가운데 떠 있는 밭은 두지 않는다. 마을마다 둘까지.
        // 0장은 사용자가 v5 지도를 보고 이음 길을 그은 밭 자리 그대로 (길이 바뀌어도 밭이 옮겨 다니지 않게 · 2026-11-24)
        var fixedFields = map.Chapter == 0 ? PixelDress.Chapter0Fields : null;
        if (fixedFields != null)
            foreach (var (c, size, alongX) in fixedFields)
            {
                fields.Add((c, size, alongX));
                int id = fields.Count - 1;
                for (int y = Mathf.Max(0, F.Py(c.y - size.y * 0.5f)); y <= Mathf.Min(h - 1, F.Py(c.y + size.y * 0.5f)); y++)
                    for (int x = Mathf.Max(0, F.Px(c.x - size.x * 0.5f)); x <= Mathf.Min(w - 1, F.Px(c.x + size.x * 0.5f)); x++)
                        if (F.PathE[y * w + x] > 0.5f) fieldId[y * w + x] = id;
            }
        foreach (MapAnchor an in map.Anchors)
        {
            if (fixedFields != null) break;
            if (an.Kind != MapAnchorKind.Landmark) continue;
            var lc = new Vector2(an.Position.x, an.Position.z);
            var cands = new List<(Vector2 c, Vector2 size, bool alongX)>();
            for (int k = 0; k < roads.Length; k++)
            {
                Vector2[] line = roads[k];
                for (int i = 1; i < line.Length; i++)
                {
                    float dl = (line[i] - lc).magnitude;
                    if (dl < 15f || dl > 55f) continue;
                    Vector2 dir = (line[i] - line[i - 1]).normalized;
                    bool alongX = Mathf.Abs(dir.x) > Mathf.Abs(dir.y);
                    foreach (float sgn in new[] { -1f, 1f })
                    {
                        Vector2 nrm = new Vector2(-dir.y, dir.x) * sgn;
                        var size = alongX ? new Vector2(Rf(14f, 20f), Rf(8f, 11f)) : new Vector2(Rf(8f, 11f), Rf(14f, 20f));
                        float across = alongX ? size.y : size.x;
                        cands.Add((line[i] + nrm * (roadHw[k] + Rf(2.5f, 4f) + across * 0.5f), size, alongX));
                    }
                }
            }
            // 섞어서 고르되 같은 장은 늘 같게 (rnd 씨앗 고정)
            for (int i = cands.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); (cands[i], cands[j]) = (cands[j], cands[i]); }
            int made = 0;
            foreach (var (c, size, alongX) in cands)
            {
                if (made >= 2) break;
                bool ok = true;
                for (float u = -0.5f; u <= 0.5f && ok; u += 0.25f)
                    for (float v = -0.5f; v <= 0.5f && ok; v += 0.25f)
                        ok = Open(c + new Vector2(u * (size.x + 2f), v * (size.y + 2f)), 1.2f);
                foreach (var f in fields)
                    if (ok && Mathf.Abs(f.c.x - c.x) < (f.size.x + size.x) * 0.5f + 4f && Mathf.Abs(f.c.y - c.y) < (f.size.y + size.y) * 0.5f + 4f) ok = false;
                var fr = new Rect(c - size * 0.5f - Vector2.one * 3f, size + Vector2.one * 6f);
                foreach (Rect r in houseRects)
                    if (ok && r.Overlaps(fr)) ok = false;
                foreach (MapBlock mb in map.Blocks)
                    if (ok && mb.Kind == MapBlockKind.Paddy && new Rect(mb.Center.x - mb.Size.x * 0.5f, mb.Center.y - mb.Size.z * 0.5f, mb.Size.x, mb.Size.z).Overlaps(fr)) ok = false;
                if (!ok) continue;
                fields.Add((c, size, alongX)); made++;
                int id = fields.Count - 1;
                for (int y = Mathf.Max(0, F.Py(c.y - size.y * 0.5f)); y <= Mathf.Min(h - 1, F.Py(c.y + size.y * 0.5f)); y++)
                    for (int x = Mathf.Max(0, F.Px(c.x - size.x * 0.5f)); x <= Mathf.Min(w - 1, F.Px(c.x + size.x * 0.5f)); x++)
                        fieldId[y * w + x] = id;
            }
        }
    }

    /// <summary>바닥 한 화소 — 길 · 물 · 숲을 칠한 뒤 덧칠 (풀 포기 · 들꽃 · 밭 · 바다).</summary>
    private Color GroundDetail(Color c, Vector2 q, int x, int y, int i, bool grassy)
    {
        if (land != null && !land[i]) return SeaColor(q, x, y);
        if (grassy)
        {
            float tuft = Mathf.PerlinNoise(q.x * 1.9f + 5f, q.y * 1.9f + 91f);
            if (tuft > 0.64f) c *= 0.9f - (tuft - 0.64f) * 0.6f;                     // 풀 포기 그늘
            float h = Hash(x * 7 + 3, y * 11 + 5);
            if (h > 0.9975f) c = Color.Lerp(c, h > 0.9991f ? Hex(0xF2EFE6) : h > 0.9984f ? Hex(0xE8C858) : Hex(0xD98AA8), 0.85f);   // 들꽃
        }
        int f = fieldId != null ? fieldId[i] : -1;
        if (f >= 0)
        {
            var fd = fields[f];
            Vector2 lq = q - fd.c;
            float along = fd.alongX ? lq.y : lq.x;
            float edge = Mathf.Max(Mathf.Abs(lq.x) - fd.size.x * 0.5f, Mathf.Abs(lq.y) - fd.size.y * 0.5f);
            float rows = Mathf.Sin(along * Mathf.PI / 0.6f);
            Color soil = Color.Lerp(SoilDark, SoilLight, 0.5f + rows * 0.45f);
            if (rows > 0.55f && (f % 2 == 0)) soil = Color.Lerp(soil, Sprout, 0.55f);   // 반은 싹 튼 밭
            c = Color.Lerp(c, soil, Ss(0.1f, -0.7f, edge));
        }
        return c;
    }

    // ── 입체 디테일 ────────────────────────────────────────────────

    private int Details()
    {
        int n = 0;
        int lastTris = 0;
        void Chk(string name) { Trace.Add($"{name} {rnd.Count}"); TrisLog.Add($"{name} {kit.Tris - lastTris}"); lastTris = kit.Tris; }
        n += Bridges(); Chk("Bridges");
        n += Reeds(); Chk("Reeds");
        n += Docks(); Chk("Docks");
        n += RoadProps(); Chk("RoadProps");
        n += Villages(); Chk("Villages");
        n += CoastScrub(); Chk("CoastScrub");
        n += DamStones(); Chk("DamStones");
        n += Farms(); Chk("Farms");
        n += Sluices(); Chk("Sluices");
        if (gameProps) n += WaterSurface();
        return n;
    }

    /// <summary>논 · 밭 입체 (결정 2-166) — 논은 물 낯 + 높은 논두렁 + 모 줄, 밭은 이랑 두둑. 게임 카메라에서도 보이게 높이를 준다.</summary>
    private int Farms()
    {
        int n = 0;
        foreach (MapBlock pb in map.Blocks)
        {
            if (pb.Kind != MapBlockKind.Paddy) continue;
            PropCraft.Paddy(kit, pb.Center, new Vector2(pb.Size.x, pb.Size.z));   // 결정 2-168 — 둥근 논두렁 · 물 낯 · 모 포기
            // 결정 2-179 — 볏가리는 논둑 바깥 귀퉁이에 둘 (거둔 볏단을 논가에 세워 말린다) · 난수를 쓰지 않는다
            if (n % 2 == 0)
                foreach (Vector2 cs in new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f) })
                {
                    Vector2 q = pb.Center + new Vector2(cs.x * (pb.Size.x * 0.5f + 1.6f), cs.y * (pb.Size.z * 0.5f + 1.6f));
                    if (!Open(q, 0.8f)) continue;
                    Sprite("haystack", q);
                    Vector2 q2 = q + new Vector2(cs.x * 1.1f, 0f);
                    if (Open(q2, 0.6f)) Sprite("haystack", q2);
                    break;
                }
            n++;
        }
        int fi = 0;
        foreach (var (c, size, alongX) in PixelDress.FieldsOf(map.Chapter))
        {
            // 옛 싹 덩이가 뽑던 배치 난수 차례를 그대로 (결정 2-168 — 뒤 소품 자리가 바뀌지 않게)
            float across = alongX ? size.y : size.x, along = alongX ? size.x : size.y;
            for (float o = -across * 0.5f + 0.5f; o < across * 0.5f - 0.3f; o += 0.9f)
                if ((Mathf.RoundToInt(c.x) & 1) == 0)
                    for (float t = -along * 0.5f + 0.8f; t < along * 0.5f - 0.6f; t += 0.7f) Burn(3);
            PropCraft.Field(kit, c, size, alongX, fi++ % 3);   // 둥근 이랑 · 배추 / 마늘 / 막 간 밭
            // 결정 2-179 — 손수레는 밭 둘 중 하나의 울 없는 변(남쪽) 밖에 세워 둔다 (거름 · 거둔 것을 나르는 수레)
            if (fi % 2 == 1)
                foreach (float t in new[] { 0.25f, -0.25f, 0f })
                {
                    Vector2 q = c + new Vector2(size.x * t, -size.y * 0.5f - 2.2f);
                    if (Open(q, 1f)) { Sprite("cart", q); break; }
                }
            n++;
        }
        return n;
    }

    /// <summary>저수지 수문 (결정 2-166) — 냇물이 저수지를 나와 처음 길(둑)과 만나는 곳 위쪽에 돌 기둥 둘 + 나무 수문 판.</summary>
    private int Sluices()
    {
        int n = 0;
        foreach (MapStream st in map.Streams)
        {
            float run = 0f;
            for (int i = 1; i < st.Line.Length && run < 24f; i++)
            {
                Vector2 a = st.Line[i - 1], b = st.Line[i];
                run += Vector2.Distance(a, b);
                bool crossed = false;
                foreach (Vector2[] line in roads)
                {
                    for (int j = 1; j < line.Length && !crossed; j++)
                        if (SegCross(a, b, line[j - 1], line[j])) crossed = true;
                    if (crossed) break;
                }
                if (!crossed) continue;
                Vector2 dir = (b - a).normalized;
                Vector2 at = a - dir * 1.0f;   // 다리 바로 위쪽(저수지 쪽)
                PropCraft.Sluice(kit, at, dir, st.HalfWidth[i] + 0.15f);   // 결정 2-168 — 홈 파인 돌 기둥 · 널 수문 · 들어 올리는 막대
                n++;
                break;
            }
        }
        return n;
    }

    private static bool SegCross(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        static float Cr(Vector2 o, Vector2 p, Vector2 q) => (p.x - o.x) * (q.y - o.y) - (p.y - o.y) * (q.x - o.x);
        float d1 = Cr(c, d, a), d2 = Cr(c, d, b), d3 = Cr(a, b, c), d4 = Cr(a, b, d);
        return d1 * d2 < 0f && d3 * d4 < 0f;
    }

    /// <summary>
    /// 결정 2-180 — 물 낯을 깐 자리를 그대로 「걸을 수 없는 물」 칸 지도로 굽는다 (WaterWalk 가 읽는다).
    /// 사용자 11-30 「저수지는 물 위로 걸어지고」 — 걸음은 물 네모 · 냇물 선 · 해안선 다각형을 따로 계산해, 녹여 합친 저수지 · 흔든 물가 · 바다 물 낯과 어긋났다.
    /// 칸 0.5m · 민물(F.Water &lt; -0.1, 물 낯 등고선과 같은 식) 또는 바다(SeaDist &gt; 0.5). 형식: int w, int h, float x0, float z0, float cell, 비트(줄마다 x 순).
    /// </summary>
    public static string WaterMaskPath(int chapter) => $"Assets/Resources/MapPhotos/Chapter{chapter}_Water.bytes";

    public int WriteWaterMask()
    {
        const float cell = WaterWalk.MaskCell;
        float x0 = -map.HalfSize.x, z0 = -map.HalfSize.y;
        int w = Mathf.CeilToInt(map.HalfSize.x * 2f / cell), h = Mathf.CeilToInt(map.HalfSize.y * 2f / cell);
        var bits = new byte[(w * h + 7) / 8];
        int wet = 0;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var q = new Vector2(x0 + (x + 0.5f) * cell, z0 + (y + 0.5f) * cell);
                // 결정 2-185 — 바다 거리를 실제 거리로 바꾼 뒤에도 해안선 다각형 밖은 늘 막는다 (옛 모따기 거리는 다각형 밖이면 늘 1m 넘었다)
                if (!(IsSea(q) || !OnLand(q) || F.Water[Idx(q)] + 0.1f < 0f)) continue;
                int i = y * w + x;
                bits[i >> 3] |= (byte)(1 << (i & 7));
                wet++;
            }
        using (var ms = new System.IO.MemoryStream())
        using (var bw = new System.IO.BinaryWriter(ms))
        {
            bw.Write(w); bw.Write(h); bw.Write(x0); bw.Write(z0); bw.Write(cell); bw.Write(bits);
            System.IO.File.WriteAllBytes(WaterMaskPath(map.Chapter), ms.ToArray());
        }
        AssetDatabase.ImportAsset(WaterMaskPath(map.Chapter));
        WaterWalk.ClearCache();
        Debug.Log($"[Props3D] {map.Chapter}장 물 칸 지도 {w}×{h} · 물 {wet}칸 → {WaterMaskPath(map.Chapter)}");
        return wet;
    }

    /// <summary>게임 판 물 낯 (결정 2-166) — 저수지 · 냇물 위에 1m 칸 물 낯을 깐다(바닥 그림의 물빛만으로는 저수지인지 몰랐다). 지도 사진은 바닥 그림이 물을 그린다.</summary>
    private int WaterSurface()
    {
        // 물가를 매끈하게 (결정 2-166 · 칸 계단이 보였다) — 마칭 스퀘어로 물 거리 마당의 등고선을 따라 자른다.
        float hx = map.HalfSize.x, hz = map.HalfSize.y;
        int n = 0;
        // 결정 2-180 (사용자 11-30 「바다 · 물길 · 저수지 물 색이 이상해」) — 단색 한 장(민물은 잿빛 남색, 바다는 다른 청록)이던 것을
        // 민물 · 바다 같은 물빛 띠로: 물가 밝은 띠 → 얕은 물 → 물 → 깊은 물. 띠는 물가에서 잰 거리로 한 겹씩 얹는다(위 겹이 조금 높다).
        float lakeY = float.IsNaN(TrialLakeY) ? 0.07f : TrialLakeY;
        // 민물 (저수지 · 냇물) — 0.75m 칸 · F.Water < -0.1 (결정 2-168 — 폰 세모, 물가 윤곽은 보간으로 매끈)
        for (int k = 0; k < FreshBands.Length; k++)
        {
            float depth = FreshBands[k].depth;
            // 결정 2-185 — 바다에 닿는 곳은 「바다면 1」로 값을 끊지 않고 바다 거리와 이어지게 (냇물 하구가 칸 줄을 따라 네모로 잘렸다)
            n += Contour(0.75f, q => seaDist != null ? Mathf.Max(F.Water[Idx(q)] + depth, SeaDist(q) - 0.5f) : F.Water[Idx(q)] + depth, FreshBands[k].col, lakeY + k * 0.002f);
        }
        if (seaDist != null)
            for (int k = 0; k < SeaBands.Length; k++)
            {
                float depth = SeaBands[k].depth;
                n += Contour(k < 3 ? 0.75f : 1.5f, q => depth - SeaDist(q), SeaBands[k].col, 0.05f + k * 0.002f);   // 결정 2-185 — 물가 가까운 띠 셋은 민물처럼 0.75m 칸
            }
        return n;
    }

    /// <summary>값이 0 보다 작은 곳을 물 낯으로 — 칸 꼭짓점 값으로 선을 보간해 윤곽이 매끈하다.</summary>
    private int Contour(float cell, System.Func<Vector2, float> f, Color col, float y)
    {
        float hx = map.HalfSize.x, hz = map.HalfSize.y;
        int nx = Mathf.CeilToInt(hx * 2f / cell), nz = Mathf.CeilToInt(hz * 2f / cell);
        var val = new float[(nx + 1) * (nz + 1)];
        for (int j = 0; j <= nz; j++)
            for (int i = 0; i <= nx; i++)
                val[j * (nx + 1) + i] = f(new Vector2(-hx + i * cell, -hz + j * cell));
        int quads = 0;
        var poly = new List<Vector3>(8);
        for (int j = 0; j < nz; j++)
        {
            int run = -1;   // 다 물인 칸은 줄로 이어 한 장으로 (세모 줄이기)
            void Flush(int iEnd)
            {
                if (run < 0) return;
                float xa = -hx + run * cell, xb = -hx + iEnd * cell, za = -hz + j * cell, zb = za + cell;
                WaterPoly(col, new[] { new Vector3(xa, y, za), new Vector3(xa, y, zb), new Vector3(xb, y, zb), new Vector3(xb, y, za) }, new[] { 0, 1, 2, 0, 2, 3 });
                run = -1; quads++;
            }
            for (int i = 0; i < nx; i++)
            {
                float v0 = val[j * (nx + 1) + i], v1 = val[j * (nx + 1) + i + 1], v2 = val[(j + 1) * (nx + 1) + i + 1], v3 = val[(j + 1) * (nx + 1) + i];
                if (v0 < 0f && v1 < 0f && v2 < 0f && v3 < 0f) { if (run < 0) run = i; continue; }
                Flush(i);
                if (v0 >= 0f && v1 >= 0f && v2 >= 0f && v3 >= 0f) continue;
                float x0 = -hx + i * cell, z0 = -hz + j * cell;
                var c = new[] { new Vector2(x0, z0), new Vector2(x0 + cell, z0), new Vector2(x0 + cell, z0 + cell), new Vector2(x0, z0 + cell) };
                var vv = new[] { v0, v1, v2, v3 };
                poly.Clear();
                for (int k = 0; k < 4; k++)
                {
                    int k2 = (k + 1) & 3;
                    if (vv[k] < 0f) poly.Add(new Vector3(c[k].x, y, c[k].y));
                    if ((vv[k] < 0f) != (vv[k2] < 0f))
                    {
                        float t = vv[k] / (vv[k] - vv[k2]);
                        Vector2 e = Vector2.Lerp(c[k], c[k2], t);
                        poly.Add(new Vector3(e.x, y, e.y));
                    }
                }
                if (poly.Count < 3) continue;
                var tri = new int[(poly.Count - 2) * 3];
                for (int k = 0; k < poly.Count - 2; k++) { tri[k * 3] = 0; tri[k * 3 + 1] = k + 2; tri[k * 3 + 2] = k + 1; }
                WaterPoly(col, poly.ToArray(), tri);
                quads++;
            }
            Flush(nx);
        }
        return quads;
    }

    private void WaterPoly(Color col, Vector3[] pos, int[] tri)
    {
        if (!waterBuilders.TryGetValue(col, out Builder b))
        {
            b = new Builder(Mat(col, 0.86f, true));
            waterBuilders[col] = b;
            builders[new Color(col.r, col.g, col.b, 0.5f)] = b;
        }
        b.Add(pos, tri, true);
    }

    /// <summary>물빛 띠 (결정 2-180) — 물가에서 이 거리(m)부터 이 빛. 민물 · 바다가 같은 물빛 갈래(청록 → 짙은 남청)를 쓴다.</summary>
    private static readonly Color WaterRim = Hex(0x3D635F), WaterBand1 = Hex(0x284F57), WaterMid = Hex(0x20434F), WaterBand3 = Hex(0x193844), WaterAbyss = Hex(0x142E3B);
    private static readonly (float depth, Color col)[] FreshBands = { (0.1f, WaterRim), (0.3f, WaterBand1), (0.9f, WaterMid), (2.2f, WaterBand3) };
    private static readonly (float depth, Color col)[] SeaBands = { (0.5f, WaterRim), (1.3f, WaterBand1), (3.5f, WaterMid), (8f, WaterBand3), (16f, WaterAbyss) };

    private bool InPaddy(Vector2 p)
    {
        foreach (MapBlock b in map.Blocks)
            if (b.Kind == MapBlockKind.Paddy && Mathf.Abs(p.x - b.Center.x) <= b.Size.x * 0.5f && Mathf.Abs(p.y - b.Center.y) <= b.Size.z * 0.5f) return true;
        return false;
    }

    /// <summary>민물 물 낯 빛깔들 — 매끈한 3D 시안(TrialWater)이 민물 덩이를 고를 때 본다.</summary>
    private static bool IsFreshWaterColor(Color c)
    {
        foreach (var (_, col) in FreshBands)
            if (Mathf.Abs(c.r - col.r) + Mathf.Abs(c.g - col.g) + Mathf.Abs(c.b - col.b) < 0.02f) return true;
        return false;
    }
    private readonly Dictionary<Color, Builder> waterBuilders = new();

    /// <summary>v5 (2026-11-24 사용자 파랑 줄 「좀 더 채우고」) — 바닷가 2 ~ 13m 띠의 빈 풀밭에 낮은 덤불 · 풀 무더기 · 돌.
    /// 막지 않는 잔 디테일이라 지도에만 둔다 (맵 규칙: 지도에만 있는 막는 물건은 넣지 않는다). 물에 가까울수록 빽빽하고, 얼룩으로 성기게.</summary>
    private int CoastScrub()
    {
        if (seaDist == null) return 0;
        int n = 0;
        Rect zb = new(-map.HalfSize.x, -map.HalfSize.y, map.HalfSize.x * 2f, map.HalfSize.y * 2f);
        for (float y = zb.yMin; y < zb.yMax; y += 2.6f)
            for (float x = zb.xMin; x < zb.xMax; x += 2.6f)
            {
                var p = new Vector2(x + Rf(-1f, 1f), y + Rf(-1f, 1f));
                if (IsSea(p) || !Open(p, 0.9f) || PixelDress.NearDock(map.Chapter, p, 9f)) continue;
                float d = 99f;
                for (int a = 0; a < 16 && d > 2f; a++)
                {
                    var dir = new Vector2(Mathf.Cos(a * 22.5f * Mathf.Deg2Rad), Mathf.Sin(a * 22.5f * Mathf.Deg2Rad));
                    for (float t = 2f; t <= 13f && t < d; t += 1.5f)
                        if (IsSea(p + dir * t)) { d = t; break; }
                }
                if (d > 13f) continue;
                float dens = Mathf.PerlinNoise(p.x * 0.07f + 13f, p.y * 0.07f + 51f);
                if (rnd.NextDouble() > (1f - d / 13f) * 0.75f * Ss(0.3f, 0.6f, dens)) continue;
                double roll = rnd.NextDouble();
                // 결정 2-168 — 덤불 무리 · 풀 무더기 · 바위 (모양 난수는 자리 씨앗, 배치 난수 차례는 옛 덩이대로)
                if (roll < 0.62)
                {
                    float r = Rf(0.6f, 1.4f);
                    Burn(7);
                    PropCraft.Shrub(kit, p, r * 0.85f, d < 5f, n);
                }
                else if (roll < 0.85) { Burn(6); PropCraft.GrassClump(kit, p, 1.1f, 1.0f, n); }
                else
                {
                    Burn(7);
                    kit.Seed(p, 43);
                    float s = kit.F(0.6f, 1.2f);
                    PropCraft.CoastRock(kit, p, new Vector3(s, s * kit.F(0.45f, 0.65f), s * kit.F(0.75f, 1.0f)), n);
                }
                n++;
            }
        return n;
    }

    /// <summary>v5 — 저수지 둑: 물 덩어리 가장자리 바로 바깥에 길이 지나면(둑 위 길) 물가에 돌을 쌓아 둑으로 보이게.</summary>
    /// <summary>매끈한 3D 시안(SmoothLookTrial)만 — 둑 소품을 빼고(지형이 둑이 된다) 민물 낯을 낮춘다. 게임 굽기는 늘 false · NaN.</summary>
    internal static bool TrialNoDams;
    internal static float TrialLakeY = float.NaN;

    private int DamStones()
    {
        int n = 0;
        foreach (MapBlock b in map.Blocks)
        {
            if (b.Kind != MapBlockKind.Water) continue;
            float hx = b.Size.x * 0.5f, hz = b.Size.z * 0.5f;
            foreach (Vector2 nrm in new[] { Vector2.down, Vector2.up, Vector2.left, Vector2.right })
            {
                Vector2 tan = new(-nrm.y, nrm.x);
                float half = Mathf.Abs(nrm.x) > 0f ? hz : hx, off = Mathf.Abs(nrm.x) > 0f ? hx : hz;
                // 결정 2-168 — 이어진 자리끼리 한 줄 둑으로 (쌓은 막돌 · 흙둑 · 둑마루 · 풀)
                Vector2? runA = null, runB = null;
                void Close() { if (runA.HasValue && !TrialNoDams) PropCraft.DamRun(kit, runA.Value - tan * 0.5f, runB.Value + tan * 0.5f, nrm); if (runA.HasValue) TrialDamRuns.Add((runA.Value - tan * 0.5f, runB.Value + tan * 0.5f, nrm)); runA = null; }
                for (float t = -half + 1.5f; t <= half - 1.5f; t += 1.0f)
                {
                    Vector2 p = b.Center + nrm * (off - 0.4f) + tan * t;
                    if (F.PathE[Idx(p + nrm * 3.2f)] > 0.5f) { Close(); continue; }          // 둑 위로 길이 지날 때만
                    if (F.Water[Idx(p + nrm * 1.2f)] < 0f) { Close(); continue; }             // 바깥이 또 물이면 (덩어리끼리 겹친 곳) 아니다
                    Burn(10);   // 옛 둑 돌이 뽑던 배치 난수 차례
                    runA ??= p; runB = p;
                    n++;
                }
                Close();
            }
        }
        return n;
    }

    /// <summary>길이 냇물을 건너는 곳 — 큰길은 나무다리(난간), 곁길은 징검돌.</summary>
    private int Bridges()
    {
        int n = 0;
        for (int k = 0; k < roads.Length; k++)
        {
            Vector2[] line = roads[k];
            int start = -1;
            for (int i = 0; i <= line.Length; i++)
            {
                bool wet = i < line.Length && F.Water[Idx(line[i])] < 0.2f && OnLand(line[i]);
                if (wet && start < 0) start = i;
                if (!wet && start >= 0)
                {
                    Vector2 a = line[Mathf.Max(0, start - 1)], b = line[Mathf.Min(line.Length - 1, i)];
                    Vector2 d = b - a; float len = d.magnitude + 2.5f;
                    if (len > 2f)
                    {
                        Vector2 mid = (a + b) * 0.5f; float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
                        Vector3 c = new(mid.x, 0f, mid.y);
                        if (roadHw[k] >= 2.5f)
                            PropCraft.Bridge(kit, mid, d.normalized, len, roadHw[k] * 1.4f);   // 결정 2-168 — 널 · 들보 · 말뚝 · 난간
                        else
                        {
                            Vector2 dir = d.normalized;
                            int si = 0;
                            for (float t = -len * 0.5f + 0.6f; t <= len * 0.5f - 0.6f; t += 1.1f) { Rf(-0.3f, 0.3f); Burn(4); }   // 옛 배치 난수 차례 (뒤 소품 자리가 바뀌지 않게)
                            // 결정 2-172 — 한국 징검돌(물_징검돌 002): 판돌이 한 걸음(0.7m)마다 거의 일직선, 긴 변은 건너는 방향과 직각
                            for (float t = -len * 0.5f + 0.5f; t <= len * 0.5f - 0.5f; t += 0.7f)
                            {
                                float wob = (Mathf.PerlinNoise(mid.x * 0.7f + t, mid.y * 0.7f) - 0.5f) * 0.16f;
                                PropCraft.SteppingStone(kit, mid + dir * t + new Vector2(-dir.y, dir.x) * wob, si++, dir);
                            }
                        }
                        n++;
                    }
                    start = -1;
                }
            }
        }
        return n;
    }

    /// <summary>냇물 둑 · 못 둘레 갈대 무리 (길이 건너는 곳 · 다리 곁은 비운다).</summary>
    /// <summary>마을 길 옆 돌담 — 2-168 에 넣었다가 2-171 에서 뺐다.</summary>
    private const bool LaneStoneWalls = false;

    private int Reeds()
    {
        int n = 0;
        void Clump(Vector2 p)
        {
            // 물가에만 — 저수지는 물 네모 여럿을 겹친 것이라 네모마다 둘레에 놓으면 겹친 안쪽(저수지 한가운데)에도 섰다 (2026-11-26)
            //   빼는 무리도 난수는 똑같이 뽑는다 — 뒤 소품(나루 · 마을 …)의 자리가 밀리지 않게
            bool shore = F.Water[Idx(p)] > -1.2f && F.Water[Idx(p)] < 1.2f;
            if (!OnLand(p) || F.PathE[Idx(p)] < 2.5f || F.InPatch(p, 1f)) return;
            int k = rnd.Next(3, 7);
            for (int j = 0; j < k; j++)
            {
                Rf(-0.7f, 0.7f); Rf(-0.7f, 0.7f);
                Rf(0.6f, 1.2f); rnd.NextDouble(); Burn(3);   // 옛 키 · 빛깔 · 덩이의 배치 난수 차례 (뒤 소품 자리가 밀리지 않게)
            }
            // 결정 2-172 — 갈대는 혼자 서지 않고 빽빽한 띠(물_갈대 001 · 015 · 032): 무리 하나 = 줄기 카드 스무 남짓, 물 쪽으로도 들어간다
            if (shore) { PropCraft.ReedBed(kit, p, F.Water[Idx(p)]); n++; }
        }
        foreach (MapStream st in map.Streams)
            for (int i = 1; i < st.Line.Length; i++)
            {
                Vector2 a = st.Line[i - 1], d = st.Line[i] - a; float len = d.magnitude;
                if (len < 1e-3f) continue;
                Vector2 dir = d / len, side = new(-dir.y, dir.x);
                for (float t = 0f; t < len; t += Rf(2.2f, 4.2f))
                    if (rnd.NextDouble() < 0.55)
                        Clump(a + dir * t + side * (st.HalfWidth[i] + Rf(-0.2f, 0.6f)) * (rnd.NextDouble() < 0.5 ? 1f : -1f));
            }
        foreach (MapBlock b in map.Blocks)
        {
            if (b.Kind != MapBlockKind.Water) continue;
            float hx = b.Size.x * 0.5f, hz = b.Size.z * 0.5f;
            for (float t = 0f; t < 1f; t += 0.06f)
                if (rnd.NextDouble() < 0.6)
                {
                    float ang = t * Mathf.PI * 2f;
                    var e = new Vector2(Mathf.Cos(ang) * (hx + 0.4f), Mathf.Sin(ang) * (hz + 0.4f));
                    Clump(b.Center + e);
                }
        }
        return n;
    }

    /// <summary>마을 가까운 바닷가 만 2 ~ 3 곳에 나루 — 잔교 · 기둥 · 나룻배 둘(물 위) · 하나는 뭍에 끌어올림 · 독 · 궤짝.</summary>
    private int Docks()
    {
        if (seaDist == null) return 0;
        // v5 (2026-11-24 사용자 「포구, 나루 … 너무 뜬금없이 배치하지마」) — 길이 바다 곁(14m 안)을 지나는 곳 중 '오목한 만'에만.
        //   만 = 물가 둘레 28m 원 안의 바다가 적은 곳(곶 끝이 아니라 안으로 들어온 물). 마을에서 90m 안을 먼저, 서로 100m 넘게 띄운다.
        //   길에서 물가까지 짧은 흙길을 내고, 물가 쪽은 숲이 아닌 곳만.
        var cand = new List<(float d, Vector2 shore, Vector2 dir, Vector2 from)>();
        for (int k = 0; k < roads.Length; k++)
            for (int i = 0; i < roads[k].Length; i += 2)
            {
                Vector2 c = roads[k][i];
                (float t, Vector2 shore, Vector2 dir) best = (float.MaxValue, c, Vector2.up);
                for (int a = 0; a < 36; a++)
                {
                    var dir = new Vector2(Mathf.Cos(a * 10f * Mathf.Deg2Rad), Mathf.Sin(a * 10f * Mathf.Deg2Rad));
                    Vector2 last = c;
                    for (float t = 0f; t < 16f; t += 0.5f)
                    {
                        Vector2 p = c + dir * t;
                        if (IsSea(p)) { if (t < best.t) best = (t, last, dir); break; }
                        last = p;
                    }
                }
                if (best.t > 15f || best.t < roadHw[k] + 2f) continue;
                if (F.Block[Idx(best.shore - best.dir * 1.5f)] > -1f) continue;   // 물가가 숲 띠 안이면 안 된다
                int sea = 0, all = 0;
                for (float dx = -28f; dx <= 28f; dx += 4f)
                    for (float dy = -28f; dy <= 28f; dy += 4f)
                    {
                        if (dx * dx + dy * dy > 28f * 28f) continue;
                        all++;
                        if (IsSea(best.shore + new Vector2(dx, dy))) sea++;
                    }
                float frac = sea / (float)Mathf.Max(1, all);
                if (frac > 0.42f) continue;                                       // 곶 끝 · 곧은 바닷가는 버린다
                float town = float.MaxValue;
                foreach (MapAnchor an in map.Anchors)
                    if (an.Kind == MapAnchorKind.Landmark) town = Mathf.Min(town, (new Vector2(an.Position.x, an.Position.z) - c).magnitude);
                cand.Add((frac + (town < 90f ? 0f : 0.25f) + best.t * 0.004f, best.shore, best.dir, c));
            }
        cand.Sort((x, y) => x.d.CompareTo(y.d));
        if (map.Chapter == 0)   // 결정 2-166 — 0장은 정해 둔 세 자리(게임 맵 표가 숲 띠를 걷은 곳)에
        {
            cand.Clear();
            foreach (Vector4 dk in PixelDress.Chapter0Docks)
            {
                var shore = new Vector2(dk.x, dk.y);
                Vector2 from = shore; float bd = float.MaxValue;
                foreach (Vector2[] line in roads) foreach (Vector2 q in line) { float dd = (q - shore).sqrMagnitude; if (dd < bd) { bd = dd; from = q; } }
                cand.Add((cand.Count, shore, new Vector2(dk.z, dk.w), from));
            }
        }
        var chosen = new List<(float d, Vector2 shore, Vector2 dir)>();
        foreach (var cd in cand)
        {
            if (chosen.Count >= 3) break;
            bool far = true;
            foreach (var ch in chosen) if ((ch.shore - cd.shore).magnitude < 100f) far = false;
            if (!far) continue;
            chosen.Add((cd.d, cd.shore, cd.dir));
            if (gameProps) Debug.Log($"[Props3D] 나루 {cd.shore.x:F2} {cd.shore.y:F2} {cd.dir.x:F3} {cd.dir.y:F3}");
            // 길 → 물가 흙길 (해진 테)
            Vector2 a0 = cd.from, ab = cd.shore - cd.from;
            int w = F.W;
            Vector2 lo = Vector2.Min(a0, cd.shore) - Vector2.one * 3f, hi = Vector2.Max(a0, cd.shore) + Vector2.one * 3f;
            for (int y = Mathf.Max(0, F.Py(lo.y)); y <= Mathf.Min(F.H - 1, F.Py(hi.y)); y++)
                for (int x = Mathf.Max(0, F.Px(lo.x)); x <= Mathf.Min(w - 1, F.Px(hi.x)); x++)
                {
                    Vector2 q = F.World(x, y);
                    float t = Mathf.Clamp01(Vector2.Dot(q - a0, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                    float e = (q - (a0 + ab * t)).magnitude - 1.3f - (Mathf.PerlinNoise(q.x * 0.4f, q.y * 0.4f) - 0.5f) * 0.6f;
                    int ii = y * w + x;
                    if (e < extraE[ii]) extraE[ii] = e;
                }
        }
        var cand2 = chosen;
        int made = 0;
        foreach (var (d, shore, dir) in cand2)
        {
            if (made >= 3) break;
            Vector2 side = new(-dir.y, dir.x);
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            // 결정 2-168 — 널 잔교 · 말뚝 · 계류 말뚝 · 궤짝 · 독 (배치 난수 차례는 옛 모양 그대로 뽑아 버린다)
            PropCraft.Dock(kit, shore, dir, out Vector3 bollard);
            int bi = 0;
            foreach (float s in new[] { -1f, 1f })
            {
                Vector2 b = shore + dir * Rf(4.5f, 7.5f) + side * s * 2.4f;
                float by = yaw + Rf(-12f, 12f);
                Burn(by < 0f ? 3 : 2);
                Sprite("boat", b, BoatFlip(dir));   // 결정 2-177 — 도트 그림 · 2-179 잔교와 나란하게 좌우를 고른다
                bi++;   // 계류 줄은 도트 배 그림과 어긋나 뺐다 (결정 2-177)
            }
            Vector2 beach = shore - dir * 2.5f + side * 4.5f;
            // 결정 2-178 — 뭍에 끌어올린 배는 물가 바로 위(뱃머리가 물에 닿게) — 풀밭 한가운데 뜬 배로 보였다. 난수를 쓰지 않는 찾기
            {
                Vector2 bb = beach; float bd = float.MaxValue;
                for (float y = -6f; y <= 6f; y += 0.5f)
                    for (float x = -6f; x <= 6f; x += 0.5f)
                    {
                        Vector2 q = beach + new Vector2(x, y);
                        if (!OnLand(q) || IsSea(q) || F.Water[Idx(q)] < 0.8f || F.Block[Idx(q)] > -1f || (q - shore).magnitude < 3.2f) continue;
                        bool wet = false;
                        for (int a8 = 0; a8 < 8 && !wet; a8++)
                        {
                            Vector2 o8 = new Vector2(Mathf.Cos(a8 * 0.785f), Mathf.Sin(a8 * 0.785f)) * 1.6f;
                            wet = IsSea(q + o8) || F.Water[Idx(q + o8)] < 0.3f;
                        }
                        if (!wet) continue;
                        float bq = (q - beach).sqrMagnitude;
                        if (bq < bd) { bd = bq; bb = q; }
                    }
                beach = bb;
            }
            Burn(yaw + 70f < 0f ? 3 : 2);
            // 결정 2-179 — 뭍에 끌어올린 배는 빼다(배 그림은 물에 뜬 모습이라 땅 위에서 어색했다). 자리 · 난수 차례는 그대로
            Burn(3);
            Vector2 rack = shore - dir * 4f - side * 3.5f;
            if (Open(rack, 0.6f)) PropCraft.NetRack(kit, rack, yaw + 90f);
            made++;
        }
        return made;
    }

    /// <summary>
    /// 길가 소품 — 일정 간격이 아니라 「사람이 멈추는 자리」에: 길이 굽는 바깥쪽 · 숲 가장자리 그늘 · 갈림길 곁.
    /// 자리마다 1 ~ 4개 느슨한 무리(소달구지 · 손수레 · 장작 · 볏가리 · 고추 시렁 · 바구니 · 독)를 제각각 방향으로, 가끔은 하나만.
    /// </summary>
    private int RoadProps()
    {
        int n = 0;
        for (int k = 0; k < roads.Length; k++)
        {
            Vector2[] line = roads[k];
            float since = Rf(0f, 25f);
            for (int i = 2; i < line.Length - 1; i++)
            {
                Vector2 d0 = (line[i] - line[i - 2]).normalized, d1 = (line[i + 1] - line[i]).normalized;
                float bend = 1f - Vector2.Dot(d0, d1);                                   // 굽은 정도
                Vector2 side = new(-d1.y, d1.x);
                float turn = d0.x * d1.y - d0.y * d1.x;                                  // 왼쪽(+) · 오른쪽(-)으로 굽음
                float s = turn > 0f ? -1f : 1f;                                          // 굽는 바깥쪽
                since += (line[i] - line[i - 1]).magnitude;
                // 멈출 맛 — 많이 굽을수록 · 숲 가장자리일수록 · 오래 비었을수록
                Vector2 probe = line[i] + side * s * (roadHw[k] + 5f);
                float shade = F.Block[Idx(probe)] > -6f ? 0.25f : 0f;
                float want = bend * 6f + shade + Mathf.Clamp01((since - 40f) / 60f) * 0.5f;
                if (since < 18f || rnd.NextDouble() > want * 0.35f) continue;
                since = 0f;
                Vector2 anchor = line[i] + side * s * (roadHw[k] + Rf(2.2f, 4f)) + d1 * Rf(-2f, 2f);
                if (!Open(anchor, 1.2f)) continue;
                int count = rnd.NextDouble() < 0.3 ? 1 : rnd.Next(2, 5);
                float baseYaw = Mathf.Atan2(d1.x, d1.y) * Mathf.Rad2Deg;
                for (int c = 0; c < count; c++)
                {
                    Vector2 p = c == 0 ? anchor : anchor + new Vector2(Rf(-3f, 3f), Rf(-3f, 3f)) * 1.2f;
                    if (c > 0 && !Open(p, 0.8f)) continue;
                    float yaw = baseYaw + Rf(-35f, 35f) + (rnd.NextDouble() < 0.3 ? 90f : 0f);
                    int neg = yaw < 0f ? 1 : 0;   // 옛 덩이는 음수 방향이면 난수를 하나 더 뽑았다
                    switch (rnd.Next(c == 0 ? 3 : 7))
                    {
                        // 결정 2-173 — 수레가 길마다 너무 많았다(소달구지 29 · 손수레 30): 난수는 그대로 뽑고, 가까이에 같은 수레가 있으면 세우지 않는다
                        // 결정 2-179 — 길가 「멈추는 자리」 무리는 세우지 않는다(사용자 11-30 「너무 다 마구잡이로 배치 … 있어야 할 곳에만」).
                        //   수레 · 볏가리는 밭 · 논 가, 장작은 집 벽, 독은 장독대 · 우물 곁(Villages · Farms)에만. 난수 차례는 그대로 뽑는다.
                        case 0: Burn(3 * (2 + neg)); break;
                        case 1: Burn(2 + neg); break;
                        case 2: break;
                        case 3: break;
                        case 4: Burn(6); break;
                        case 5: Burn(3); break;
                        default: Burn(3); break;
                    }
                    n++;
                }
            }
        }
        n += Camps();
        foreach (Vector2 j in junctions)
        {
            // 장승 한 쌍 — 갈림길 곁
            for (int t = 0; t < 12; t++)
            {
                float ang = Rf(0f, Mathf.PI * 2f);
                Vector2 p = j + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Rf(4.5f, 7f);
                if (!Open(p, 0.8f)) continue;
                Burn(6);   // 옛 머리 덩이 둘의 배치 난수 차례
                // 결정 2-173 — 장승은 갈림길마다가 아니라 마을 어귀에만(참고 길가_장승: 마을 들머리 길가에 한 쌍) · 쌍끼리 70m 넘게 떨어져
                // 결정 2-178 — 물가(나루 곁)에는 세우지 않고, 마을로 드는 길 양쪽에 마주 세운다(풀숲에 아무 방향으로 선 기둥은 쓰임이 안 읽혔다)
                if (NearVillage(j, 12f, 45f) && F.Water[Idx(j)] > 14f && Spaced(jangseungs, j, 70f))
                {
                    // 결정 2-184 — 길 양쪽 자리를 못 찾으면 세우지 않는다. 예전엔 풀밭에 0.9m 간격으로 세워 북쪽 잔교 곁에서 둘이 화면에 앞뒤로 겹쳤다
                    if (GatePosts(j, out Vector2 ga, out Vector2 gb)) { Sprite("jangseung", ga); Sprite("jangseung", gb); Debug.Log($"[MapRender3D] 장승 한 쌍 갈림길 ({j.x:0.0},{j.y:0.0}) → ({ga.x:0.0},{ga.y:0.0}) · ({gb.x:0.0},{gb.y:0.0})"); }
                    else Debug.Log($"[MapRender3D] 장승 한 쌍 갈림길 ({j.x:0.0},{j.y:0.0}) — 길 양쪽 자리가 없어 세우지 않음");
                    n++;
                }
                break;
            }
        }
        return n;
    }

    private readonly List<Vector2> jangseungs = new();

    /// <summary>마을 둘레 3D 헛간 · 뒷간 (결정 2-179 에서 끔).</summary>
    private const bool VillageSheds = false;

    /// <summary>
    /// 배 그림은 이물이 화면 오른쪽 아래를 본다. 잔교가 화면에서 ↗↙ 로 뻗으면 좌우를 뒤집어 잔교와 나란하게 (카메라 35° 돌림, ArtCatalog.CardTilt).
    /// </summary>
    private static bool BoatFlip(Vector2 dir)
    {
        float yaw = ArtCatalog.CardTilt.eulerAngles.y * Mathf.Deg2Rad;
        var right = new Vector2(Mathf.Cos(yaw), -Mathf.Sin(yaw)); var up = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));
        return Vector2.Dot(dir, right) * Vector2.Dot(dir, up) > 0f;
    }

    /// <summary>list 안 어느 것과도 gap 넘게 떨어졌으면 list 에 넣고 참.</summary>
    private static bool Spaced(List<Vector2> list, Vector2 p, float gap)
    {
        foreach (Vector2 q in list) if ((q - p).sqrMagnitude < gap * gap) return false;
        list.Add(p); return true;
    }

    /// <summary>
    /// 결정 2-178 — 갈림길에서 가장 가까운 집 쪽으로 뻗은 길을 6m 따라가 그 길 양쪽 가장자리 자리 둘 (장승 한 쌍이 마을 들머리 길을 사이에 두고 마주 선다).
    /// 난수를 쓰지 않는다. 길을 못 찾거나 자리가 막혔으면 거짓.
    /// </summary>
    private bool GatePosts(Vector2 j, out Vector2 a, out Vector2 b)
    {
        a = b = default;
        Vector2 home = j; float hb = float.MaxValue;
        foreach (Rect r in houseRects) { float d = (r.center - j).sqrMagnitude; if (d < hb) { hb = d; home = r.center; } }
        Vector2 dv = (home - j).normalized;
        float best = -2f; bool found = false;
        for (int k = 0; k < roads.Length; k++)
        {
            Vector2[] line = roads[k];
            int ni = -1; float nd = 9f;
            for (int i = 0; i < line.Length; i++) { float d = (line[i] - j).sqrMagnitude; if (d < nd) { nd = d; ni = i; } }
            if (ni < 0) continue;
            foreach (int step in new[] { -1, 1 })
            // 길을 따라 6m — 막혔으면 5 · 7 · 8 · 9m, 길 가에서 1.3 · 1.8m 도 본다 (결정 2-184)
            foreach (float far in new[] { 6f, 5f, 7f, 8f, 9f })
            {
                int i = ni; float acc = 0f;
                while (i + step >= 0 && i + step < line.Length && acc < far) { acc += (line[i + step] - line[i]).magnitude; i += step; }
                if (acc < 4f) continue;
                Vector2 q = line[i], tan = (line[i] - line[i - step]).normalized;
                float score = Vector2.Dot((q - j).normalized, dv);
                if (score <= best) continue;
                bool ok = false;
                foreach (float gap in new[] { 1.3f, 1.8f })
                {
                    Vector2 side = new Vector2(-tan.y, tan.x) * (roadHw[k] + gap);
                    if (!Open(q + side, 0.4f) || !Open(q - side, 0.4f)) continue;
                    best = score; a = q + side; b = q - side; found = true; ok = true; break;
                }
                if (ok) break;
            }
        }
        return found && best > 0.2f;
    }

    /// <summary>결정 2-178 — 마을 가운데 lc 에서 14m 안, 길 가장자리에서 1.6 ~ 4m 떨어진 빈 땅 가운데 옛 자리(fallback)에 가장 가까운 곳. 없으면 옛 자리.</summary>
    private Vector2 WellSpot(Vector2 lc, Vector2 fallback)
    {
        Vector2 best = fallback; float bd = float.MaxValue;
        for (float y = -14f; y <= 14f; y += 0.7f)
            for (float x = -14f; x <= 14f; x += 0.7f)
            {
                Vector2 q = lc + new Vector2(x, y);
                if (x * x + y * y > 196f) continue;
                float pe = F.PathE[Idx(q)];
                if (pe < 1.6f || pe > 4f || !Open(q, 1.4f) || F.InPatch(q, 1.4f)) continue;
                float d = (q - fallback).sqrMagnitude;
                if (d < bd) { bd = d; best = q; }
            }
        return best;
    }

    /// <summary>가장 가까운 집 가운데가 lo ~ hi m 사이 — 마을 안은 아니고 어귀.</summary>
    private bool NearVillage(Vector2 p, float lo, float hi)
    {
        float best = float.MaxValue;
        foreach (Rect r in houseRects) best = Mathf.Min(best, (r.center - p).magnitude);
        return best >= lo && best <= hi;
    }

    /// <summary>마을 — 집마다 장독대 · 장작 · 감나무, 마을마다 우물 · 헛간 · 뒷간 · 볏가리, 오솔길 양옆 돌담, 밭 울타리.</summary>
    private int Villages()
    {
        int n = 0;
        foreach (Rect r in houseRects)
        {
            // 집 둘레 바깥 귀퉁이에 장독대 · 장작 · 감나무
            Vector2[] corners = { new(r.xMin - 2.2f, r.yMax + 2.2f), new(r.xMax + 2.2f, r.yMax + 2.2f), new(r.xMax + 2.4f, r.yMin - 1.5f), new(r.xMin - 2.4f, r.yMin - 1.5f) };
            int placed = 0;
            foreach (Vector2 c in corners)
            {
                if (!Open(c, 0.8f)) continue;
                switch (placed)
                {
                    case 0: Burn(30); Sprite("jangdokdae", c); break;
                    case 1: { Vector2 q = c + new Vector2(Rf(-1f, 1f), Rf(-1f, 1f)); Burn(46); PropCraft.PersimmonTree(kit, q); break; }
                    // 결정 2-179 — 장작은 귀퉁이 바깥 2.4m 가 아니라 그 쪽 벽에 붙여 쌓는다 · 볏가리는 집이 아니라 밭 · 논 가에(Farms)
                    case 2: { Rf(0f, 180f); Vector2 wall = new(c.x < r.center.x ? r.xMin - 0.7f : r.xMax + 0.7f, Mathf.Clamp(c.y, r.yMin + 1f, r.yMax - 1f)); Sprite("woodpile", Open(wall, 0.5f) ? wall : c); break; }
                    default: Burn(6); break;
                }
                placed++; n++;
            }
            // 결정 2-178 — 고추 멍석은 길가가 아니라 집 마당 곁에(햇볕 드는 남 · 동쪽 빈 땅). 집 둘 중 하나만 · 난수를 쓰지 않는다.
            int hi = houseRects.IndexOf(r);
            if (hi % 2 == 0)
            {
                // 결정 2-179 — 집마다 같은 자리에 찍힌 듯 보였다: 집 번호로 앞마당 · 동쪽 · 서쪽 중 먼저 볼 곳과 돌림을 바꾼다
                Vector2[] spots = { new(r.center.x + 1.5f, r.yMin - 3.2f), new(r.xMax + 3f, r.center.y - 1f), new(r.xMin - 3f, r.center.y + 0.5f), new(r.center.x - 2f, r.yMin - 3.4f) };
                for (int k = 0; k < spots.Length; k++)
                {
                    Vector2 m = spots[(k + hi / 2) % spots.Length];
                    if (Open(m, 1.3f)) { PropCraft.PepperRack(kit, m, 8f); break; }   // 돌리면 도트 결이 뭉개졌다 (화면 검증) — 자리만 바꾼다
                }
            }
        }
        foreach (MapAnchor an in map.Anchors)
        {
            if (an.Kind != MapAnchorKind.Landmark) continue;
            var lc = new Vector2(an.Position.x, an.Position.z);
            // 우물 (마을 마당) · 헛간 · 뒷간
            for (int t = 0; t < 30; t++)
            {
                Vector2 p = lc + new Vector2(Rf(-8f, 8f), Rf(-8f, 8f));
                if (!Open(p, 1.2f) && F.PathE[Idx(p)] < 1.5f) continue;
                if (F.InPatch(p, 1f) || !OnLand(p)) continue;
                Burn(6);
                // 결정 2-178 — 우물은 마을 길 곁에(물 길어 가는 길이 읽히게) · 물동이 독을 곁에. 자리 고르기는 난수를 쓰지 않는다(옛 자리 p 는 기준으로만)
                Vector2 wp = WellSpot(lc, p);
                Sprite("well", wp);   // 결정 2-177 — 도트 그림 (2-172 의 3D 우물을 바꿨다)
                Vector2 jw = wp + new Vector2(1.9f, -0.5f);
                if (Open(jw, 0.6f)) Sprite("jars", jw);
                n++; break;
            }
            for (int t = 0; t < 40; t++)
            {
                float ang = Rf(0f, Mathf.PI * 2f);
                Vector2 p = lc + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Rf(12f, 24f);
                if (!Open(p, 2.5f)) continue;
                float yaw = Rf(0f, 90f);
                Burn(2);
                // 결정 2-179 — 마을 둘레 아무 데나 선 3D 헛간 · 뒷간은 뺀다: 부딪힘이 없어 주인공이 지붕 위를 걷고, 꾸밈 덤불이 지붕을 뚫고 섰다(화면 검증 조사). 난수 차례는 그대로
                if (VillageSheds) PropCraft.Shed(kit, p, yaw);   // 헛간 — 기둥 · 널벽 · 초가 맞배
                Vector2 o = p + new Vector2(Mathf.Cos(ang + 1.2f), Mathf.Sin(ang + 1.2f)) * 3.6f;
                if (Open(o, 0.8f))
                {
                    Burn(3);
                    if (VillageSheds) PropCraft.Outhouse(kit, o, yaw);   // 뒷간
                }
                n++; break;
            }
        }
        // 오솔길 양옆 돌담 (집 문 앞 6m 부터)
        // 결정 2-168 — 이어진 담 자리끼리 한 줄 돌담 (흙 속 · 막돌 세 켜 · 갓돌 · 풀)
        var wallRun = new[] { new List<Vector2>(), new List<Vector2>() };
        var wallDir = new Vector2[2];
        void CloseWall(int si)
        {
            List<Vector2> r = wallRun[si];
            // 결정 2-171 — 풀밭 길 옆 돌담은 세우지 않는다(사용자 「돌담? 너무 이상하지 않아..?」 — 판돌을 한 줄로 세운 비석 같았고 무엇을 막는지 몰랐다). 자리 · 난수 차례는 그대로
            if (r.Count >= 2 && LaneStoneWalls) { r.Add(r[r.Count - 1] + wallDir[si] * 0.9f); PropCraft.StoneWall(kit, r); }
            wallRun[si] = new List<Vector2>();
        }
        foreach (Vector2[] line in laneLines)
        {
            float total = 0f;
            for (int i = 1; i < line.Length; i++) total += Vector2.Distance(line[i - 1], line[i]);
            if (total < 12f) continue;
            float acc = 0f, next = 4f;
            for (int i = 1; i < line.Length; i++)
            {
                Vector2 a = line[i - 1], d = line[i] - a; float len = d.magnitude;
                if (len < 1e-3f) continue;
                Vector2 dir = d / len, side = new(-dir.y, dir.x);
                float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                while (next < acc + len && next < Mathf.Min(total - 4f, 26f))   // 집 가까이 26m 까지만 — 마을 안 길
                {
                    Vector2 q = a + dir * (next - acc);
                    for (int si = 0; si < 2; si++)
                    {
                        float s = si == 0 ? -1f : 1f;
                        Vector2 p = q + side * s * 2.5f;
                        if (!Open(p, 0.3f)) { CloseWall(si); continue; }
                        Burn(yaw < 0f ? 3 : 2);   // 옛 돌 덩이의 배치 난수 차례
                        if (wallRun[si].Count == 0) wallRun[si].Add(p - dir * 0.9f);
                        wallRun[si].Add(p);
                        wallDir[si] = dir;
                    }
                    next += 1.8f;
                }
                acc += len;
            }
            CloseWall(0); CloseWall(1);
            n++;
        }
        // 밭 울타리 (세 변 · 싸리 울) · 밭가에 볏가리
        foreach (var (c, size, alongX) in fields)
        {
            float hx = size.x * 0.5f + 0.6f, hz = size.y * 0.5f + 0.6f;
            // 싸리 울 세 변 (결정 2-168 — 말뚝 · 엮은 싸리 판 · 묶음 띠)
            PropCraft.WattleFence(kit, new Vector2(c.x - hx, c.y + hz), new Vector2(c.x + hx, c.y + hz));
            PropCraft.WattleFence(kit, new Vector2(c.x - hx, c.y - hz), new Vector2(c.x - hx, c.y + hz));
            PropCraft.WattleFence(kit, new Vector2(c.x + hx, c.y - hz), new Vector2(c.x + hx, c.y + hz));
            Vector2 hs = c + new Vector2(-hx - 2.2f, -hz + 1.5f);
            if (Open(hs, 0.8f)) { Burn(6); Sprite("haystack", hs); }
            n++;
        }
        return n;
    }

    /// <summary>
    /// 길가 숲 기슭의 작은 야영 자리 몇 — 모닥불 자국(검은 재 · 돌 테) · 통나무 걸상 · 거적 움막 · 장작. 마을 · 다른 야영에서 떨어진 곳.
    /// </summary>
    private int Camps()
    {
        int made = 0;
        var placed = new List<Vector2>();
        foreach (MapAnchor an in map.Anchors) if (an.Kind == MapAnchorKind.Landmark) placed.Add(new Vector2(an.Position.x, an.Position.z));
        for (int t = 0; t < 400 && made < 5; t++)
        {
            Vector2[] line = roads[rnd.Next(roads.Length)];
            Vector2 q = line[rnd.Next(line.Length)];
            Vector2 p = q + new Vector2(Rf(-1f, 1f), Rf(-1f, 1f)).normalized * Rf(9f, 16f);
            if (!Open(p, 4f) || F.Block[Idx(p)] < -16f) continue;   // 숲 기슭(16m 안)만
            bool far = true;
            foreach (Vector2 o in placed) if ((o - p).sqrMagnitude < 60f * 60f) { far = false; break; }
            if (!far) continue;
            placed.Add(p); made++;
            campfires.Add(p);
            Burn(21);   // 옛 돌 일곱의 배치 난수 차례
            PropCraft.FireRing(kit, p);
            for (int k = 0; k < 2; k++)
            {
                float a = Rf(0f, Mathf.PI * 2f);
                Vector2 lg = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Rf(2.2f, 3f);
                Burn(2);
                PropCraft.LogSeat(kit, lg, a * Mathf.Rad2Deg + 90f);
            }
            float ty = Rf(0f, 360f);
            Vector2 tent = p + new Vector2(Mathf.Cos(ty * Mathf.Deg2Rad), Mathf.Sin(ty * Mathf.Deg2Rad)) * 4.2f;
            if (Open(tent, 1.5f))
            {
                Burn(2);
                PropCraft.LeanTo(kit, tent, ty);   // 거적 움막
                Sprite("woodpile", tent + new Vector2(1.8f, -0.6f));
            }
        }
        return made;
    }

    private readonly List<Vector2> campfires = new();

    /// <summary>솔 — 층진 갓 셋, 위로 갈수록 좁게 (푸른 기 도는 짙은 초록).</summary>
    private void Pine(Vector2 p, float r)
    {
        Color col = rnd.NextDouble() < 0.5 ? PineLeaf : PineLeaf2;
        float baseY = r * 0.9f + Rf(1.2f, 2.6f);
        for (int k = 0; k < 3; k++)
        {
            float rr = r * (1f - k * 0.27f);
            Lump(col, 0.05f, new Vector3(p.x + Rf(-0.2f, 0.2f), baseY + k * r * 0.55f, p.y + Rf(-0.2f, 0.2f)), new Vector3(rr, rr * 0.45f, rr), 0.2f);
        }
    }
}
