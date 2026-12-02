using UnityEngine;

/// <summary>
/// 【물가 걸음】 (결정 2-179 · 2026-11-30 사용자 「기본적으로 물가는 못가게 하고, 다리 혹은 부두 같은 곳은 올라갈 수 있게」)
///   · 물 = 물 네모(못 · 저수지) · 굽이치는 냇물 · 해안선(섬 테) 밖 바다 — 걸어 들어가지 못한다(2-149 「무릎 냇물」을 접는다)
///   · 건너는 곳 = 길이 물을 지나는 자리(맵 굽기가 거기에 다리 · 징검돌을 놓는다, MapRender3D.Bridges) · 나루 잔교 판(PixelDress.Chapter0Docks, 길이 9m · 폭 2.2m)
///   · 플레이어 걸음 · 대시가 다음 걸음 자리를 물어본다(PlayerMovement.LandStep). 적은 길찾기(NavMesh)를 굽을 때 물을 뺀다(ZoneMapBaker).
/// </summary>
public static class WaterWalk
{
    /// <summary>앞을 내다보는 거리(m) — 몸 반지름쯤. 물가에서 이만큼 떨어져 선다.</summary>
    public const float Look = 0.45f;

    /// <summary>잔교 — 물가 쪽 1.5m 뒤에서 물 쪽으로 이 길이 · 반폭.</summary>
    public const float DockLength = 10.5f, DockHalfWidth = 1.0f;

    /// <summary>물 칸 지도 한 칸(m) — 맵 굽기(MapRender3D.WriteWaterMask)와 같다.</summary>
    public const float MaskCell = 0.5f;

    /// <summary>구운 물 칸 지도 (결정 2-180) — 게임 화면의 물 낯을 깐 자리 그대로. 없으면 null(맵 표로 계산).</summary>
    private sealed class Mask { public int W, H; public float X0, Z0, Cell; public byte[] Bits; }
    private static readonly System.Collections.Generic.Dictionary<int, Mask> masks = new();

    public static void ClearCache() => masks.Clear();

    private static Mask MaskOf(int chapter)
    {
        if (masks.TryGetValue(chapter, out Mask m)) return m;
        m = null;
        var ta = Resources.Load<TextAsset>($"MapPhotos/Chapter{chapter}_Water");
        if (ta != null && ta.bytes.Length > 20)
        {
            using var br = new System.IO.BinaryReader(new System.IO.MemoryStream(ta.bytes));
            m = new Mask { W = br.ReadInt32(), H = br.ReadInt32(), X0 = br.ReadSingle(), Z0 = br.ReadSingle(), Cell = br.ReadSingle() };
            m.Bits = br.ReadBytes((m.W * m.H + 7) / 8);
            Resources.UnloadAsset(ta);
        }
        masks[chapter] = m;
        return m;
    }

    /// <summary>물 안인가 (못 · 냇물 · 바다) — 구운 물 칸 지도가 있으면 그것(화면의 물과 같다), 없으면 맵 표로.</summary>
    public static bool IsWet(ChapterMap map, Vector2 p)
    {
        if (map == null) return false;
        Mask m = MaskOf(map.Chapter);
        if (m != null)
        {
            int x = Mathf.FloorToInt((p.x - m.X0) / m.Cell), y = Mathf.FloorToInt((p.y - m.Z0) / m.Cell);
            if (x < 0 || y < 0 || x >= m.W || y >= m.H) return true;   // 판 밖은 바다
            int i = y * m.W + x;
            return (m.Bits[i >> 3] & (1 << (i & 7))) != 0;
        }
        return IsWetByTable(map, p);
    }

    /// <summary>맵 표로 계산한 물 (물 네모 · 냇물 선 · 해안선) — 물 칸 지도를 굽기 전 · 지도가 없는 장.</summary>
    public static bool IsWetByTable(ChapterMap map, Vector2 p)
    {
        if (map == null) return false;
        map.WaterDistance(p, out bool inside);
        if (inside) return true;
        Vector2[] coast = ZoneMapTable.CoastOf(map.Chapter);
        return coast != null && coast.Length >= 3 && !InPolygon(coast, p);
    }

    /// <summary>건너는 곳(다리 · 징검돌이 놓인 길 · 잔교 판) 위인가.</summary>
    public static bool OnCrossing(ChapterMap map, Vector2 p)
    {
        if (map == null) return false;
        if (map.Chapter == 0)
            foreach (Vector4 d in PixelDress.Chapter0Docks)
            {
                var dir = new Vector2(d.z, d.w);
                Vector2 q = p - (new Vector2(d.x, d.y) - dir * 1.5f);
                float along = Vector2.Dot(q, dir), side = Mathf.Abs(dir.x * q.y - dir.y * q.x);
                if (along >= 0f && along <= DockLength && side <= DockHalfWidth) return true;
            }
        Vector2[][] roads = PixelDress.Paths(map.Chapter);
        for (int k = 0; k < roads.Length; k++)
        {
            float hw = map.Chapter == 0 && k < PixelDress.Chapter0PathHalfWidths.Length ? PixelDress.Chapter0PathHalfWidths[k] : DressPlan.PathHalfWidth;
            if (NearLine(roads[k], p, hw)) return true;
        }
        return false;
    }

    /// <summary>이 자리에 발을 디딜 수 없는가 — 물 안이고 건너는 곳도 아니다.</summary>
    public static bool Blocks(ChapterMap map, Vector3 p)
    {
        var q = new Vector2(p.x, p.z);
        return IsWet(map, q) && !OnCrossing(map, q);
    }

    /// <summary>
    /// 이번 걸음 속도를 물가에서 거른다 — 지금 자리가 이미 물이면(밀려 들어갔으면) 가장 가까운 뭍 쪽 몫만 남겨 빠져나오게 하고,
    /// 앞이 물이면 축마다 따로 보아 물가를 따라 미끄러지게, 둘 다 막히면 멈춘다.
    /// </summary>
    public static Vector3 Filter(ChapterMap map, Vector3 pos, Vector3 velocity)
    {
        if (map == null || velocity.sqrMagnitude < 1e-6f) return velocity;
        if (Blocks(map, pos))
        {
            // 이미 물 안(밀려 들어감 · 넉백) — 가장 가까운 뭍 쪽으로만 걷는다. 예전엔 그대로 둬서 물 위를 어디로든 걸어 다녔다 (결정 2-180)
            Vector3 shore = ShoreDirection(map, pos);
            if (shore == Vector3.zero) return velocity;
            float toward = Vector3.Dot(velocity, shore);
            return toward > 0f ? shore * toward : Vector3.zero;
        }
        if (!Blocks(map, pos + velocity.normalized * Look)) return velocity;
        var vx = new Vector3(velocity.x, 0f, 0f);
        var vz = new Vector3(0f, 0f, velocity.z);
        bool okX = vx.sqrMagnitude > 1e-6f && !Blocks(map, pos + vx.normalized * Look);
        bool okZ = vz.sqrMagnitude > 1e-6f && !Blocks(map, pos + vz.normalized * Look);
        if (okX && okZ) return vx.sqrMagnitude >= vz.sqrMagnitude ? vx : vz;
        if (okX) return vx;
        if (okZ) return vz;
        return Vector3.zero;
    }

    /// <summary>물 안에서 가장 가까운 뭍으로 가는 방향(단위) — 16방향 · 0.5m 씩 12m 까지. 못 찾으면 0.</summary>
    public static Vector3 ShoreDirection(ChapterMap map, Vector3 pos)
    {
        for (float r = 0.5f; r <= 12f; r += 0.5f)
            for (int a = 0; a < 16; a++)
            {
                float t = a * Mathf.PI / 8f;
                var d = new Vector3(Mathf.Cos(t), 0f, Mathf.Sin(t));
                if (!Blocks(map, pos + d * r)) return d;
            }
        return Vector3.zero;
    }

    private static bool NearLine(Vector2[] line, Vector2 p, float r)
    {
        float r2 = r * r;
        for (int i = 1; i < line.Length; i++)
        {
            Vector2 a = line[i - 1], ab = line[i] - a;
            // 빠른 거르기 — 토막 둘레 네모 밖이면 건너뛴다
            if (p.x < Mathf.Min(a.x, a.x + ab.x) - r || p.x > Mathf.Max(a.x, a.x + ab.x) + r ||
                p.y < Mathf.Min(a.y, a.y + ab.y) - r || p.y > Mathf.Max(a.y, a.y + ab.y) + r) continue;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            if ((a + ab * t - p).sqrMagnitude <= r2) return true;
        }
        return false;
    }

    public static bool InPolygon(Vector2[] poly, Vector2 p)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            Vector2 a = poly[i], b = poly[j];
            if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                inside = !inside;
        }
        return inside;
    }
}
