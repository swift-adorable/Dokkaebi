using System.Collections.Generic;
using UnityEngine;
using static PropKit;

/// <summary>
/// 【0장 소품 모양】 (결정 2-168 · 2026-11-25 사용자 「개 대충 그려놨네 · 좀 한번 할 때 잘하자」 — 기준은 게임 속 한옥)
/// 소품 하나하나를 실제 짜임대로 짓는다 (자리 · 방향은 MapRender3D.Details 가 정한 그대로 받는다):
///   다리(널 · 들보 · 말뚝 · 난간) · 징검돌 · 수문 · 둑 · 논(둥근 논두렁 · 물 낯 · 모 포기) · 밭(이랑 · 작물 · 싸리 울)
///   나루(잔교 · 계류 말뚝 · 줄) · 나룻배 · 소달구지 · 손수레 · 장승 · 볏가리 · 장독대 · 우물 · 헛간 · 뒷간 · 돌담
///   바닷가 덤불 · 바위 · 풀 · 갈대 · 고추 시렁 · 장작 · 바구니 · 독 · 야영(불 자리 · 통나무 걸상 · 거적 움막) · 감나무 · 궤짝 · 그물 시렁
/// 모양 난수는 k.Seed(자리) 로 — 맵 배치 난수와 따로다.
/// </summary>
public static class PropCraft
{
    private static Vector3 V(Vector2 p, float y = 0f) => new(p.x, y, p.y);

    /// <summary>자기 좌표 (x = 오른쪽 · y = 위 · z = 앞).</summary>
    private readonly struct Frame
    {
        public readonly Vector3 O; public readonly Quaternion Q;
        public Frame(Vector3 o, float yaw, float pitch = 0f, float roll = 0f) { O = o; Q = Quaternion.Euler(pitch, yaw, roll); }
        public Vector3 P(float x, float y, float z) => O + Q * new Vector3(x, y, z);
        public Vector3 D(Vector3 v) => Q * v;
        public Vector3 R => Q * Vector3.right;
        public Vector3 U => Q * Vector3.up;
        public Vector3 Fw => Q * Vector3.forward;
    }

    /// <summary>한 장 카드를 게임 카메라(남서에서 북동을 봄) 쪽으로 — 판이 옆으로 서서 사라지지 않게 ±25° 흔든다.</summary>
    private static float CamYaw(PropKit k) => -35f + k.F(-25f, 25f);

    private static M Wood(PropKit k, float wet = 0f) => k.Chance(wet) ? M.PlankWet : (k.Chance(0.3f) ? M.PlankWarm : M.Plank);

    private static Vector3[] Circle(Vector3 c, float r, int n)
    {
        var p = new Vector3[n];
        for (int i = 0; i < n; i++) { float a = i / (float)n * Mathf.PI * 2f; p[i] = c + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r); }
        return p;
    }

    private static Vector3[] Circle3(Vector3 c, Vector3 axis, float r, int n)
    {
        Vector3 u = Vector3.Cross(axis, Mathf.Abs(axis.normalized.y) < 0.95f ? Vector3.up : Vector3.right).normalized, v = Vector3.Cross(axis.normalized, u);
        var p = new Vector3[n];
        for (int i = 0; i < n; i++) { float a = i / (float)n * Mathf.PI * 2f; p[i] = c + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * r; }
        return p;
    }

    // ══ 다리 · 징검돌 · 수문 · 둑 ═══════════════════════════════════

    /// <summary>큰길 나무다리 (참고 물_나무다리 — 한국민속촌 나무다리 · 해외 12장) — 거의 평평한 널 바닥(틈 · 끝 들쭉날쭉) · 들보 셋 · 말뚝 줄과 멍에 · 허리 높이(0.9m) 기둥 난간에 둥근 통나무 난간대 · 양 끝 돌.</summary>
    public static void Bridge(PropKit k, Vector2 mid, Vector2 dir, float len, float width)
    {
        k.Seed(mid, 11);
        float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
        var f = new Frame(V(mid), yaw);
        float H(float t) => 0.16f + 0.06f * (1f - Mathf.Pow(Mathf.Clamp(2f * t / len, -1f, 1f), 2f));   // 널 윗면 높이
        float Slope(float t) => Mathf.Atan(-0.06f * 8f * t / (len * len)) * Mathf.Rad2Deg;
        float hw = width * 0.5f;
        int count = Mathf.Max(4, Mathf.RoundToInt(len / 0.3f));
        float pitch = len / count;
        for (int i = 0; i < count; i++)
        {
            float t = -len * 0.5f + (i + 0.5f) * pitch;
            float w = width + k.F(-0.12f, 0.12f), off = k.F(-0.06f, 0.06f);
            float endWet = Mathf.Abs(t) > len * 0.38f ? 0.35f : 0.12f;
            var rot = Quaternion.Euler(0f, yaw + k.F(-1.5f, 1.5f), 0f) * Quaternion.Euler(Slope(t), 0f, k.F(-0.8f, 0.8f));
            k.Box(G.Solid, Wood(k, endWet), f.P(off, H(t) - 0.035f + k.F(-0.008f, 0.008f), t), new Vector3(w, 0.07f, pitch - 0.035f - k.F(0f, 0.02f)), rot, 0.012f, Vector3.right);
        }
        foreach (float x in new[] { -hw * 0.72f, 0f, hw * 0.72f })
        {
            int segs = Mathf.Max(2, Mathf.CeilToInt(len / 1.8f));
            for (int s = 0; s < segs; s++)
            {
                float t0 = -len * 0.5f + s * len / segs, t1 = t0 + len / segs;
                k.Beam(G.Solid, M.WoodDark, f.P(x, H(t0) - 0.16f, t0 - 0.02f), f.P(x, H(t1) - 0.16f, t1 + 0.02f), 0.15f, 0.17f, Vector3.up, 0.02f);
            }
        }
        var bents = new List<float> { -len * 0.5f + 0.5f, len * 0.5f - 0.5f };
        int inner = Mathf.FloorToInt((len - 1f) / 3.2f);
        for (int i = 1; i <= inner; i++) bents.Add(-len * 0.5f + 0.5f + i * (len - 1f) / (inner + 1));
        foreach (float t in bents)
        {
            float top = H(t) - 0.25f - 0.08f;
            foreach (float x in new[] { -hw * 0.82f, hw * 0.82f })
                k.Prism(G.Solid, M.WoodDark, f.P(x + k.F(-0.03f, 0.03f), -0.35f, t), f.P(x, top, t), 7, 0.12f, 0.105f, M.LogEnd, 0f, k.F(0f, 1f), 0.06f);
            k.Beam(G.Solid, M.WoodDark, f.P(-hw - 0.12f, top + 0.08f, t), f.P(hw + 0.12f, top + 0.08f, t), 0.17f, 0.15f, Vector3.up, 0.02f);
            if (Mathf.Abs(t) < len * 0.4f)
                k.Beam(G.Solid, M.WoodDark, f.P(-hw * 0.82f, 0.0f, t + 0.13f), f.P(hw * 0.82f, top - 0.05f, t + 0.13f), 0.07f, 0.05f, f.Fw, 0f);
        }
        int posts = Mathf.Max(2, Mathf.RoundToInt(len / 1.5f));
        foreach (float sx in new[] { -1f, 1f })
        {
            float x = sx * (hw - 0.05f);
            var tops = new List<Vector3>();
            for (int i = 0; i <= posts; i++)
            {
                float t = -len * 0.5f + 0.15f + i * (len - 0.3f) / posts;
                float y = H(t);
                float ph = 0.9f + k.F(-0.03f, 0.03f);   // 사진 난간은 허리 ~ 가슴 (0.9 ~ 1.1m)
                k.Box(G.Solid, M.WoodDark, f.P(x, y - 0.25f + (ph + 0.25f) * 0.5f, t), new Vector3(0.12f, ph + 0.25f, 0.12f), Quaternion.Euler(0f, yaw + k.F(-2f, 2f), k.F(-1.5f, 1.5f)), 0f, Vector3.up, 0f, true);
                tops.Add(f.P(x, y + ph, t));
            }
            for (int i = 0; i < tops.Count - 1; i++)
            {
                Vector3 a = tops[i], b = tops[i + 1], d = (b - a).normalized;
                k.Prism(G.Solid, i % 2 == 0 ? M.PlankWarm : M.Plank, a - d * 0.06f + Vector3.up * 0.04f, b + d * 0.06f + Vector3.up * 0.04f, 6, 0.06f, 0.055f, M.LogEnd);   // 껍질 벗긴 둥근 통나무 난간대
                k.Beam(G.Solid, M.WoodDark, a + Vector3.down * 0.45f + d * 0.06f, b + Vector3.down * 0.45f - d * 0.06f, 0.06f, 0.06f, Vector3.up, 0.01f);
            }
        }
        // 다리 머리 양쪽 물가에 막돌 석축 (한국민속촌 나무다리 — 기슭을 큰 막돌로 쌓아 받침)
        foreach (float st in new[] { -1f, 1f })
            for (float x = -hw - 1.6f; x <= hw + 1.6f; x += k.F(0.45f, 0.6f))
            {
                float s = k.F(0.45f, 0.65f);
                k.Rock(G.Solid, k.Pick(M.Stone, M.StoneMoss, M.StoneWet), f.P(x, 0f, st * (len * 0.5f - 0.55f + k.F(-0.1f, 0.1f))), new Vector3(s, s * 0.7f, s * 0.8f), k.F(0f, 360f), 0, 0.18f, 0.3f, 0.06f);
            }
    }

    /// <summary>
    /// 징검돌 한 개 (참고 물_징검돌 002 울산 태화강 · 006) — 넓적한 네모꼴 판돌(가로 0.9 ~ 1.15 · 세로 0.4 ~ 0.52 · 두께 0.3), 윗면 평평 · 모서리만 깎였다.
    /// 긴 변이 건너는 방향(dir)과 직각. 물에 닿는 아래는 젖어 어둡다 · 가끔 둥근 자연석.
    /// </summary>
    public static void SteppingStone(PropKit k, Vector2 p, int idx, Vector2 dir)
    {
        k.Seed(p, 12 + idx);
        float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg + k.F(-6f, 6f);
        if (k.Chance(0.0f))
        {
            float s = k.F(0.6f, 0.75f);
            k.Rock(G.Solid, M.Stone, V(p), new Vector3(s, 0.4f, s * 0.85f), k.F(0f, 360f), 1, 0.12f, 0.42f, 0.1f);
            return;
        }
        float w = k.F(0.9f, 1.15f), d = k.F(0.4f, 0.52f), h = k.F(0.42f, 0.5f);
        // 물 아래로 0.2m 잠긴다 — 윗면은 물 위 0.2 ~ 0.3m
        k.Box(G.Solid, k.Chance(0.25f) ? M.StoneMoss : M.Stone, V(p, h * 0.5f - 0.2f), new Vector3(w, h, d), Quaternion.Euler(k.F(-2f, 2f), yaw, k.F(-2f, 2f)), 0.05f, Vector3.right, 0.025f, true, null, k.F(0f, 99f));
        k.Box(G.Solid, M.StoneWet, V(p, -0.12f), new Vector3(w + 0.03f, 0.16f, d + 0.03f), Quaternion.Euler(0f, yaw, 0f), 0.03f, Vector3.right, 0.02f, true, null, k.F(0f, 99f));
    }

    /// <summary>저수지 수문 — 홈 파인 돌 기둥 둘(다듬은 돌 세 켜 · 덮개돌) · 홈에 끼운 나무 수문(틀 · 세로 널 · 띠) · 위 가름대 · 들어 올리는 막대와 줄.</summary>
    public static void Sluice(PropKit k, Vector2 at, Vector2 dir, float hw)
    {
        k.Seed(at, 13);
        float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
        var f = new Frame(V(at), yaw);   // z = 물 흐름 · x = 가로
        foreach (float sx in new[] { -1f, 1f })
        {
            for (int c = 0; c < 3; c++)
            {
                float y0 = c * 0.46f, hgt = 0.44f;
                float jx = k.F(-0.03f, 0.03f), jz = k.F(-0.03f, 0.03f);
                k.Box(G.Solid, c == 0 ? M.StoneMoss : M.Stone, f.P(sx * (hw + 0.48f) + jx, y0 + hgt * 0.5f, jz), new Vector3(0.62f, hgt, 0.86f), Quaternion.Euler(0f, yaw + k.F(-2f, 2f), 0f), 0.04f, Vector3.right, 0.02f, false, null, k.F(0f, 50f));
                foreach (float sz in new[] { -1f, 1f })
                    k.Box(G.Solid, M.Stone, f.P(sx * (hw + 0.09f), y0 + hgt * 0.5f, sz * 0.25f), new Vector3(0.2f, hgt, 0.32f), Quaternion.Euler(0f, yaw, 0f), 0.03f, Vector3.right, 0.012f, false, null, k.F(0f, 50f));
            }
            k.Box(G.Solid, M.Stone, f.P(sx * (hw + 0.4f), 1.45f, 0f), new Vector3(0.98f, 0.14f, 1.0f), Quaternion.Euler(0f, yaw + k.F(-3f, 3f), 0f), 0.04f, Vector3.right);
            for (int i = 0; i < 3; i++)
            {
                float s = k.F(0.25f, 0.4f);
                k.Rock(G.Solid, M.Stone, f.P(sx * (hw + k.F(0.2f, 0.9f)), 0f, k.F(-0.9f, 0.9f) + (i == 0 ? 0.7f : 0f)), new Vector3(s, s * 0.6f, s), k.F(0f, 360f), 0, 0.2f, 0.5f, 0.12f);
            }
        }
        float gy0 = 0.18f, gy1 = 1.05f;
        foreach (float sx in new[] { -1f, 1f })
            k.Beam(G.Solid, M.WoodDark, f.P(sx * (hw + 0.05f), -0.1f, 0f), f.P(sx * (hw + 0.05f), 1.42f, 0f), 0.09f, 0.08f, f.Fw, 0.01f);
        int boards = Mathf.Max(3, Mathf.RoundToInt(hw * 2f / 0.22f));
        float bw = hw * 2f / boards;
        for (int i = 0; i < boards; i++)
        {
            float x = -hw + (i + 0.5f) * bw;
            k.Beam(G.Solid, Wood(k, 0.4f), f.P(x, gy0 + k.F(-0.02f, 0.02f), 0f), f.P(x, gy1 + k.F(-0.02f, 0.02f), 0f), bw - 0.018f, 0.05f, f.Fw, 0.008f);
        }
        foreach (float y in new[] { gy0 + 0.12f, gy1 - 0.1f })
            k.Beam(G.Solid, M.WoodDark, f.P(-hw, y, 0.05f), f.P(hw, y, 0.05f), 0.1f, 0.06f, Vector3.up, 0.01f);
        k.Beam(G.Solid, M.WoodDark, f.P(-hw - 0.75f, 1.6f, 0f), f.P(hw + 0.75f, 1.6f, 0f), 0.18f, 0.17f, Vector3.up, 0.025f);
        k.Prism(G.Solid, M.WoodDark, f.P(0f, gy1 - 0.1f, 0.02f), f.P(0f, 2.05f, 0.02f), 6, 0.04f, 0.035f, M.LogEnd);
        k.Beam(G.Solid, M.WoodDark, f.P(-0.32f, 1.98f, 0.02f), f.P(0.32f, 1.98f, 0.02f), 0.05f, 0.05f, Vector3.up, 0f);
        k.Tube(G.Solid, M.Rope, Sag(f.P(-hw * 0.6f, gy1 - 0.08f, 0.08f), f.P(-0.3f, 1.69f, 0.1f), 0.02f, 3), 0.02f);
        k.Tube(G.Solid, M.Rope, Sag(f.P(hw * 0.6f, gy1 - 0.08f, 0.08f), f.P(0.3f, 1.69f, 0.1f), 0.02f, 3), 0.02f);
    }

    /// <summary>
    /// 저수지 둑 한 줄 — a → b 는 물가 돌 줄, nrm 은 물에서 바깥(길 쪽). 물가부터: 쌓은 막돌 세 켜(맨 아래는 젖은 빛) →
    /// 낮은 흙둑(물 쪽 비탈 · 밟혀 닳은 둑마루 · 뒤 비탈, 풀) — 걷는 땅보다 높이 솟지 않게 0.42m 까지만.
    /// </summary>
    public static void DamRun(PropKit k, Vector2 a, Vector2 b, Vector2 nrm)
    {
        k.Seed((a + b) * 0.5f, 14);
        Vector2 along = b - a;
        float len = along.magnitude;
        if (len < 0.5f) return;
        Vector2 t = along / len;
        float[] off = { -0.18f, 0.12f, 0.38f }, yc = { 0.04f, 0.16f, 0.28f }, hh = { 0.3f, 0.26f, 0.2f };
        for (int c = 0; c < 3; c++)
        {
            float s = k.F(0f, 0.3f);
            while (s < len)
            {
                float l = k.F(0.38f, 0.6f);
                if (s + l * 0.5f > len) break;
                Vector2 q = a + t * (s + l * 0.5f) + nrm * (off[c] + k.F(-0.04f, 0.04f));
                float yaw = Mathf.Atan2(t.x, t.y) * Mathf.Rad2Deg + 90f + k.F(-6f, 6f);
                M m = c == 0 ? M.StoneWet : (k.Chance(0.25f) ? M.StoneMoss : M.Stone);
                k.Box(G.Solid, m, V(q, yc[c]), new Vector3(l - 0.04f, hh[c], 0.36f), Quaternion.Euler(k.F(-4f, 4f), yaw, k.F(-5f, 5f)), 0.035f, Vector3.right, 0.035f, true, null, k.F(0f, 99f));
                s += l;
            }
        }
        // 결정 2-171 — 솟은 흙둑 판(둑마루 · 풀 · 끝 마구리)은 빼고 물가에 쌓은 막돌만 (판이 땅에서 떠 보였다 · 사용자 「어색한 구조물들 다시 리빌딩해」)
    }

    // ══ 논 · 밭 ═════════════════════════════════════════════════

    /// <summary>논 한 배미 — 둥근 단면 논두렁(모서리 둥글게 · 살짝 굽이) · 물 낯(하늘이 비치는 흙탕 물빛) · 줄 맞춘 모 포기 · 논두렁 풀.</summary>
    public static void Paddy(PropKit k, Vector2 c, Vector2 size)
    {
        k.Seed(c, 15);
        float hx = size.x * 0.5f, hz = size.y * 0.5f, inset = 0.4f, rr = 0.9f;
        var path = new List<Vector3>(); var side = new List<Vector3>(); var wm = new List<float>();
        void Add(Vector2 lp, Vector2 outward)
        {
            Vector2 w = c + lp;
            float wob = (Mathf.PerlinNoise(w.x * 0.35f + 4f, w.y * 0.35f) - 0.5f) * 0.18f;
            path.Add(V(w + outward * wob, (Mathf.PerlinNoise(w.x * 0.9f, w.y * 0.9f + 7f) - 0.5f) * 0.05f));
            side.Add(V(outward));
            wm.Add(1f + (Mathf.PerlinNoise(w.x * 0.5f + 20f, w.y * 0.5f) - 0.5f) * 0.25f);
        }
        float ax = hx - inset - rr, az = hz - inset - rr;
        var corners = new[] { new Vector2(ax, az), new Vector2(-ax, az), new Vector2(-ax, -az), new Vector2(ax, -az) };
        for (int q = 0; q < 4; q++)
        {
            Vector2 cc = corners[q], nx = corners[(q + 1) % 4];
            float a0 = q * 90f;
            for (int s = 0; s <= 4; s++)
            {
                float ang = (a0 + s * 22.5f) * Mathf.Deg2Rad;
                Vector2 o = new(Mathf.Cos(ang), Mathf.Sin(ang));
                Add(cc + o * rr, o);
            }
            Vector2 on = new(Mathf.Cos((a0 + 90f) * Mathf.Deg2Rad), Mathf.Sin((a0 + 90f) * Mathf.Deg2Rad));
            Vector2 from = cc + on * rr, to = nx + on * rr;
            int m = Mathf.Max(1, Mathf.RoundToInt((to - from).magnitude / 0.8f));
            for (int s = 1; s < m; s++) Add(Vector2.Lerp(from, to, s / (float)m), on);
        }
        Vector2[] prof = { new(-0.44f, 0.0f), new(-0.3f, 0.15f), new(-0.12f, 0.24f), new(0.12f, 0.24f), new(0.3f, 0.15f), new(0.44f, 0.0f) };
        k.Loft(G.Solid, path, side, prof, new[] { M.Mud, M.Bank, M.Turf, M.Bank, M.Bank }, true, wm);
        float wi = inset + 0.3f;
        k.FlatTiled(G.Fine, M.PaddyWater,   // 한옥과 같은 셰이더 — 밤 시야 어둠을 받는다 (물빛 비침은 재질 그림에)
             Rect.MinMaxRect(c.x - hx + wi, c.y - hz + wi, c.x + hx - wi, c.y + hz - wi), 0.075f);
        bool alongX = size.x >= size.y;
        float lenA = (alongX ? hx : hz) - inset - 0.55f, lenC = (alongX ? hz : hx) - inset - 0.5f;
        for (float cr = -lenC; cr <= lenC; cr += 0.42f)
            for (float al = -lenA; al <= lenA; al += 0.36f)
            {
                if (k.Chance(0.04f)) continue;
                float wv = (Mathf.PerlinNoise((cr + c.x) * 0.3f, c.y * 0.2f) - 0.5f) * 0.12f;
                Vector2 lp = alongX ? new Vector2(al + k.F(-0.03f, 0.03f), cr + wv + k.F(-0.025f, 0.025f)) : new Vector2(cr + wv + k.F(-0.025f, 0.025f), al + k.F(-0.03f, 0.03f));
                k.Card(G.Fine, M.CardSeedling, Cell(M.CardSeedling, k.I(0, 16)), V(c + lp, 0.04f), CamYaw(k), k.F(0.95f, 1.15f), 1);   // 게임 카메라 거리에서도 모 줄이 읽히게 — 판은 카메라 쪽으로 돌려 한 장 (11-26)
            }
        for (int i = 0; i < path.Count; i++)
            if (k.Chance(0.55f))
                k.Card(G.Fine, M.CardGrass, Cell(M.CardGrass, k.I(0, 16)), path[i] + side[i] * k.F(-0.25f, 0.3f) + Vector3.up * 0.14f, CamYaw(k), k.F(0.6f, 0.95f), 1);
    }

    /// <summary>밭 — 긴 변을 따라 둥근 이랑(0.9m 마다 · 끝은 둥글게 내려앉음) · 이랑 위 작물(kind 0 배추 · 1 마늘 · 2 막 갈아 싹만).</summary>
    public static void Field(PropKit k, Vector2 c, Vector2 size, bool alongX, int kind)
    {
        k.Seed(c, 16);
        float across = alongX ? size.y : size.x, along = alongX ? size.x : size.y;
        Vector3 ax = alongX ? Vector3.right : Vector3.forward, sx = alongX ? Vector3.forward : Vector3.right;
        // 결정 2-172 — 한국 고추밭(논밭_밭 016 · 017): 두둑은 좁고(0.45m) 고랑이 넓고 평평하다(0.55m)
        Vector2[] prof = { new(-0.25f, 0f), new(-0.17f, 0.15f), new(0f, 0.2f), new(0.17f, 0.15f), new(0.25f, 0f) };
        for (float o = -across * 0.5f + 0.5f; o < across * 0.5f - 0.3f; o += 1.0f)
        {
            var path = new List<Vector3>(); var side = new List<Vector3>(); var wm = new List<float>();
            float L = along * 0.5f - 0.45f;
            int n = Mathf.Max(2, Mathf.CeilToInt(L * 2f / 1.6f));
            float Wv(float s) => (Mathf.PerlinNoise(s * 0.25f + o, c.x * 0.1f) - 0.5f) * 0.12f;
            for (int i = 0; i <= n; i++)
            {
                float s = -L + 2f * L * i / n;
                Vector3 p = V(c) + ax * s + sx * (o + Wv(s));
                float endFall = Mathf.Clamp01((L - Mathf.Abs(s)) / 0.6f);
                p.y = -0.2f * (1f - Mathf.Sqrt(endFall)) + (Mathf.PerlinNoise(p.x * 0.8f, p.z * 0.8f) - 0.5f) * 0.03f;
                path.Add(p); side.Add(sx); wm.Add(0.9f + 0.1f * Mathf.Sqrt(endFall));
            }
            k.Loft(G.Solid, path, side, prof, new[] { M.Soil }, false, wm);
            float step = kind == 0 ? 0.6f : kind == 1 ? 0.42f : 0.7f;
            for (float s = -L + 0.35f; s < L - 0.3f; s += step)
            {
                if (kind == 2 && k.Chance(0.45f)) continue;
                Vector3 p = V(c) + ax * (s + k.F(-0.04f, 0.04f)) + sx * (o + k.F(-0.05f, 0.05f) + Wv(s)) + Vector3.up * 0.16f;
                M cm = kind == 0 ? M.CardCropLeafy : M.CardCropThin;
                k.Card(G.Fine, cm, Cell(cm, k.I(0, 16)), p, kind == 0 ? k.F(0f, 180f) : CamYaw(k), kind == 2 ? k.F(0.5f, 0.7f) : k.F(0.85f, 1.1f), kind == 0 ? 2 : 1);
            }
        }
    }

    /// <summary>싸리 울 — a → b 를 1.6 ~ 1.9m 마다 말뚝(뾰족 · 조금씩 기움), 사이에 엮은 싸리 판(틈 · 처짐) · 위 묶음 띠.</summary>
    public static void WattleFence(PropKit k, Vector2 a, Vector2 b)
    {
        k.Seed(a + b, 17);
        float len = Vector2.Distance(a, b);
        int n = Mathf.Max(1, Mathf.CeilToInt(len / 1.85f));
        Vector2 t = (b - a) / len;
        var foots = new Vector3[n + 1];
        for (int i = 0; i <= n; i++)
        {
            Vector2 q = a + t * (len * i / n) + new Vector2(-t.y, t.x) * k.F(-0.04f, 0.04f);
            float h = k.F(0.95f, 1.08f);
            Vector3 lean = new(k.F(-0.05f, 0.05f), 0f, k.F(-0.05f, 0.05f));
            foots[i] = V(q, -0.05f);
            k.Prism(G.Solid, k.Chance(0.5f) ? M.Bark : M.WoodDark, foots[i], V(q, h) + lean, 4, 0.06f, 0.05f, M.LogEnd, 0.07f, k.F(0f, 1f));
        }
        for (int i = 0; i < n; i++)
        {
            Vector3 p0 = foots[i] + Vector3.up * 0.08f, p1 = foots[i + 1] + Vector3.up * 0.08f;
            float seg = Vector3.Distance(p0, p1);
            float hgt = 0.86f, sag = k.F(0.0f, 0.05f);
            Vector3 mid = (p0 + p1) * 0.5f + Vector3.down * sag;
            float uMax = Mathf.Min(47f, seg * Ppm);
            float u0 = k.F(0f, Mathf.Max(0f, 47f - uMax));
            Vector3[] pts = { p0, mid, p1, p1 + Vector3.up * hgt, mid + Vector3.up * hgt, p0 + Vector3.up * hgt };
            Vector2[] uv = { new(u0 + 0.5f, 0.5f), new(u0 + uMax * 0.5f, 0.5f), new(u0 + uMax - 0.5f, 0.5f), new(u0 + uMax - 0.5f, 21.5f), new(u0 + uMax * 0.5f, 21.5f), new(u0 + 0.5f, 21.5f) };
            Vector3 nn = Vector3.Cross(p1 - p0, Vector3.up).normalized;
            Vector3 nl = (nn + Vector3.up * 0.4f).normalized;
            k.Raw(G.Solid, M.Wattle, pts, new[] { nl, nl, nl, nl, nl, nl }, uv, new[] { 0, 1, 4, 0, 4, 5, 1, 2, 3, 1, 3, 4 });
            k.Tube(G.Solid, M.Bark, Sag(p0 + Vector3.up * (hgt - 0.02f), p1 + Vector3.up * (hgt - 0.02f), sag, 2), 0.024f, 3);
        }
    }

    // ══ 나루 · 배 ════════════════════════════════════════════════

    /// <summary>
    /// 잔교 — 물가에서 dir 로 9m, 폭 2.2m. 가로 널(틈 · 끝 들쭉날쭉 · 물 쪽일수록 젖은 빛) · 들보 둘 · 2.2m 마다 둥근 말뚝(위로 조금 솟음)과 멍에 ·
    /// 몇 줄은 엇댄 버팀 · 끝 계류 말뚝(감은 줄) · 궤짝 · 독. bollardTop = 계류 말뚝 줄 매는 자리.
    /// </summary>
    public static void Dock(PropKit k, Vector2 shore, Vector2 dir, out Vector3 bollardTop)
    {
        k.Seed(shore, 18);
        const float Len = 9f, Wd = 2.2f, Deck = 0.48f;
        float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
        var f = new Frame(V(shore - dir * 0.5f), yaw);
        int count = Mathf.RoundToInt(Len / 0.26f);
        float pitch = Len / count;
        for (int i = 0; i < count; i++)
        {
            float z = (i + 0.5f) * pitch;
            float wet = 0.15f + 0.45f * z / Len;
            float w = Wd + k.F(-0.1f, 0.14f);
            k.Box(G.Solid, Wood(k, wet), f.P(k.F(-0.05f, 0.05f), Deck - 0.03f + k.F(-0.01f, 0.01f), z), new Vector3(w, 0.06f, pitch - 0.03f - k.F(0f, 0.02f)), Quaternion.Euler(0f, yaw + k.F(-1.5f, 1.5f), k.F(-1f, 1f)), 0.01f, Vector3.right);
        }
        foreach (float x in new[] { -0.75f, 0.75f })
            for (int s = 0; s < 3; s++)
                k.Beam(G.Solid, M.WoodDark, f.P(x, Deck - 0.14f, s * Len / 3f), f.P(x, Deck - 0.14f, (s + 1) * Len / 3f), 0.14f, 0.16f, Vector3.up, 0.02f);
        int bent = 0;
        for (float z = 0.3f; z <= Len; z += 2.2f, bent++)
        {
            foreach (float x in new[] { -Wd * 0.5f - 0.02f, Wd * 0.5f + 0.02f })
            {
                float top = Deck + (k.Chance(0.5f) ? k.F(0.05f, 0.35f) : -0.06f);
                k.Prism(G.Solid, M.WoodDark, f.P(x + k.F(-0.03f, 0.03f), -0.9f, z + k.F(-0.04f, 0.04f)), f.P(x, top, z), 7, 0.12f, 0.105f, M.LogEnd, 0f, k.F(0f, 1f), 0.05f);
            }
            k.Beam(G.Solid, M.WoodDark, f.P(-Wd * 0.5f - 0.15f, Deck - 0.3f, z), f.P(Wd * 0.5f + 0.15f, Deck - 0.3f, z), 0.15f, 0.14f, Vector3.up, 0.02f);
            if (bent % 2 == 1)
                k.Beam(G.Solid, M.WoodDark, f.P(-Wd * 0.5f, -0.2f, z + 0.1f), f.P(Wd * 0.5f, Deck - 0.38f, z + 0.1f), 0.07f, 0.05f, f.Fw, 0f);
        }
        Vector3 bb = f.P(Wd * 0.5f - 0.2f, -0.6f, Len - 0.45f);
        k.Prism(G.Solid, M.WoodDark, bb, bb + Vector3.up * (Deck + 1.2f), 8, 0.15f, 0.13f, M.LogEnd, 0f, 0f, 0.04f);
        for (int r = 0; r < 3; r++)
        {
            var ring = new List<Vector3>();
            float y = Deck + 0.3f + r * 0.06f;
            for (int i = 0; i <= 8; i++) { float a = i / 8f * Mathf.PI * 2f; ring.Add(new Vector3(bb.x + Mathf.Cos(a) * 0.16f, y + i * 0.006f, bb.z + Mathf.Sin(a) * 0.16f)); }
            k.Tube(G.Solid, M.Rope, ring, 0.025f, 4);
        }
        bollardTop = new Vector3(bb.x, Deck + 0.42f, bb.z);
        Crate(k, f.P(-0.45f, Deck, Len - 1.3f), yaw + 15f, 0.75f);
        Onggi(k, f.P(0.45f, Deck, Len - 1.7f), 0.62f, 0.3f, 1);
    }

    /// <summary>
    /// 나룻배 (한국 평저선 · 참고 물_나룻배 em_005 · em_022~025) — 평평한 바닥 · 거의 곧게 선 뱃전(널 두 켜) · 거의 수평인 뱃전 선,
    /// 이물 · 고물 모두 뭉툭한 네모 마구리 판(이물이 조금 들리고 앞으로 누움 · 고물이 더 넓다) · 뱃전 덧대 ·
    /// 뱃전 밖으로 삐져나온 가로 멍에(가룡목) 셋 · 바닥 널 · 고물 마루 · 고물 밖으로 길게 뻗은 노 하나.
    /// at = 배 가운데 바닥, yaw = 이물 방향. 돌려주는 값은 이물 끝(줄 매는 자리).
    /// </summary>
    public static Vector3 Boat(PropKit k, Vector3 at, float yaw, float roll = 0f)
    {
        k.Seed(new Vector2(at.x, at.z), 19);
        const float L = 5.0f;
        var f = new Frame(at, yaw, 0f, roll);
        const int N = 10;
        var outer = new Vector3[N + 1, 2, 3];
        // t = 0 고물 · 1 이물. 폭은 가운데가 넓고 양 끝은 뭉툭하게 끊긴다 (뾰족하지 않다)
        float HW(float t) => t < 0.5f ? 0.8f - 0.16f * Mathf.Pow((0.5f - t) / 0.5f, 2f) : 0.8f - 0.3f * Mathf.Pow((t - 0.5f) / 0.5f, 2f);
        float BW(float t) => HW(t) * 0.8f;
        float YB(float t) => 0.24f * Mathf.Pow(Mathf.Max(0f, (t - 0.72f) / 0.28f), 2f) + 0.07f * Mathf.Pow(Mathf.Max(0f, (0.18f - t) / 0.18f), 2f);
        float YS(float t) => 0.5f + 0.16f * Mathf.Pow(Mathf.Max(0f, (t - 0.6f) / 0.4f), 2f) + 0.07f * Mathf.Pow(Mathf.Max(0f, (0.25f - t) / 0.25f), 2f);
        float Z(float t) => -L * 0.5f + t * L;
        for (int i = 0; i <= N; i++)
        {
            float t = i / (float)N;
            float rake = i == N ? 0.24f : i == 0 ? -0.08f : 0f;   // 이물 판은 앞으로 눕고 고물 판은 조금 뒤로
            for (int s = 0; s < 2; s++)
            {
                float sg = s == 0 ? -1f : 1f;
                Vector3 bot = f.P(sg * BW(t), YB(t), Z(t)), top = f.P(sg * HW(t), YS(t), Z(t) + rake);
                outer[i, s, 0] = bot; outer[i, s, 1] = Vector3.Lerp(bot, top, 0.5f) + f.R * sg * 0.02f; outer[i, s, 2] = top;
            }
        }
        Vector3 cen = f.P(0f, 0.25f, 0f);
        for (int i = 0; i < N; i++)
            for (int s = 0; s < 2; s++)
            {
                k.Poly(G.Solid, M.PlankWet, new[] { outer[i, s, 0], outer[i + 1, s, 0], outer[i + 1, s, 1], outer[i, s, 1] }, f.Fw, cen, null, null, false);
                k.Poly(G.Solid, s == 0 ? M.Plank : M.PlankWarm, new[] { outer[i, s, 1], outer[i + 1, s, 1], outer[i + 1, s, 2], outer[i, s, 2] }, f.Fw, cen, null, null, false);
            }
        // 바닥 널 (안쪽)
        for (int i = 0; i < N; i++)
            k.Poly(G.Solid, M.Plank, new[] { outer[i, 0, 0] + f.U * 0.04f, outer[i + 1, 0, 0] + f.U * 0.04f, outer[i + 1, 1, 0] + f.U * 0.04f, outer[i, 1, 0] + f.U * 0.04f }, f.Fw, null, f.U);
        // 네모 마구리 판 — 고물 · 이물
        foreach (int i in new[] { 0, N })
            k.Poly(G.Solid, i == 0 ? M.PlankWarm : M.Plank, new[] { outer[i, 0, 0], outer[i, 1, 0], outer[i, 1, 1], outer[i, 1, 2], outer[i, 0, 2], outer[i, 0, 1] }, f.R, cen);
        foreach (int i in new[] { 0, N })   // 마구리 판 위 덧댄 각목
            k.Beam(G.Solid, M.WoodDark, outer[i, 0, 2] + f.U * 0.03f, outer[i, 1, 2] + f.U * 0.03f, 0.09f, 0.07f, f.U, 0.01f);
        // 뱃전 덧대
        for (int s = 0; s < 2; s++)
            for (int i = 0; i < N; i++)
                k.Beam(G.Solid, M.WoodDark, outer[i, s, 2] + f.U * 0.03f, outer[i + 1, s, 2] + f.U * 0.03f, 0.09f, 0.07f, f.U, 0.01f);
        // 가로 멍에(가룡목) — 뱃전을 꿰뚫고 밖으로 삐져나온다 (em_005)
        foreach (float t in new[] { 0.27f, 0.5f, 0.73f })
        {
            float y = YS(t) - 0.09f, w = HW(t) + 0.14f;
            k.Beam(G.Solid, M.WoodDark, f.P(-w, y, Z(t)), f.P(w, y, Z(t)), 0.1f, 0.09f, f.U, 0.012f);
        }
        // 고물 마루 — 사공이 서는 널
        float sy = YS(0.06f) - 0.06f;
        for (int b = 0; b < 3; b++)
        {
            float z = Z(0.02f) + 0.12f + b * 0.2f, w = HW(0.05f) - 0.03f;
            k.Beam(G.Solid, Wood(k), f.P(-w, sy, z), f.P(w, sy, z), 0.18f, 0.04f, f.U, 0.006f);
        }
        // 노 — 고물 놋좆에 걸쳐 배 밖 뒤로 길게, 끝 날은 물에 잠긴다
        Vector3 pin = f.P(0.32f, YS(0.04f) + 0.06f, Z(0.04f));
        k.Prism(G.Solid, M.WoodDark, pin - f.U * 0.08f, pin + f.U * 0.08f, 5, 0.03f, 0.025f);
        Vector3 grip = pin + f.Fw * 1.1f + f.U * 0.35f - f.R * 0.15f, tip = pin - f.Fw * 2.3f + f.R * 0.55f - f.U * (YS(0.04f) + 0.1f);
        k.Prism(G.Solid, M.PlankWarm, grip, tip, 5, 0.035f, 0.03f);
        Vector3 od = (tip - grip).normalized;
        k.Box(G.Solid, M.PlankWarm, tip - od * 0.3f, new Vector3(0.17f, 0.03f, 0.7f), Quaternion.LookRotation(od, Vector3.up), 0.008f, Vector3.forward);
        return (outer[N, 0, 2] + outer[N, 1, 2]) * 0.5f + f.U * 0.08f;
    }

    // ══ 길가 · 마을 살림 ═════════════════════════════════════════

    /// <summary>나무 바퀴 — 테(마디 12, 네모 단면 관), 바퀴살, 굴대통. axis = 굴대 방향.</summary>
    private static void Wheel(PropKit k, Vector3 c, Vector3 axis, float r, int spokes, float width)
    {
        axis.Normalize();
        Vector3 u = Vector3.Cross(axis, Vector3.up).normalized; if (u.sqrMagnitude < 0.5f) u = Vector3.forward;
        Vector3 v = Vector3.Cross(axis, u);
        int Seg = r > 0.45f ? 12 : 10;
        // 테 — 바깥 · 안 · 양 옆 네 면 띠 (모서리 없이 이어진 둥근 테)
        var outer = new Vector3[Seg + 1]; var inner = new Vector3[Seg + 1];
        for (int i = 0; i <= Seg; i++)
        {
            float a = i / (float)Seg * Mathf.PI * 2f;
            Vector3 d = u * Mathf.Cos(a) + v * Mathf.Sin(a);
            outer[i] = c + d * r; inner[i] = c + d * (r - 0.08f);
        }
        Vector3 hw = axis * width * 0.5f;
        for (int i = 0; i < Seg; i++)
        {
            k.Poly(G.Solid, M.WoodDark, new[] { outer[i] - hw, outer[i + 1] - hw, outer[i + 1] + hw, outer[i] + hw }, outer[i + 1] - outer[i], c);
            k.Poly(G.Solid, M.WoodDark, new[] { outer[i] + hw, outer[i + 1] + hw, inner[i + 1] + hw, inner[i] + hw }, outer[i + 1] - outer[i], null, axis);
            k.Poly(G.Solid, M.WoodDark, new[] { outer[i] - hw, outer[i + 1] - hw, inner[i + 1] - hw, inner[i] - hw }, outer[i + 1] - outer[i], null, -axis);
        }
        for (int i = 0; i < spokes; i++)
        {
            float a = (i + 0.5f) / spokes * Mathf.PI * 2f;
            Vector3 d = u * Mathf.Cos(a) + v * Mathf.Sin(a);
            k.Prism(G.Solid, M.Plank, c + d * 0.07f, c + d * (r - 0.07f), 3, 0.024f, 0.02f);
        }
        k.Prism(G.Solid, M.WoodDark, c - axis * width * 1.4f, c + axis * width * 1.4f, 8, 0.115f, 0.1f, M.LogEnd);
    }

    /// <summary>
    /// 볏단 한 묶음 (a = 밑동 · b = 이삭 쪽) — 허리를 새끼로 동여 잘록하고, 밑동 끝은 잘린 짚 대롱 마구리, 이삭 쪽은 퍼지며 이삭이 삐져나온다.
    /// </summary>
    public static void Sheaf(PropKit k, Vector3 a, Vector3 b, float r)
    {
        Vector3 ax = b - a; float L = ax.magnitude; Vector3 d = ax / L;
        var prof = new[] { new Vector2(r * 0.95f, 0f), new Vector2(r * 0.68f, 0.45f * L), new Vector2(r * 1.06f, 0.82f * L), new Vector2(r * 1.12f, L) };
        k.Lathe(G.Solid, M.StrawBundle, a, prof, 6, Vector3.up, 0f, false, null, 0.06f, 1f, null, d);
        k.Poly(G.Solid, M.StrawEnds, Circle3(a, d, r * 0.9f, 6), Vector3.up, null, -d);                    // 밑동 마구리
        k.Poly(G.Solid, M.Straw, Circle3(b, d, r * 1.12f, 6), Vector3.up, null, d);
        k.Lathe(G.Solid, M.Rope, a + d * (0.45f * L), new[] { new Vector2(r * 0.7f, 0f), new Vector2(r * 0.72f, 0.05f) }, 6, Vector3.up, 0f, false, null, 0f, 1f, null, d);
        Vector3 side = Vector3.Cross(d, Vector3.up).normalized; if (side.sqrMagnitude < 0.5f) side = Vector3.right;
        for (int i = 0; i < 3; i++)   // 이삭 — 이삭 쪽 끝에서 바깥으로
        {
            float t = (i + 0.5f) / 3f * Mathf.PI * 2f;
            Vector3 o = (side * Mathf.Cos(t) + Vector3.Cross(d, side) * Mathf.Sin(t)).normalized;
            OutCard(k, M.CardEars, Cell(M.CardEars, k.I(0, 16)), b - d * 0.02f + o * r * 0.7f, (d + o * 0.6f).normalized, k.F(0.7f, 0.9f));
        }
    }

    /// <summary>
    /// 소달구지 (소 없이 세워 둔 · 참고 길가_손수레 em_054 · em_055 · em_056 · em_059 · em_062 국내 박물관 달구지) — 넓은 널 판(세로 널 · 옆널 없음),
    /// 짐칸 밑 두 틀이 그대로 앞으로 길게 뻗어 좁아지는 끌채가 되고, 살 14개 큰 바퀴가 짐칸 옆구리에 바짝 붙는다. 세워 두면 끌채 끝이 땅에 닿아 앞으로 기운다.
    /// </summary>
    public static void OxCart(PropKit k, Vector2 p, float yaw)
    {
        k.Seed(p, 20);
        var f = new Frame(V(p), yaw);
        const float R = 0.6f, Hw = 0.62f;
        foreach (float sx in new[] { -1f, 1f }) Wheel(k, f.P(sx * (Hw + 0.12f), R, 0f), f.R, R, 14, 0.08f);
        k.Prism(G.Solid, M.WoodDark, f.P(-Hw - 0.25f, R, 0f), f.P(Hw + 0.25f, R, 0f), 6, 0.06f, 0.06f, M.LogEnd);
        // 짐칸 — 굴대에 얹혀 앞으로 기운 틀 (끌채 끝이 땅에)
        const float Tip = 3.1f;
        float by = R + 0.12f;
        float pitch = Mathf.Asin(Mathf.Clamp01((by - 0.05f) / Tip)) * Mathf.Rad2Deg;
        var bf = new Frame(f.P(0f, by, 0f), yaw, pitch);
        foreach (float sx in new[] { -1f, 1f })
        {
            k.Beam(G.Solid, M.WoodDark, bf.P(sx * 0.5f, 0f, -1.15f), bf.P(sx * 0.5f, 0f, 1.15f), 0.11f, 0.12f, bf.U, 0.02f);
            k.Beam(G.Solid, M.WoodDark, bf.P(sx * 0.5f, 0f, 1.15f), bf.P(sx * 0.28f, 0f, Tip), 0.09f, 0.1f, bf.U, 0.015f);   // 끌채
        }
        foreach (float z in new[] { -0.95f, 0f, 0.95f })   // 밑 가로대
            k.Beam(G.Solid, M.WoodDark, bf.P(-0.58f, -0.06f, z), bf.P(0.58f, -0.06f, z), 0.09f, 0.08f, bf.U, 0.012f);
        int planks = 6; float pw = Hw * 2f / planks;
        for (int i = 0; i < planks; i++)   // 세로 널
        {
            float x = -Hw + (i + 0.5f) * pw;
            k.Beam(G.Solid, Wood(k), bf.P(x, 0.08f, -1.2f + k.F(-0.04f, 0.03f)), bf.P(x, 0.08f, 1.2f + k.F(-0.03f, 0.05f)), pw - 0.02f, 0.045f, bf.U, 0.006f);
        }
        foreach (float z in new[] { -1.2f, 1.2f })   // 앞 · 뒤 낮은 가로막 판
            k.Beam(G.Solid, M.Plank, bf.P(-Hw, 0.17f, z), bf.P(Hw, 0.17f, z), 0.04f, 0.14f, bf.U, 0.006f);
        // 실은 볏단 — 밑동을 바깥으로, 이삭을 가운데로 엇갈려 두 켜
        for (int row = 0; row < 2; row++)
            for (int i = 0; i < (row == 0 ? 3 : 2); i++)
            {
                float x = (i - (row == 0 ? 1f : 0.5f)) * 0.4f + k.F(-0.03f, 0.03f);
                float y = 0.26f + row * 0.26f;
                float sgn = (i + row) % 2 == 0 ? 1f : -1f;
                Sheaf(k, bf.P(x, y, sgn * (0.9f + k.F(-0.06f, 0.06f))), bf.P(x + k.F(-0.05f, 0.05f), y + 0.02f, sgn * -0.05f), 0.17f);
            }
    }


    /// <summary>손수레 — 작은 바퀴 둘 · 상자 짐칸(널 · 옆널) · 앞으로 뻗어 땅에 닿은 손잡이 · 받침 다리 · 실은 것.</summary>
    public static void HandCart(PropKit k, Vector2 p, float yaw)
    {
        k.Seed(p, 21);
        var f = new Frame(V(p), yaw);
        const float R = 0.36f;
        foreach (float sx in new[] { -1f, 1f }) Wheel(k, f.P(sx * 0.55f, R, -0.25f), f.R, R, 6, 0.05f);
        k.Prism(G.Solid, M.WoodDark, f.P(-0.65f, R, -0.25f), f.P(0.65f, R, -0.25f), 5, 0.04f, 0.04f);
        var bf = new Frame(f.P(0f, R + 0.14f, 0f), yaw, 6f);
        for (float z = -0.6f; z < 0.6f; z += 0.3f) k.Beam(G.Solid, Wood(k), bf.P(-0.45f, 0f, z + 0.15f), bf.P(0.45f, 0f, z + 0.15f), 0.28f, 0.035f, bf.U, 0.006f);
        foreach (float sx in new[] { -0.46f, 0.46f }) k.Beam(G.Solid, M.Plank, bf.P(sx, 0.12f, -0.62f), bf.P(sx, 0.12f, 0.62f), 0.035f, 0.22f, bf.U, 0.006f);
        k.Beam(G.Solid, M.Plank, bf.P(-0.48f, 0.12f, -0.62f), bf.P(0.48f, 0.12f, -0.62f), 0.035f, 0.22f, bf.U, 0.006f);
        foreach (float sx in new[] { -0.36f, 0.36f })
        {
            k.Prism(G.Solid, M.PlankWarm, bf.P(sx, -0.04f, -0.5f), f.P(sx * 0.85f, 0.04f, 1.55f), 5, 0.035f, 0.03f, M.LogEnd);
            k.Prism(G.Solid, M.WoodDark, bf.P(sx, -0.04f, 0.45f), f.P(sx, 0f, 0.55f), 5, 0.03f, 0.03f);
        }
        if (k.Chance(0.5f)) Basket(k, bf.P(0.05f, 0.02f, -0.1f), 0.8f);
        else { Sheaf(k, bf.P(-0.18f, 0.17f, -0.55f), bf.P(-0.2f, 0.17f, 0.3f), 0.15f); Sheaf(k, bf.P(0.2f, 0.17f, 0.5f), bf.P(0.18f, 0.19f, -0.35f), 0.15f); }
    }

    /// <summary>
    /// 장승 (참고 길가_장승 하회 015 · 037 · 낙안 016 ~ 021 · 002 · 004 · 006 · 008) — 통나무 한 개를 거의 곧게 그대로 세웠다(머리만 불룩하지 않다).
    /// 칠하지 않은 바랜 은회색 나무(여장군) · 검게 그을린 나무(대장군), 얼굴은 안으로 판 새김(그림) · 코만 원래 면으로 도드라지고 양옆에 얇은 판 귀.
    /// 대장군은 통나무 꼭대기를 깎은 네모 높은 관 · 둘레 띠 · 양옆 수평 날개 판, 여장군은 낮은 족두리. 글씨는 몸 앞에 바로 세로로(그림).
    /// </summary>
    public static void Jangseung(PropKit k, Vector2 p, Vector2 face, bool male)
    {
        k.Seed(p, male ? 22 : 23);
        Vector3 fv = V(face.normalized);
        Vector3 c = V(p);
        float h = male ? 2.05f : 1.98f;
        Vector3 side = Vector3.Cross(Vector3.up, fv);
        Quaternion look = Quaternion.LookRotation(fv);
        M body = male ? M.JangHiM : M.JangHiF;
        // 조금 기울게 (09 · 05)
        Vector3 tilt = new Vector3(k.F(-0.04f, 0.04f), 0f, k.F(-0.04f, 0.04f));
        var prof = new[] { new Vector2(0.215f, 0f), new Vector2(0.2f, 0.6f), new Vector2(0.195f, 1.25f), new Vector2(0.205f, 1.5f), new Vector2(0.21f, 1.9f), new Vector2(0.195f, h) };
        k.Lathe(G.Solid, body, c, prof, 8, fv, 0.5f, !male, body, 0.02f, 1f, new RectInt(0, 0, JangW, JangH), Vector3.up + tilt, JangDensity);
        Vector3 up = (Vector3.up + tilt).normalized;
        float fr = 0.205f;
        float total = 0f; for (int i = 1; i < prof.Length; i++) total += Vector2.Distance(prof[i], prof[i - 1]);
        float pxPerM = Ppm * JangDensity * Mathf.Min(1f, (JangH - 1f) / (total * Ppm * JangDensity));
        float Yv(float v)
        {
            float want = v / pxPerM, acc = 0f;
            for (int i = 1; i < prof.Length; i++)
            {
                float l = Vector2.Distance(prof[i], prof[i - 1]);
                if (acc + l >= want) return Mathf.Lerp(prof[i - 1].y, prof[i].y, (want - acc) / l);
                acc += l;
            }
            return prof[prof.Length - 1].y;
        }
        Vector3 At(float y) => c + up * y;
        RectInt grain = new(2, 20, 30, 30);   // 글씨 띠(x 37 ~ 59)를 피한 맨 나무 결   // 몸 그림 가운데 맨 나무 결 조각 — 코 · 귀 · 관을 같은 나무로
        // 코 — 원래 면 높이로 남긴 주먹코 (둘레는 그림으로 판 그늘)
        k.Prism(G.Solid, body, At(Yv(113f)) + fv * (fr + 0.035f), At(Yv(122f)) + fv * (fr + 0.01f), 4, 0.06f, 0.03f, null, 0f, Mathf.PI * 0.25f, 0f, grain);
        // 눈썹 뼈 — 살짝 도드라진 가로 턱
        k.Box(G.Solid, body, At(Yv(132f)) + fv * (fr + 0.006f), new Vector3(0.3f, 0.035f, 0.04f), look, 0f, Vector3.right, 0f, true, null, 0f, grain, -fv);
        // 얇은 판 귀 (11 · 12)
        foreach (float s in new[] { -1f, 1f })
            k.Box(G.Solid, body, At(Yv(122f)) + side * s * (fr + 0.02f), new Vector3(0.03f, 0.2f, 0.11f), look * Quaternion.Euler(0f, s * 12f, 0f), 0.01f, Vector3.up, 0.005f, false, null, 0f, grain);
        if (male)
        {
            // 네모 높은 관 (008 · 037) — 몸과 같은 너비 · 둘레 띠 · 양옆 수평 날개 판
            Vector3 hc = At(h + 0.19f);
            k.Box(G.Solid, body, hc, new Vector3(0.36f, 0.4f, 0.36f), look, 0.025f, Vector3.up, 0.005f, true, null, 0f, grain);
            k.Box(G.Solid, body, At(h + 0.03f), new Vector3(0.42f, 0.07f, 0.42f), look, 0.015f, Vector3.right, 0f, true, null, 0f, grain);
            foreach (float s in new[] { -1f, 1f })
                k.Box(G.Solid, body, At(h + 0.08f) + side * s * 0.36f, new Vector3(0.34f, 0.15f, 0.06f), look * Quaternion.Euler(0f, 0f, s * -4f), 0.025f, Vector3.right, 0.004f, false, null, 0f, grain);
        }
        else
        {
            // 낮은 족두리 — 육모 작은 관
            k.Prism(G.Solid, body, At(h - 0.01f), At(h + 0.13f), 6, 0.13f, 0.09f, body, 0f, 0f, 0f, grain);
        }
        if (k.Chance(0.2f))
        {
            float a = k.F(0f, Mathf.PI * 2f), r = k.F(0.3f, 0.42f), s = k.F(0.16f, 0.24f);
            k.Rock(G.Solid, k.Pick(M.Stone, M.StoneMoss), c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r, new Vector3(s, s * 0.7f, s * 0.9f), k.F(0f, 360f), 0, 0.2f, 0.4f);
        }
    }

    /// <summary>
    /// 볏가리 · 볏단 고깔 (참고 길가_볏가리 003 · 006 · 007 · 008 · 길가_소달구지 1956 한국 논) — 볏단 여럿을 밑동을 바깥 아래로 벌려 세운
    /// 뾰족한 원뿔(높이 1.0 ~ 1.35 · 밑 지름 0.9 ~ 1.2). 옆면은 세로 결 짚, 밑단은 치마처럼 벌어지고, 꼭대기를 새끼로 한 번 묶어 위로 이삭 술이 퍼진다.
    /// </summary>
    public static void Haystack(PropKit k, Vector2 p)
    {
        k.Seed(p, 24);
        float s = k.F(0.85f, 1.1f);
        Vector3 c = V(p);
        Vector3 lean = new(k.F(-0.05f, 0.05f), 0f, k.F(-0.05f, 0.05f));
        float tie = 1.25f * s;
        var body = new List<Vector2> { new(0.52f * s, 0f), new(0.43f * s, 0.12f * s) };
        for (int i = 1; i <= 5; i++) { float t = i / 5f; body.Add(new Vector2(Mathf.Lerp(0.43f * s, 0.07f, Mathf.Pow(t, 0.85f)) * (1f + k.F(-0.04f, 0.04f)), Mathf.Lerp(0.12f * s, tie, t))); }
        k.Lathe(G.Solid, M.StrawBundle, c, body, 12, Vector3.forward, 0f, false, null, 0.05f, 1f, null, (Vector3.up + lean / tie).normalized);
        Vector3 top = c + lean + Vector3.up * tie;
        // 꼭대기 묶음 새끼
        k.Lathe(G.Solid, M.Rope, top - Vector3.up * 0.04f, new[] { new Vector2(0.085f, 0f), new Vector2(0.09f, 0.05f) }, 8, Vector3.forward, 0f);
        // 이삭 술 — 묶은 자리 위로 둥근 솔처럼 퍼진다
        k.Lathe(G.Solid, M.StrawCap, top, new[] { new Vector2(0.07f, 0f), new Vector2(0.2f * s, 0.12f), new Vector2(0.24f * s, 0.2f), new Vector2(0.16f * s, 0.29f), new Vector2(0.02f, 0.33f) }, 9, Vector3.forward, 0f, false, null, 0.05f);
        int n = k.I(4, 6);
        for (int i = 0; i < n; i++)
        {
            float a = (i + k.F(-0.25f, 0.25f)) / n * Mathf.PI * 2f;
            var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            OutCard(k, M.CardEars, Cell(M.CardEars, k.I(0, 16)), top + Vector3.up * 0.26f + d * 0.12f * s, d, k.F(0.4f, 0.5f));
        }
        // 밑단 — 볏단 밑동 끝이 땅에 닿아 벌어진 치마 (들쭉날쭉)
        int m = k.I(5, 8);
        for (int i = 0; i < m; i++)
        {
            float a = (i + k.F(-0.3f, 0.3f)) / m * Mathf.PI * 2f;
            var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            OutCard(k, M.CardEars, Cell(M.CardEars, k.I(0, 16)), c + d * 0.44f * s + Vector3.up * 0.16f, d, k.F(0.45f, 0.6f));
        }
        for (int i = 0; i < 3; i++)   // 옆면 늘어진 짚 — 매끈한 원뿔이 아니게
        {
            float a = (i + k.F(-0.3f, 0.3f)) / 7f * Mathf.PI * 2f, yy = k.F(0.45f, 0.85f) * tie;
            var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            OutCard(k, M.CardEars, Cell(M.CardEars, k.I(0, 16)), c + lean * (yy / tie) + d * (Mathf.Lerp(0.43f * s, 0.07f, yy / tie) - 0.02f) + Vector3.up * yy, d, k.F(0.4f, 0.5f));
        }
    }

    /// <summary>둘레 바깥을 향해 비스듬히 아래로 기운 카드 한 장 (볏단 이삭 · 잎 끝).</summary>
    private static void OutCard(PropKit k, M m, RectInt cell, Vector3 at, Vector3 outward, float scale)
    {
        float w = cell.width / Ppm * scale, h = cell.height / Ppm * scale;
        Vector3 side = Vector3.Cross(Vector3.up, outward).normalized;
        Vector3 down = (outward * 0.85f - Vector3.up * 0.55f).normalized;   // 카드 위쪽(그림 v) = 밑동 → 끝이 바깥 아래로
        Vector3 nrm = (outward + Vector3.up * 0.6f).normalized;
        Vector3[] pts = { at - side * w * 0.5f, at + side * w * 0.5f, at + side * w * 0.5f + down * h, at - side * w * 0.5f + down * h };
        var uv = new[] { new Vector2(cell.xMin + 0.01f, cell.yMin + 0.01f), new Vector2(cell.xMax - 0.01f, cell.yMin + 0.01f), new Vector2(cell.xMax - 0.01f, cell.yMax - 0.01f), new Vector2(cell.xMin + 0.01f, cell.yMax - 0.01f) };
        k.Raw(G.Fine, m, pts, new[] { nrm, nrm, nrm, nrm }, uv, new[] { 0, 2, 1, 0, 3, 2 });
    }

    /// <summary>
    /// 옹기 하나 — kind 0 항아리(키 큼 · 어깨가 높고 좁은 입), 1 독(둥글고 큰 배), 2 단지(낮고 넓적 · 작은 손잡이).
    /// 또렷한 어깨선 · 짧은 목 · 바깥으로 말린 입술, 검붉은 유약에 해 쪽 세로 반짝임 · 맨 흙 발. lid 0 = 열림(안이 검게) · 1 = 납작한 옹기 뚜껑 · 2 = 뚜껑을 곁에 기대 둠.
    /// </summary>
    public static void Onggi(PropKit k, Vector3 at, float h, float r, int kind, int lid = 1)
    {
        Vector3 toCam = new(-0.55f, 0f, -0.83f);
        Vector2[] prof = kind switch
        {
            0 => new[] { new Vector2(0.52f, 0f), new Vector2(0.84f, 0.28f), new Vector2(1.0f, 0.62f), new Vector2(0.86f, 0.82f), new Vector2(0.56f, 0.92f), new Vector2(0.64f, 1.0f), new Vector2(0.56f, 1.0f) },
            1 => new[] { new Vector2(0.58f, 0f), new Vector2(0.92f, 0.22f), new Vector2(1.0f, 0.48f), new Vector2(0.84f, 0.78f), new Vector2(0.6f, 0.93f), new Vector2(0.67f, 1.0f), new Vector2(0.59f, 1.0f) },
            _ => new[] { new Vector2(0.64f, 0f), new Vector2(0.96f, 0.28f), new Vector2(0.95f, 0.66f), new Vector2(0.62f, 0.92f), new Vector2(0.68f, 1.0f), new Vector2(0.6f, 1.0f) },
        };
        for (int i = 0; i < prof.Length; i++) prof[i] = new Vector2(prof[i].x * r, prof[i].y * h);
        k.Lathe(G.Solid, M.Onggi, at, prof, 9, toCam, 0.33f, false, null, 0.015f);   // 9각 — 장독대 하나에 독 열 남짓이라 폰 세모를 아낀다
        if (kind == 2)   // 단지 손잡이 둘
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 d = Vector3.Cross(Vector3.up, toCam.normalized) * s;
                k.Box(G.Solid, M.Onggi, at + d * (0.93f * r) + Vector3.up * (0.7f * h), new Vector3(0.05f, 0.04f, 0.07f), Quaternion.LookRotation(d), 0f, Vector3.up);
            }
        float mouth = prof[prof.Length - 1].x;
        if (lid == 1)
            OnggiLid(k, at + Vector3.up * (h - 0.005f), mouth + 0.03f, Vector3.up);
        else
        {
            k.Poly(G.Solid, M.Iron, Circle(at + Vector3.up * (h - 0.03f), mouth * 0.95f, 10), Vector3.right, null, Vector3.up);
            if (lid == 2)   // 벗긴 뚜껑 — 독 옆에 비스듬히 기대
            {
                Vector3 side = Vector3.Cross(Vector3.up, toCam.normalized);
                Vector3 n = (side * 0.75f + Vector3.up * 0.65f).normalized;
                OnggiLid(k, at - side * (r + 0.02f) + Vector3.up * (mouth + 0.02f) + toCam.normalized * 0.05f, mouth + 0.03f, n);
            }
        }
    }

    /// <summary>옹기 뚜껑 — 입보다 넓게 덮어 입술 아래까지 내려오는 낮은 돔 · 가운데 작은 꼭지 (참고 마을_장독대). up 방향으로 놓인다.</summary>
    private static void OnggiLid(PropKit k, Vector3 at, float r, Vector3 up)
    {
        r *= 1.2f;
        k.Lathe(G.Solid, M.Lid, at, new[] { new Vector2(r * 0.97f, -0.05f), new Vector2(r, -0.01f), new Vector2(r * 0.7f, 0.08f), new Vector2(r * 0.15f, 0.13f), new Vector2(0f, 0.16f) }, 9, new Vector3(-0.55f, 0f, -0.83f), 0.33f, false, null, 0f, 1f, null, up);
    }

    /// <summary>
    /// 장독대 (참고 마을_장독대 · 마을_옹기) — 작은 돌 두 켜로 두른 낮은 단(안은 다진 흙). 독이 빽빽하게(틈 0 ~ 5cm) 세 줄 —
    /// 뒷줄 큰 항아리 · 독, 가운데 중간 독, 앞줄 작은 단지. 뚜껑은 입보다 넓은 돔, 몇은 뚜껑 위에 누름돌 · 하나는 작은 독을 포개 얹고 · 가끔 고추 채반.
    /// </summary>
    public static void Jangdokdae(PropKit k, Vector2 p)
    {
        k.Seed(p, 25);
        const float W = 2.8f, D = 1.7f, Ht = 0.26f;
        Vector3 c = V(p);
        void Edge(Vector3 a, Vector3 b)
        {
            float len = Vector3.Distance(a, b); Vector3 d = (b - a) / len;
            for (int course = 0; course < 2; course++)
            {
                float s = course * k.F(0.1f, 0.18f), hh = Ht * 0.5f;
                while (s < len - 0.05f)
                {
                    float l = Mathf.Min(k.F(0.24f, 0.4f), len - s);
                    Vector3 q = a + d * (s + l * 0.5f);
                    k.Box(G.Solid, k.Chance(0.25f) ? M.StoneMoss : M.Stone, q + Vector3.up * (course * hh + hh * 0.5f), new Vector3(0.22f, hh * k.F(0.9f, 1.12f), l - 0.025f), Quaternion.LookRotation(d) * Quaternion.Euler(k.F(-3f, 3f), k.F(-4f, 4f), 0f), 0f, Vector3.forward, 0.02f, true, null, k.F(0f, 99f), null, (c - q).normalized);
                    s += l;
                }
            }
        }
        Vector3 A = c + new Vector3(-W * 0.5f, 0f, -D * 0.5f), B = c + new Vector3(W * 0.5f, 0f, -D * 0.5f), C = c + new Vector3(W * 0.5f, 0f, D * 0.5f), Dd = c + new Vector3(-W * 0.5f, 0f, D * 0.5f);
        Edge(A, B); Edge(Dd, C); Edge(A + Vector3.forward * 0.11f, Dd - Vector3.forward * 0.11f); Edge(B + Vector3.forward * 0.11f, C - Vector3.forward * 0.11f);
        k.TiledQuad(G.Solid, M.WallEarth, c + new Vector3(-W * 0.5f + 0.11f, Ht - 0.01f, -D * 0.5f + 0.11f), Vector3.right * (W - 0.22f), Vector3.forward * (D - 0.22f), Vector3.up);
        int lidOff = k.I(0, 12), stacked = k.I(0, 4), sieve = k.Chance(0.5f) ? k.I(4, 12) : -1, idx = 0;
        float[] rowZ = { D * 0.27f, 0f, -D * 0.27f };
        for (int row = 0; row < 3; row++)
        {
            float x = -W * 0.5f + 0.16f;
            while (true)
            {
                int kind = row == 0 ? (k.Chance(0.5f) ? 0 : 1) : row == 1 ? 1 : (k.Chance(0.65f) ? 2 : 1);
                float r = row == 0 ? k.F(0.27f, 0.33f) : row == 1 ? k.F(0.21f, 0.26f) : k.F(0.15f, 0.19f);
                if (x + 2f * r > W * 0.5f - 0.14f) break;
                float hh = kind == 0 ? r * k.F(2.7f, 3.0f) : kind == 1 ? r * k.F(2.0f, 2.2f) : r * k.F(1.5f, 1.7f);
                Vector3 at = c + new Vector3(x + r, Ht, rowZ[row] + k.F(-0.04f, 0.04f));
                bool open = idx == lidOff;
                Onggi(k, at, hh, r, kind, open ? 0 : 1);
                float lidTop = hh + 0.15f;
                if (!open && idx == stacked && row == 0)   // 포갠 작은 독
                    Onggi(k, at + Vector3.up * (hh + 0.1f), r * 1.1f, r * 0.55f, 2, 1);
                else if (!open && idx == sieve)            // 고추 채반
                    Sieve(k, at + Vector3.up * lidTop, r * 1.15f);
                else if (!open && k.Chance(0.25f))         // 누름돌
                    k.Rock(G.Solid, M.Stone, at + Vector3.up * (hh + 0.08f), new Vector3(0.16f, 0.1f, 0.13f), k.F(0f, 360f), 0, 0.2f, 0.2f);
                x += 2f * r + k.F(0.0f, 0.05f);
                idx++;
            }
        }
    }

    /// <summary>고추 채반 (참고 길가_고추말리기) — 대오리 테 두른 둥근 판에 붉은 고추.</summary>
    public static void Sieve(PropKit k, Vector3 at, float r)
    {
        k.Lathe(G.Solid, M.StrawBundle, at, new[] { new Vector2(r * 0.85f, 0f), new Vector2(r, 0.04f), new Vector2(r * 1.02f, 0.06f), new Vector2(r * 0.95f, 0.06f) }, 12, Vector3.forward, 0f);
        k.Poly(G.Solid, M.PepperMat, Circle(at + Vector3.up * 0.035f, r * 0.94f, 12), Vector3.right, null, Vector3.up);
    }


    /// <summary>
    /// 우물 (참고 마을_우물 037 양동마을 · em_006 단원 「우물가」 · em_054 타래박 · em_098 두레박) — 틀 · 도르래 없는 낮은 막돌 우물.
    /// 작은 막돌(0.2 ~ 0.4m) 다섯 켜를 엇갈려 쌓은 둥근 테(바깥 지름 1.5 · 높이 0.72) · 맨 위 다듬은 넓적 갓돌 고리 · 검은 물 ·
    /// 갓돌 위 네모 나무 두레박(세운 판 손잡이 · 줄) · 둘레 지름 3.5m 판돌 마당과 가장자리 테 돌 · 곁에 돌확.
    /// </summary>
    public static void Well(PropKit k, Vector2 p)
    {
        k.Seed(p, 26);
        Vector3 c = V(p);
        const float Rr = 0.62f;
        float y0 = 0f;
        for (int course = 0; course < 5; course++)
        {
            float hh0 = 0.125f;
            float a = k.F(0f, 0.6f) + course * 0.17f;
            float end = a + Mathf.PI * 2f - 0.03f;
            while (a < end)
            {
                float arc = Mathf.Min(k.F(0.2f, 0.38f) / Rr, end - a);
                float mid = a + arc * 0.5f;
                Vector3 d = new(Mathf.Cos(mid), 0f, Mathf.Sin(mid));
                float hh = hh0 * k.F(0.85f, 1.2f);
                k.Box(G.Solid, course == 0 || k.Chance(0.25f) ? M.StoneMoss : M.Stone, c + d * (Rr + k.F(-0.02f, 0.025f)) + Vector3.up * (y0 + hh * 0.5f),
                      new Vector3(arc * Rr - 0.025f, hh, k.F(0.2f, 0.26f)), Quaternion.LookRotation(d) * Quaternion.Euler(k.F(-4f, 4f), k.F(-5f, 5f), k.F(-4f, 4f)), 0f, Vector3.right, 0.02f, true, null, k.F(0f, 99f));
                a += arc;
            }
            y0 += hh0;
        }
        // 갓돌 고리 — 다듬어 윗면이 평평한 넓적 돌 열
        for (int i = 0; i < 10; i++)
        {
            float mid = (i + k.F(-0.05f, 0.05f)) / 10f * Mathf.PI * 2f;
            Vector3 d = new(Mathf.Cos(mid), 0f, Mathf.Sin(mid));
            k.Box(G.Solid, k.Chance(0.2f) ? M.StoneMoss : M.Stone, c + d * 0.64f + Vector3.up * (y0 + 0.045f), new Vector3(0.43f, 0.09f, 0.32f), Quaternion.LookRotation(d) * Quaternion.Euler(0f, k.F(-3f, 3f), 0f), 0.02f, Vector3.right, 0.008f, true, null, k.F(0f, 99f));
        }
        k.Poly(G.Solid, M.WaterDark, Circle(c + Vector3.up * 0.42f, 0.5f, 12), Vector3.right, null, Vector3.up);
        // 두레박 — 갓돌 위에 놓고 줄은 우물 안으로
        float ba = k.F(-2.4f, -1.6f);
        Vector3 bd = new(Mathf.Cos(ba), 0f, Mathf.Sin(ba));
        Vector3 bucket = c + bd * 0.62f + Vector3.up * (y0 + 0.09f);
        Bucket(k, bucket, Quaternion.LookRotation(Vector3.Cross(Vector3.up, bd)));
        k.Tube(G.Solid, M.Rope, Sag(bucket + Vector3.up * 0.34f, c + bd * 0.3f + Vector3.up * (y0 - 0.05f), 0.05f, 4), 0.012f, 3);
        // 둘레 판돌 마당 (지름 3.5m, 037) — 다진 흙 바탕에 크기 제각각 판돌을 고리 줄 없이 흩어 깐다 · 가장자리 테 돌은 띄엄띄엄
        k.Poly(G.Solid, M.Mud, Circle(c + Vector3.up * 0.012f, 1.75f, 20), Vector3.right, null, Vector3.up);
        var laid = new List<Vector3>();
        for (int t = 0; t < 140 && laid.Count < 34; t++)
        {
            float a = k.F(0f, Mathf.PI * 2f), rad = Mathf.Sqrt(k.F(0.62f * 0.62f, 1.0f)) * 1.62f;
            if (rad < 0.86f) continue;
            Vector3 q = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rad;
            float sz = k.F(0.26f, 0.42f);
            bool hit = false; foreach (Vector3 o in laid) if (Vector3.Distance(o, q) < sz * 0.95f) { hit = true; break; }
            if (hit) continue;
            laid.Add(q);
            k.Rock(G.Solid, k.Pick(M.Stone, M.Stone, M.StoneMoss, M.StoneWet), q, new Vector3(sz, 0.07f, sz * k.F(0.7f, 0.95f)), k.F(0f, 360f), 0, 0.12f, 0.55f);
        }
        for (int i = 0; i < 16; i++)
        {
            if (k.Chance(0.35f)) continue;
            float a = (i + k.F(-0.3f, 0.3f)) / 16f * Mathf.PI * 2f, sz = k.F(0.16f, 0.22f);
            k.Rock(G.Solid, k.Pick(M.Stone, M.StoneMoss), c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.8f, new Vector3(sz, 0.1f, sz * 0.8f), k.F(0f, 360f), 0, 0.15f, 0.5f);
        }
        // 돌확 — 우물 곁 돌 물통
        float qa = k.F(0.4f, 1.0f);
        Vector3 qc = c + new Vector3(Mathf.Cos(qa), 0f, Mathf.Sin(qa)) * 1.25f;
        k.Lathe(G.Solid, M.Stone, qc, new[] { new Vector2(0.24f, 0f), new Vector2(0.27f, 0.12f), new Vector2(0.26f, 0.24f), new Vector2(0.18f, 0.24f), new Vector2(0.15f, 0.12f) }, 9, Vector3.forward, 0f, false, null, 0.015f);
        k.Poly(G.Solid, M.WaterDark, Circle(qc + Vector3.up * 0.18f, 0.16f, 9), Vector3.right, null, Vector3.up);
    }

    /// <summary>두레박 (마을_우물 em_054 · em_098) — 밑이 둥근 네모 나무 통 · 가운데 세운 판 손잡이(끝 구멍에 줄) · 쇠 띠.</summary>
    private static void Bucket(PropKit k, Vector3 at, Quaternion rot)
    {
        k.Box(G.Solid, M.Plank, at + rot * new Vector3(0f, 0.08f, 0f), new Vector3(0.32f, 0.15f, 0.2f), rot, 0.03f, Vector3.right);
        k.Poly(G.Solid, M.WaterDark, new[] { at + rot * new Vector3(-0.14f, 0.156f, -0.08f), at + rot * new Vector3(0.14f, 0.156f, -0.08f), at + rot * new Vector3(0.14f, 0.156f, 0.08f), at + rot * new Vector3(-0.14f, 0.156f, 0.08f) }, rot * Vector3.right, null, Vector3.up);
        k.Box(G.Solid, M.Iron, at + rot * new Vector3(0f, 0.12f, 0f), new Vector3(0.33f, 0.03f, 0.21f), rot, 0f, Vector3.right);
        k.Box(G.Solid, M.PlankWarm, at + rot * new Vector3(0f, 0.27f, 0f), new Vector3(0.1f, 0.26f, 0.025f), rot, 0.008f, Vector3.up);
    }

    /// <summary>헛간 — 주춧돌 · 귀 · 사이 기둥, 아래 · 위 도리, 옆 · 뒤 가로 널벽(틈), 앞 한 칸은 트여 볏단 · 연장이 보인다 · 두툼한 초가 맞배 지붕(용마름 · 새끼 그물) · 박공 널.</summary>
    public static void Shed(PropKit k, Vector2 p, float yaw)
    {
        k.Seed(p, 27);
        var f = new Frame(V(p), yaw);
        const float W = 3.2f, D = 2.4f, Hw = 1.85f;
        float hx = W * 0.5f, hz = D * 0.5f;
        foreach (Vector2 q in new[] { new Vector2(-hx, -hz), new Vector2(hx, -hz), new Vector2(hx, hz), new Vector2(-hx, hz), new Vector2(0f, -hz), new Vector2(0f, hz) })
        {
            k.Rock(G.Solid, M.Stone, f.P(q.x, 0f, q.y), new Vector3(0.34f, 0.22f, 0.32f), k.F(0f, 90f), 0, 0.12f, 0.3f);
            k.Box(G.Solid, M.WoodDark, f.P(q.x, Hw * 0.5f + 0.06f, q.y), new Vector3(0.16f, Hw, 0.16f), f.Q, 0.025f, Vector3.up, 0f, true);
        }
        foreach (float y in new[] { 0.16f, Hw })
        {
            k.Beam(G.Solid, M.WoodDark, f.P(-hx - 0.1f, y, -hz), f.P(hx + 0.1f, y, -hz), 0.14f, 0.14f, Vector3.up, 0.02f);
            k.Beam(G.Solid, M.WoodDark, f.P(-hx - 0.1f, y, hz), f.P(hx + 0.1f, y, hz), 0.14f, 0.14f, Vector3.up, 0.02f);
            k.Beam(G.Solid, M.WoodDark, f.P(-hx, y, -hz - 0.1f), f.P(-hx, y, hz + 0.1f), 0.14f, 0.14f, Vector3.up, 0.02f);
            k.Beam(G.Solid, M.WoodDark, f.P(hx, y, -hz - 0.1f), f.P(hx, y, hz + 0.1f), 0.14f, 0.14f, Vector3.up, 0.02f);
        }
        // 벽 (결정 2-172 · 참고 마을_장독대 026 · 027 · 마을_뒷간 사진) — 아래 0.7m 막돌, 위 흙벽 (널벽은 해외 헛간 꼴이라 뺐다)
        void Boards(Vector3 a, Vector3 b, Vector3 outward)
        {
            float len = Vector3.Distance(a, b); Vector3 d = (b - a) / len;
            float y = 0f;
            for (int course = 0; y < 0.66f; course++)
            {
                float hh = k.F(0.16f, 0.22f), s0 = course % 2 == 0 ? 0.05f : k.F(0.12f, 0.2f);
                while (s0 < len - 0.06f)
                {
                    float l = Mathf.Min(k.F(0.24f, 0.42f), len - s0 - 0.03f);
                    k.Box(G.Solid, k.Chance(0.3f) ? M.StoneMoss : M.Stone, a + d * (s0 + l * 0.5f) + outward * 0.03f + Vector3.up * (y + hh * 0.5f), new Vector3(0.24f, hh, l - 0.02f), Quaternion.LookRotation(d) * Quaternion.Euler(k.F(-4f, 4f), k.F(-5f, 5f), k.F(-3f, 3f)), 0f, Vector3.forward, 0.03f, true, null, k.F(0f, 99f));
                    s0 += l;
                }
                y += hh * 0.95f;
            }
            Vector3 n = outward;
            k.Poly(G.Solid, M.WallEarth, new[] { a + d * 0.08f + n * 0.04f + Vector3.up * (y - 0.02f), b - d * 0.08f + n * 0.04f + Vector3.up * (y - 0.02f), b - d * 0.08f + n * 0.04f + Vector3.up * (Hw - 0.06f), a + d * 0.08f + n * 0.04f + Vector3.up * (Hw - 0.06f) }, d, null, n);
        }
        Boards(f.P(-hx, 0f, hz), f.P(0f, 0f, hz), f.Fw); Boards(f.P(0f, 0f, hz), f.P(hx, 0f, hz), f.Fw);
        Boards(f.P(-hx, 0f, -hz), f.P(-hx, 0f, hz), -f.R); Boards(f.P(hx, 0f, -hz), f.P(hx, 0f, hz), f.R);
        Boards(f.P(0f, 0f, -hz), f.P(hx, 0f, -hz), -f.Fw);
        for (int i = 0; i < 4; i++)
        {
            float x = -hx + 0.35f + i * 0.33f;
            k.Prism(G.Solid, M.StrawBundle, f.P(x, 0.05f, hz - 0.3f), f.P(x + k.F(-0.05f, 0.05f), 0.95f, hz - 0.45f), 7, 0.15f, 0.12f, M.Straw, 0.12f, k.F(0f, 1f), 0.1f);
        }
        k.Prism(G.Solid, M.PlankWarm, f.P(-0.25f, 0.02f, -hz + 0.25f), f.P(-0.15f, 1.6f, -hz + 0.05f), 5, 0.025f, 0.025f);
        float ridgeY = Hw + 1.0f, eaveY = Hw - 0.05f, oh = 0.45f;
        const float Th = 0.24f;   // 이엉 두께
        foreach (float sz in new[] { -1f, 1f })
        {
            Vector3 e0 = f.P(-hx - oh, eaveY, sz * (hz + oh)), r0 = f.P(-hx - oh, ridgeY, 0f);
            Vector3 along = f.R * (W + oh * 2f), slope = r0 - e0;
            Vector3 upN = Vector3.Cross(along, slope).normalized; if (upN.y < 0f) upN = -upN;
            // 윗면 — 처마에서 용마루까지 두 마디로 가운데가 불룩 (한국 초가 곁채 · 장독대 027)
            Vector3 bulge = upN * 0.14f;
            Vector3 m0 = e0 + slope * 0.5f + bulge;
            k.TiledQuad(G.Solid, M.Thatch, e0 + upN * Th, along, m0 - e0, upN);
            Vector3 up2 = Vector3.Cross(along, (e0 + slope) - m0).normalized; if (up2.y < 0f) up2 = -up2;
            k.TiledQuad(G.Solid, M.Thatch, m0 + upN * Th, along, (e0 + slope) - m0, up2);
            k.Poly(G.Solid, M.Thatch, new[] { e0, e0 + along, e0 + along + slope, e0 + slope }, along, null, -upN);
            foreach (float t in new[] { 0f, 1f })
                k.Poly(G.Solid, M.Thatch, new[] { e0 + along * t, e0 + along * t + upN * Th, m0 + along * t + upN * Th, e0 + along * t + slope + upN * Th, e0 + along * t + slope }, slope, null, f.R * (t < 0.5f ? -1f : 1f));
            k.Prism(G.Solid, M.Thatch, e0 + upN * (Th * 0.5f) - f.R * 0.05f, e0 + along + upN * (Th * 0.5f) + f.R * 0.05f, 6, Th * 0.62f, Th * 0.62f, M.Thatch, 0f, 0.3f, 0.06f);
            // 새끼 그물 — 세로(처마 → 용마루) · 가로 두 줄
            for (float x = 0.35f; x < W + oh * 2f; x += 0.75f)
                k.Tube(G.Solid, M.Rope, new[] { e0 + f.R * x + upN * (Th + 0.03f), m0 + f.R * x + upN * (Th + 0.03f), e0 + slope + f.R * x + up2 * (Th + 0.03f) }, 0.02f, 3);
            foreach (float t in new[] { 0.3f, 0.72f })
            {
                Vector3 q0 = t < 0.5f ? Vector3.Lerp(e0, m0, t * 2f) + upN * (Th + 0.03f) : Vector3.Lerp(m0, e0 + slope, t * 2f - 1f) + up2 * (Th + 0.03f);
                k.Tube(G.Solid, M.Rope, new[] { q0, q0 + along }, 0.02f, 3);
            }
        }
        k.Prism(G.Solid, M.ThatchDark, f.P(-hx - oh - 0.1f, ridgeY + 0.22f, 0f), f.P(hx + oh + 0.1f, ridgeY + 0.22f, 0f), 8, 0.22f, 0.22f, M.ThatchDark, 0f, 0.2f, 0.05f);
        foreach (float sx in new[] { -1f, 1f })
            k.Poly(G.Solid, M.WallEarth, new[] { f.P(sx * hx, Hw, -hz), f.P(sx * hx, Hw, hz), f.P(sx * hx, ridgeY - 0.05f, 0f) }, Vector3.up, f.O + Vector3.up * Hw);
    }

    /// <summary>뒷간 (참고 마을_뒷간 em_001 · 사진(1960년대)) — 막돌 쌓은 세 벽(1.3m) · 앞 한쪽 짧은 벽과 세로 싸리 엮음 문 · 둥글고 처진 초가 덩이 · 꼭지 묶음.</summary>
    public static void Outhouse(PropKit k, Vector2 p, float yaw)
    {
        k.Seed(p, 28);
        var f = new Frame(V(p), yaw);
        const float Hx = 0.8f, Hz = 0.7f, Hh = 1.3f;
        void Wall(Vector3 a, Vector3 b)
        {
            float len = Vector3.Distance(a, b); Vector3 d = (b - a) / len;
            float y = 0f;
            for (int course = 0; y < Hh - 0.05f; course++)
            {
                float hh = k.F(0.17f, 0.24f), s = course % 2 == 0 ? 0f : k.F(0.1f, 0.18f);
                while (s < len - 0.04f)
                {
                    float l = Mathf.Min(k.F(0.22f, 0.4f), len - s);
                    k.Box(G.Solid, k.Chance(0.25f) ? M.StoneMoss : M.Stone, a + d * (s + l * 0.5f) + Vector3.up * (y + hh * 0.5f), new Vector3(0.3f, hh, l - 0.02f), Quaternion.LookRotation(d) * Quaternion.Euler(k.F(-4f, 4f), k.F(-5f, 5f), k.F(-4f, 4f)), 0f, Vector3.forward, 0.03f, true, null, k.F(0f, 99f));
                    s += l;
                }
                y += hh * 0.95f;
            }
        }
        Wall(f.P(-Hx, 0f, Hz), f.P(Hx, 0f, Hz));
        Wall(f.P(-Hx, 0f, -Hz), f.P(-Hx, 0f, Hz));
        Wall(f.P(Hx, 0f, -Hz), f.P(Hx, 0f, Hz));
        Wall(f.P(Hx - 0.45f, 0f, -Hz), f.P(Hx, 0f, -Hz));
        // 싸리 엮음 문 — 세로 결, 조금 열려 비스듬히
        Vector3 d0 = f.P(-Hx + 0.12f, 0.05f, -Hz - 0.05f), d1 = f.P(Hx - 0.5f, 0.05f, -Hz - 0.2f);
        k.Poly(G.Solid, M.Wattle, new[] { d0, d1, d1 + Vector3.up * 1.15f, d0 + Vector3.up * 1.15f }, Vector3.up, f.O + Vector3.up * 0.6f);
        k.Poly(G.Solid, M.Iron, new[] { f.P(-Hx + 0.13f, 0.04f, -Hz + 0.03f), f.P(Hx - 0.46f, 0.04f, -Hz + 0.03f), f.P(Hx - 0.46f, 1.15f, -Hz + 0.03f), f.P(-Hx + 0.13f, 1.15f, -Hz + 0.03f) }, Vector3.up, f.O + Vector3.up * 0.6f);   // 문 안 어둠
        // 둥글고 처진 초가 덩이
        k.Lathe(G.Solid, M.Thatch, f.P(0f, Hh - 0.12f, 0f), new[] { new Vector2(1.22f, -0.12f), new Vector2(1.2f, 0.06f), new Vector2(0.98f, 0.28f), new Vector2(0.62f, 0.48f), new Vector2(0.22f, 0.6f), new Vector2(0.05f, 0.63f) }, 12, f.Fw, 0f, false, null, 0.05f);
        k.Lathe(G.Solid, M.ThatchDark, f.P(0f, Hh + 0.48f, 0f), new[] { new Vector2(0.12f, 0f), new Vector2(0.14f, 0.08f), new Vector2(0.03f, 0.24f) }, 6, Vector3.forward, 0f);
        k.Lathe(G.Solid, M.Rope, f.P(0f, Hh + 0.2f, 0f), new[] { new Vector2(0.9f, 0f), new Vector2(0.88f, 0.03f) }, 12, Vector3.forward, 0f);
    }


    /// <summary>
    /// 돌담 한 줄 — pts 를 따라: 흙 속(흙빛 띠가 돌 틈 · 켜 사이로 보인다) 양쪽 낯에 크기 제각각 막돌 두 켜(아래 켜 크게),
    /// 위는 넓적한 갓돌 · 흙 · 풀. 높이 0.85m. 돌은 모서리 없는 들쭉날쭉 상자(폰 — 미터당 세모 약 100).
    /// </summary>
    public static void StoneWall(PropKit k, IList<Vector2> pts)
    {
        if (pts.Count < 2) return;
        k.Seed(pts[0] + pts[pts.Count - 1], 29);
        var path = new List<Vector3>(); var side = new List<Vector3>();
        for (int i = 0; i < pts.Count; i++)
        {
            Vector2 d = (pts[Mathf.Min(pts.Count - 1, i + 1)] - pts[Mathf.Max(0, i - 1)]).normalized;
            path.Add(V(pts[i])); side.Add(new Vector3(-d.y, 0f, d.x));
        }
        Vector2[] prof = { new(-0.29f, 0f), new(-0.25f, 0.74f), new(0f, 0.84f), new(0.25f, 0.74f), new(0.29f, 0f) };
        k.Loft(G.Solid, path, side, prof, new[] { M.WallEarth, M.WallCap, M.WallCap, M.WallEarth });
        float[] cy = { 0.18f, 0.5f }, ch = { 0.34f, 0.25f };
        for (int i = 0; i + 1 < path.Count; i++)
        {
            Vector3 a = path[i], b = path[i + 1];
            float len = Vector3.Distance(a, b);
            Vector3 d = (b - a) / Mathf.Max(1e-4f, len);
            Vector3 sd = Vector3.Cross(Vector3.up, d);
            foreach (float s in new[] { -1f, 1f })
                for (int c = 0; c < 2; c++)
                {
                    float t = c == 0 ? k.F(0f, 0.15f) : k.F(0.2f, 0.4f);
                    while (t < len)
                    {
                        float l = Mathf.Min(c == 0 ? k.F(0.55f, 0.95f) : k.F(0.4f, 0.7f), len - t + 0.1f);
                        float hh = ch[c] * k.F(0.75f, 1.12f);
                        Vector3 q = a + d * (t + l * 0.5f) + sd * s * (0.25f - c * 0.03f + k.F(-0.02f, 0.03f)) + Vector3.up * (cy[c] + k.F(-0.025f, 0.02f));
                        M m = k.Chance(c == 0 ? 0.35f : 0.2f) ? M.StoneMoss : M.Stone;
                        if (c == 1 && k.Chance(0.25f)) { t += l; continue; }   // 윗켜 돌 빠진 자리 — 흙 속이 보인다
                        k.Box(G.Solid, m, q, new Vector3(0.22f, hh, l - 0.045f), Quaternion.LookRotation(d) * Quaternion.Euler(k.F(-7f, 7f), k.F(-8f, 8f), k.F(-6f, 6f)), 0f, Vector3.forward, 0.05f, true, null, k.F(0f, 99f), null, -sd * s);
                        t += l;
                    }
                }
            for (float t = k.F(0f, 0.2f); t < len; t += k.F(0.7f, 0.95f))
                k.Box(G.Solid, k.Chance(0.35f) ? M.StoneMoss : M.Stone, a + d * t + Vector3.up * 0.8f + sd * k.F(-0.05f, 0.05f), new Vector3(k.F(0.55f, 0.7f), 0.09f, k.F(0.45f, 0.62f)), Quaternion.LookRotation(d) * Quaternion.Euler(k.F(-5f, 5f), k.F(-12f, 12f), k.F(-5f, 5f)), 0f, Vector3.right, 0.035f, true, null, k.F(0f, 99f));
            if (k.Chance(0.55f)) k.Card(G.Fine, M.CardGrass, Cell(M.CardGrass, k.I(0, 16)), a + d * k.F(0f, len) + Vector3.up * 0.84f, CamYaw(k), k.F(0.7f, 1.0f), 1);
        }
    }

    // ══ 자연 ═══════════════════════════════════════════════════

    /// <summary>덤불 — 크기 · 빛깔이 다른 잎 덩이 둘 ~ 다섯이 엉긴 무리 · 밑동 풀.</summary>
    public static void Shrub(PropKit k, Vector2 p, float r, bool dry, int salt)
    {
        k.Seed(p, 30 + salt);
        M m = dry ? M.LeavesDry : (k.Chance(0.3f) ? M.LeavesDry : M.Leaves);
        int n = r > 1.0f ? k.I(6, 9) : k.I(4, 6);
        float yawMain = k.F(0f, 360f);
        for (int i = 0; i < n; i++)
        {
            // 결정 2-172 — 바닷가 덤불(바닷가_덤불 027 · 035 · 050): 덩이가 서로 녹아 붙고 바람에 눌려 윗면이 낮고 평평하다
            float a = k.F(0f, Mathf.PI * 2f), d = i == 0 ? 0f : r * k.F(0.3f, 0.55f);
            float rr = r * (i == 0 ? k.F(0.75f, 0.9f) : k.F(0.38f, 0.6f));
            float hh = rr * k.F(0.42f, 0.58f);
            Vector3 q = V(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d, hh * 0.3f);
            k.Lump(G.Solid, i == n - 1 && k.Chance(0.5f) ? (m == M.Leaves ? M.LeavesDry : M.Leaves) : m, q, new Vector3(rr * 1.25f, hh, rr * k.F(0.9f, 1.2f)), yawMain + k.F(-30f, 30f), i == 0 && r >= 1.15f ? 1 : 0, i == 0 ? 0.34f : 0.2f, 0.3f);
        }
        int g = k.I(1, 4);
        for (int i = 0; i < g; i++)
        {
            float a = k.F(0f, Mathf.PI * 2f);
            k.Card(G.Fine, M.CardGrass, Cell(M.CardGrass, k.I(0, 16)), V(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * k.F(0.7f, 1.0f)), CamYaw(k), k.F(0.9f, 1.2f), 1);
        }
        // 겉의 작은 잎 뭉치 — 덩이 테두리가 공처럼 매끈하지 않게
        int tw = k.I(0, 3);
        for (int i = 0; i < tw; i++)
        {
            float a = k.F(0f, Mathf.PI * 2f), d = r * k.F(0.45f, 0.7f), q = r * k.F(0.22f, 0.34f);
            k.Lump(G.Solid, m, V(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d, q * 0.45f + r * k.F(0.02f, 0.15f)), new Vector3(q * 1.2f, q, q), k.F(0f, 360f), 0, 0.2f, 0.4f);
        }
    }

    /// <summary>
    /// 풀 무더기 (참고 바닷가_풀) — 밑동이 한 점에 모여 위로 분수처럼 벌어진 터석 한두 덩이. 판마다 바깥으로 조금씩 기운다.
    /// </summary>
    public static void GrassClump(PropKit k, Vector2 p, float sx, float sz, int salt)
    {
        k.Seed(p, 31 + salt);
        int clumps = sx * sz > 0.9f ? 2 : 1;
        for (int c = 0; c < clumps; c++)
        {
            Vector2 cp = p + (c == 0 ? Vector2.zero : new Vector2(k.F(-sx, sx), k.F(-sz, sz)) * 0.4f);
            int n = k.I(5, 8);
            float sc = c == 0 ? k.F(1.15f, 1.4f) : k.F(0.85f, 1.05f);
            for (int i = 0; i < n; i++)
            {
                float a = (i + k.F(-0.3f, 0.3f)) / n * 360f;
                Vector2 o = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * k.F(0.03f, 0.1f);
                k.Card(G.Fine, M.CardGrass, Cell(M.CardGrass, k.I(0, 16)), V(cp + o), a - 90f, sc * k.F(0.85f, 1.1f), 1, k.F(0.15f, 0.32f));   // yaw - 90 → 판이 밑동에서 바깥으로 기운다
            }
        }
    }

    /// <summary>
    /// 바닷가 바위 (참고 바닷가_바위 000 부산 · 004 · 018 · 026) — 낮고 넓적한 모난 바위 턱. 수평 켜가 계단처럼 두세 켜 겹치고,
    /// 윗면은 맨돌(밝은 회색), 물 닿는 밑동 0.15m 는 젖어 검다 · 곁에 물에 씻긴 자갈 · 틈에 풀.
    /// </summary>
    public static void CoastRock(PropKit k, Vector2 p, Vector3 size, int salt)
    {
        k.Seed(p, 32 + salt);
        float yaw = k.F(0f, 360f);
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        // 아래 켜 — 가장 넓고 낮다, 위 켜는 한쪽으로 물러나 계단꼴. 켜마다 모난 돌(면 평평 · 마디로 끊긴 옆면)
        int layers = size.x >= 0.85f ? 3 : 2;
        float y = 0f;
        for (int i = 0; i < layers; i++)
        {
            float sh = 1f - i * 0.24f;
            float hh = size.y * k.F(0.55f, 0.7f) * (i == 0 ? 1.2f : 1f);
            Vector3 off = q * new Vector3(k.F(-0.15f, 0.15f) * size.x * i, 0f, k.F(0.08f, 0.2f) * size.z * i);
            k.Rock(G.Solid, M.Stone, V(p) + off + Vector3.up * y, new Vector3(size.x * 1.45f * sh, hh * 1.6f, size.z * 1.25f * sh), yaw + k.F(-20f, 20f), 1, 0.14f, i == 0 ? 0.35f : 0.12f, 0.14f);
            y += hh * (i == 0 ? 0.62f : 0.8f);
        }
        k.Rock(G.Solid, M.StoneWet, V(p), new Vector3(size.x * 1.35f, 0.3f, size.z * 1.2f), yaw, 0, 0.12f, 0.55f);   // 젖은 밑동 띠
        int n = k.I(2, 5);
        for (int i = 0; i < n; i++)
        {
            float a = k.F(0f, Mathf.PI * 2f), s = size.x * k.F(0.12f, 0.24f);
            k.Rock(G.Solid, M.StoneWet, V(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * size.x * k.F(0.75f, 1.05f)), new Vector3(s, s * 0.55f, s * 0.85f), k.F(0f, 360f), 0, 0.15f, 0.4f);
        }
        if (k.Chance(0.6f)) k.Card(G.Fine, M.CardGrass, Cell(M.CardGrass, k.I(0, 16)), V(p + new Vector2(size.x * 0.5f, -size.z * 0.35f), y * 0.6f), CamYaw(k), 0.9f, 1);
    }

    /// <summary>갈대 한 포기 (키 hgt m) — 이삭 달린 줄기 카드 십자.</summary>
    public static void Reed(PropKit k, Vector3 at, float hgt, int salt)
    {
        k.Seed(new Vector2(at.x, at.z), 33 + salt);
        int col = hgt < 0.8f ? 0 : hgt < 1.0f ? 1 : 2;
        float content = new[] { 30f, 38f, 44f }[col] / Ppm;
        k.Card(G.Fine, M.CardReed, Cell(M.CardReed, col), at, k.F(0f, 180f), hgt * 1.35f / content, 2, k.F(-0.08f, 0.08f));
    }

    /// <summary>
    /// 갈대밭 한 덩이 (참고 물_갈대 001 · 015 · 024 · 029 · 032) — 줄기 카드 18 ~ 26장을 길쭉한 덩이로 빽빽이. 가운데가 높고 가장자리가 낮아
    /// 윗선은 고르게 둥글고, 물 쪽(water 가 음수 = 물 안쪽) 끝은 둥근 덩이로 물에 들어선다. 키 1.1 ~ 1.7m.
    /// </summary>
    public static void ReedBed(PropKit k, Vector2 p, float water)
    {
        k.Seed(p, 33);
        float yaw = k.F(0f, Mathf.PI), ax = k.F(1.0f, 1.5f), az = k.F(0.55f, 0.8f);
        Vector2 u = new(Mathf.Cos(yaw), Mathf.Sin(yaw)), v = new(-u.y, u.x);
        int n = k.I(34, 46);
        for (int i = 0; i < n; i++)
        {
            float r = Mathf.Sqrt(k.F(0f, 1f)), a = k.F(0f, Mathf.PI * 2f);
            Vector2 o = p + u * (Mathf.Cos(a) * r * ax) + v * (Mathf.Sin(a) * r * az);
            float hgt = Mathf.Lerp(1.7f, 1.1f, r * r) * k.F(0.9f, 1.05f);
            int col = hgt < 1.25f ? 1 : 2;
            float content = new[] { 30f, 38f, 44f }[col] / Ppm;
            k.Card(G.Fine, M.CardReed, Cell(M.CardReed, col), V(o, -0.05f), CamYaw(k), hgt / content, 1, k.F(-0.06f, 0.12f));
        }
    }

    // ══ 길가 소품 ═══════════════════════════════════════════════

    /// <summary>고추 말리는 자리 (참고 길가_고추말리기 — 한국 사진에 매단 시렁은 없다) — 비스듬히 겹친 멍석 두 장에 고추 · 곁에 둥근 채반 둘 셋.</summary>
    public static void PepperRack(PropKit k, Vector2 p, float yaw)
    {
        k.Seed(p, 34);
        var f = new Frame(V(p), yaw);
        k.Box(G.Solid, M.Mat, f.P(0f, 0.02f, 0f), new Vector3(1.2f, 0.035f, 1.9f), f.Q, 0f, Vector3.forward, 0f, true, M.PepperMat);
        k.Box(G.Solid, M.Mat, f.P(0.75f, 0.045f, 0.35f), new Vector3(1.1f, 0.035f, 1.7f), f.Q * Quaternion.Euler(0f, k.F(14f, 26f), 0f), 0f, Vector3.forward, 0f, true, M.PepperMat);
        k.Prism(G.Solid, M.Mat, f.P(-0.6f, 0.07f, 0.95f), f.P(0.6f, 0.07f, 0.95f), 7, 0.07f, 0.07f, M.Mat);
        int n = k.I(2, 4);
        for (int i = 0; i < n; i++)
            Sieve(k, f.P(-1.0f + k.F(-0.1f, 0.1f), 0f, -0.6f + i * 0.62f), k.F(0.27f, 0.33f));
    }


    /// <summary>
    /// 장작 더미 (참고 길가_장작더미 — 해외 · 모양만) — 짧게 쪼갠 토막을 마구리가 앞을 보게 쌓은 곧은 벽 꼴(길이 1.5 ~ 1.9 · 높이 0.9 ~ 1.2 · 깊이 0.42),
    /// 앞 · 뒤 면은 마구리 모자이크, 양 끝은 토막을 우물 정(井) 자로 엇걸어 받치고, 윗면은 거적을 덮어 돌로 눌렀다.
    /// </summary>
    public static void Firewood(PropKit k, Vector2 p, float yaw)
    {
        k.Seed(p, 35);
        var f = new Frame(V(p), yaw);
        float L = k.F(1.5f, 1.9f), H = k.F(0.9f, 1.2f);
        const float Dp = 0.42f;
        k.Box(G.Solid, M.WoodpileEnds, f.P(0f, H * 0.5f, 0f), new Vector3(L, H, Dp), f.Q * Quaternion.Euler(0f, 0f, k.F(-1f, 1f)), 0.03f, Vector3.right, 0.02f, true, null, k.F(0f, 99f));
        // 양 끝 井 자 받침 — 토막을 켜마다 엇갈려
        foreach (float sx in new[] { -1f, 1f })
            for (float y = 0.06f; y < H; y += 0.12f)
            {
                bool across = Mathf.RoundToInt(y / 0.12f) % 2 == 0;
                for (int j = -1; j <= 1; j += 2)
                {
                    Vector3 a = across ? f.P(sx * (L * 0.5f + 0.06f) + j * 0.13f, y, -Dp * 0.55f) : f.P(sx * (L * 0.5f - 0.1f), y, j * 0.15f);
                    Vector3 b = across ? f.P(sx * (L * 0.5f + 0.06f) + j * 0.13f, y, Dp * 0.55f) : f.P(sx * (L * 0.5f + 0.22f), y, j * 0.15f);
                    k.Prism(G.Solid, M.Bark, a, b, 5, 0.06f, 0.06f, M.LogEnd, 0f, k.F(0f, 3f));
                }
            }
        // 덮개 거적 · 누름돌
        k.Box(G.Solid, M.Mat, f.P(0f, H + 0.03f, 0f), new Vector3(L + 0.5f, 0.05f, Dp + 0.22f), f.Q * Quaternion.Euler(k.F(-3f, 3f), k.F(-3f, 3f), 0f), 0.02f, Vector3.right, 0.02f, false, null, k.F(0f, 99f));
        for (int i = 0; i < 2; i++)
            k.Rock(G.Solid, M.Stone, f.P((i - 0.5f) * L * 0.6f, H + 0.06f, 0f), new Vector3(0.2f, 0.13f, 0.17f), k.F(0f, 360f), 0, 0.2f, 0.15f);
    }


    /// <summary>바구니 — 결어 만든 둥근 바구니 · 두꺼운 테 · 담긴 배추 몇.</summary>
    public static void Basket(PropKit k, Vector3 at, float s = 1f)
    {
        k.Lathe(G.Solid, M.StrawBundle, at, new[] { new Vector2(0.17f * s, 0f), new Vector2(0.25f * s, 0.06f * s), new Vector2(0.31f * s, 0.2f * s), new Vector2(0.33f * s, 0.27f * s), new Vector2(0.36f * s, 0.29f * s), new Vector2(0.33f * s, 0.31f * s) }, 10, Vector3.forward, 0f);
        k.Poly(G.Solid, M.Mat, Circle(at + Vector3.up * 0.04f * s, 0.2f * s, 10), Vector3.right, null, Vector3.up);
        for (int i = 0; i < 3; i++)
            k.Lump(G.Solid, M.Leaves, at + new Vector3(k.F(-0.1f, 0.1f) * s, 0.24f * s, k.F(-0.1f, 0.1f) * s), Vector3.one * 0.22f * s, k.F(0f, 360f), 0, 0.15f);
    }

    /// <summary>
    /// 평상 — 마당에 두는 낮은 나무 마루 (2.2 × 1.5m · 높이 0.42m — 지금 평상 그림과 같은 크기). 굵은 테 넷 · 다리 여섯(긴 쪽 셋씩) · 아래 가로대 ·
    /// 긴 쪽으로 깐 마루널(틈 1cm, 널마다 빛 조금씩 다름) · 반쯤 펴 둔 돗자리. yaw 0 = 긴 쪽이 x(동서).
    /// </summary>
    public static void Pyeongsang(PropKit k, Vector2 p, float yaw)
    {
        const float L = 2.2f, W = 1.5f, H = 0.42f, rail = 0.09f, leg = 0.085f;
        var f = new Frame(new Vector3(p.x, 0f, p.y), yaw);
        // 다리 — 긴 쪽 셋씩
        foreach (float sz in new[] { -1f, 1f })
            foreach (float tx in new[] { -1f, 0f, 1f })
                k.Box(G.Solid, M.WoodDark, f.P(tx * (L * 0.5f - leg * 0.7f), (H - rail) * 0.5f, sz * (W * 0.5f - leg * 0.7f)), new Vector3(leg, H - rail, leg), f.Q, 0.008f, Vector3.up);
        // 아래 가로대 — 짧은 쪽 다리끼리 (발목 높이)
        foreach (float tx in new[] { -1f, 1f })
            k.Box(G.Solid, M.WoodDark, f.P(tx * (L * 0.5f - leg * 0.7f), 0.12f, 0f), new Vector3(0.05f, 0.05f, W - leg * 1.4f), f.Q, 0.006f, Vector3.forward);
        // 테 — 긴 쪽 둘 · 짧은 쪽 둘, 마루널보다 짙은 나무 (마루널보다 1cm 높게 올라와 귀가 보인다)
        foreach (float sz in new[] { -1f, 1f })
            k.Box(G.Solid, M.WoodDark, f.P(0f, H - rail * 0.5f + 0.01f, sz * (W * 0.5f - rail * 0.5f)), new Vector3(L, rail, rail), f.Q, 0.012f, Vector3.right);
        foreach (float sx in new[] { -1f, 1f })
            k.Box(G.Solid, M.WoodDark, f.P(sx * (L * 0.5f - rail * 0.5f), H - rail * 0.5f + 0.01f, 0f), new Vector3(rail, rail, W - rail * 2f), f.Q, 0.012f, Vector3.forward);
        // 마루널 — 긴 쪽으로 일곱 장, 짙은 나무 (옅은 널은 바래 보이고 못 자국 점무늬가 어색했다 — 12-03 비교 시트)
        const int n = 7;
        float inner = W - rail * 2f, bw = inner / n;
        for (int i = 0; i < n; i++)
        {
            float z = -inner * 0.5f + bw * (i + 0.5f);
            k.Box(G.Solid, k.Chance(0.3f) ? M.PlankWet : M.WoodDark, f.P(0f, H - 0.02f, z), new Vector3(L - rail * 2f, 0.035f, bw - 0.012f), f.Q * Quaternion.Euler(0f, k.F(-0.4f, 0.4f), 0f), 0.006f, Vector3.right);
        }
        // 돗자리 — 한쪽 2/3 쯤 펴 둠 (지금 평상 그림처럼)
        k.Box(G.Solid, M.Mat, f.P(L * 0.12f, H + 0.004f, 0f), new Vector3(L * 0.58f, 0.01f, inner * 0.92f), f.Q * Quaternion.Euler(0f, 2f, 0f), 0f, Vector3.right);
    }

    /// <summary>궤짝 — 널 상자에 귀 띠 · 뚜껑 널.</summary>
    public static void Crate(PropKit k, Vector3 at, float yaw, float s)
    {
        var f = new Frame(at, yaw);
        k.Box(G.Solid, M.Plank, f.P(0f, s * 0.45f, 0f), new Vector3(s, s * 0.9f, s * 0.8f), f.Q, 0.02f, Vector3.right);
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                k.Box(G.Solid, M.WoodDark, f.P(sx * s * 0.48f, s * 0.46f, sz * s * 0.38f), new Vector3(0.07f, s * 0.92f, 0.07f), f.Q, 0.01f, Vector3.up);
        for (int i = 0; i < 3; i++)
            k.Box(G.Solid, M.PlankWarm, f.P(0f, s * 0.92f, (i - 1) * s * 0.27f), new Vector3(s * 1.04f, 0.04f, s * 0.25f), f.Q * Quaternion.Euler(0f, k.F(-2f, 2f), 0f), 0.008f, Vector3.right);
    }

    /// <summary>그물 시렁 — 기둥 둘 · 가름대 · 늘어진 그물.</summary>
    public static void NetRack(PropKit k, Vector2 p, float yaw)
    {
        k.Seed(p, 36);
        var f = new Frame(V(p), yaw);
        foreach (float sx in new[] { -1.15f, 1.15f })
            k.Prism(G.Solid, M.Bark, f.P(sx, -0.05f, 0f), f.P(sx + k.F(-0.04f, 0.04f), 1.4f, 0f), 6, 0.06f, 0.05f, M.LogEnd);
        k.Prism(G.Solid, M.Bark, f.P(-1.3f, 1.3f, 0f), f.P(1.3f, 1.3f, 0f), 6, 0.04f, 0.04f, M.LogEnd);
        Vector3 n = (f.Fw + Vector3.up * 0.3f).normalized;
        const float Sg = 0.12f;
        var pts = new[] { f.P(-1.05f, 1.28f, 0.01f), f.P(0f, 1.28f - Sg, 0.03f), f.P(1.05f, 1.28f, 0.01f), f.P(1.0f, 0.38f, 0.06f), f.P(0f, 0.28f, 0.08f), f.P(-1.0f, 0.38f, 0.06f) };
        var uv = new[] { new Vector2(0.5f, 39.5f), new Vector2(24f, 39.5f), new Vector2(47.5f, 39.5f), new Vector2(47.5f, 4.5f), new Vector2(24f, 4.5f), new Vector2(0.5f, 4.5f) };
        k.Raw(G.Solid, M.Net, pts, new[] { n, n, n, n, n, n }, uv, new[] { 0, 1, 4, 0, 4, 5, 1, 2, 3, 1, 3, 4 });
    }

    /// <summary>야영 불 자리 — 둥글게 놓은 돌 여덟 · 숯이 된 장작 셋 · 재.</summary>
    public static void FireRing(PropKit k, Vector2 p)
    {
        k.Seed(p, 37);
        for (int i = 0; i < 8; i++)
        {
            float a = (i + k.F(-0.15f, 0.15f)) / 8f * Mathf.PI * 2f, s = k.F(0.22f, 0.32f);
            k.Rock(G.Solid, M.Stone, V(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.85f), new Vector3(s, s * 0.65f, s * 0.85f), k.F(0f, 360f), 1, 0.2f, 0.35f);
        }
        k.Poly(G.Solid, M.Iron, Circle(V(p, 0.03f), 0.6f, 10), Vector3.right, null, Vector3.up);
        for (int i = 0; i < 3; i++)
        {
            float a = i / 3f * Mathf.PI * 2f + k.F(-0.3f, 0.3f);
            var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            k.Prism(G.Solid, M.Iron, V(p, 0.05f) + d * 0.55f, V(p, 0.2f) - d * 0.08f, 5, 0.06f, 0.045f, M.Iron);
        }
    }

    /// <summary>통나무 걸상 — 껍질 통나무(마구리 · 곁가지 그루터기).</summary>
    public static void LogSeat(PropKit k, Vector2 p, float yaw)
    {
        k.Seed(p, 38);
        var f = new Frame(V(p), yaw);
        float r = k.F(0.17f, 0.22f);
        Vector3 a = f.P(-0.85f, r, 0f), b = f.P(0.85f, r * 0.95f, 0f);
        k.Prism(G.Solid, M.Bark, a, b, 8, r, r * 0.92f, M.LogEnd, 0f, k.F(0f, 1f), 0.04f);
        k.Prism(G.Solid, M.LogEnd, a + (a - b).normalized * 0.001f, a, 8, r, r, M.LogEnd);
        k.Prism(G.Solid, M.Bark, f.P(0.2f, r * 1.6f, 0.05f), f.P(0.25f, r * 2.1f, 0.12f), 5, 0.05f, 0.04f, M.LogEnd);
    }

    /// <summary>움막 (참고 야영_움막 원두막 옛 사진 · 마을_뒷간 사진(1960년대) 둥근 초가) — 땅에 닿는 둥근 고깔 초가 덩이 · 앞 작은 입구(어둠) · 위에 얹은 가지 · 새끼 테.</summary>
    public static void LeanTo(PropKit k, Vector2 p, float yaw)
    {
        k.Seed(p, 39);
        var f = new Frame(V(p), yaw);
        k.Lathe(G.Solid, M.Thatch, f.O, new[] { new Vector2(1.25f, -0.05f), new Vector2(1.2f, 0.25f), new Vector2(0.98f, 0.75f), new Vector2(0.62f, 1.25f), new Vector2(0.24f, 1.68f), new Vector2(0.04f, 1.85f) }, 12, f.Fw, 0f, false, null, 0.06f);
        k.Lathe(G.Solid, M.ThatchDark, f.O + Vector3.up * 1.78f, new[] { new Vector2(0.12f, 0f), new Vector2(0.14f, 0.08f), new Vector2(0.03f, 0.28f) }, 6, Vector3.forward, 0f);
        foreach (float y in new[] { 0.55f, 1.15f })
        {
            float r = y < 1f ? 1.1f : 0.68f;
            k.Lathe(G.Solid, M.Rope, f.O + Vector3.up * y, new[] { new Vector2(r + 0.04f, 0f), new Vector2(r + 0.02f, 0.035f) }, 12, Vector3.forward, 0f);
        }
        // 입구 — 앞 초가를 걷어 낸 어두운 구멍과 거적 한 장
        Vector3 e0 = f.P(-0.33f, 0.02f, 1.24f), e1 = f.P(0.33f, 0.02f, 1.24f), e2 = f.P(0.22f, 0.95f, 1.0f), e3 = f.P(-0.22f, 0.95f, 1.0f);
        k.Poly(G.Solid, M.Iron, new[] { e0, e1, e2, e3 }, Vector3.up, f.O + Vector3.up * 0.5f);
        k.Poly(G.Solid, M.Mat, new[] { f.P(0.33f, 0.02f, 1.26f), f.P(0.62f, 0.02f, 1.12f), f.P(0.42f, 0.9f, 0.95f), f.P(0.22f, 0.95f, 1.02f) }, Vector3.up, f.O + Vector3.up * 0.5f);
        for (int i = 0; i < 3; i++)   // 얹은 가지
        {
            float a = k.F(0f, Mathf.PI * 2f);
            var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            k.Prism(G.Solid, M.Bark, f.O + Vector3.up * 1.75f + d * 0.05f, f.O + Vector3.up * 0.35f + d * 1.25f, 4, 0.035f, 0.03f, M.LogEnd);
        }
    }


    /// <summary>
    /// 감나무 (참고 마을_감나무 000 · 001 하회마을 · 해외 같은 종) — 짧고 검은 굵은 줄기에서 굵은 가지 넷 다섯이 비스듬히 뻗고 꺾인 잔가지,
    /// 성긴 잎 덩이(사이로 가지가 보인다) · 작고 많은 주황 감(30 ~ 45)이 수관 겉과 가지 끝에. 키 약 5m.
    /// </summary>
    public static void PersimmonTree(PropKit k, Vector2 p)
    {
        k.Seed(p, 40);
        Vector3 b = V(p), lean = new(k.F(-0.2f, 0.2f), 0f, k.F(-0.2f, 0.2f));
        Vector3 fork = b + Vector3.up * 1.4f + lean;
        k.Prism(G.Solid, M.Bark, b, fork, 7, 0.3f, 0.21f, null, 0f, 0f, 0.12f);
        var lumps = new List<(Vector3 c, Vector3 s)>();
        int nb = k.I(4, 6);
        for (int i = 0; i < nb; i++)
        {
            float a = (i + k.F(-0.3f, 0.3f)) / nb * Mathf.PI * 2f;
            var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Vector3 mid = fork + d * k.F(0.7f, 1.0f) + Vector3.up * k.F(0.9f, 1.3f);
            Vector3 tip = mid + (d * 0.6f + Vector3.up * 0.7f).normalized * k.F(0.9f, 1.3f) + new Vector3(k.F(-0.3f, 0.3f), 0f, k.F(-0.3f, 0.3f));
            k.Prism(G.Solid, M.Bark, fork, mid, 5, 0.13f, 0.09f);
            k.Prism(G.Solid, M.Bark, mid, tip, 5, 0.09f, 0.035f);
            Vector3 twig = mid + (d * 0.9f + Vector3.up * 0.2f + Vector3.Cross(d, Vector3.up) * k.F(-0.6f, 0.6f)).normalized * k.F(0.6f, 0.9f);
            k.Prism(G.Solid, M.Bark, mid, twig, 4, 0.05f, 0.02f);
            float rr = k.F(0.6f, 0.85f);
            lumps.Add((tip + Vector3.up * 0.1f, new Vector3(rr * 1.4f, rr * 0.85f, rr * 1.3f)));
            lumps.Add((Vector3.Lerp(mid, tip, 0.45f) + d * 0.25f + Vector3.up * 0.2f, new Vector3(rr * 1.1f, rr * 0.7f, rr * 1.05f)));   // 가지 따라 잇는 덩이 — 끊긴 덩이들이 종이 조각처럼 떠 보였다
            lumps.Add((twig, new Vector3(rr, rr * 0.7f, rr)));
        }
        lumps.Add((fork + Vector3.up * 2.6f, new Vector3(1.3f, 0.9f, 1.2f)));
        foreach (var (c, sz) in lumps)
            k.Lump(G.Solid, M.Persimmon, c, sz, k.F(0f, 360f), 1, 0.42f, 0.45f);
        int fruits = k.I(30, 46);
        for (int i = 0; i < fruits; i++)
        {
            var (c, sz) = lumps[k.I(0, lumps.Count)];
            Vector3 d = new Vector3(k.F(-1f, 1f), k.F(-0.5f, 0.6f), k.F(-1f, 1f)).normalized;
            k.Lump(G.Solid, M.Fruit, c + Vector3.Scale(d, sz * 0.5f) * 1.02f, new Vector3(0.15f, 0.14f, 0.15f), 0f, 0, 0.05f);
        }
    }
}
