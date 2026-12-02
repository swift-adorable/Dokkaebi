using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 【소굴 3D — 깎은 돌 · 초가 · 곳간】 (2026-11-25 · 결정 2-167 ⑪)
///   · 깎은 돌 상자(ChamferBox) — 모서리를 깎고 꼭짓점을 조금씩 흔들어 손으로 다듬은 돌처럼 (매끈한 회색 상자 대신)
///   · 돌 지붕(StoneRoof) — 비각 · 석등 옥개석처럼 오목하게 휘고 네 귀가 들린다, 앞 비탈에 기왓골 새김
///   · 석등 — 지대석 · 하대석(엎은 연꽃) · 팔모 간주석(마디) · 상대석(핀 연꽃) · 화사석(네 면 창, 빛 받지 않는 등 빛) · 팔모 옥개석(귀 들림) · 상륜(노반 · 복발 · 보주)
///   · 초가 지붕(ThatchRoof) — 둥글게 부푼 이엉 · 처진 처마 말림 · 새끼줄 그물 · 용마름
///   · 곳간(StoreHouse) — 주춧돌 위 들린 마루 · 널벽 · 널문(빗장 · 자물쇠) · 초가 · 곁 항아리 · 자루
///   · 바닥 살림 3D 소품 — 땅을 뚫고 나온 뿌리 혹 · 얕은 뿌리 가닥 · 장작더미 · 앉는 통나무
/// </summary>
public static partial class BunkerHollowMesh
{
    // ── 도형 ─────────────────────────────────────────────

    private static float Hash(int a, int b, int c, int d, int e)
    {
        unchecked
        {
            uint h = 2166136261u;
            foreach (int v in new[] { a, b, c, d, e }) { h ^= (uint)v; h *= 16777619u; h ^= h >> 13; h *= 0x5bd1e995u; }
            return (h & 0xFFFFFF) / 16777216f;
        }
    }

    /// <summary>다각형 하나 — 바깥 법선 n, UV 는 법선에 맞춘 평면 투영(월드 미터 ÷ 타일).</summary>
    private static void Poly(Bag b, Vector3[] v, Vector3 n)
    {
        int i0 = b.V.Count;
        n = n.normalized;
        int ua, va;
        float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
        if (ay >= ax && ay >= az) { ua = 0; va = 2; } else if (ax >= az) { ua = 2; va = 1; } else { ua = 0; va = 1; }
        foreach (Vector3 p in v)
        {
            b.V.Add(p); b.N.Add(n);
            b.UV.Add(new Vector2(p[ua] / b.TileM, p[va] / b.TileM));
        }
        for (int k = 1; k + 1 < v.Length; k++) b.T.AddRange(new[] { i0, i0 + k, i0 + k + 1 });
    }

    /// <summary>
    /// 깎은 돌 상자 — 바닥 가운데 기준(c.y = 아랫면). 모서리를 e 만큼 깎고(빗면이 빛을 받아 모서리가 읽힌다),
    /// 꼭짓점마다 jitter 만큼 흔들어 손으로 다듬은 돌처럼. 같은 seed 면 늘 같은 모양.
    /// </summary>
    private static void ChamferBox(Bag b, Vector3 c, Vector3 size, float e, float jitter = 0.015f, int seed = 0)
    {
        Vector3 h = size * 0.5f, mid = c + Vector3.up * h.y;
        e = Mathf.Min(e, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.45f);
        Vector3 P(int sx, int sy, int sz, int face)
        {
            var p = new Vector3(sx * (face == 0 ? h.x : h.x - e), sy * (face == 1 ? h.y : h.y - e), sz * (face == 2 ? h.z : h.z - e));
            if (jitter > 0f)
                p += new Vector3((Hash(sx, sy, sz, 0, seed) - 0.5f) * 2f * jitter, (Hash(sx, sy, sz, 1, seed) - 0.5f) * jitter, (Hash(sx, sy, sz, 2, seed) - 0.5f) * 2f * jitter);
            return mid + p;
        }
        int[] S = { -1, 1 };
        // 면 여섯
        foreach (int s in S)
        {
            Poly(b, new[] { P(s, -1, -1, 0), P(s, 1, -1, 0), P(s, 1, 1, 0), P(s, -1, 1, 0) }, new Vector3(s, 0, 0));
            Poly(b, new[] { P(-1, s, -1, 1), P(1, s, -1, 1), P(1, s, 1, 1), P(-1, s, 1, 1) }, new Vector3(0, s, 0));
            Poly(b, new[] { P(-1, -1, s, 2), P(1, -1, s, 2), P(1, 1, s, 2), P(-1, 1, s, 2) }, new Vector3(0, 0, s));
        }
        // 빗면 열둘
        foreach (int a in S)
        foreach (int d in S)
        {
            Poly(b, new[] { P(a, d, -1, 0), P(a, d, 1, 0), P(a, d, 1, 1), P(a, d, -1, 1) }, new Vector3(a, d, 0));   // x · y 사이
            Poly(b, new[] { P(a, -1, d, 0), P(a, 1, d, 0), P(a, 1, d, 2), P(a, -1, d, 2) }, new Vector3(a, 0, d));   // x · z 사이
            Poly(b, new[] { P(-1, a, d, 1), P(1, a, d, 1), P(1, a, d, 2), P(-1, a, d, 2) }, new Vector3(0, a, d));   // y · z 사이
        }
        // 귀 여덟
        foreach (int sx in S) foreach (int sy in S) foreach (int sz in S)
            Poly(b, new[] { P(sx, sy, sz, 0), P(sx, sy, sz, 1), P(sx, sy, sz, 2) }, new Vector3(sx, sy, sz));
    }

    /// <summary>높이 격자 — f(u, v) 가 점(월드 · 부모 좌표)을 준다. 법선은 이웃 차이로(위를 보게).</summary>
    private static void Grid(Bag b, int nu, int nv, System.Func<float, float, Vector3> f)
    {
        int i0 = b.V.Count;
        for (int j = 0; j <= nv; j++)
        for (int i = 0; i <= nu; i++)
        {
            float u = i / (float)nu, v = j / (float)nv;
            Vector3 p = f(u, v);
            const float d = 0.01f;
            Vector3 du = f(Mathf.Min(1f, u + d), v) - f(Mathf.Max(0f, u - d), v);
            Vector3 dv = f(u, Mathf.Min(1f, v + d)) - f(u, Mathf.Max(0f, v - d));
            Vector3 n = Vector3.Cross(dv, du);
            if (n.sqrMagnitude < 1e-10f) n = Vector3.up;
            n.Normalize();
            if (n.y < 0f) n = -n;
            b.V.Add(p); b.N.Add(n);
            b.UV.Add(new Vector2(p.x / b.TileM, p.z / b.TileM));
        }
        for (int j = 0; j < nv; j++)
        for (int i = 0; i < nu; i++)
        {
            int a = i0 + j * (nu + 1) + i, c = a + 1, d = a + nu + 1, e = d + 1;
            b.T.AddRange(new[] { a, d, c, c, d, e });
        }
    }

    /// <summary>둘레 띠 — 가장자리 점들(닫힌 고리)에서 아래로 thick 만큼 내린 판 (지붕돌 · 초가 처마 두께).</summary>
    private static void Skirt(Bag b, List<Vector3> ring, float thick, Vector3 centre)
    {
        for (int k = 0; k < ring.Count; k++)
        {
            Vector3 a = ring[k], c = ring[(k + 1) % ring.Count];
            Vector3 n = (a + c) * 0.5f - centre; n.y = 0f;
            Poly(b, new[] { a, c, c + Vector3.down * thick, a + Vector3.down * thick }, n);
        }
    }

    /// <summary>
    /// 네모 돌 지붕(비각 · 돌문 옥개석) — 바닥 가운데 c(처마 밑면 높이), 반폭 hx · 반깊이 hz(용마루는 x 쪽), 오목하게 rise 만큼 오르고 네 귀가 lift 만큼 들린다.
    /// 앞(-z) 비탈에 기왓골을 새긴다. 처마 두께 thick.
    /// </summary>
    private static void StoneRoof(Bag top, Bag edge, Bag line, Vector3 c, float hx, float hz, float rise, float lift, float thick)
    {
        float ridgeHalf = Mathf.Max(0f, hx - hz);
        float H(float x, float z)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(x) - ridgeHalf), dz = Mathf.Abs(z);
            float d = Mathf.Clamp01(Mathf.Pow(Mathf.Pow(dx, 6f) + Mathf.Pow(dz, 6f), 1f / 6f) / hz);
            float corner = Mathf.Pow(Mathf.Max(Mathf.Abs(x) / hx, 0f), 6f) * Mathf.Pow(Mathf.Abs(z) / hz, 6f);
            float eaveCurve = Mathf.Max(Mathf.Pow(Mathf.Abs(x) / hx, 8f), Mathf.Pow(Mathf.Abs(z) / hz, 8f)) * 0.35f;
            return c.y + thick + rise * Mathf.Pow(1f - d, 1.7f) + lift * Mathf.Pow(d, 3f) * Mathf.Clamp01(corner * 3f + eaveCurve);
        }
        Vector3 F(float u, float v) { float x = (u * 2f - 1f) * hx, z = (v * 2f - 1f) * hz; return new Vector3(c.x + x, H(x, z), c.z + z); }
        Grid(top, 28, 10, F);
        var ring = new List<Vector3>();
        const int seg = 14;
        for (int i = 0; i < seg; i++) ring.Add(F(i / (float)seg, 0f));
        for (int i = 0; i < seg / 2; i++) ring.Add(F(1f, i / (float)(seg / 2)));
        for (int i = 0; i < seg; i++) ring.Add(F(1f - i / (float)seg, 1f));
        for (int i = 0; i < seg / 2; i++) ring.Add(F(0f, 1f - i / (float)(seg / 2)));
        Skirt(edge, ring, thick, c + Vector3.up * thick);
        // 기와 새김 — 앞 비탈에 밝은 수키와 줄 · 어두운 골 줄을 번갈아, 처마 끝에 둥근 막새 (줄무늬 한 가지가 아니라 기와지붕으로 읽히게)
        for (float x = -hx + 0.22f; x < hx - 0.18f; x += 0.26f)
        {
            var ridgeL = new List<Vector3>(); var grooveL = new List<Vector3>(); var r1 = new List<float>(); var r2 = new List<float>();
            for (int k = 0; k <= 7; k++)
            {
                float z = Mathf.Lerp(-0.1f, -hz + 0.03f, k / 7f);
                ridgeL.Add(new Vector3(c.x + x, H(x, z) + 0.018f, c.z + z)); r1.Add(0.032f);
                grooveL.Add(new Vector3(c.x + x + 0.13f, H(x + 0.13f, z) + 0.004f, c.z + z)); r2.Add(0.012f);
            }
            Tube(edge, ridgeL, r1, 5, 0f, 0);
            Tube(line, grooveL, r2, 4, 0f, 0);
            VDisc(edge, new Vector3(c.x + x, H(x, -hz + 0.03f) - 0.02f, c.z - hz - 0.012f), 0.055f, 8);
        }
        // 지붕 위 이끼 — 골에 고인 듯 드문드문
        for (int k = 0; k < 9; k++)
        {
            float x = -hx + 0.4f + Hash(k, 1, 2, 3, 77) * (hx * 2f - 0.8f), z = -hz * (0.25f + 0.6f * Hash(k, 4, 5, 6, 77));
            Rock(B(k % 3 == 0 ? "herbDry" : "herb"), new Vector3(c.x + x, H(x, z) - 0.01f, c.z + z), new Vector3(0.1f + 0.08f * Hash(k, 7, 8, 9, 77), 0.035f, 0.08f), k);
        }
    }

    /// <summary>팔모 돌 지붕(석등 옥개석) — 바닥 가운데 c, 반지름 r, 오목하게 rise, 여덟 귀가 lift 만큼 들린다.</summary>
    private static void OctRoof(Bag top, Bag edge, Vector3 c, float r, float rise, float lift, float thick)
    {
        float Rad(float a)
        {
            float sector = Mathf.PI / 4f, m = Mathf.Repeat(a, sector) - sector * 0.5f;
            return r * Mathf.Cos(sector * 0.5f) / Mathf.Cos(m);   // 팔모 둘레
        }
        float Lift(float a) => Mathf.Pow(Mathf.Abs(Mathf.Cos((Mathf.Repeat(a, Mathf.PI / 4f)) * 4f)), 6f);
        Vector3 F(float u, float v)
        {
            float a = u * Mathf.PI * 2f + Mathf.PI / 8f, rr = Rad(a) * v;
            return new Vector3(c.x + Mathf.Cos(a) * rr, c.y + thick + rise * Mathf.Pow(1f - v, 1.6f) + lift * Mathf.Pow(v, 3f) * Lift(a), c.z + Mathf.Sin(a) * rr);
        }
        Grid(top, 32, 6, F);
        var ring = new List<Vector3>();
        for (int i = 0; i < 32; i++) ring.Add(F(i / 32f, 1f));
        Skirt(edge, ring, thick, c + Vector3.up * thick);
    }

    /// <summary>
    /// 둥근 초가 지붕 — 바닥 가운데 c(처마 높이), 반폭 hx · 반깊이 hz(처마 포함), 둥글게 rise 만큼 부푼다.
    /// 처마는 처지며 말리고(굵은 이엉 띠), 위에 새끼줄 그물 · 용마름.
    /// </summary>
    private static void Thatch(Vector3 c, float hx, float hz, float rise)
    {
        Bag straw = B("straw"), rope = B("rope");
        float ridgeHalf = Mathf.Max(0f, hx - hz * 0.95f);
        float D(float x, float z)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(x) - ridgeHalf), dz = Mathf.Abs(z);
            return Mathf.Clamp01(Mathf.Pow(Mathf.Pow(dx / (hx - ridgeHalf), 2.6f) + Mathf.Pow(dz / hz, 2.6f), 1f / 2.6f));
        }
        float H(float x, float z)
        {
            float d = D(x, z);
            float lump = (Mathf.PerlinNoise(x * 1.3f + 7f, z * 1.3f + 3f) - 0.5f) * 0.08f * (1f - d);
            return c.y + rise * (1f - d * d) - 0.1f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.85f, 1f, d)) + lump;   // 낮게 부푼 둔덕 — 옆이 벽처럼 서지 않게
        }
        // 둘레가 둥근 모양이라 네모 격자의 바깥 귀는 처마 아래로 내린다 — 대신 둥근 고리 격자로 만든다
        Vector3 R(float u, float v)
        {
            float a = u * Mathf.PI * 2f;
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            // 둥근 네모 둘레까지의 거리 — 이분법
            float lo = 0f, hi = hx + hz;
            for (int k = 0; k < 18; k++) { float m = (lo + hi) * 0.5f; if (D(dir.x * m, dir.y * m) < 1f) lo = m; else hi = m; }
            float rr = lo * v;
            float x = dir.x * rr, z = dir.y * rr;
            return new Vector3(c.x + x, H(x, z), c.z + z);
        }
        int sv = straw.V.Count;
        Grid(straw, 48, 10, R);
        // 이엉 결 — 잔 줄이 용마루와 나란하게(월드 x · z, 타일을 잘게) — 굵은 띠가 빵 껍질처럼 보이지 않게
        for (int q = sv; q < straw.V.Count; q++)
            straw.UV[q] = new Vector2(straw.V[q].x * 2.2f / straw.TileM, straw.V[q].z * 2.2f / straw.TileM);
        // 처마 말림 — 둘레를 따라 굵은 이엉 띠
        var ring = new List<Vector3>(); var rad = new List<float>();
        for (int i = 0; i <= 48; i++) { ring.Add(R(i / 48f, 1f) + Vector3.down * 0.06f); rad.Add(0.13f); }
        Tube(straw, ring, rad, 7, 0.15f, 5);
        // 새끼줄 그물 — 용마루와 나란한 줄 · 비탈을 내려오는 줄 (짚빛 새끼, 가늘게 — 우리처럼 검게 튀지 않게)
        Bag net = B("ropeStraw");
        for (float z = -hz + 0.4f; z < hz - 0.35f; z += 0.45f)
        {
            var path = new List<Vector3>(); var pr = new List<float>();
            for (float x = -hx; x <= hx; x += 0.1f)
                if (D(x, z) < 0.95f) { path.Add(new Vector3(c.x + x, H(x, z) + 0.025f, c.z + z)); pr.Add(0.013f); }
            if (path.Count > 2) Tube(net, path, pr, 4, 0f, 0);
        }
        for (float x = -hx + 0.35f; x < hx - 0.3f; x += 0.45f)
        {
            var path = new List<Vector3>(); var pr = new List<float>();
            for (float z = -hz; z <= hz; z += 0.08f)
                if (D(x, z) < 0.95f) { path.Add(new Vector3(c.x + x, H(x, z) + 0.025f, c.z + z)); pr.Add(0.013f); }
            if (path.Count > 2) Tube(net, path, pr, 4, 0f, 0);
        }
        // 용마름 — 꼭대기를 덮은 굵은 이엉 + 동여맨 새끼
        var ridge = new List<Vector3>(); var rr2 = new List<float>();
        for (int i = 0; i <= 8; i++) { float x = Mathf.Lerp(-ridgeHalf - hz * 0.45f, ridgeHalf + hz * 0.45f, i / 8f); ridge.Add(new Vector3(c.x + x, H(x, 0f) + 0.06f, c.z)); rr2.Add(0.15f); }
        Tube(straw, ridge, rr2, 8, 0.12f, 9);
        for (float x = -ridgeHalf - hz * 0.3f; x <= ridgeHalf + hz * 0.3f; x += 0.4f)
        {
            var ring2 = new List<Vector3>(); var r3 = new List<float>();
            for (int k = 0; k <= 10; k++) { float a = k / 10f * Mathf.PI * 2f; ring2.Add(new Vector3(c.x + x, H(x, 0f) + 0.06f + Mathf.Sin(a) * 0.16f, c.z + Mathf.Cos(a) * 0.16f)); r3.Add(0.018f); }
            Tube(rope, ring2, r3, 4, 0f, 0);
        }
    }

    /// <summary>초가 지붕 한 채 — parent 아래(로컬 좌표), 처마 높이 eaveY · 덮는 반폭 hx · 반깊이 hz.</summary>
    public static GameObject ThatchRoof(Transform parent, float hx, float hz, float eaveY, float rise)
        => Piece(parent, "ThatchRoof", () => Thatch(new Vector3(0f, eaveY, 0f), hx, hz, rise));

    // ── 석등 ─────────────────────────────────────────────

    /// <summary>석등 — root = 바닥 가운데. 높이 약 2.3m.</summary>
    public static void StoneLantern(Transform root)
    {
        Piece(root, "StoneLantern", () =>
        {
            ChamferBox(B("graniteDark"), V(0f, 0f, 0f), V(0.95f, 0.12f, 0.95f), 0.04f, 0.02f, 11);                  // 지대석
            Lathe(B("granite"), V(0f, 0.12f, 0f), new[] { 0f, 0.16f, 0.2f }, new[] { 0.42f, 0.4f, 0.32f }, 8, 0f);    // 하대석
            for (int k = 0; k < 12; k++)   // 엎은 연꽃잎 — 하대석 어깨에 짧고 도톰하게
            {
                float a = k * Mathf.PI / 6f + Mathf.PI / 12f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Tube(B("granite"), new List<Vector3> { V(0f, 0.33f, 0f) + d * 0.2f, V(0f, 0.3f, 0f) + d * 0.29f, V(0f, 0.26f, 0f) + d * 0.33f }, new List<float> { 0.03f, 0.05f, 0.02f }, 5, 0f, k);
            }
            Lathe(B("granite"), V(0f, 0.32f, 0f), new[] { 0f, 0.08f }, new[] { 0.18f, 0.12f }, 8, 0f);
            Lathe(B("granite"), V(0f, 0.4f, 0f), new[] { 0f, 0.6f }, new[] { 0.1f, 0.095f }, 8, 0f);                  // 간주석
            Lathe(B("graniteLight"), V(0f, 0.66f, 0f), new[] { 0f, 0.04f, 0.08f }, new[] { 0.11f, 0.125f, 0.11f }, 8, 0f);   // 마디
            Lathe(B("granite"), V(0f, 1.0f, 0f), new[] { 0f, 0.06f, 0.12f }, new[] { 0.12f, 0.26f, 0.32f }, 8, 0f);   // 상대석
            for (int k = 0; k < 12; k++)   // 핀 연꽃잎 — 상대석 둘레에 짧게
            {
                float a = k * Mathf.PI / 6f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Tube(B("granite"), new List<Vector3> { V(0f, 1.05f, 0f) + d * 0.2f, V(0f, 1.09f, 0f) + d * 0.27f, V(0f, 1.13f, 0f) + d * 0.3f }, new List<float> { 0.028f, 0.045f, 0.02f }, 5, 0f, k + 12);
            }
            // 화사석 — 네 귀 기둥 · 창 넷(등 빛) · 창틀
            float cy = 1.12f, ch = 0.46f;
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                ChamferBox(B("granite"), V(sx * 0.19f, cy, sz * 0.19f), V(0.12f, ch, 0.12f), 0.025f, 0.008f, (int)(sx * 3 + sz * 5));
            BoxGeo(B("glow"), V(0f, cy + 0.04f, 0f), V(0.3f, ch - 0.1f, 0.3f));
            foreach (float s in new[] { -1f, 1f })
            {
                BoxGeo(B("graniteLight"), V(0f, cy + 0.02f, s * 0.2f), V(0.32f, 0.03f, 0.04f));
                BoxGeo(B("graniteLight"), V(s * 0.2f, cy + 0.02f, 0f), V(0.04f, 0.03f, 0.32f));
            }
            Lathe(B("graniteDark"), V(0f, cy + ch, 0f), new[] { 0f, 0.05f }, new[] { 0.3f, 0.34f }, 8, 0f);
            OctRoof(B("granite"), B("graniteLight"), V(0f, cy + ch + 0.05f, 0f), 0.48f, 0.3f, 0.08f, 0.07f);           // 옥개석
            float ry = cy + ch + 0.05f + 0.07f + 0.3f;
            Lathe(B("graniteDark"), V(0f, ry - 0.02f, 0f), new[] { 0f, 0.06f, 0.08f }, new[] { 0.1f, 0.1f, 0.08f }, 8, 0f);   // 노반
            Lathe(B("granite"), V(0f, ry + 0.06f, 0f), new[] { 0f, 0.05f, 0.1f }, new[] { 0.06f, 0.09f, 0.05f }, 8, 0f);       // 복발
            Ball(B("graniteLight"), V(0f, ry + 0.22f, 0f), 0.065f, 8);                                                          // 보주
            Lathe(B("graniteLight"), V(0f, ry + 0.28f, 0f), new[] { 0f, 0.06f }, new[] { 0.025f, 0.005f }, 6, 0f);
            // 이끼 — 지대석 귀 · 상대석 아래
            Rock(B("herb"), V(0.36f, 0.12f, -0.32f), V(0.12f, 0.035f, 0.1f), 1.3f);
            Rock(B("herbDry"), V(-0.34f, 0.12f, -0.3f), V(0.09f, 0.03f, 0.08f), 2.1f);
        });
    }

    // ── 곳간 ─────────────────────────────────────────────

    /// <summary>
    /// 곳간 — c = 창고 궤 자리. 궤 뒤(북)로 물려 세운 작은 광: 주춧돌 위 들린 마루 · 판벽 · 널문(빗장 · 놋 자물쇠) · 둥근 초가 ·
    /// 곁에 항아리 · 자루. 걸어 들어가지 않게 몸에 부딪힘 상자.
    /// </summary>
    public static GameObject StoreHouse(Vector3 c)
    {
        var root = new GameObject("Bunker Store House").transform;
        root.position = c + new Vector3(0f, 0f, 1.6f);   // 궤(곳간 자리) 바로 뒤 — 궤가 널문 앞에 놓인 모양
        const float hx = 1.45f, hz = 0.85f, floorY = 0.42f, wallTop = 2.0f;
        Piece(root, "StoreHouseBody", () =>
        {
            // 주춧돌 여섯 + 들린 마루
            foreach (float x in new[] { -hx, 0f, hx })
            foreach (float z in new[] { -hz, hz })
                ChamferBox(B("graniteDark"), V(x, 0f, z), V(0.36f, floorY - 0.06f, 0.36f), 0.05f, 0.03f, (int)(x * 10 + z * 7));
            ChamferBox(B("woodDark"), V(0f, floorY - 0.08f, 0f), V(hx * 2f + 0.2f, 0.12f, hz * 2f + 0.2f), 0.03f, 0f);
            // 기둥 넷 · 위 인방
            foreach (float x in new[] { -hx, hx })
            foreach (float z in new[] { -hz, hz })
                ChamferBox(B("woodDark"), V(x, floorY, z), V(0.16f, wallTop - floorY, 0.16f), 0.025f, 0.01f, (int)(x * 3 + z * 9));
            foreach (float z in new[] { -hz, hz }) BoxGeo(B("woodDark"), V(0f, wallTop - 0.14f, z), V(hx * 2f, 0.14f, 0.18f));
            foreach (float x in new[] { -hx, hx }) BoxGeo(B("woodDark"), V(x, wallTop - 0.14f, 0f), V(0.18f, 0.14f, hz * 2f));
            // 판벽 — 세로 널(밝고 어두운 널이 섞인다) · 앞은 가운데 널문 자리를 비운다
            float door = 0.8f;
            void Planks(Vector3 a, Vector3 b2, bool skipDoor)
            {
                Vector3 dir = b2 - a; float len = dir.magnitude; dir /= len;
                int n = Mathf.RoundToInt(len / 0.22f);
                for (int k = 0; k < n; k++)
                {
                    float t = (k + 0.5f) / n;
                    Vector3 p = a + dir * (len * t);
                    if (skipDoor && Mathf.Abs(p.x) < door * 0.5f) continue;
                    bool alongX = Mathf.Abs(dir.x) > 0.5f;
                    float w = len / n - 0.02f;
                    float hv = Hash(k, alongX ? 1 : 2, (int)(a.z * 10), 0, 3);
                    BoxGeo(B(hv < 0.35f ? "woodDark" : "wood"), p + Vector3.up * floorY, alongX ? V(w, wallTop - 0.14f - floorY, 0.06f) : V(0.06f, wallTop - 0.14f - floorY, w));
                }
            }
            Planks(V(-hx, 0f, hz), V(hx, 0f, hz), false);
            Planks(V(-hx, 0f, -hz), V(-hx, 0f, hz), false);
            Planks(V(hx, 0f, -hz), V(hx, 0f, hz), false);
            Planks(V(-hx, 0f, -hz), V(hx, 0f, -hz), true);
            BoxGeo(B("woodDark"), V(0f, floorY + 0.55f, -hz - 0.04f), V(hx * 2f, 0.1f, 0.05f));   // 가로 띠
            // 널문 — 두 짝 · 띠장 · 빗장 · 놋 자물쇠 · 돌쩌귀
            float dz = -hz - 0.03f;
            foreach (float sx in new[] { -1f, 1f })
            {
                BoxGeo(B("wood"), V(sx * door * 0.25f, floorY, dz), V(door * 0.5f - 0.02f, wallTop - 0.16f - floorY, 0.05f));
                foreach (float y in new[] { floorY + 0.2f, wallTop - 0.45f }) BoxGeo(B("woodDark"), V(sx * door * 0.25f, y, dz - 0.03f), V(door * 0.5f - 0.06f, 0.07f, 0.02f));
                BoxGeo(B("iron"), V(sx * (door * 0.5f - 0.04f), floorY + 0.35f, dz - 0.04f), V(0.05f, 0.08f, 0.02f));
                BoxGeo(B("iron"), V(sx * (door * 0.5f - 0.04f), wallTop - 0.6f, dz - 0.04f), V(0.05f, 0.08f, 0.02f));
            }
            BoxGeo(B("woodDark"), V(0f, floorY + 0.7f, dz - 0.06f), V(door + 0.3f, 0.09f, 0.05f));   // 빗장
            foreach (float sx in new[] { -0.52f, 0.52f }) BoxGeo(B("iron"), V(sx, floorY + 0.66f, dz - 0.07f), V(0.05f, 0.16f, 0.03f));
            BoxGeo(B("brass"), V(0f, floorY + 0.58f, dz - 0.1f), V(0.14f, 0.1f, 0.04f));          // 자물쇠
            Stick(B("brass"), V(-0.04f, floorY + 0.68f, dz - 0.1f), V(0.04f, floorY + 0.68f, dz - 0.1f), 0.012f, 4);
            // 곁 — 왼쪽 항아리 셋 · 오른쪽 자루 둘
            Vector3[] jars = { V(-hx - 0.45f, 0f, -0.35f), V(-hx - 0.4f, 0f, 0.25f), V(-hx - 0.85f, 0f, -0.05f) };
            float[] js = { 1f, 0.8f, 0.65f };
            for (int k = 0; k < jars.Length; k++)
            {
                float s = js[k];
                Lathe(B("clay"), jars[k], new[] { 0f, 0.04f, 0.25f * s, 0.45f * s, 0.6f * s, 0.66f * s }, new[] { 0.1f * s, 0.24f * s, 0.32f * s, 0.32f * s, 0.22f * s, 0.2f * s }, 12, 0f);
                Lathe(B("woodDark"), jars[k] + Vector3.up * 0.65f * s, new[] { 0f, 0.04f, 0.07f }, new[] { 0.23f * s, 0.2f * s, 0.05f }, 12, 0f);
            }
            Vector3[] sacks = { V(hx + 0.45f, 0f, -0.3f), V(hx + 0.4f, 0f, 0.3f) };
            foreach (Vector3 sk in sacks)
            {
                Lathe(B("cloth"), sk, new[] { 0f, 0.04f, 0.2f, 0.36f, 0.44f, 0.5f, 0.55f }, new[] { 0.1f, 0.26f, 0.28f, 0.22f, 0.09f, 0.11f, 0.03f }, 10, 0.1f, (int)(sk.z * 10));
                Lathe(B("rope"), sk + Vector3.up * 0.42f, new[] { 0f, 0.03f }, new[] { 0.1f, 0.1f }, 8, 0f);
            }
            Thatch(V(0f, wallTop + 0.02f, 0f), hx + 0.42f, hz + 0.4f, 0.7f);
        });
        var col = root.gameObject.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 1f, 0f);
        col.size = new Vector3(hx * 2f + 0.3f, 2f, hz * 2f + 0.3f);
        return root.gameObject;
    }

    // ── 바닥을 가로지르는 뿌리 (2026-11-25) ────────────────

    /// <summary>
    /// 뿌리 기둥 · 밑동에서 나와 바닥을 낮게 가로지르는 굵은 뿌리 — 걸을 수 있게 낮고(0.25m 아래), 길 · 시설 앞 · 비울 자리에서는 땅속으로 들어간다.
    /// 점(x, z)을 Catmull-Rom 으로 굽힌다. 부딪힘 없음(보이는 것만).
    /// </summary>
    public static readonly Vector2[][] RootRuns =
    {
        new[] { new Vector2(-7.4f, 3.0f), new Vector2(-6.0f, 2.2f), new Vector2(-4.6f, 2.6f), new Vector2(-3.2f, 3.6f), new Vector2(-1.8f, 4.0f) },
        new[] { new Vector2(8.0f, 1.0f), new Vector2(6.8f, 0.0f), new Vector2(5.6f, -0.4f), new Vector2(4.6f, 0.4f), new Vector2(3.6f, 1.2f) },
        new[] { new Vector2(-4.6f, -8.0f), new Vector2(-5.6f, -6.6f), new Vector2(-7.2f, -6.0f), new Vector2(-8.4f, -5.0f) },
    };

    private static Vector2 CatmullRom(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        => 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);

    private static void RootRun(Vector2[] pts)
    {
        var path = new List<Vector3>(); var rad = new List<float>();
        int seg = 0, total = (pts.Length - 1) * 8;
        for (int i = 0; i + 1 < pts.Length; i++)
        for (int k = 0; k < 8 || (i + 2 == pts.Length && k == 8); k++)
        {
            float t = k / 8f;
            Vector2 a = pts[Mathf.Max(0, i - 1)], b2 = pts[i], c = pts[i + 1], d = pts[Mathf.Min(pts.Length - 1, i + 2)];
            Vector2 q = CatmullRom(a, b2, c, d, t);
            float along = seg / (float)total;
            bool hide = BunkerHollow.PathDistance(q) < 1.25f || BunkerDressPlan.InKeepOut(q);
            float hump = Mathf.Sin(along * Mathf.PI * 5.3f) * 0.07f + 0.02f;
            float y = hide ? -0.32f : Mathf.Lerp(0.02f, -0.06f, along) + hump;
            path.Add(new Vector3(q.x, y, q.y));
            rad.Add(Mathf.Lerp(0.24f, 0.09f, along));
            seg++;
        }
        Tube(B("root"), path, rad, 8, 0.22f, (int)(pts[0].x * 10f));
        // 잔뿌리 — 굵은 뿌리 옆구리에서 땅으로
        for (int k = 2; k < path.Count - 2; k += 5)
        {
            if (path[k].y < -0.15f) continue;
            Vector3 dir = (path[k + 1] - path[k - 1]).normalized, side = new Vector3(-dir.z, 0f, dir.x) * ((k / 5) % 2 == 0 ? 1f : -1f);
            Tube(B("root"), new List<Vector3> { path[k] + Vector3.up * 0.05f, path[k] + side * 0.35f + dir * 0.1f, path[k] + side * 0.6f + dir * 0.25f + Vector3.down * 0.06f },
                new List<float> { rad[k] * 0.4f, rad[k] * 0.25f, 0.015f }, 5, 0.25f, k);
        }
    }

    // ── 바닥 살림 (3D 소품) ──────────────────────────────

    /// <summary>바닥 살림 소품 — BuildProp 이 부른다. 못 만드는 이름이면 false.</summary>
    private static bool BuildGroundProp(string sprite)
    {
        Vector3 o0 = Vector3.zero;
        switch (sprite)
        {
            case "root_hump":   // 땅을 뚫고 나와 낮게 휘었다 다시 박히는 굵은 뿌리 + 잔뿌리
            {
                var path = new List<Vector3>(); var rad = new List<float>();
                for (int k = 0; k <= 10; k++)
                {
                    float t = k / 10f;
                    path.Add(new Vector3(Mathf.Lerp(-0.85f, 0.85f, t), -0.08f + Mathf.Sin(t * Mathf.PI) * 0.28f, Mathf.Sin(t * 5f) * 0.1f));
                    rad.Add(Mathf.Lerp(0.15f, 0.1f, t));
                }
                Tube(B("root"), path, rad, 8, 0.2f, 31);
                for (int k = 0; k < 3; k++)
                {
                    float x = -0.4f + k * 0.4f;
                    Tube(B("root"), new List<Vector3> { V(x, 0.12f, 0.05f), V(x + 0.15f, 0.04f, 0.3f + k * 0.05f), V(x + 0.25f, -0.03f, 0.48f) }, new List<float> { 0.045f, 0.03f, 0.012f }, 5, 0.2f, 40 + k);
                }
                return true;
            }
            case "surface_roots":   // 땅 위를 기는 얕은 뿌리 가닥 셋
                for (int s = 0; s < 3; s++)
                {
                    var path = new List<Vector3>(); var rad = new List<float>();
                    float a0 = s * 2.1f + 0.4f;
                    for (int k = 0; k <= 8; k++)
                    {
                        float t = k / 8f;
                        float a = a0 + Mathf.Sin(t * 4f + s) * 0.35f;
                        path.Add(new Vector3(Mathf.Cos(a) * t * 1.1f, -0.01f + Mathf.Sin(t * Mathf.PI * 2f + s) * 0.03f, Mathf.Sin(a) * t * 0.8f));
                        rad.Add(Mathf.Lerp(0.06f, 0.012f, t));
                    }
                    Tube(B("root"), path, rad, 5, 0.25f, 50 + s);
                }
                Rock(B("root"), V(0f, -0.04f, 0f), V(0.16f, 0.1f, 0.14f), 2f);
                return true;
            case "firewood_stack":   // 장작더미 — 쪼갠 장작을 엇갈려 쌓고 밝은 마구리
                for (int row = 0; row < 3; row++)
                for (int k = 0; k < 4 - row; k++)
                {
                    float x = -0.27f + k * 0.18f + row * 0.09f, y = 0.07f + row * 0.13f;
                    float jz = (Hash(row, k, 1, 0, 9) - 0.5f) * 0.08f;
                    Stick(B(k % 2 == 0 ? "wood" : "clay"), V(x, y, -0.4f + jz), V(x, y, 0.4f + jz), 0.075f, 6);
                    VDisc(B("paper"), V(x, y, -0.405f + jz), 0.065f, 6);
                }
                Stick(B("woodDark"), V(0.45f, 0.04f, -0.2f), V(0.6f, 0.04f, 0.3f), 0.05f, 5);
                return true;
            case "drying_rack":   // 말림 걸대 — 두 갈래 기둥 위 가로대에 약초 · 뿌리 다발
            {
                foreach (float sx in new[] { -0.55f, 0.55f })
                {
                    Stick(B("woodDark"), V(sx, 0f, -0.12f), V(sx, 1.15f, 0f), 0.03f, 5);
                    Stick(B("woodDark"), V(sx, 0f, 0.12f), V(sx, 1.15f, 0f), 0.03f, 5);
                }
                Stick(B("wood"), V(-0.7f, 1.12f, 0f), V(0.7f, 1.12f, 0f), 0.028f, 6);
                for (int k = 0; k < 5; k++)
                    Bundle(B("rope"), B(k % 2 == 0 ? "herbDry" : (k == 1 ? "herb" : "root")), V(-0.4f + k * 0.2f, 1.1f, 0f), 0.38f, 0.075f);
                return true;
            }
            case "root_basket":   // 캐 온 뿌리 바구니 — 짚 바구니에 굵은 뿌리 토막
                Lathe(B("straw"), o0, new[] { 0f, 0.03f, 0.18f, 0.26f }, new[] { 0.2f, 0.27f, 0.32f, 0.33f }, 12, 0.03f);
                Lathe(B("rope"), o0 + Vector3.up * 0.24f, new[] { 0f, 0.03f }, new[] { 0.335f, 0.335f }, 12, 0f);
                for (int k = 0; k < 5; k++)
                {
                    float a = k * 1.25f;
                    var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Tube(B("root"), new List<Vector3> { V(0f, 0.24f, 0f) + d * 0.18f, V(0f, 0.3f, 0f) - d * 0.05f + Vector3.Cross(d, Vector3.up) * 0.12f }, new List<float> { 0.05f, 0.035f }, 6, 0.2f, k);
                }
                return true;
            case "stone_cluster":   // 돌무더기 — 큰 돌 둘 · 작은 돌 넷 (깎은 돌이 아니라 둥근 막돌)
            {
                float[][] st = { new[] { 0f, 0f, 0.34f, 0.24f }, new[] { 0.42f, 0.12f, 0.24f, 0.17f }, new[] { -0.36f, 0.18f, 0.2f, 0.14f },
                                 new[] { 0.2f, -0.3f, 0.13f, 0.09f }, new[] { -0.15f, -0.32f, 0.11f, 0.08f }, new[] { 0.6f, -0.18f, 0.09f, 0.07f } };
                const float sc = 1.7f;   // 바닥 너른 곳에서 읽히게 크게
                for (int k = 0; k < st.Length; k++)
                    Rock(B(k < 2 ? "stone" : "granite"), V(st[k][0] * sc, -0.02f, st[k][1] * sc), V(st[k][2] * sc, st[k][3] * sc, st[k][2] * 0.85f * sc), k * 1.3f);
                Rock(B("herb"), V(-0.05f, 0.34f, 0.08f), V(0.26f, 0.05f, 0.2f), 3f);
                Rock(B("herbDry"), V(0.7f, 0.26f, 0.2f), V(0.16f, 0.04f, 0.12f), 4f);
                return true;
            }
            case "sitting_log":   // 앉는 통나무 — 굵고 짧게 누운 통나무(껍질 · 밝은 마구리 · 이끼)
                Tube(B("wood"), new List<Vector3> { V(-0.6f, 0.2f, 0f), V(0f, 0.21f, 0.02f), V(0.6f, 0.2f, 0f) }, new List<float> { 0.2f, 0.21f, 0.2f }, 10, 0.08f, 17);
                for (int k = 0; k < 4; k++) Stick(B("woodDark"), V(-0.45f + k * 0.3f, 0.4f, -0.05f), V(-0.35f + k * 0.3f, 0.39f, 0.08f), 0.02f, 4);   // 껍질 틈
                Rock(B("herb"), V(0.1f, 0.36f, 0.05f), V(0.18f, 0.04f, 0.1f), 1f);
                Rock(B("herbDry"), V(-0.35f, 0.33f, -0.05f), V(0.1f, 0.03f, 0.07f), 2f);
                return true;
        }
        return false;
    }
}
