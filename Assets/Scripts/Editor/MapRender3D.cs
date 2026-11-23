using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 【찍는 지도】 (결정 2-157 ⑦ · 2026-11-23 사용자 「그린 지도가 저품질 · 대충 만든 것 같다 — 진짜 지도처럼」)
/// 덕코프 지도는 「위에서 비춰 찍은 3D 장면」이다. 그래서 평면에 칠하지(MapPainter) 않고, 굽는 동안 잠깐 모형을 세워 실제로 찍는다.
///   · 땅 = 한 장의 큰 바닥 그림 — 풀은 여러 크기의 얼룩 · 흙길은 폭이 들쭉날쭉하고 가장자리가 해진 길 · 길가 흙 자국 · 숲 바닥은 어둡게
///     나무 밑동 둘레는 미리 어둡게(접지 그늘 — SSAO 대신. 굽는 카메라에만 SSAO 를 켜려면 렌더러 설정을 바꿔야 해서)
///   · 나무 = 울퉁불퉁한 공 몇 개로 만든 3D 갓 — 크기 · 빛깔이 제각각 · 북서 해 하나에 부드러운 그림자 · 하늘빛(위) 주변광
///     대숲은 가늘고 푸르게 · 바위는 각진 회색 돌 · 고목은 큰 한 그루 · 울타리는 덤불 줄
///   · 꾸밈 그림(덤불 · 풀 · 꽃 · 돌 · 통나무 · 장독 …)은 그 자리에 작은 입체로 — 빈 풀밭이 초록 판으로 보이지 않게(걸음은 막지 않는 것들만)
///   · 집 = 씬의 진짜 3D 집(LockedSite · ClosedHanok)을 같은 빛 · 그림자로 함께 찍는다 — 오려 붙인 네모 없음
///   · 가장자리 = 판 끝에 닿은 막힌 땅을 따라 걷는 땅에서 멀어질수록 검게 (네모 비네트 아님)
/// 2배로 찍어 줄인다. 만든 것은 Dispose 로 전부 지운다.
/// </summary>
public sealed class MapRender3D : System.IDisposable
{
    public const int Layer = MapDiorama.Layer;
    private const int GroundPpm = 10;

    private readonly ChapterMap map;
    private readonly System.Random rnd;
    private readonly GameObject root;
    private readonly List<Object> owned = new();
    public MapPainter.Fields F { get; private set; }

    // ── 빛깔 (바탕빛 — 해 · 주변광을 받아 밝아진다) ─────────────────
    private static readonly Color GrassA = Hex(0x56632A), GrassB = Hex(0x6A7632), GrassDry = Hex(0x7A7238), GrassDeep = Hex(0x435226);
    private static readonly Color Dirt = Hex(0xA88552), DirtLight = Hex(0xB89664), DirtDark = Hex(0x866A44), Trampled = Hex(0x857A41);
    private static readonly Color FloorA = Hex(0x2A3417), FloorB = Hex(0x36401C);
    private static readonly Color RockGround = Hex(0x6E6A58);
    private static readonly Color WaterDeep = Hex(0x1E2D52), WaterShallow = Hex(0x3C5A80), Shore = Hex(0x9C9466);

    private static readonly Color[] Leaf =
    {
        Hex(0x7A8C48), Hex(0x85964C), Hex(0x6E8243), Hex(0x90A052), Hex(0x667A40), Hex(0x9AA858),
    };
    private static readonly Color[] BambooLeaf = { Hex(0x4B6E4A), Hex(0x547850), Hex(0x436444) };
    private static readonly Color[] Stone = { Hex(0x7A766A), Hex(0x6A675D), Hex(0x878274) };
    private static readonly Color HedgeLeaf = Hex(0x55693A);
    private static readonly Color OldLeaf = Hex(0x889A4C);

    private readonly Dictionary<Color, Builder> builders = new();

    public MapRender3D(ChapterMap map, List<(string sprite, Vector3 pos, float ppm)> cards)
    {
        this.map = map;
        rnd = new System.Random(7300 + map.Chapter);
        root = new GameObject("MapRender3D (bake)") { hideFlags = HideFlags.HideAndDontSave };

        int gw = MapRaster.WidthOf(map, GroundPpm), gh = MapRaster.HeightOf(map, GroundPpm);
        F = MapPainter.Measure(map, gw, gh, cards);

        Rect oldTree = Rect.zero;
        foreach (MapBlock b in map.Blocks)
            if (b.Kind == MapBlockKind.Tree)
                oldTree = new Rect(b.Center - new Vector2(b.Size.x, b.Size.z) * 0.5f, new Vector2(b.Size.x, b.Size.z));

        var contact = new List<(Vector2 c, float r)>();
        int trees = 0;
        foreach (MapPainter.Crown cr in F.Crowns)
        {
            if (oldTree.width > 0f && oldTree.Contains(cr.C) && cr.K == MapPainter.Kind.Forest) continue;
            if (Darkness(cr.C) > 0.97f) continue;   // 검게 잠기는 곳은 세우지 않는다
            Tree(cr);
            contact.Add((cr.C, cr.R));
            trees++;
        }
        if (oldTree.width > 0f)
        {
            OldTree(oldTree.center, Mathf.Min(oldTree.width, oldTree.height) * 0.5f);
            contact.Add((oldTree.center, oldTree.width * 0.5f));
        }

        int props = 0;
        if (cards != null)
            foreach (var (sprite, pos, _) in cards)
                if (Prop(sprite, new Vector2(pos.x, pos.z))) props++;

        BuildGround(contact);
        foreach (Builder b in builders.Values)
            b.Flush(root.transform, owned);
        Debug.Log($"[MapPhoto] 찍는 지도 — 나무 {trees}그루 · 꾸밈 {props}개 · 바닥 {gw}×{gh}");
    }

    public void Dispose()
    {
        Object.DestroyImmediate(root);
        foreach (Object o in owned)
            if (o != null)
                Object.DestroyImmediate(o);
    }

    // ── 가장자리 어둠 ──────────────────────────────────────────────

    private float[] dark;   // 1m 칸 · 0 = 밝음 · 1 = 검정
    private int dw, dh;

    /// <summary>
    /// 판 끝에 닿은 막힌 땅(바깥)에서, 걷는 땅으로부터의 거리로 어둡기를 정한다. 판 안쪽에 갇힌 숲은 어둡히지 않는다.
    /// </summary>
    private void BuildDarkness()
    {
        dw = Mathf.CeilToInt(map.HalfSize.x * 2f); dh = Mathf.CeilToInt(map.HalfSize.y * 2f);
        var blocked = new bool[dw * dh];
        Rect zoneBox = map.Areas[0].Bounds;
        foreach (ZoneArea za in map.Areas)
            zoneBox = Rect.MinMaxRect(Mathf.Min(zoneBox.xMin, za.Bounds.xMin), Mathf.Min(zoneBox.yMin, za.Bounds.yMin), Mathf.Max(zoneBox.xMax, za.Bounds.xMax), Mathf.Max(zoneBox.yMax, za.Bounds.yMax));
        for (int y = 0; y < dh; y++)
            for (int x = 0; x < dw; x++)
            {
                var p = new Vector2(x + 0.5f - map.HalfSize.x, y + 0.5f - map.HalfSize.y);
                blocked[y * dw + x] = map.IsBlocked(new Vector3(p.x, 0f, p.y)) || !zoneBox.Contains(p);   // 구역 네모 밖(넓힌 숲 띠)은 냇물이 흘러도 바깥   // 결정 2-161 — 노이즈 섞인 그림 마당(F.Block)은 작은 덩어리 이음매에 가짜 빈틈이 생겨 어둠이 얼룩졌다. 맵 표 그대로 본다
            }
        // 판 끝에서 막힌 칸만 따라 번진다 = 바깥
        var outside = new bool[dw * dh];
        var q = new Queue<int>();
        for (int x = 0; x < dw; x++) { Seed(x, 0); Seed(x, dh - 1); }
        for (int y = 0; y < dh; y++) { Seed(0, y); Seed(dw - 1, y); }
        void Seed(int x, int y) { int i = y * dw + x; if (blocked[i] && !outside[i]) { outside[i] = true; q.Enqueue(i); } }
        while (q.Count > 0)
        {
            int i = q.Dequeue(), x = i % dw, y = i / dw;
            if (x > 0) Seed(x - 1, y);
            if (x < dw - 1) Seed(x + 1, y);
            if (y > 0) Seed(x, y - 1);
            if (y < dh - 1) Seed(x, y + 1);
        }
        // 바깥이 아닌 칸에서의 거리 (모따기 거리 두 번 훑기)
        var d = new float[dw * dh];
        for (int i = 0; i < d.Length; i++) d[i] = outside[i] ? 1e6f : 0f;
        const float D1 = 1f, D2 = 1.4142f;
        for (int y = 0; y < dh; y++)
            for (int x = 0; x < dw; x++)
            {
                int i = y * dw + x; float v = d[i];
                if (x > 0) v = Mathf.Min(v, d[i - 1] + D1);
                if (y > 0) v = Mathf.Min(v, d[i - dw] + D1);
                if (x > 0 && y > 0) v = Mathf.Min(v, d[i - dw - 1] + D2);
                if (x < dw - 1 && y > 0) v = Mathf.Min(v, d[i - dw + 1] + D2);
                d[i] = v;
            }
        for (int y = dh - 1; y >= 0; y--)
            for (int x = dw - 1; x >= 0; x--)
            {
                int i = y * dw + x; float v = d[i];
                if (x < dw - 1) v = Mathf.Min(v, d[i + 1] + D1);
                if (y < dh - 1) v = Mathf.Min(v, d[i + dw] + D1);
                if (x < dw - 1 && y < dh - 1) v = Mathf.Min(v, d[i + dw + 1] + D2);
                if (x > 0 && y < dh - 1) v = Mathf.Min(v, d[i + dw - 1] + D2);
                d[i] = v;
            }
        dark = new float[dw * dh];
        for (int y = 0; y < dh; y++)
            for (int x = 0; x < dw; x++)
            {
                int i = y * dw + x;
                float n = (Mathf.PerlinNoise(x * 0.03f + 13f, y * 0.03f + 77f) - 0.5f) * 6f;
                float a = Ss(2f, 21f, d[i] + n);   // 결정 2-161 — 판 끝에 닿은 숲은 걷는 땅에서 멀수록 끊김 없이 검게 (판 끝 거리로 자르던 것이 검은 얼룩을 남겼다)
                // 판 네모 끝(길목이 판 밖으로 나가는 곳)도 살짝 어둡게
                float edge = Mathf.Min(Mathf.Min(x, dw - 1 - x), Mathf.Min(y, dh - 1 - y));
                // 판 네모 끝 — 큰 노이즈로 흔들어 네모가 아니게 (걷는 땅이 판 끝까지 닿은 곳도 어둠에 잠기며 섬처럼)
                float en = edge + (Mathf.PerlinNoise(x * 0.01f + 51f, y * 0.01f + 3f) - 0.5f) * 22f + (Mathf.PerlinNoise(x * 0.04f + 9f, y * 0.04f + 30f) - 0.5f) * 4f;
                a = Mathf.Max(a, 1f - Ss(0f, 24f, en));
                a = Mathf.Max(a, 1f - Ss(0f, 3f, edge));
                dark[i] = Mathf.Clamp01(a);
            }

        // 점검용 — 빨강 = 바깥 · 초록 = 어둡기
        var dbg = new Texture2D(dw, dh, TextureFormat.RGB24, false);
        var dp = new Color32[dw * dh];
        for (int i = 0; i < dp.Length; i++) dp[i] = new Color32((byte)(outside[i] ? 200 : 0), (byte)(dark[i] * 255f), (byte)(blocked[i] ? 120 : 0), 255);
        dbg.SetPixels32(dp); dbg.Apply(false);
        System.IO.File.WriteAllBytes("Temp/map_dark.png", dbg.EncodeToPNG());
        Object.DestroyImmediate(dbg);
    }

    /// <summary>월드 점의 어둡기 (0 ~ 1, 쌍선형).</summary>
    public float Darkness(Vector2 p)
    {
        if (dark == null) BuildDarkness();
        float fx = p.x + map.HalfSize.x - 0.5f, fy = p.y + map.HalfSize.y - 0.5f;
        int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, dw - 1), y0 = Mathf.Clamp(Mathf.FloorToInt(fy), 0, dh - 1);
        int x1 = Mathf.Min(x0 + 1, dw - 1), y1 = Mathf.Min(y0 + 1, dh - 1);
        float tx = Mathf.Clamp01(fx - x0), ty = Mathf.Clamp01(fy - y0);
        return Mathf.Lerp(Mathf.Lerp(dark[y0 * dw + x0], dark[y0 * dw + x1], tx), Mathf.Lerp(dark[y1 * dw + x0], dark[y1 * dw + x1], tx), ty);
    }

    /// <summary>찍은 그림에 가장자리 어둠을 입힌다 (검은 숲 바탕으로 잠긴다).</summary>
    public void ApplyDarkness(Color32[] px, int w, int h)
    {
        var deep = new Color(0.035f, 0.045f, 0.035f);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2((x + 0.5f) / w * map.HalfSize.x * 2f - map.HalfSize.x, (y + 0.5f) / h * map.HalfSize.y * 2f - map.HalfSize.y);
                float a = Darkness(p);
                if (a <= 0.001f) continue;
                int i = y * w + x;
                Color c = px[i];
                c = Color.Lerp(c, deep, a * a * (3f - 2f * a));
                px[i] = c;
            }
    }

    // ── 집터 마당 접지 그늘 ─────────────────────────────────────

    /// <summary>
    /// 【담 안쪽 그늘】 (결정 2-157 ⑧) — 집터 담 안쪽을 따라 마당에 1.6m 짜리 어두운 띠(접지 그늘)를 깐다. 마당 바로 위에 깔려
    /// 채 · 기단이 그 위를 덮으면 저절로 가려진다. 반투명 띠라 찍는 동안만 있다.
    /// </summary>
    public void YardShade(Rect site, float inset = 0.35f, float band = 1.6f, float strength = 0.5f)
    {
        var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
        const float Y = 0.05f;
        Rect a = Rect.MinMaxRect(site.xMin + inset, site.yMin + inset, site.xMax - inset, site.yMax - inset);
        Rect b = Rect.MinMaxRect(a.xMin + band, a.yMin + band, a.xMax - band, a.yMax - band);
        if (b.width <= 0f || b.height <= 0f) return;
        Vector3 P(float x, float z) => new(x, Y, z);
        var outer = new[] { P(a.xMin, a.yMin), P(a.xMax, a.yMin), P(a.xMax, a.yMax), P(a.xMin, a.yMax) };
        var inner = new[] { P(b.xMin, b.yMin), P(b.xMax, b.yMin), P(b.xMax, b.yMax), P(b.xMin, b.yMax) };
        var dark = new Color(0.05f, 0.04f, 0.03f, strength);
        var clear = new Color(0.05f, 0.04f, 0.03f, 0f);
        for (int k = 0; k < 4; k++)
        {
            int o = v.Count, n = (k + 1) % 4;
            v.Add(outer[k]); v.Add(outer[n]); v.Add(inner[n]); v.Add(inner[k]);
            c.Add(dark); c.Add(dark); c.Add(clear); c.Add(clear);
            t.AddRange(new[] { o, o + 2, o + 1, o, o + 3, o + 2 });   // 위에서 보이는 감김
        }
        var mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
        mesh.SetVertices(v); mesh.SetColors(c); mesh.SetTriangles(t, 0);
        mesh.RecalculateBounds();
        owned.Add(mesh);
        if (shadeMat == null)
        {
            shadeMat = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
            shadeMat.SetInt("_Cull", 0);
            owned.Add(shadeMat);
        }
        var go = new GameObject("YardShade") { hideFlags = HideFlags.HideAndDontSave, layer = Layer };
        go.transform.SetParent(root.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = shadeMat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    private Material shadeMat;

    // ── 땅 ────────────────────────────────────────────────────────

    private void BuildGround(List<(Vector2 c, float r)> contact)
    {
        int w = F.W, h = F.H;
        float ppm = F.Ppm;

        // 나무 밑 접지 그늘 (0 = 그늘 없음)
        var ao = new float[w * h];
        foreach (var (c, r) in contact)
        {
            float rr = r * 1.35f + 0.6f;
            int x0 = Mathf.Max(0, F.Px(c.x - rr)), x1 = Mathf.Min(w - 1, F.Px(c.x + rr));
            int y0 = Mathf.Max(0, F.Py(c.y - rr)), y1 = Mathf.Min(h - 1, F.Py(c.y + rr));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = (F.World(x, y) - c).magnitude / rr;
                    if (d >= 1f) continue;
                    float a = (1f - d * d) * 0.42f;
                    int i = y * w + x;
                    ao[i] = 1f - (1f - ao[i]) * (1f - a);
                }
        }
        // 집터 둘레 접지 그늘
        foreach (var (r, grow) in F.Patches)
        {
            Rect g = Rect.MinMaxRect(r.xMin - grow * 0.3f, r.yMin - grow * 0.3f, r.xMax + grow * 0.3f, r.yMax + grow * 0.3f);
            const float Band = 1.6f;
            for (int y = Mathf.Max(0, F.Py(g.yMin - Band)); y <= Mathf.Min(h - 1, F.Py(g.yMax + Band)); y++)
                for (int x = Mathf.Max(0, F.Px(g.xMin - Band)); x <= Mathf.Min(w - 1, F.Px(g.xMax + Band)); x++)
                {
                    Vector2 q = F.World(x, y);
                    float dx = Mathf.Max(g.xMin - q.x, q.x - g.xMax), dz = Mathf.Max(g.yMin - q.y, q.y - g.yMax);
                    float out_ = Mathf.Max(dx, dz);
                    if (out_ < 0f || out_ > Band) continue;
                    int i = y * w + x;
                    ao[i] = Mathf.Max(ao[i], (1f - out_ / Band) * 0.35f);
                }
        }

        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                Vector2 q = F.World(x, y);

                // 풀 — 큰 얼룩 · 중간 얼룩(마른 풀 · 짙은 풀) · 잔무늬
                float big = Fbm(q * 0.012f + new Vector2(7f, 19f), 3);
                float mid = Fbm(q * 0.035f + new Vector2(41f, 3f), 3);
                float fine = Mathf.PerlinNoise(q.x * 0.55f + 17f, q.y * 0.55f + 5f);
                float grain = Hash(x, y) - 0.5f;
                Color c = Color.Lerp(GrassA, GrassB, Ss(0.25f, 0.75f, big));
                c = Color.Lerp(c, GrassDry, Ss(0.55f, 0.75f, mid) * 0.7f);
                c = Color.Lerp(c, GrassDeep, Ss(0.45f, 0.25f, mid) * 0.6f);
                c *= 1f + (fine - 0.5f) * 0.10f + grain * 0.05f;

                // 흙길 · 공터 — 가장자리를 잔 노이즈로 해지게, 폭도 크게 들쭉날쭉
                float fray = (Mathf.PerlinNoise(q.x * 0.45f + 60f, q.y * 0.45f + 13f) - 0.5f) * 1.1f
                           + (Mathf.PerlinNoise(q.x * 1.6f + 9f, q.y * 1.6f + 31f) - 0.5f) * 0.45f
                           + (Mathf.PerlinNoise(q.x * 0.05f + 3f, q.y * 0.05f + 88f) - 0.5f) * 1.6f;
                float e = F.PathE[i] + fray;
                // 길가 흙 자국 (길에서 6m 안 · 얼룩이 높은 곳)
                if (F.PathE[i] < 6f)
                {
                    float patch = Mathf.PerlinNoise(q.x * 0.16f + 120f, q.y * 0.16f + 7f) + (Mathf.PerlinNoise(q.x * 0.8f, q.y * 0.8f) - 0.5f) * 0.25f;
                    float pe = (0.70f - patch) * 9f + Mathf.Max(0f, F.PathE[i]) * 0.6f;
                    e = Mathf.Min(e, pe);
                }
                // 길 바깥 1m 는 밟혀 누렇게
                if (e > 0f && e < 1.2f)
                    c = Color.Lerp(c, Trampled, (1f - e / 1.2f) * 0.55f);
                float pc = Mathf.Clamp01(0.5f - e * ppm * 0.5f);
                if (pc > 0f)
                {
                    float ruts = Mathf.PerlinNoise(q.x * 0.3f + 200f, q.y * 0.3f + 50f);
                    Color d = Color.Lerp(DirtDark, Dirt, Ss(0f, 1.4f, -e));
                    d = Color.Lerp(d, DirtLight, Ss(0.55f, 0.8f, ruts) * Ss(0.5f, 2f, -e));
                    d *= 1f + grain * 0.10f + (fine - 0.5f) * 0.08f;
                    // 흙 위 풀 몇 포기
                    if (Mathf.PerlinNoise(q.x * 1.3f + 7f, q.y * 1.3f + 99f) > 0.78f) d = Color.Lerp(d, GrassA, 0.45f);
                    c = Color.Lerp(c, d, pc);
                }

                // 물 — 깊은 곳 진하게 · 물가 얕게 · 그 밖에 모래빛 띠
                float we = F.Water[i] + (Mathf.PerlinNoise(q.x * 0.5f + 3f, q.y * 0.5f + 8f) - 0.5f) * 0.5f;
                if (we < 0.9f && we > 0f)
                    c = Color.Lerp(c, Shore, (1f - we / 0.9f) * 0.75f);
                float wc = Mathf.Clamp01(0.5f - we * ppm);
                if (wc > 0f)
                {
                    Color wcol = Color.Lerp(WaterShallow, WaterDeep, Ss(0f, 1.8f, -we));
                    wcol *= 1f + (Mathf.PerlinNoise(q.x * 0.2f + 30f, q.y * 0.9f) - 0.5f) * 0.12f;
                    if (pc > 0f) wcol = Color.Lerp(wcol, Color.Lerp(Dirt, WaterShallow, 0.55f), pc * 0.6f);   // 길이 건너는 여울
                    c = Color.Lerp(c, wcol, wc);
                }

                // 숲 바닥 · 바위 언덕
                float f = F.Block[i];
                if (f > -1.5f)
                {
                    bool rock = (MapPainter.Kind)F.Kind[i] == MapPainter.Kind.Rock;
                    Color floor = rock ? RockGround * (1f + (mid - 0.5f) * 0.2f) : Color.Lerp(FloorA, FloorB, mid);
                    c = Color.Lerp(c, floor, Ss(-0.3f, 1.6f, f) * (rock ? 0.9f : 0.85f));
                }

                c *= 1f - ao[i] * 0.6f;
                px[i] = new Color32((byte)(Mathf.Clamp01(c.r) * 255f), (byte)(Mathf.Clamp01(c.g) * 255f), (byte)(Mathf.Clamp01(c.b) * 255f), 255);
            }

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4, hideFlags = HideFlags.HideAndDontSave };
        tex.SetPixels32(px);
        tex.Apply(true);
        owned.Add(tex);

        Material m = Mat(Color.white, 0.0f);
        m.SetTexture("_BaseMap", tex);
        m.mainTexture = tex;

        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "Ground";
        go.hideFlags = HideFlags.HideAndDontSave;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.layer = Layer;
        go.transform.SetParent(root.transform, false);
        go.transform.SetPositionAndRotation(new Vector3(0f, -0.02f, 0f), Quaternion.Euler(90f, 0f, 0f));
        go.transform.localScale = new Vector3(map.HalfSize.x * 2f, map.HalfSize.y * 2f, 1f);
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = m;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = true;
    }

    // ── 나무 · 바위 ──────────────────────────────────────────────

    private float Rf(float a, float b) => a + (b - a) * (float)rnd.NextDouble();

    private void Tree(MapPainter.Crown cr)
    {
        Vector3 c = new(cr.C.x, 0f, cr.C.y);
        switch (cr.K)
        {
            case MapPainter.Kind.Rock:
                Boulder(c, cr.R * Rf(0.6f, 0.9f));
                break;
            case MapPainter.Kind.Bamboo:
            {
                Color col = BambooLeaf[rnd.Next(BambooLeaf.Length)];
                int n = rnd.Next(3, 6);
                for (int k = 0; k < n; k++)
                {
                    float r = cr.R * Rf(0.45f, 0.65f);
                    Vector3 o = new(Rf(-0.6f, 0.6f) * cr.R, Rf(3.0f, 5.0f), Rf(-0.6f, 0.6f) * cr.R);
                    Lump(col, 0.03f, c + o, new Vector3(r, r * 1.5f, r), 0.18f);
                }
                break;
            }
            case MapPainter.Kind.Hedge:
                Lump(HedgeLeaf, 0.04f, c + Vector3.up * 0.7f, new Vector3(cr.R, cr.R * 0.75f, cr.R), 0.15f);
                break;
            default:
            {
                Color col = Leaf[rnd.Next(Leaf.Length)];
                float r = cr.R * Rf(0.72f, 0.85f);
                float top = r * 1.1f + Rf(1.5f, 3.5f);
                Lump(col, 0.05f, c + Vector3.up * top, new Vector3(r, r * 0.85f, r), 0.12f);
                int n = r > 1.7f ? rnd.Next(1, 3) : rnd.Next(0, 2);
                for (int k = 0; k < n; k++)
                {
                    float a = Rf(0f, Mathf.PI * 2f), rr = r * Rf(0.5f, 0.7f);
                    Vector3 o = new(Mathf.Cos(a) * r * 0.55f, top + Rf(-0.4f, 0.3f) * r, Mathf.Sin(a) * r * 0.55f);
                    Lump(col, 0.05f, c + o, new Vector3(rr, rr * 0.85f, rr), 0.12f);
                }
                break;
            }
        }
    }

    private void OldTree(Vector2 center, float radius)
    {
        Vector3 c = new(center.x, 0f, center.y);
        float r = radius * 0.62f;
        Lump(OldLeaf, 0.05f, c + Vector3.up * 9f, new Vector3(r, r * 0.7f, r), 0.10f);
        for (int k = 0; k < 9; k++)
        {
            float a = k / 9f * Mathf.PI * 2f + Rf(-0.2f, 0.2f), rr = radius * Rf(0.32f, 0.42f);
            Vector3 o = new(Mathf.Cos(a) * radius * 0.6f, 7f + Rf(-1f, 1.5f), Mathf.Sin(a) * radius * 0.6f);
            Lump(Color.Lerp(OldLeaf, Leaf[k % Leaf.Length], 0.35f), 0.05f, c + o, new Vector3(rr, rr * 0.8f, rr), 0.12f);
        }
    }

    private void Boulder(Vector3 c, float r)
    {
        Color col = Stone[rnd.Next(Stone.Length)];
        Lump(col, 0.15f, c + Vector3.up * r * 0.15f, new Vector3(r, r * Rf(0.5f, 0.75f), r * Rf(0.8f, 1.1f)), 0.28f, flat: true, subdiv: 1);
    }

    /// <summary>꾸밈 그림 하나 → 작은 입체. 막는 나무 · 대 · 큰 바위는 갓 목록(Crowns)에 이미 들어 있어 건너뛴다.</summary>
    private bool Prop(string s, Vector2 p)
    {
        if (F.InPatch(p, 0f) || Darkness(p) > 0.9f) return false;
        Vector3 c = new(p.x, 0f, p.y);
        if (s == "jangseung")
        {
            Box(Hex(0x6B4A2E), c + Vector3.up * 1.1f, new Vector3(0.45f, 2.2f, 0.45f));
            return true;
        }
        if (PixelDress.Blocks(s) || s.StartsWith("story_") || s.StartsWith("tree_")) return false;
        switch (s)
        {
            case "bush":
                Lump(Leaf[rnd.Next(Leaf.Length)] * 0.9f, 0.05f, c + Vector3.up * 0.45f, new Vector3(0.75f, 0.55f, 0.75f) * Rf(0.8f, 1.2f), 0.15f, subdiv: 1);
                return true;
            case "fern":
                Lump(Hex(0x4A6630), 0.03f, c + Vector3.up * 0.25f, new Vector3(0.7f, 0.35f, 0.7f) * Rf(0.8f, 1.2f), 0.25f, subdiv: 1);
                return true;
            case "grass":
                return false;   // 너무 잘아 색 가루처럼 보인다
            case "silvergrass":
            case "reeds":
                Lump(s == "reeds" ? Hex(0x8C9450) : Hex(0xB8AE7E), 0.03f, c + Vector3.up * 0.35f, new Vector3(0.45f, 0.5f, 0.45f), 0.3f, subdiv: 1);
                return true;
            case "flowers":
            case "lily":
            {
                Color[] fl = { Hex(0xC86A86), Hex(0xD8BC58), Hex(0xB884C8) };
                Lump(Hex(0x5E8A2E), 0.03f, c + Vector3.up * 0.12f, new Vector3(0.45f, 0.2f, 0.45f), 0.2f, subdiv: 1);
                for (int k = 0; k < 2; k++)
                    Lump(fl[rnd.Next(fl.Length)], 0.1f, c + new Vector3(Rf(-0.35f, 0.35f), 0.3f, Rf(-0.35f, 0.35f)), Vector3.one * 0.13f, 0.1f, subdiv: 0);
                return true;
            }
            case "rock_pile":
            case "rock_moss":
                for (int k = 0; k < 3; k++)
                    Lump(s == "rock_moss" ? Color.Lerp(Stone[k], Hex(0x6E8040), 0.4f) : Stone[k], 0.15f, c + new Vector3(Rf(-0.5f, 0.5f), 0.1f, Rf(-0.5f, 0.5f)), new Vector3(0.35f, 0.25f, 0.3f) * Rf(0.8f, 1.4f), 0.25f, flat: true, subdiv: 0);
                return true;
            case "log":
            {
                float a = Rf(0f, 180f);
                Lump(Hex(0x6B4B2E), 0.05f, c + Vector3.up * 0.3f, new Vector3(1.3f, 0.3f, 0.3f), 0.05f, subdiv: 1, yaw: a);
                return true;
            }
            case "mushrooms":
                Lump(Hex(0xC4583E), 0.1f, c + Vector3.up * 0.1f, Vector3.one * 0.18f, 0.1f, subdiv: 0);
                return true;
            case "jars":
                for (int k = 0; k < 3; k++)
                    Lump(Hex(0x4A3424), 0.3f, c + new Vector3(Rf(-0.6f, 0.6f), 0.35f, Rf(-0.4f, 0.4f)), new Vector3(0.35f, 0.4f, 0.35f), 0.03f, subdiv: 1);
                return true;
            case "woodpile":
                Box(Hex(0x7A5634), c + Vector3.up * 0.4f, new Vector3(1.6f, 0.8f, 0.8f), Rf(0f, 90f));
                return true;
            case "cart":
                Box(Hex(0x8A6440), c + Vector3.up * 0.5f, new Vector3(1.2f, 0.6f, 2.0f), Rf(0f, 90f));
                return true;
            case "basket":
                Lump(Hex(0xA8844E), 0.1f, c + Vector3.up * 0.25f, new Vector3(0.35f, 0.25f, 0.35f), 0.05f, subdiv: 1);
                return true;
            case "lantern":
                Box(Hex(0x5A3E26), c + Vector3.up * 0.8f, new Vector3(0.25f, 1.6f, 0.25f));
                return true;
        }
        return false;
    }

    // ── 모양 짓기 ────────────────────────────────────────────────

    private void Lump(Color col, float jitter, Vector3 center, Vector3 scale, float bump, bool flat = false, int subdiv = 2, float yaw = -1f)
    {
        // 한 덩이 안에서도 빛깔을 살짝 흔든다 (재질은 빛깔별로 묶이므로 몇 단계로 둔다)
        float t = Rf(-1f, 1f);
        Color c = new(col.r * (1f + t * jitter), col.g * (1f + t * jitter * 0.8f), col.b * (1f - t * jitter * 0.5f));
        c = Quantize(c);
        Builder b = BuilderOf(c);
        Mesh ico = Ico(subdiv);
        Vector3[] v = ico.vertices;
        int[] tri = ico.triangles;
        float seed = Rf(0f, 100f);
        Quaternion rot = Quaternion.Euler(0f, yaw < 0f ? Rf(0f, 360f) : yaw, 0f);
        var pos = new Vector3[v.Length];
        for (int k = 0; k < v.Length; k++)
        {
            Vector3 n = v[k];
            float d = 1f + (Mathf.PerlinNoise(n.x * 1.7f + seed, n.z * 1.7f + n.y * 0.9f + seed) - 0.5f) * 2f * bump;
            Vector3 s = Vector3.Scale(n * d, scale);
            if (s.y < -scale.y * 0.4f) s.y = -scale.y * 0.4f + (s.y + scale.y * 0.4f) * 0.3f;   // 밑은 납작하게
            pos[k] = center + rot * s;
        }
        b.Add(pos, tri, flat);
    }

    private void Box(Color col, Vector3 center, Vector3 size, float yaw = 0f)
    {
        Builder b = BuilderOf(Quantize(col));
        Mesh cube = Ico(-1);
        Vector3[] v = cube.vertices;
        var pos = new Vector3[v.Length];
        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
        for (int k = 0; k < v.Length; k++) pos[k] = center + rot * Vector3.Scale(v[k], size);
        b.Add(pos, cube.triangles, true);
    }

    private static Color Quantize(Color c) => new(Mathf.Round(c.r * 64f) / 64f, Mathf.Round(c.g * 64f) / 64f, Mathf.Round(c.b * 64f) / 64f, 1f);

    private Builder BuilderOf(Color c)
    {
        if (!builders.TryGetValue(c, out Builder b))
        {
            b = new Builder(Mat(c, 0.28f, true));
            builders[c] = b;
        }
        return b;
    }

    private Material Mat(Color color, float smooth, bool sheen = false)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var m = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, color = color };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_SpecularHighlights")) m.SetFloat("_SpecularHighlights", sheen ? 1f : 0f);
        if (!sheen) m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        if (m.HasProperty("_EnvironmentReflections")) m.SetFloat("_EnvironmentReflections", 0f);
        owned.Add(m);
        return m;
    }

    private readonly Dictionary<int, Mesh> icos = new();

    /// <summary>단위 공(반지름 1) — subdiv 0 ~ 2. -1 이면 단위 상자(변 1).</summary>
    private Mesh Ico(int subdiv)
    {
        if (icos.TryGetValue(subdiv, out Mesh m)) return m;
        m = new Mesh { hideFlags = HideFlags.HideAndDontSave };
        if (subdiv < 0)
        {
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh src = temp.GetComponent<MeshFilter>().sharedMesh;
            m.vertices = src.vertices; m.triangles = src.triangles;
            Object.DestroyImmediate(temp);
        }
        else
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var verts = new List<Vector3>
            {
                new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0),
                new(0, -1, t), new(0, 1, t), new(0, -1, -t), new(0, 1, -t),
                new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1),
            };
            for (int i = 0; i < verts.Count; i++) verts[i] = verts[i].normalized;
            var tris = new List<int> { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                                       3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            for (int s = 0; s < subdiv; s++)
            {
                var cache = new Dictionary<long, int>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (cache.TryGetValue(key, out int r)) return r;
                    verts.Add(((verts[a] + verts[b]) * 0.5f).normalized);
                    return cache[key] = verts.Count - 1;
                }
                var next = new List<int>();
                for (int i = 0; i < tris.Count; i += 3)
                {
                    int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                tris = next;
            }
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
        }
        owned.Add(m);
        icos[subdiv] = m;
        return m;
    }

    /// <summary>같은 재질의 덩이를 큰 메시 몇 개로 묶는다 (그리기 호출 줄이기).</summary>
    private sealed class Builder
    {
        private readonly Material mat;
        private readonly List<Vector3> v = new();
        private readonly List<Vector3> n = new();
        private readonly List<int> t = new();
        private readonly List<Mesh> done = new();

        public Builder(Material m) { mat = m; }

        public void Add(Vector3[] pos, int[] tri, bool flat)
        {
            if (flat)
            {
                for (int i = 0; i < tri.Length; i += 3)
                {
                    Vector3 a = pos[tri[i]], b = pos[tri[i + 1]], c = pos[tri[i + 2]];
                    Vector3 nn = Vector3.Cross(b - a, c - a).normalized;
                    int o = v.Count;
                    v.Add(a); v.Add(b); v.Add(c); n.Add(nn); n.Add(nn); n.Add(nn);
                    t.Add(o); t.Add(o + 1); t.Add(o + 2);
                }
            }
            else
            {
                int o = v.Count;
                var acc = new Vector3[pos.Length];
                for (int i = 0; i < tri.Length; i += 3)
                {
                    Vector3 a = pos[tri[i]], b = pos[tri[i + 1]], c = pos[tri[i + 2]];
                    Vector3 nn = Vector3.Cross(b - a, c - a);
                    acc[tri[i]] += nn; acc[tri[i + 1]] += nn; acc[tri[i + 2]] += nn;
                }
                for (int i = 0; i < pos.Length; i++) { v.Add(pos[i]); n.Add(acc[i].normalized); }
                foreach (int i in tri) t.Add(o + i);
            }
            if (v.Count > 500000) Cut();
        }

        private void Cut()
        {
            if (v.Count == 0) return;
            var m = new Mesh { hideFlags = HideFlags.HideAndDontSave, indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            done.Add(m);
            v.Clear(); n.Clear(); t.Clear();
        }

        public void Flush(Transform parent, List<Object> owned)
        {
            Cut();
            foreach (Mesh m in done)
            {
                var go = new GameObject("Lumps") { hideFlags = HideFlags.HideAndDontSave, layer = Layer };
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
                owned.Add(m);
            }
            done.Clear();
        }
    }

    // ── 잔 도구 ──────────────────────────────────────────────────

    private static float Fbm(Vector2 p, int oct)
    {
        float s = 0f, a = 0.5f, norm = 0f;
        for (int i = 0; i < oct; i++)
        {
            s += Mathf.PerlinNoise(p.x, p.y) * a; norm += a;
            p = p * 2.03f + new Vector2(17.1f, 9.7f); a *= 0.5f;
        }
        return s / norm;
    }

    private static float Hash(int x, int y)
    {
        uint h = (uint)(x * 374761393 + y * 668265263);
        h = (h ^ (h >> 13)) * 1274126177u;
        return ((h ^ (h >> 16)) & 0xffff) / 65535f;
    }

    private static float Ss(float e0, float e1, float x) { float t = Mathf.Clamp01((x - e0) / (e1 - e0)); return t * t * (3f - 2f * t); }

    private static Color Hex(int rgb) => new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
}
