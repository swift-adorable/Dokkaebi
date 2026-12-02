using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// 【장 맵 도트 바닥 굽기】 (2026-11-17) — nanasha 바닥 타일(32칸, 이음매 없음)을 그대로 이어 깔아 장 바닥 한 장을 굽는다.
///   · 1m 에 23.5칸 (캐릭터 · 소굴 바닥과 같은 도트 밀도). 타일 그림은 바꾸지 않고 어느 타일을 깔지만 정한다
///   · 길(PixelDress.Paths) → 솔잎 길, 냇물 → 검은 냇물, 냇가 → 갈대 진흙, 바위 둘레 → 이끼 바위 땅, 집 앞 → 다져진 흙,
///     나머지 → 밤 풀밭 · 이끼 숲 바닥 · 짙은 숲 바닥 (큰 얼룩 노이즈), 구역 밖 → 짙은 숲 바닥
///   · 경계는 2칸 덩이로 흩어(디더) 도트답게 섞는다
///   · 그 바깥(장 밖 띠)은 원래 바닥 판에 짙은 숲 바닥 타일을 되풀이해 깐다
/// </summary>
public static class PixelGroundBaker
{
    private const string Source = "Assets/Art/PixelSource/Floors";
    private const float Ppm = 23.5f;
    private const float Margin = 6f;

    [MenuItem("Dokkaebi/Art/0장 도트 바닥 굽기 (열린 0장 씬)")]
    public static void BakeOpen()
    {
        Scene scene = SceneManager.GetActiveScene();
        int chapter = ZoneMapTable.ChapterOfScene(scene.name);
        ChapterMap map = ZoneMapTable.Of(chapter);
        if (map == null || !PixelDress.Has(chapter))
        {
            Debug.LogWarning("[PixelGround] 도트 꾸밈 장 씬(Chapter0)을 열고 돌린다.");
            return;
        }
        Bake(scene, map);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    /// <summary>장마다의 바닥 타일 (결정 2-148) — Texture Pixel(lynocs, CC0)을 도트로 줄이고 장 색으로 물들인 것. 없으면 nanasha 타일.</summary>
    public static string ChapterFolder(int chapter) => $"Assets/Art/Floors/Chapter{chapter}";
    private static readonly string[] ChapterNames = { "dark", "grass", "moss", "trail", "stream", "mud", "rock", "dirt" };

    private static Color32[] Tile(string path, out int size)
    {
        var t = new Texture2D(2, 2);
        t.LoadImage(File.ReadAllBytes(path));
        size = t.width;
        Color32[] px = t.GetPixels32();
        Object.DestroyImmediate(t);
        return px;
    }

    private static uint Hash(int x, int y)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return h ^ (h >> 16);
        }
    }

    public static void Bake(Scene scene, ChapterMap map)
    {
        string[] names = { "dark_forest_floor", "night_hill_grass", "mossy_forest_floor", "pine_needle_trail", "misty_black_stream", "marsh_reed_mud", "mossy_rock_ground", "trodden_camp_dirt" };
        const int Dark = 0, Grass = 1, Moss = 2, Trail = 3, Stream = 4, Mud = 5, RockG = 6, Dirt = 7;
        var tiles = new Color32[names.Length][];
        var sizes = new int[names.Length];
        string own = ChapterFolder(map.Chapter);
        bool chapterTiles = File.Exists($"{own}/{ChapterNames[0]}.png");
        for (int i = 0; i < names.Length; i++)
            tiles[i] = Tile(chapterTiles ? $"{own}/{ChapterNames[i]}.png" : $"{Source}/{names[i]}.png", out sizes[i]);

        float halfX = map.HalfSize.x + Margin, halfZ = map.HalfSize.y + Margin;
        int w = Mathf.RoundToInt(halfX * 2f * Ppm), h = Mathf.RoundToInt(halfZ * 2f * Ppm);
        var outPx = new Color32[w * h];
        var rocks = new List<MapBlock>();
        var shutBlocks = new List<MapBlock>();
        // 대문 앞 흙길 (결정 2-166 · 2026-11-26) — 게임은 단색 판을 걷고 바닥이 같은 길 질감으로 칠한다. 집을 잠깐 세워 네모만 읽고 지운다.
        var gateRects = new List<Rect>();
        LockedSite.PreviewOnly = true;
        try
        {
            foreach (ZoneArea area in map.Areas)
                foreach (LockSite site in LockSiteTable.OpenHouses(map, area.ZoneId))
                {
                    LockedSite ls = LockedSite.Create(site);
                    gateRects.AddRange(ls.GatePathRects);
                    foreach (MeshFilter mf in ls.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null && !AssetDatabase.Contains(mf.sharedMesh)) Object.DestroyImmediate(mf.sharedMesh);
                    Object.DestroyImmediate(ls.gameObject);
                }
        }
        finally { LockedSite.PreviewOnly = false; }
        bool InGate(Vector2 q, float fray)
        {
            foreach (Rect r in gateRects)
                if (q.x > r.xMin - fray && q.x < r.xMax + fray && q.y > r.yMin - fray && q.y < r.yMax + fray) return true;
            return false;
        }
        var yardBlocks = new List<MapBlock>();
        foreach (MapBlock b in map.Blocks)
            if (b.Kind is MapBlockKind.Building or MapBlockKind.Stall or MapBlockKind.Well or MapBlockKind.Post) yardBlocks.Add(b);
        var paddies = new List<MapBlock>();
        var fields = PixelDress.FieldsOf(map.Chapter);
        // 논 · 밭 곁인지 1m 칸으로 미리 (칸마다 모든 논 · 밭을 재면 느리다)
        int farmW = Mathf.CeilToInt(halfX * 2f) + 1, farmH = Mathf.CeilToInt(halfZ * 2f) + 1;
        var farmCell = new bool[farmW * farmH];
        void MarkFarm(Vector2 c, Vector2 size)
        {
            for (int fz = Mathf.Max(0, (int)(c.y - size.y * 0.5f + halfZ) - 2); fz <= Mathf.Min(farmH - 1, (int)(c.y + size.y * 0.5f + halfZ) + 2); fz++)
                for (int fx = Mathf.Max(0, (int)(c.x - size.x * 0.5f + halfX) - 2); fx <= Mathf.Min(farmW - 1, (int)(c.x + size.x * 0.5f + halfX) + 2); fx++)
                    farmCell[fz * farmW + fx] = true;
        }
        foreach (var fd in fields) MarkFarm(fd.c, fd.size);
        foreach (MapBlock b in map.Blocks) if (b.Kind == MapBlockKind.Paddy) MarkFarm(b.Center, new Vector2(b.Size.x, b.Size.z));
        foreach (MapBlock b in map.Blocks)
        {
            if (b.Kind == MapBlockKind.Paddy) paddies.Add(b);
            if (b.Kind == MapBlockKind.Rock) rocks.Add(b);
            if (b.Kind is MapBlockKind.Bamboo or MapBlockKind.Rock or MapBlockKind.Tree or MapBlockKind.Bush or MapBlockKind.Forest) shutBlocks.Add(b);
        }

        // 막힌 덩어리를 8m 칸에 미리 나눠 둔다 (남해도판은 덩어리가 860여 개 — 칸마다 다 재면 굽기가 수십 분 걸렸다 · 2026-11-24)
        const float ShutCell = 8f;
        int shutGw = Mathf.CeilToInt(halfX * 2f / ShutCell) + 1, shutGh = Mathf.CeilToInt(halfZ * 2f / ShutCell) + 1;
        var shutGrid = new List<MapBlock>[shutGw * shutGh];
        foreach (MapBlock b in shutBlocks)
        {
            float pad = 5.5f;   // 흔들림 wob 최대 ±4.5m + 여유
            int x0 = Mathf.Max(0, (int)((b.Center.x - b.Size.x * 0.5f - pad + halfX) / ShutCell)), x1 = Mathf.Min(shutGw - 1, (int)((b.Center.x + b.Size.x * 0.5f + pad + halfX) / ShutCell));
            int z0 = Mathf.Max(0, (int)((b.Center.y - b.Size.z * 0.5f - pad + halfZ) / ShutCell)), z1 = Mathf.Min(shutGh - 1, (int)((b.Center.y + b.Size.z * 0.5f + pad + halfZ) / ShutCell));
            for (int gz = z0; gz <= z1; gz++)
                for (int gx = x0; gx <= x1; gx++)
                    (shutGrid[gz * shutGw + gx] ??= new List<MapBlock>()).Add(b);
        }

        // 배치 틀 (결정 2-147) — 공터 · 디딤돌은 DressPlan이 정한다. 디딤돌은 1m 칸으로 묶어 빨리 찾는다.
        DressPlan.ClearCache();
        var stoneGrid = new Dictionary<(int, int), List<Vector2>>();
        foreach (Vector2 st in DressPlan.SteppingStones(map))
        {
            var k = (Mathf.FloorToInt(st.x), Mathf.FloorToInt(st.y));
            if (!stoneGrid.TryGetValue(k, out var l)) stoneGrid[k] = l = new List<Vector2>();
            l.Add(st);
        }

        // 【거리 밭】 (결정 2-150 v2) — 길이 곡선이 되며 점이 많아져 칸마다 길 거리를 재면 느리다. 4칸(약 0.17m) 간격으로 미리 재 두고 사이는 겹선형으로.
        const int G = 4;
        int lw = w / G + 2, lh = h / G + 2;
        var roadField = new float[lw * lh];
        var clearField = new float[lw * lh];
        for (int j = 0; j < lh; j++)
        for (int i = 0; i < lw; i++)
        {
            var q0 = new Vector2(-halfX + (i * G + 0.5f) / Ppm, -halfZ + (j * G + 0.5f) / Ppm);
            roadField[j * lw + i] = PixelDress.PathDistance(map.Chapter, q0);
            clearField[j * lw + i] = DressPlan.ClearingDistance(map, q0, out _);
        }
        float Sample(float[] f, int x, int y)
        {
            float fx = x / (float)G, fy = y / (float)G;
            int i0 = Mathf.Min((int)fx, lw - 2), j0 = Mathf.Min((int)fy, lh - 2);
            float tx = fx - i0, ty = fy - j0;
            return Mathf.Lerp(Mathf.Lerp(f[j0 * lw + i0], f[j0 * lw + i0 + 1], tx), Mathf.Lerp(f[(j0 + 1) * lw + i0], f[(j0 + 1) * lw + i0 + 1], tx), ty);
        }

        // 1) 칸마다 어느 바닥인지 — 예전과 같은 규칙
        var kind = new byte[w * h];
        var flags = new byte[w * h];   // 1 = 디딤돌(또렷하게) · 2 = 길가 그늘 · 4 = 막힌 곳
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            var p = new Vector3(-halfX + (x + 0.5f) / Ppm, 0f, -halfZ + (y + 0.5f) / Ppm);
            var q = new Vector2(p.x, p.z);
            float d = (Hash(x >> 1, y >> 1) & 1023) / 1023f - 0.5f;
            float n = Mathf.PerlinNoise(p.x * 0.045f + 11f, p.z * 0.045f + 3f);
            float n2 = Mathf.PerlinNoise(p.x * 0.2f + 7f, p.z * 0.2f + 19f);
            float nLow = Mathf.PerlinNoise(p.x * 0.07f + 40f, p.z * 0.07f + 9f);   // 길 폭이 천천히 넓어졌다 좁아졌다

            int t;
            byte f = 0;
            if (map.ZoneAt(p) == null && (Mathf.Abs(p.x) > map.HalfSize.x - 0.5f || Mathf.Abs(p.z) > map.HalfSize.y - 0.5f))
                t = Dark;
            else
            {
                float wet = DressPlan.WaterDistance(map, q, out bool inWater);
                float road = Sample(roadField, x, y);
                float clear = Sample(clearField, x, y);
                bool rocky = false;
                foreach (MapBlock b in rocks)
                    if (b.Contains(p, (Mathf.PerlinNoise(p.x * 0.06f + 3f, p.z * 0.06f + 71f) - 0.5f) * 9f + (n2 - 0.5f) * 2f))   // 바위 땅도 노이즈 윤곽 (v4 — 네모였다)
                        rocky = true;
                bool stone = false;
                if (stoneGrid.TryGetValue((Mathf.FloorToInt(q.x), Mathf.FloorToInt(q.y)), out var near))
                    foreach (Vector2 st in near)
                        stone |= (st - q).sqrMagnitude < DressPlan.StoneRadius * DressPlan.StoneRadius;
                if (!stone)
                    for (int ox = -1; ox <= 1 && !stone; ox++)
                    for (int oz = -1; oz <= 1 && !stone; oz++)
                        if ((ox != 0 || oz != 0) && stoneGrid.TryGetValue((Mathf.FloorToInt(q.x) + ox, Mathf.FloorToInt(q.y) + oz), out var n3))
                            foreach (Vector2 st in n3)
                                stone |= (st - q).sqrMagnitude < DressPlan.StoneRadius * DressPlan.StoneRadius;

                float roadW = DressPlan.PathHalfWidth + (nLow - 0.5f) * 1.1f + (n2 - 0.5f) * 0.4f;
                if (clear > 0.6f && road >= roadW - 0.1f && road < roadW + 0.5f) f |= 2;
                float edgeOfMap = Mathf.Min(map.HalfSize.x - Mathf.Abs(p.x), map.HalfSize.y - Mathf.Abs(p.z));

                // 논 · 밭 (2026-11-24 남해도판) — 논은 물 댄 배미(물 바닥)에 논두렁(진흙), 밭은 흙 · 진흙 이랑이 번갈아
                float paddyEdge = float.MaxValue, fieldEdge = float.MaxValue; int field = -1;
                bool farmNear = farmCell[Mathf.Clamp((int)(p.z + halfZ), 0, farmH - 1) * farmW + Mathf.Clamp((int)(p.x + halfX), 0, farmW - 1)];
                if (farmNear)
                foreach (MapBlock pb in paddies)
                    paddyEdge = Mathf.Min(paddyEdge, Mathf.Max(Mathf.Abs(p.x - pb.Center.x) - pb.Size.x * 0.5f, Mathf.Abs(p.z - pb.Center.y) - pb.Size.z * 0.5f));
                if (farmNear)
                for (int fi = 0; fi < fields.Length; fi++)
                {
                    var fd = fields[fi];
                    float e = Mathf.Max(Mathf.Abs(q.x - fd.c.x) - fd.size.x * 0.5f, Mathf.Abs(q.y - fd.c.y) - fd.size.y * 0.5f);
                    if (e < fieldEdge) { fieldEdge = e; field = fi; }
                }
                if (paddyEdge < 0f) { t = paddyEdge > -0.8f ? Mud : Stream; f |= 8; }
                else if (fieldEdge < 0f)
                {
                    var fd = fields[field];
                    float along = fd.alongX ? q.y - fd.c.y : q.x - fd.c.x;
                    t = fieldEdge > -0.5f ? Grass : (Mathf.Repeat(along, 0.9f) < 0.45f ? Dirt : Mud);
                    f |= 8;   // 섞지 않고 또렷하게 — 섞기(흐림)에 이랑 줄이 지워졌다 (2026-11-24 폰)
                }
                else if (inWater) t = Stream;
                else if (wet < 0.9f + (n2 - 0.5f) * 0.6f + d * 0.4f) t = RockG;
                else if (wet < 1.9f + (n2 - 0.5f) * 1.2f + d * 0.6f) t = Mud;
                else if (stone) { t = RockG; f |= 1; }
                else if (clear < (n2 - 0.5f) * 1.6f + (nLow - 0.5f) * 1.5f) t = Dirt;
                else if (road < roadW) t = Trail;
                else if (InGate(q, (nLow - 0.5f) * 0.5f + (n2 - 0.5f) * 0.35f)) t = Trail;   // 대문 앞 흙길 — 맵 길과 같은 질감 · 가장자리는 해지게
                else if (YardAmount(yardBlocks, p) > 0.55f + (n2 - 0.5f) * 0.4f + d * 0.25f) t = Dirt;   // 마당 덩어리만 미리 골라 둔다 (ArtCatalog.YardAmount 와 같은 식)
                else if (LockSiteTable.InAnySite(map, q, 1.4f + (n2 - 0.5f) * 1.6f + d * 0.6f)) t = Dirt;
                else if (rocky) t = RockG;
                else if (edgeOfMap < 7f + (n - 0.5f) * 4f) t = Dark;
                else
                {
                    float v = n - Mathf.Clamp01((road - 12f) / 14f) * 0.3f;
                    t = v < 0.32f ? Dark : v < 0.58f ? Grass : Moss;
                }
            }
            float wob = (Mathf.PerlinNoise(p.x * 0.06f + 3f, p.z * 0.06f + 71f) - 0.5f) * 9f + (Mathf.PerlinNoise(p.x * 0.2f + 5f, p.z * 0.2f + 13f) - 0.5f) * 3f;   // ±4.5m 큰 흔들림 + 잔 흔들림
            var shutHere = shutGrid[Mathf.Clamp((int)((p.z + halfZ) / ShutCell), 0, shutGh - 1) * shutGw + Mathf.Clamp((int)((p.x + halfX) / ShutCell), 0, shutGw - 1)];
            if (shutHere != null)
                foreach (MapBlock b in shutHere)
                    if (b.Contains(p, wob - 0.5f)) { f |= 4; break; }
            if ((f & 4) != 0 && t != Stream) t = Dark;
            kind[y * w + x] = (byte)t;
            flags[y * w + x] = f;
        }

        // 2) 【바닥 섞기】 (결정 2-150 v2 · 사용자 「뜬금없이 색감이 변한 것처럼 보이는 부분」) — 칸마다 한 타일만 고르면 경계에서 색이 뚝 바뀐다.
        //    4칸 덩이로 종류별 비율을 세고 두 번 흐려(약 1.3m 폭) 경계에서 타일끼리 서서히 섞는다. 막힌 곳 어둡기도 같이 흐린다.
        int nk = names.Length;
        var weight = new float[nk + 1][];
        for (int c = 0; c <= nk; c++) weight[c] = new float[lw * lh];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            int cell = (y / G) * lw + x / G;
            weight[kind[y * w + x]][cell] += 1f;
            if ((flags[y * w + x] & 4) != 0) weight[nk][cell] += 1f;
        }
        var tmp = new float[lw * lh];
        const int R = 4;
        foreach (float[] wf in weight)
            for (int pass = 0; pass < 2; pass++)
            {
                for (int j = 0; j < lh; j++)   // 가로
                {
                    float acc = 0f; int cnt = 0;
                    for (int i = -R; i < lw + R; i++)
                    {
                        if (i + R < lw) { acc += wf[j * lw + i + R]; cnt++; }
                        if (i - R - 1 >= 0) { acc -= wf[j * lw + i - R - 1]; cnt--; }
                        if (i >= 0 && i < lw) tmp[j * lw + i] = acc / Mathf.Max(1, cnt);
                    }
                }
                for (int i = 0; i < lw; i++)   // 세로
                {
                    float acc = 0f; int cnt = 0;
                    for (int j = -R; j < lh + R; j++)
                    {
                        if (j + R < lh) { acc += tmp[(j + R) * lw + i]; cnt++; }
                        if (j - R - 1 >= 0) { acc -= tmp[(j - R - 1) * lw + i]; cnt--; }
                        if (j >= 0 && j < lh) wf[j * lw + i] = acc / Mathf.Max(1, cnt);
                    }
                }
            }

        var wv = new float[nk + 1];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            byte f = flags[y * w + x];
            Color32 col;
            if ((f & 1) != 0)   // 디딤돌은 또렷하게
            {
                int ts0 = sizes[RockG];
                col = tiles[RockG][(y % ts0) * ts0 + (x % ts0)];
            }
            else if ((f & 8) != 0)   // 논 · 밭도 또렷하게 (이랑 · 논두렁)
            {
                int kk = kind[y * w + x], ts1 = sizes[kk];
                col = tiles[kk][(y % ts1) * ts1 + (x % ts1)];
                if (kk == Mud) col = new Color32((byte)(col.r * 0.78f), (byte)(col.g * 0.74f), (byte)(col.b * 0.7f), 255);   // 고랑 · 논두렁 그늘
            }
            else
            {
                float total = 0f;
                for (int c = 0; c <= nk; c++) { wv[c] = Sample(weight[c], x, y); if (c < nk) total += wv[c]; }
                float r = 0f, g = 0f, bl = 0f;
                for (int c = 0; c < nk; c++)
                {
                    if (wv[c] < 0.02f * total) continue;
                    int ts = sizes[c];
                    Color32 tc = tiles[c][(y % ts) * ts + (x % ts)];
                    float k = wv[c] / total;
                    r += tc.r * k; g += tc.g * k; bl += tc.b * k;
                }
                // 막힌 곳 어둡기도 흐린 비율만큼 (가장자리가 서서히 어두워진다)
                float shutK = Mathf.Clamp01(wv[nk] / Mathf.Max(1f, total));
                r *= Mathf.Lerp(1f, 0.62f, shutK); g *= Mathf.Lerp(1f, 0.66f, shutK); bl *= Mathf.Lerp(1f, 0.72f, shutK);
                // 길가 그늘 띠는 뺐다 (v3 — 섞인 바닥 위에서 혼자 또렷한 직선으로 남아 풀밭을 가르는 금처럼 보였다)
                col = new Color32((byte)Mathf.Clamp(r, 0f, 255f), (byte)Mathf.Clamp(g, 0f, 255f), (byte)Mathf.Clamp(bl, 0f, 255f), 255);
            }
            outPx[y * w + x] = col;
        }

        // 조각으로 나눠 굽는다 (결정 2-149 — 맵을 2배로 늘려 한 장이 4096칸을 넘는다). 조각마다 그림 · 재질 · 판 하나.
        string folder = SceneArtDresser.GeneratedFolder;
        int nx = Mathf.CeilToInt(w / 4096f), nz = Mathf.CeilToInt(h / 4096f);
        int cw = Mathf.CeilToInt(w / (float)nx), ch = Mathf.CeilToInt(h / (float)nz);
        var chunks = new List<(string path, RectInt rect)>();
        // 【같은 자리는 덮어쓴다】 (결정 2-161) — 예전엔 조각 그림 · 재질을 지우고 같은 이름으로 새로 만들었다. 지운 그림의 GUID 를 Unity 가
        // 나중에 되살려(.meta 가 그대로) 새 재질이 가리킨 GUID 가 사라지고, 재질 6개 중 5개의 _BaseMap 이 비었다(세 번 중 두 번).
        // 이제 그림 파일은 그 자리에 덮어써 .meta(GUID)를 지키고, 조각 수가 줄어 남는 것만 지운다.
        var keepPng = new HashSet<string>();
        for (int j = 0; j < nz; j++)
        for (int i = 0; i < nx; i++)
            keepPng.Add($"{folder}/Chapter{map.Chapter}_PixelGround_{i}_{j}.png".Replace('\\', '/'));
        foreach (string old in Directory.GetFiles(folder, $"Chapter{map.Chapter}_PixelGround*.png"))
            if (!keepPng.Contains(old.Replace('\\', '/')))
                AssetDatabase.DeleteAsset(old);
        for (int j = 0; j < nz; j++)
        for (int i = 0; i < nx; i++)
        {
            var rect = new RectInt(i * cw, j * ch, Mathf.Min(cw, w - i * cw), Mathf.Min(ch, h - j * ch));
            var part = new Color32[rect.width * rect.height];
            for (int y = 0; y < rect.height; y++)
                System.Array.Copy(outPx, (rect.y + y) * w + rect.x, part, y * rect.width, rect.width);
            string texPath = $"{folder}/Chapter{map.Chapter}_PixelGround_{i}_{j}.png";
            var tex = new Texture2D(rect.width, rect.height, TextureFormat.RGBA32, false);
            tex.SetPixels32(part);
            tex.Apply(false);
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(texPath) is TextureImporter ti)
            {
                ti.filterMode = FilterMode.Point;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.mipmapEnabled = false;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.maxTextureSize = 4096;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;   // 보통 압축은 도트가 뭉갰다 — 고품질(BC7 · ASTC 4x4)
                ti.SaveAndReimport();
            }
            chunks.Add((texPath, rect));
        }

        // 바깥 띠 — 짙은 숲 바닥 타일 되풀이
        string outerSrc = chapterTiles ? $"{own}/{ChapterNames[0]}.png" : $"{Source}/dark_forest_floor.png";
        if (AssetImporter.GetAtPath(outerSrc) is TextureImporter oi)
        {
            oi.filterMode = FilterMode.Point;
            oi.wrapMode = TextureWrapMode.Repeat;
            oi.mipmapEnabled = false;
            oi.textureCompression = TextureImporterCompression.Uncompressed;
            oi.SaveAndReimport();
        }

        Transform root = null;
        foreach (GameObject r in scene.GetRootGameObjects())
            if (r.name == SceneArtDresser.RootName(map))
                root = r.transform;
        if (root == null)
        {
            Debug.LogWarning("[PixelGround] Art_Ch 뿌리가 없다 — 먼저 「지금 장 꾸미기」.");
            return;
        }

        Transform ground = root.Find("Ground");
        if (ground != null)
        {
            Vector3 s = ground.localScale;
            float tileM = sizes[Dark] / Ppm;
            ground.GetComponent<MeshRenderer>().sharedMaterial =
                Mat($"{folder}/Chapter{map.Chapter}_OuterGround.mat", AssetDatabase.LoadAssetAtPath<Texture2D>(outerSrc), new Vector2(s.x / tileM, s.y / tileM));
        }

        for (int k = root.childCount - 1; k >= 0; k--)
            if (root.GetChild(k).name.StartsWith("PixelGround"))
                Object.DestroyImmediate(root.GetChild(k).gameObject);
        // 재질도 덮어쓴다 (결정 2-161) — 조각 수가 줄어 남는 것만 지운다
        var keepMat = new HashSet<string>();
        foreach (var (path, _) in chunks) keepMat.Add(Path.ChangeExtension(path, ".mat").Replace('\\', '/'));
        foreach (string old in Directory.GetFiles(folder, $"Chapter{map.Chapter}_PixelGround*.mat"))
            if (!keepMat.Contains(old.Replace('\\', '/')))
                AssetDatabase.DeleteAsset(old);
        var made = new List<(Material mat, string texPath)>();
        foreach (var (path, rect) in chunks)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var chunkTex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (chunkTex == null) Debug.LogError($"[PixelGround] {path} 를 읽지 못했다 — 재질 그림이 빈다");
            Material inner = Mat($"{folder}/{name}.mat", chunkTex, Vector2.one);
            made.Add((inner, path));
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = name.Replace($"Chapter{map.Chapter}_", "");
            quad.transform.SetParent(root, false);
            float x0 = -halfX + rect.x / Ppm, z0 = -halfZ + rect.y / Ppm;
            float sw = rect.width / Ppm, sh = rect.height / Ppm;
            quad.transform.position = new Vector3(x0 + sw * 0.5f, 0.012f, z0 + sh * 0.5f);
            quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(sw, sh, 1f);
            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = inner;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            quad.isStatic = true;
        }
        AssetDatabase.SaveAssets();
        // 다 쓴 뒤 한 번 더 본다 — 재질마다 제 그림(같은 GUID)을 가리키는가
        int bad = 0;
        foreach (var (mat, texPath) in made)
        {
            Texture t = mat.GetTexture("_BaseMap");
            string want = AssetDatabase.AssetPathToGUID(texPath);
            if (t == null || AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(t)) != want)
            {
                bad++;
                Debug.LogError($"[PixelGround] {AssetDatabase.GetAssetPath(mat)} 의 그림이 {texPath} 가 아니다 — 다시 건다");
                var again = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                mat.SetTexture("_BaseMap", again); mat.mainTexture = again;
                EditorUtility.SetDirty(mat);
            }
        }
        if (bad > 0) AssetDatabase.SaveAssets();
        Debug.Log($"[PixelGround] {map.Chapter}장 바닥 {w}×{h} ({nx}×{nz} 조각) · 재질 그림 점검 {made.Count - bad}/{made.Count}");
    }

    /// <summary>
    /// 이미 구운 도트 바닥(조각 그림 · 재질)을 다시 굽지 않고 판만 새 꾸밈 뿌리에 붙인다 — 꾸밈만 다시 만들면(SceneArtDresser.Dress)
    /// 뿌리를 통째로 지워 바닥 판도 사라졌다(결정 2-179 화면 검증). 조각 나눔은 Bake 와 같은 식.
    /// </summary>
    public static bool Reattach(Scene scene, ChapterMap map)
    {
        Transform root = null;
        foreach (GameObject r in scene.GetRootGameObjects())
            if (r.name == SceneArtDresser.RootName(map)) root = r.transform;
        if (root == null) return false;
        string folder = SceneArtDresser.GeneratedFolder;
        float halfX = map.HalfSize.x + Margin, halfZ = map.HalfSize.y + Margin;
        int w = Mathf.RoundToInt(halfX * 2f * Ppm), h = Mathf.RoundToInt(halfZ * 2f * Ppm);
        int nx = Mathf.CeilToInt(w / 4096f), nz = Mathf.CeilToInt(h / 4096f);
        int cw = Mathf.CeilToInt(w / (float)nx), ch = Mathf.CeilToInt(h / (float)nz);
        Transform ground = root.Find("Ground");
        var outer = AssetDatabase.LoadAssetAtPath<Material>($"{folder}/Chapter{map.Chapter}_OuterGround.mat");
        if (ground != null && outer != null) ground.GetComponent<MeshRenderer>().sharedMaterial = outer;
        for (int k = root.childCount - 1; k >= 0; k--)
            if (root.GetChild(k).name.StartsWith("PixelGround")) Object.DestroyImmediate(root.GetChild(k).gameObject);
        int made = 0;
        for (int j = 0; j < nz; j++)
        for (int i = 0; i < nx; i++)
        {
            var rect = new RectInt(i * cw, j * ch, Mathf.Min(cw, w - i * cw), Mathf.Min(ch, h - j * ch));
            string name = $"Chapter{map.Chapter}_PixelGround_{i}_{j}";
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{folder}/{name}.mat");
            if (mat == null) { Debug.LogError($"[PixelGround] {name}.mat 없음 — 「0장만 다시 굽기」로 바닥부터"); return false; }
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = name.Replace($"Chapter{map.Chapter}_", "");
            quad.transform.SetParent(root, false);
            float x0 = -halfX + rect.x / Ppm, z0 = -halfZ + rect.y / Ppm;
            float sw = rect.width / Ppm, sh = rect.height / Ppm;
            quad.transform.position = new Vector3(x0 + sw * 0.5f, 0.012f, z0 + sh * 0.5f);
            quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(sw, sh, 1f);
            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            quad.isStatic = true;
            made++;
        }
        Debug.Log($"[PixelGround] {map.Chapter}장 구운 바닥 판 {made}장을 다시 붙임");
        return true;
    }

    private static Material Mat(string path, Texture2D tex, Vector2 tiling)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(SeeThrough.LitShader());
            AssetDatabase.CreateAsset(mat, path);
        }
        // 시야(2026-11-23) — 땅도 보이지 않는 곳은 어둡게 그리려면 SeeThroughLit 이어야 한다. 땅은 주인공을 가리지 않으니 비쳐 보이기는 끈다.
        if (mat.shader != SeeThrough.LitShader()) mat.shader = SeeThrough.LitShader();
        mat.SetFloat("_SeeThrough", 0f);
        mat.SetTexture("_BaseMap", tex);
        mat.mainTexture = tex;
        mat.SetTextureScale("_BaseMap", tiling);
        mat.mainTextureScale = tiling;
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Smoothness", 0f);
        mat.SetFloat("_SpecularHighlights", 0f);
        mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static float YardAmount(List<MapBlock> yard, Vector3 p)
    {
        float best = 0f;
        foreach (MapBlock b in yard)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(p.x - b.Center.x) - b.Size.x * 0.5f);
            float dz = Mathf.Max(0f, Mathf.Abs(p.z - b.Center.y) - b.Size.z * 0.5f);
            if (dx > 6f || dz > 6f) continue;
            best = Mathf.Max(best, 1f - Mathf.InverseLerp(2.5f, 6f, Mathf.Sqrt(dx * dx + dz * dz)));
        }
        return best;
    }
}
