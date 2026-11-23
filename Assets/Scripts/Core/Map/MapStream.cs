using UnityEngine;

/// <summary>
/// 【굽이치는 냇물】 (결정 2-159 · 2026-11-23 사용자 「강 줄기도 꼭 직선일 필요가 없잖아」)
/// 물 덩어리(MapBlock.Water)는 네모뿐이라 냇물이 자로 그은 띠가 됐다. 냇물은 가운데 선(점 몇 개 → Catmull-Rom 으로 매끈하게)과
/// 점마다의 반폭으로 둔다. 걸음은 막지 않는다(물 덩어리와 같다) — 바닥 · 꾸밈 · 지도만 이 모양을 따른다.
/// 물까지의 거리는 ChapterMap.WaterDistance 하나로 모두 읽는다.
/// </summary>
public sealed class MapStream
{
    /// <summary>매끈하게 한 가운데 선 (월드 x · z).</summary>
    public readonly Vector2[] Line;
    /// <summary>Line 점마다의 반폭 (m).</summary>
    public readonly float[] HalfWidth;
    /// <summary>물이 닿는 네모 (반폭 포함).</summary>
    public readonly Rect Bounds;

    /// <param name="keys">가운데 선을 잡는 점 (차례대로)</param>
    /// <param name="halfWidths">점마다의 반폭 — keys 와 같은 수</param>
    /// <param name="subdiv">점 사이를 몇 토막으로 매끈하게 할까</param>
    public MapStream(Vector2[] keys, float[] halfWidths, int subdiv = 8)
    {
        int n = keys.Length;
        var line = new System.Collections.Generic.List<Vector2>();
        var hw = new System.Collections.Generic.List<float>();
        for (int i = 0; i < n - 1; i++)
        {
            Vector2 p0 = keys[Mathf.Max(0, i - 1)], p1 = keys[i], p2 = keys[i + 1], p3 = keys[Mathf.Min(n - 1, i + 2)];
            for (int s = 0; s < subdiv; s++)
            {
                float t = s / (float)subdiv;
                line.Add(CatmullRom(p0, p1, p2, p3, t));
                hw.Add(Mathf.Lerp(halfWidths[i], halfWidths[i + 1], t * t * (3f - 2f * t)));
            }
        }
        line.Add(keys[n - 1]);
        hw.Add(halfWidths[n - 1]);
        Line = line.ToArray();
        HalfWidth = hw.ToArray();

        float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
        for (int i = 0; i < Line.Length; i++)
        {
            x0 = Mathf.Min(x0, Line[i].x - HalfWidth[i]); x1 = Mathf.Max(x1, Line[i].x + HalfWidth[i]);
            z0 = Mathf.Min(z0, Line[i].y - HalfWidth[i]); z1 = Mathf.Max(z1, Line[i].y + HalfWidth[i]);
        }
        Bounds = Rect.MinMaxRect(x0, z0, x1, z1);
    }

    /// <summary>
    /// 물가까지의 부호 거리 — 물 안이면 음수. 물 네모에서 Far 넘게 떨어진 점은 정확히 재지 않고 네모까지의 거리를 돌려준다(빠르게 · 늘 Far 이상).
    /// </summary>
    public float SignedDistance(Vector2 p)
    {
        const float Far = 12f;
        float bx = Mathf.Max(0f, Mathf.Max(Bounds.xMin - p.x, p.x - Bounds.xMax));
        float bz = Mathf.Max(0f, Mathf.Max(Bounds.yMin - p.y, p.y - Bounds.yMax));
        if (bx > Far || bz > Far)
            return Mathf.Sqrt(bx * bx + bz * bz);

        float best = float.MaxValue;
        for (int i = 1; i < Line.Length; i++)
        {
            Vector2 a = Line[i - 1], ab = Line[i] - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            float d = Vector2.Distance(p, a + ab * t) - Mathf.Lerp(HalfWidth[i - 1], HalfWidth[i], t);
            if (d < best) best = d;
        }
        return best;
    }

    /// <summary>가운데 선 위 z 자리의 x (선이 z 를 따라 한 번만 지나는 냇물용 — 찾지 못하면 NaN).</summary>
    public float CenterXAt(float z)
    {
        for (int i = 1; i < Line.Length; i++)
        {
            Vector2 a = Line[i - 1], b = Line[i];
            if ((z - a.y) * (z - b.y) <= 0f && Mathf.Abs(b.y - a.y) > 1e-6f)
                return Mathf.Lerp(a.x, b.x, (z - a.y) / (b.y - a.y));
        }
        return float.NaN;
    }

    private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }
}
