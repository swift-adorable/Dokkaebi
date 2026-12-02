using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 【구역의 걷는 땅 넓이】 (결정 2-163) — 적 · 바깥 상자 수를 구역 네모 넓이가 아니라 걸어서 닿는 땅 넓이로 잰다.
/// 섬 모양 맵(0장 남해도판)은 구역 네모 안에 바다 · 어둠 · 해안 숲이 많아 네모 넓이로 세면 수가 상한에 묶여 듬성해진다.
///
///   · 1m 칸 · 몸 반지름 0.5m — 막힌 덩어리(MapBlock.Solid)를 칸에 찍고, 구역 땅(ZoneAt == 그 구역) 안에서만
///     그 구역의 자리(출발 · 길목 · 조각 …)들에서 4방향으로 번진다. 닿은 칸 중 물(못 · 냇물)은 넓이에서 뺀다(지나갈 수는 있다).
///   · 자리가 하나도 없는 구역은 막히지 않은 구역 땅을 다 센다.
///   · 맵(ChapterMap)과 구역마다 한 번 재고 기억한다 — 판을 열 때 적 · 상자가 같은 값을 읽는다. 0-1(약 300 × 400m 네모)에 수십 ms.
/// </summary>
public static class ZoneWalkArea
{
    public const float Cell = 1f;
    public const float Body = 0.5f;

    private static readonly Dictionary<ChapterMap, Dictionary<string, float>> cache = new();

    /// <summary>그 구역의 걸어서 닿는 땅 넓이(㎡). 기억해 둔 값이 있으면 그것.</summary>
    public static float Of(ChapterMap map, string zoneId)
    {
        if (map == null || zoneId == null)
            return 0f;

        if (!cache.TryGetValue(map, out Dictionary<string, float> zones))
            cache[map] = zones = new Dictionary<string, float>();

        if (!zones.TryGetValue(zoneId, out float area))
            zones[zoneId] = area = Compute(map, zoneId);

        return area;
    }

    public static void ClearCache() => cache.Clear();

    /// <summary>기억하지 않고 잰다.</summary>
    public static float Compute(ChapterMap map, string zoneId)
    {
        ZoneArea? zone = map?.AreaOf(zoneId);
        if (!zone.HasValue)
            return 0f;

        // 구역 네모 ∩ 맵 바닥
        Rect b = zone.Value.Bounds;
        float xMin = Mathf.Max(b.xMin, -map.HalfSize.x), xMax = Mathf.Min(b.xMax, map.HalfSize.x);
        float zMin = Mathf.Max(b.yMin, -map.HalfSize.y), zMax = Mathf.Min(b.yMax, map.HalfSize.y);
        if (xMax <= xMin || zMax <= zMin)
            return 0f;

        int nx = Mathf.CeilToInt((xMax - xMin) / Cell), nz = Mathf.CeilToInt((zMax - zMin) / Cell);
        var free = new bool[nx * nz];    // 구역 땅 · 바닥 안 · 막히지 않음
        var wet = new bool[nx * nz];

        for (int z = 0; z < nz; z++)
        for (int x = 0; x < nx; x++)
        {
            var p = new Vector3(xMin + (x + 0.5f) * Cell, 0f, zMin + (z + 0.5f) * Cell);
            free[z * nx + x] = map.InBounds(p, Body) && map.ZoneAt(p) == zoneId;
        }

        // 덩어리를 칸에 찍는다 — 덩어리마다 덮는 칸만 본다(칸마다 덩어리를 다 훑지 않는다).
        foreach (MapBlock blk in map.Blocks)
        {
            bool solid = blk.Solid, water = blk.Kind == MapBlockKind.Water;
            if (!solid && !water)
                continue;

            float r = solid ? Body : 0f;
            Stamp(blk.Center.x - blk.Size.x * 0.5f - r, blk.Center.x + blk.Size.x * 0.5f + r,
                  blk.Center.y - blk.Size.z * 0.5f - r, blk.Center.y + blk.Size.z * 0.5f + r,
                  xMin, zMin, nx, nz, solid ? free : wet, !solid);
        }

        // 굽이치는 냇물 — 토막마다 그 둘레 칸만 거리를 잰다 (칸마다 냇물 전체를 훑으면 0-1 에 수백 ms).
        foreach (MapStream s in map.Streams)
            for (int k = 1; k < s.Line.Length; k++)
            {
                Vector2 a = s.Line[k - 1], ab = s.Line[k] - a;
                float h0 = s.HalfWidth[k - 1], h1 = s.HalfWidth[k], hm = Mathf.Max(h0, h1);
                int x0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, a.x + ab.x) - hm - xMin) / Cell));
                int x1 = Mathf.Min(nx - 1, Mathf.FloorToInt((Mathf.Max(a.x, a.x + ab.x) + hm - xMin) / Cell));
                int z0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, a.y + ab.y) - hm - zMin) / Cell));
                int z1 = Mathf.Min(nz - 1, Mathf.FloorToInt((Mathf.Max(a.y, a.y + ab.y) + hm - zMin) / Cell));
                float len2 = Mathf.Max(1e-6f, ab.sqrMagnitude);
                for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    int i = z * nx + x;
                    if (wet[i])
                        continue;
                    var p = new Vector2(xMin + (x + 0.5f) * Cell, zMin + (z + 0.5f) * Cell);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                    if (Vector2.Distance(p, a + ab * t) <= Mathf.Lerp(h0, h1, t))
                        wet[i] = true;
                }
            }

        // 그 구역의 자리들에서 번진다.
        var seen = new bool[nx * nz];
        var queue = new Queue<int>();
        foreach (MapAnchor a in map.Anchors)
        {
            if (a.ZoneId != zoneId)
                continue;
            int cx = Mathf.FloorToInt((a.Position.x - xMin) / Cell), cz = Mathf.FloorToInt((a.Position.z - zMin) / Cell);
            for (int dz = -1; dz <= 1; dz++)       // 자리가 덩어리 가장자리에 걸쳐 있어도 둘레 칸에서 시작
            for (int dx = -1; dx <= 1; dx++)
            {
                int x = cx + dx, z = cz + dz;
                if (x < 0 || z < 0 || x >= nx || z >= nz)
                    continue;
                int i = z * nx + x;
                if (free[i] && !seen[i])
                {
                    seen[i] = true;
                    queue.Enqueue(i);
                }
            }
        }

        if (queue.Count == 0)   // 자리가 없다 — 막히지 않은 구역 땅을 다 센다
            for (int i = 0; i < free.Length; i++)
                seen[i] = free[i];

        while (queue.Count > 0)
        {
            int i = queue.Dequeue();
            int x = i % nx, z = i / nx;
            Visit(x + 1, z); Visit(x - 1, z); Visit(x, z + 1); Visit(x, z - 1);
        }

        int count = 0;
        for (int i = 0; i < seen.Length; i++)
            if (seen[i] && !wet[i])
                count++;

        return count * Cell * Cell;

        void Visit(int x, int z)
        {
            if (x < 0 || z < 0 || x >= nx || z >= nz)
                return;
            int i = z * nx + x;
            if (!free[i] || seen[i])
                return;
            seen[i] = true;
            queue.Enqueue(i);
        }
    }

    /// <summary>네모(월드)에 가운데가 든 칸을 value로 찍는다.</summary>
    private static void Stamp(float x0w, float x1w, float z0w, float z1w, float xMin, float zMin, int nx, int nz, bool[] grid, bool value)
    {
        // 칸 가운데 (x + 0.5)·Cell + xMin 이 [x0w, x1w] 안인 x
        int x0 = Mathf.Max(0, Mathf.CeilToInt((x0w - xMin) / Cell - 0.5f)), x1 = Mathf.Min(nx - 1, Mathf.FloorToInt((x1w - xMin) / Cell - 0.5f));
        int z0 = Mathf.Max(0, Mathf.CeilToInt((z0w - zMin) / Cell - 0.5f)), z1 = Mathf.Min(nz - 1, Mathf.FloorToInt((z1w - zMin) / Cell - 0.5f));
        for (int z = z0; z <= z1; z++)
        for (int x = x0; x <= x1; x++)
            grid[z * nx + x] = value;
    }
}
