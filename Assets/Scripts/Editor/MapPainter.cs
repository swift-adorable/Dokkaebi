using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 【그린 지도】 (결정 2-157 덧붙임 · 2026-11-23 사용자 「딱 봐도 갈 수 있는 곳과 갈 수 없는 곳들이 명확하게 구분 … 타일을 하나하나 붙여 넣은 것처럼 보이는 게 아니라 하나의 맵 같이」)
/// 씬을 위에서 찍은 사진(도트 바닥 타일이 그대로 보인다) 대신, 맵 표로 덕코프 지도처럼 「그린」 지도를 만든다.
///   · 걷는 땅 = 밝고 평평한 연두 (아주 큰 무늬만 살짝)
///   · 흙길 · 공터 = 매끈한 주황 띠 (진짜 길 선 · 가장자리 살짝 진하게)
///   · 막힌 숲 · 대숲 · 바위 = 어두운 바닥 위에 둥근 나무 갓을 빽빽이 (왼쪽 위 밝게 · 테 어둡게 · 남동 그림자) — 가장자리는 노이즈로 울퉁불퉁
///   · 물 = 평평한 파랑 · 물가 밝은 테
///   · 집터 · 건물 = 씬 사진에서 그 자리만 오려 붙인다(지붕 · 마당 그대로)
///   · 맵 가장자리는 검게 (비네트)
/// 색은 참고전용_Duckov_맵 (02 제로존 · 03 창고구역) 에서 뽑았다 — 풀 중앙값 #a4ae59 (20~80% #929e50 ~ #b1bb60) · 흙길 #e1b378 (20% #c89d67) ·
/// 숲 바닥 #495529 (20% #3b461b) · 나무 갓 밝은 곳 #abba7b (80% #c4d195) · 물 #3e4f7d. JPEG 라 조금 바래 있어 채도를 살짝 올려 썼다.
/// </summary>
public static class MapPainter
{
    private static readonly Color GrassLo = Hex(0x9AAE4E), GrassHi = Hex(0xB2C462);
    private static readonly Color PathFill = Hex(0xE2B274), PathEdge = Hex(0xC39363);
    private static readonly Color ForestFloor = Hex(0x36421A);
    private static readonly Color WaterFill = Hex(0x3E4F7D), WaterEdge = Hex(0x6A80B0);

    public enum Kind { Forest, Bamboo, Rock, Hedge }

    // 나무 갓 색 (테 · 가운데 · 밝은 곳)
    private static readonly (Color rim, Color mid, Color hi)[] Canopy =
    {
        (Hex(0x3C4C22), Hex(0x7C984A), Hex(0xBACE84)),   // 숲 · 고목
        (Hex(0x37522A), Hex(0x6F9649), Hex(0xAACC80)),   // 대숲 — 조금 푸른 기
        (Hex(0x55523F), Hex(0x8F8B74), Hex(0xC4BEA2)),   // 바위 — 이끼 낀 누런 회색
        (Hex(0x3E4C24), Hex(0x748C46), Hex(0xA8BC78)),   // 울타리 덤불
    };

    public struct Crown { public Vector2 C; public float R; public Kind K; public float Tint; }

    /// <summary>
    /// 맵 표에서 뽑은 거리 마당 — 길 · 공터(PathE, 안이 음수) · 막힌 곳(Block, 안이 양수 · Kind) · 물(Water, 안이 음수) ·
    /// 집터 네모(Patches) · 나무 갓 자리(Crowns). 그린 지도(Paint)와 찍는 지도(MapRender3D)가 같이 쓴다.
    /// </summary>
    public sealed class Fields
    {
        public int W, H;
        public float Ppm;
        public ChapterMap Map;
        public float[] PathE, Block, Water;
        public byte[] Kind;
        public List<(Rect r, float grow)> Patches;
        public List<Crown> Crowns;
        public Vector2 World(int x, int y) => new((x + 0.5f) / Ppm - Map.HalfSize.x, (y + 0.5f) / Ppm - Map.HalfSize.y);
        public int Px(float wx) => Mathf.FloorToInt((wx + Map.HalfSize.x) * Ppm);
        public int Py(float wz) => Mathf.FloorToInt((wz + Map.HalfSize.y) * Ppm);
        /// <summary>월드 점의 화소 번호 (판 밖이면 가장자리로 붙인다).</summary>
        public int Index(Vector2 p) => Mathf.Clamp(Py(p.y), 0, H - 1) * W + Mathf.Clamp(Px(p.x), 0, W - 1);
        public bool InPatch(Vector2 p, float m)
        {
            foreach (var (r, grow) in Patches)
                if (p.x > r.xMin - grow - m && p.x < r.xMax + grow + m && p.y > r.yMin - grow - m && p.y < r.yMax + grow + m) return true;
            return false;
        }
    }

    public static Fields Measure(ChapterMap map, int w, int h, List<(string sprite, Vector3 pos, float ppm)> cards)
    {
        float ppm = w / (map.HalfSize.x * 2f);
        var rnd = new System.Random(4200 + map.Chapter);

        Vector2 World(int x, int y) => new((x + 0.5f) / ppm - map.HalfSize.x, (y + 0.5f) / ppm - map.HalfSize.y);
        int Px(float wx) => Mathf.FloorToInt((wx + map.HalfSize.x) * ppm);
        int Py(float wz) => Mathf.FloorToInt((wz + map.HalfSize.y) * ppm);

        // ── 집터 · 건물 (사진에서 오려 붙일 곳) ─────────────────────
        var patches = new List<(Rect r, float grow)>();
        foreach (ZoneArea area in map.Areas)
            foreach (LockSite site in LockSiteTable.OpenHouses(map, area.ZoneId))
                patches.Add((site.Footprint, 1.0f));
        foreach (MapBlock b in map.Blocks)
            if (b.Kind is MapBlockKind.Building or MapBlockKind.Stall or MapBlockKind.Well or MapBlockKind.Post or MapBlockKind.Flowerbed)
                patches.Add((new Rect(b.Center - new Vector2(b.Size.x, b.Size.z) * 0.5f, new Vector2(b.Size.x, b.Size.z)), b.Kind == MapBlockKind.Building ? 2.2f : 1.0f));

        // ── 길 · 공터: 가장자리까지의 거리 (안이면 음수) ─────────────
        var pathE = Fill(w * h, 99f);
        Vector2[][] paths = PixelDress.Paths(map.Chapter);
        for (int k = 0; k < paths.Length; k++)
        {
            float hw = map.Chapter == 0 && k < PixelDress.Chapter0PathHalfWidths.Length ? PixelDress.Chapter0PathHalfWidths[k] : DressPlan.PathHalfWidth;
            Vector2[] line = paths[k];
            for (int i = 1; i < line.Length; i++)
            {
                Vector2 a = line[i - 1], ab = line[i] - a;
                float pad = hw * 1.3f + 1.5f;
                int x0 = Mathf.Max(0, Px(Mathf.Min(a.x, line[i].x) - pad)), x1 = Mathf.Min(w - 1, Px(Mathf.Max(a.x, line[i].x) + pad));
                int y0 = Mathf.Max(0, Py(Mathf.Min(a.y, line[i].y) - pad)), y1 = Mathf.Min(h - 1, Py(Mathf.Max(a.y, line[i].y) + pad));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        Vector2 q = World(x, y);
                        float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                        float wob = 1f + 0.14f * (Mathf.PerlinNoise(q.x * 0.11f + 3f, q.y * 0.11f + 91f) - 0.5f) * 2f;   // 폭이 살짝 들쭉날쭉 — 손으로 그린 길
                        float e = Vector2.Distance(q, a + ab * t) - hw * wob;
                        int idx = y * w + x;
                        if (e < pathE[idx]) pathE[idx] = e;
                    }
            }
        }
        foreach (DressPlan.Clearing c in DressPlan.Clearings(map))
        {
            if (c.Radius < 3f) continue;   // v6: 작은 자리(길목 · 줍기 · 출발 …)는 흙 동그라미를 칠하지 않는다 (사용자 「동그랗게 … 제거」)
            float pad = c.Radius * 1.4f + 1f;
            for (int y = Mathf.Max(0, Py(c.Center.y - pad)); y <= Mathf.Min(h - 1, Py(c.Center.y + pad)); y++)
                for (int x = Mathf.Max(0, Px(c.Center.x - pad)); x <= Mathf.Min(w - 1, Px(c.Center.x + pad)); x++)
                {
                    Vector2 v = World(x, y) - c.Center;
                    float ang = Mathf.Atan2(v.y, v.x);
                    float wobble = Mathf.PerlinNoise(Mathf.Cos(ang) * 1.4f + c.Center.x * 0.13f + 50f, Mathf.Sin(ang) * 1.4f + c.Center.y * 0.13f + 50f);
                    float e = v.magnitude - c.Radius * (0.72f + 0.56f * wobble);   // DressPlan.ClearingDistance 와 같은 윤곽
                    int idx = y * w + x;
                    if (e < pathE[idx]) pathE[idx] = e;
                }
        }

        // ── 막힌 곳: 노이즈로 흔든 부호 거리 (안이 양수) ─────────────
        var block = Fill(w * h, -99f);
        var kind = new byte[w * h];
        var water = Fill(w * h, 99f);
        foreach (MapBlock b in map.Blocks)
        {
            Kind? k = b.Kind switch
            {
                MapBlockKind.Forest or MapBlockKind.Boundary or MapBlockKind.Tree or MapBlockKind.Bush => Kind.Forest,
                MapBlockKind.Bamboo => Kind.Bamboo,
                MapBlockKind.Rock => Kind.Rock,
                _ => null,
            };
            bool wet = b.Kind == MapBlockKind.Water;
            if (k == null && !wet) continue;
            // 큰 덩어리일수록 윤곽을 크게 흔든다 — 네모가 안 보이게
            float amp = wet ? Mathf.Clamp(Mathf.Min(b.Size.x, b.Size.z) * 0.14f, 0.8f, 2.2f) : k == Kind.Rock ? 3f : Mathf.Clamp(Mathf.Min(b.Size.x, b.Size.z) * 0.3f, 1.2f, 8f);   // 작은 덩어리(바닷가 띠 · 낱그루)는 거의 안 흔든다 — 해안선이 뭉개지지 않게 (2026-11-24)
            float hx = b.Size.x * 0.5f, hz = b.Size.z * 0.5f, pad = amp + 1f;
            for (int y = Mathf.Max(0, Py(b.Center.y - hz - pad)); y <= Mathf.Min(h - 1, Py(b.Center.y + hz + pad)); y++)
                for (int x = Mathf.Max(0, Px(b.Center.x - hx - pad)); x <= Mathf.Min(w - 1, Px(b.Center.x + hx + pad)); x++)
                {
                    Vector2 q = World(x, y);
                    // 모서리를 둥글린 네모 — 반지름은 짧은 변의 절반 (네모 숲 · 네모 못이 안 보이게)
                    float rad = Mathf.Min(hx, hz) * 0.5f;
                    float dx = Mathf.Abs(q.x - b.Center.x) - (hx - rad), dz = Mathf.Abs(q.y - b.Center.y) - (hz - rad);
                    float sd = Mathf.Min(Mathf.Max(dx, dz), 0f) + new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dz, 0f)).magnitude - rad;
                    float n = (Mathf.PerlinNoise(q.x * 0.07f + 11f, q.y * 0.07f + 37f) * 0.6f + Mathf.PerlinNoise(q.x * 0.19f + 5f, q.y * 0.19f + 71f) * 0.4f - 0.5f) * 2.4f;
                    int idx = y * w + x;
                    if (wet)
                    {
                        float e = sd + amp * n * 0.5f;
                        // 겹친 물 덩어리는 부드럽게 녹여 합친다 (smooth min, 4m) — 저수지가 네모 몇 개로 안 보이게 (v5)
                        float kk = 4f, hh = Mathf.Max(kk - Mathf.Abs(water[idx] - e), 0f) / kk;
                        water[idx] = Mathf.Min(water[idx], e) - hh * hh * kk * 0.25f;
                        continue;
                    }
                    float f = -sd + amp * n;
                    // 덩어리 밖으로 번진 숲은 길 · 공터를 덮지 않는다 (덩어리 안은 원래 막힌 곳이라 그대로)
                    if (sd > 0f) f = Mathf.Min(f, pathE[idx] - 1.4f);
                    if (f > block[idx]) { block[idx] = f; kind[idx] = (byte)k.Value; }
                }
        }

        // 굽이치는 냇물 (결정 2-159) — 물가를 살짝 흔들어
        foreach (MapStream st in map.Streams)
        {
            Rect r = st.Bounds;
            for (int y = Mathf.Max(0, Py(r.yMin - 2f)); y <= Mathf.Min(h - 1, Py(r.yMax + 2f)); y++)
                for (int x = Mathf.Max(0, Px(r.xMin - 2f)); x <= Mathf.Min(w - 1, Px(r.xMax + 2f)); x++)
                {
                    Vector2 q = World(x, y);
                    float n = (Mathf.PerlinNoise(q.x * 0.07f + 11f, q.y * 0.07f + 37f) * 0.6f + Mathf.PerlinNoise(q.x * 0.19f + 5f, q.y * 0.19f + 71f) * 0.4f - 0.5f) * 2.4f;
                    float e = st.SignedDistance(q) + 0.4f * n;
                    int idx = y * w + x;
                    if (e < water[idx]) water[idx] = e;
                }
        }

        // ── 나무 갓 목록 ──────────────────────────────────────────
        var crowns = new List<Crown>();
        float R(float a, float b) => a + (b - a) * (float)rnd.NextDouble();
        bool InPatch(Vector2 p, float m)
        {
            foreach (var (r, grow) in patches)
                if (p.x > r.xMin - grow - m && p.x < r.xMax + grow + m && p.y > r.yMin - grow - m && p.y < r.yMax + grow + m) return true;
            return false;
        }
        const float Step = 2.1f;
        for (float gz = -map.HalfSize.y; gz < map.HalfSize.y; gz += Step)
            for (float gx = -map.HalfSize.x; gx < map.HalfSize.x; gx += Step)
            {
                var p = new Vector2(gx + R(-0.45f, 0.45f) * Step, gz + R(-0.45f, 0.45f) * Step);
                int x = Px(p.x), y = Py(p.y);
                if (x < 0 || y < 0 || x >= w || y >= h) continue;
                float f = block[y * w + x];
                if (f < -0.4f || InPatch(p, 0f)) continue;
                var k = (Kind)kind[y * w + x];
                float r = k switch { Kind.Bamboo => R(0.9f, 1.7f), Kind.Rock => R(1.0f, 2.4f), _ => R(1.2f, 3.0f) };
                if (f < 1.5f) r = Mathf.Min(r, R(1.2f, 2.0f));   // 가장자리는 작은 갓 — 윤곽이 둥글게 울퉁불퉁
                crowns.Add(new Crown { C = p, R = r, K = k, Tint = R(-1f, 1f) });
                if (k == Kind.Bamboo && f > 0f)   // 대숲은 더 빽빽하게
                    crowns.Add(new Crown { C = p + new Vector2(R(-1f, 1f), R(-1f, 1f)), R = R(0.8f, 1.3f), K = k, Tint = R(-1f, 1f) });
            }
        // 길 사이 숲 덩어리 · 낱 나무 (도트 꾸밈이 세운 막는 그림 — 나무 밑동 막이와 같은 목록)
        if (cards != null)
            foreach (var (sprite, pos, cppm) in cards)
            {
                if (!PixelDress.Blocks(sprite) || map.IsBlocked(pos, 0f)) continue;
                var p = new Vector2(pos.x, pos.z);
                if (InPatch(p, -0.5f)) continue;
                Kind k = sprite.StartsWith("bamboo") ? Kind.Bamboo : sprite.StartsWith("rock") ? Kind.Rock : Kind.Forest;
                float r = Mathf.Clamp(PixelDress.WidthOf(sprite, cppm) * 0.42f, 1.2f, 3.0f);
                crowns.Add(new Crown { C = p, R = r * R(0.9f, 1.1f), K = k, Tint = R(-1f, 1f) });
            }
        // 울타리 · 장 끝 금줄 — 덤불 한 줄 (막힌 선)
        foreach (MapBlock b in map.Blocks)
        {
            if (b.Kind != MapBlockKind.Fence && b.Kind != MapBlockKind.Geumjul) continue;
            bool alongX = b.Size.x >= b.Size.z;
            float len = alongX ? b.Size.x : b.Size.z;
            for (float s = -len * 0.5f + 0.6f; s <= len * 0.5f - 0.6f; s += 1.1f)
            {
                var p = b.Center + (alongX ? new Vector2(s, R(-0.2f, 0.2f)) : new Vector2(R(-0.2f, 0.2f), s));
                if (pathE[Mathf.Clamp(Py(p.y), 0, h - 1) * w + Mathf.Clamp(Px(p.x), 0, w - 1)] < 0.5f) continue;   // 길이 지나는 틈은 비운다
                crowns.Add(new Crown { C = p, R = R(0.8f, 1.1f), K = Kind.Hedge, Tint = R(-1f, 1f) });
            }
        }
        crowns.Sort((a, b) => b.C.y.CompareTo(a.C.y));   // 북쪽부터 — 남쪽 갓이 위에 겹친다

        return new Fields { W = w, H = h, Ppm = ppm, Map = map, PathE = pathE, Block = block, Water = water, Kind = kind, Patches = patches, Crowns = crowns };
    }

    public static void Paint(Texture2D tex, ChapterMap map, List<(string sprite, Vector3 pos, float ppm)> cards)
    {
        int w = tex.width, h = tex.height;
        Fields fd = Measure(map, w, h, cards);
        float ppm = fd.Ppm;
        Color32[] photo = tex.GetPixels32();
        Vector2 World(int x, int y) => fd.World(x, y);
        int Px(float wx) => fd.Px(wx);
        int Py(float wz) => fd.Py(wz);
        float[] pathE = fd.PathE, block = fd.Block, water = fd.Water;
        byte[] kind = fd.Kind;
        var patches = fd.Patches;
        var crowns = fd.Crowns;

        // ── 칠하기 ─────────────────────────────────────────────────
        var col = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                Vector2 q = World(x, y);
                // 풀 — 아주 큰 무늬만 (타일 무늬 없음)
                float v = Mathf.PerlinNoise(q.x * 0.016f + 7f, q.y * 0.016f + 19f) * 0.75f + Mathf.PerlinNoise(q.x * 0.055f + 41f, q.y * 0.055f + 3f) * 0.25f;
                Color c = Color.Lerp(GrassLo, GrassHi, Ss(0.15f, 0.85f, v));
                // 숲 가장자리 밖 3m 는 살짝 그늘 — 숲이 땅 위에 솟아 보이게
                float f = block[i];
                if (f > -3f && f < 0f) c *= Mathf.Lerp(0.86f, 1f, -f / 3f);

                // 흙길 · 공터
                float e = pathE[i];
                float pc = Mathf.Clamp01(0.5f - e * ppm);
                if (pc > 0f)
                {
                    float grain = (Mathf.PerlinNoise(q.x * 0.09f + 60f, q.y * 0.09f + 13f) - 0.5f) * 0.06f;
                    Color dirt = Color.Lerp(PathEdge, PathFill, Ss(0f, 0.9f, -e)) * (1f + grain);
                    c = Color.Lerp(c, dirt, pc);
                }

                // 물 (냇물은 걸어 건넌다 — 길이 지나는 곳은 얕은 여울로 흙빛이 비친다)
                float we = water[i];
                float wc = Mathf.Clamp01(0.5f - we * ppm);
                if (wc > 0f)
                {
                    Color wcol = Color.Lerp(WaterEdge, WaterFill, Ss(0f, 1.1f, -we));
                    if (pc > 0f) wcol = Color.Lerp(wcol, Color.Lerp(PathFill, WaterEdge, 0.35f), pc * 0.75f);
                    c = Color.Lerp(c, wcol, wc);
                }

                // 숲 바닥
                if (f > -0.5f)
                    c = Color.Lerp(c, (Kind)kind[i] == Kind.Rock ? Canopy[2].rim : ForestFloor, Mathf.Clamp01((f + 0.5f) * ppm * 0.5f));
                col[i] = c;
            }

        // 그림자 (남동으로) → 갓
        foreach (Crown cr in crowns)
            Disc(col, w, h, ppm, cr.C + new Vector2(0.35f, -0.45f) * cr.R, cr.R * 1.02f, (ref Color c, float d, Vector2 o) => c *= Mathf.Lerp(0.5f, 1f, Ss(0.7f, 1f, d)));
        foreach (Crown cr in crowns)
        {
            var (rim, mid, hi) = Canopy[(int)cr.K];
            Color tint = new(1f + cr.Tint * 0.04f, 1f + cr.Tint * 0.05f, 1f - cr.Tint * 0.03f);
            Disc(col, w, h, ppm, cr.C, cr.R, (ref Color c, float d, Vector2 o) =>
            {
                // 왼쪽 위(북서)에서 빛 — 둥근 갓
                float lit = Vector2.Dot(o, new Vector2(-0.55f, 0.65f)) * 0.9f + Mathf.Sqrt(Mathf.Max(0f, 1f - d * d)) * 0.35f;
                Color s = lit > 0f ? Color.Lerp(mid, hi, Mathf.Clamp01(lit)) : Color.Lerp(mid, rim, Mathf.Clamp01(-lit * 1.4f));
                s = Color.Lerp(s, rim, Ss(0.78f, 1f, d) * 0.85f);
                c = s * tint;
            });
        }

        // ── 집터 · 건물은 사진 그대로 (부드러운 가장자리) ─────────────
        foreach (var (r, grow) in patches)
        {
            Rect g = Rect.MinMaxRect(r.xMin - grow, r.yMin - grow, r.xMax + grow, r.yMax + grow);
            const float Feather = 1.4f;
            for (int y = Mathf.Max(0, Py(g.yMin - Feather)); y <= Mathf.Min(h - 1, Py(g.yMax + Feather)); y++)
                for (int x = Mathf.Max(0, Px(g.xMin - Feather)); x <= Mathf.Min(w - 1, Px(g.xMax + Feather)); x++)
                {
                    Vector2 q = World(x, y);
                    float dx = Mathf.Max(g.xMin - q.x, q.x - g.xMax), dz = Mathf.Max(g.yMin - q.y, q.y - g.yMax);
                    float a = Mathf.Clamp01(0.5f - Mathf.Max(dx, dz) / Feather);
                    if (a <= 0f) continue;
                    int i = y * w + x;
                    col[i] = Color.Lerp(col[i], (Color)photo[i], a);
                }
        }

        // ── 비네트 (맵 가장자리 28m 를 검게) ─────────────────────────
        const float Edge = 28f;
        var outPx = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                float dx = Mathf.Min(x, w - 1 - x) / ppm, dz = Mathf.Min(y, h - 1 - y) / ppm;
                float edge = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(dx, dz) / Edge));
                Color c = col[i] * Mathf.Lerp(0.14f, 1f, edge);
                outPx[i] = new Color32((byte)(Mathf.Clamp01(c.r) * 255f), (byte)(Mathf.Clamp01(c.g) * 255f), (byte)(Mathf.Clamp01(c.b) * 255f), 255);
            }
        tex.SetPixels32(outPx);
        Debug.Log($"[MapPhoto] 그린 지도 — 나무 갓 {crowns.Count}개 · 사진에서 오린 집터 {patches.Count}곳");
    }

    private delegate void Shade(ref Color c, float d, Vector2 o);

    /// <summary>원 하나 — 안 화소마다 shade(색, 중심에서 거리 0~1, 중심에서 방향(반지름 단위)). 가장자리 1화소 부드럽게.</summary>
    private static void Disc(Color[] col, int w, int h, float ppm, Vector2 c, float r, Shade shade)
    {
        float hx = c.x * ppm + w * 0.5f, hy = c.y * ppm + h * 0.5f, rp = r * ppm;
        int x0 = Mathf.Max(0, Mathf.FloorToInt(hx - rp - 1)), x1 = Mathf.Min(w - 1, Mathf.CeilToInt(hx + rp + 1));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(hy - rp - 1)), y1 = Mathf.Min(h - 1, Mathf.CeilToInt(hy + rp + 1));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float ox = x + 0.5f - hx, oy = y + 0.5f - hy;
                float dist = Mathf.Sqrt(ox * ox + oy * oy);
                float a = Mathf.Clamp01(rp - dist + 0.5f);
                if (a <= 0f) continue;
                int i = y * w + x;
                Color before = col[i], s = before;
                shade(ref s, Mathf.Min(1f, dist / rp), new Vector2(ox, oy) / rp);
                col[i] = Color.Lerp(before, s, a);
            }
    }

    /// <summary>GLSL smoothstep — Mathf.SmoothStep 은 from ~ to 사이 값을 돌려주는 다른 함수라 쓰지 않는다.</summary>
    private static float Ss(float e0, float e1, float x) { float t = Mathf.Clamp01((x - e0) / (e1 - e0)); return t * t * (3f - 2f * t); }

    private static float[] Fill(int n, float v) { var a = new float[n]; for (int i = 0; i < n; i++) a[i] = v; return a; }

    private static Color Hex(int rgb) => new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
}
