using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 【0장 소품 짓는 도구】 (결정 2-168 · 2026-11-25 사용자 「0장 3d로 작업한 것들 전부 다 다시 작업할거야 개 대충 그려놨네」)
/// 상자 · 공 덩이로 만든 소품을 한옥(HouseMesh)과 같은 결로 다시 짓는다 — 모따기 · 가늘어짐 · 들쭉날쭉한 모양에
/// 한옥과 같은 도트 재질(1m = 23.5칸 · 점 필터)을 입힌다. 재질 그림은 한 장(Props3D_Atlas.png · 48칸 칸 40여 개 + 아래 32줄 단색 팔레트).
///   · 면마다 UV 를 그 칸 안에 맞춘다 — 결(grain)을 u 로 · 칸보다 크면 줄여 넣는다(그래서 긴 면은 잘라서 짓는다)
///   · 메시는 무리(G)마다 모은다: 단단한 것(그림자) · 잔 카드(풀 · 모 · 갈대, 그림자 없음) · 물(반들반들한 재질)
///   · 모양 난수(R)는 자리로 씨앗을 정한다 — 맵 배치 난수(MapRender3D.rnd)와 따로라 배치가 바뀌지 않는다
/// </summary>
public sealed class PropKit
{
    public const int Atlas = 512, Tile = 48, Strip = 32, Cols = 10;
    public const float Ppm = 23.5f;
    public const string AtlasPath = "Assets/Art/Props3D/Props3D_Atlas.png";

    /// <summary>재질 칸 — Dokkaebi-art/props3d/atlas_gen.py 와 같은 번호.</summary>
    public enum M
    {
        Plank = 0, PlankWarm = 1, WoodDark = 2, LogEnd = 3, Stone = 4, StoneMoss = 5, StoneWet = 6, Thatch = 7, Straw = 8, Soil = 9,
        Turf = 10, Bank = 11, Onggi = 12, Rope = 13, PaddyWater = 14, JangM = 15, JangF = 16, Leaves = 17, LeavesDry = 18, Bark = 19,
        Persimmon = 20, CardSeedling = 21, CardCropThin = 22, CardCropLeafy = 23, CardReed = 24, CardGrass = 25, Wattle = 26, Net = 27, PepperMat = 28, WoodpileEnds = 29,
        Mud = 30, Iron = 31, WallEarth = 32, StrawBundle = 33, Mat = 34, Paint = 35, WallCap = 36, ThatchDark = 37, PlankWet = 38, StoneWaterline = 39,
        Lid = 40, WaterDark = 41, Path = 42, Fruit = 43, Pepper = 44, CardEars = 45, StrawCap = 46, StrawEnds = 47,
        /// <summary>장승 몸 — 칸 격자 밖 고해상 그림(1m = 70.5칸, 96 × 150, 앞 = u 48). Lathe(density 3) 로만.</summary>
        JangHiM = 90, JangHiF = 91,
    }

    public enum G { Solid = 0, Fine = 1, Water = 2 }

    public sealed class Buf
    {
        public readonly List<Vector3> V = new(), N = new();
        public readonly List<Vector2> UV = new();
        public readonly List<int> T = new();
    }

    public readonly Buf[] Bufs = { new(), new(), new() };
    public System.Random R = new(1);

    public int Tris { get { int n = 0; foreach (Buf b in Bufs) n += b.T.Count / 3; return n; } }

    // ── 난수 ─────────────────────────────────────────────────────
    /// <summary>점검용 — 씨앗 소금(소품 종류)마다 (개수, 세모).</summary>
    public readonly Dictionary<int, (int n, int tris)> Stats = new();
    private int lastSalt = -1, lastTris;
    public void CloseStats() { if (lastSalt >= 0) { Stats.TryGetValue(lastSalt, out var st); Stats[lastSalt] = (st.n + 1, st.tris + Tris - lastTris); } lastSalt = -1; lastTris = Tris; }

    public void Seed(Vector2 p, int salt)
    {
        CloseStats(); lastSalt = salt; lastTris = Tris;
        unchecked
        {
            int h = Mathf.RoundToInt(p.x * 100f) * 73856093 ^ Mathf.RoundToInt(p.y * 100f) * 19349663 ^ salt * 83492791;
            R = new System.Random(h);
        }
    }
    public float F(float a, float b) => a + (b - a) * (float)R.NextDouble();
    public int I(int a, int b) => R.Next(a, b);
    public bool Chance(float p) => R.NextDouble() < p;
    public M Pick(params M[] xs) => xs[R.Next(xs.Length)];

    // ── 칸 ───────────────────────────────────────────────────────
    public static Vector2 TileOrigin(M m)
    {
        if (m == M.JangHiM) return new Vector2(0f, Strip + 5 * Tile);
        if (m == M.JangHiF) return new Vector2(96f, Strip + 5 * Tile);
        int i = (int)m; return new Vector2((i % Cols) * Tile, Strip + (i / Cols) * Tile);
    }
    public const int JangW = 96, JangH = 150;
    public const float JangDensity = 3f;
    private static readonly RectInt Full = new(0, 0, Tile, Tile);

    /// <summary>카드 칸의 그림 하나 — 칸마다 4×4 (12칸) 또는 갈대는 세 줄(16칸 폭)로 나눠 그렸다 (atlas_gen.py).</summary>
    public static RectInt Cell(M m, int i)
    {
        if (m == M.CardReed) return new RectInt((i % 3) * 16, 0, 16, Tile);
        return new RectInt((i % 4) * 12, ((i / 4) % 4) * 12, 12, 12);
    }

    // ── 면 ───────────────────────────────────────────────────────

    /// <summary>
    /// 볼록 다각형 한 면 (부채꼴). 법선은 center 에서 바깥쪽 (center 가 없으면 점 순서대로 · normal 을 주면 그것).
    /// UV — 결(grain)을 면에 눕힌 축이 u · 그와 직각(위쪽)이 v. 1m = 23.5칸 그대로, 칸을 넘치면 줄인다. randomOffset 이면 칸 안 아무 데서나.
    /// </summary>
    public void Poly(G g, M m, IList<Vector3> p, Vector3 grain, Vector3? center = null, Vector3? normal = null, RectInt? sub = null, bool randomOffset = true, float scale = 1f)
    {
        int c = p.Count;
        if (c < 3) return;
        Vector3 n = normal ?? Newell(p);
        if (n.sqrMagnitude < 1e-12f) return;
        n.Normalize();
        if (center.HasValue)
        {
            Vector3 fc = Vector3.zero; foreach (Vector3 q in p) fc += q; fc /= c;
            if (Vector3.Dot(n, fc - center.Value) < 0f) n = -n;
        }
        Vector3 u = grain - n * Vector3.Dot(grain, n);
        if (u.sqrMagnitude < 1e-6f) u = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.forward);
        u.Normalize();
        Vector3 v = Vector3.Cross(n, u);
        if (Vector3.Dot(v, Vector3.up) < -1e-3f || (Mathf.Abs(Vector3.Dot(v, Vector3.up)) <= 1e-3f && Vector3.Dot(v, Vector3.forward) < 0f)) v = -v;

        RectInt r = sub ?? Full;
        float k = Ppm * scale;
        var uv = new Vector2[c];
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        for (int i = 0; i < c; i++)
        {
            var q = new Vector2(Vector3.Dot(p[i], u) * k, Vector3.Dot(p[i], v) * k);
            uv[i] = q;
            x0 = Mathf.Min(x0, q.x); y0 = Mathf.Min(y0, q.y); x1 = Mathf.Max(x1, q.x); y1 = Mathf.Max(y1, q.y);
        }
        float room = r.width - 1f, roomY = r.height - 1f;
        float sx = Mathf.Min(1f, room / Mathf.Max(1e-4f, x1 - x0)), sy = Mathf.Min(1f, roomY / Mathf.Max(1e-4f, y1 - y0));
        float ox, oy;
        if (randomOffset) { ox = F(0f, room - (x1 - x0) * sx); oy = F(0f, roomY - (y1 - y0) * sy); }
        else
        {
            // 이어지게 — 칸 크기의 배수만큼만 옮긴다(그림이 이음 없이 반복된다), 넘치면 그때만 밀어 넣는다
            ox = Mathf.Repeat(x0, r.width); oy = Mathf.Repeat(y0, r.height);
            if (ox + (x1 - x0) * sx > room) ox = room - (x1 - x0) * sx;
            if (oy + (y1 - y0) * sy > roomY) oy = roomY - (y1 - y0) * sy;
        }
        Vector2 org = TileOrigin(m) + new Vector2(r.x + 0.5f, r.y + 0.5f);
        Buf b = Bufs[(int)g];
        int o = b.V.Count;
        for (int i = 0; i < c; i++)
        {
            b.V.Add(p[i]); b.N.Add(n);
            b.UV.Add((org + new Vector2(ox + (uv[i].x - x0) * sx, oy + (uv[i].y - y0) * sy)) / Atlas);
        }
        for (int i = 1; i + 1 < c; i++) { b.T.Add(o); b.T.Add(o + i); b.T.Add(o + i + 1); }
    }

    /// <summary>UV 를 직접 준 면 (칸 안 화소 좌표). 법선도 점마다.</summary>
    public void Raw(G g, M m, IList<Vector3> p, IList<Vector3> n, IList<Vector2> px, IList<int> tri)
    {
        Buf b = Bufs[(int)g];
        int o = b.V.Count;
        Vector2 org = TileOrigin(m);
        for (int i = 0; i < p.Count; i++)
        {
            Vector3 nn = n[i];
            if (float.IsNaN(nn.x + nn.y + nn.z) || nn.sqrMagnitude < 0.25f) nn = Vector3.up;   // 돌림 모양 꼭지 등 길이 0 법선 — Play 블룸이 NaN 화소를 하얗게 번지게 했다
            b.V.Add(p[i]); b.N.Add(nn); b.UV.Add((org + px[i]) / Atlas);
        }
        foreach (int t in tri) b.T.Add(o + t);
    }

    public static Vector3 Newell(IList<Vector3> p)
    {
        Vector3 n = Vector3.zero;
        for (int i = 0; i < p.Count; i++)
        {
            Vector3 a = p[i], b = p[(i + 1) % p.Count];
            n.x += (a.y - b.y) * (a.z + b.z); n.y += (a.z - b.z) * (a.x + b.x); n.z += (a.x - b.x) * (a.y + b.y);
        }
        return n;
    }

    // ── 상자 (모따기 · 들쭉날쭉) ─────────────────────────────────────

    /// <summary>
    /// 모따기 상자 — c 가운데 · size 크기 · rot 방향. grain 은 상자 자기 축(예: Vector3.forward = 길이 방향 결).
    /// jitter 는 꼭짓점을 자리 노이즈로 흔든다(돌). skipBottom 이면 밑면을 뺀다(땅에 닿는 것). top 이면 윗면만 다른 재질.
    /// </summary>
    public void Box(G g, M m, Vector3 c, Vector3 size, Quaternion rot, float bevel = 0f, Vector3? grain = null, float jitter = 0f, bool skipBottom = true, M? top = null, float seed = 0f, RectInt? sub = null, Vector3? hide = null)
    {
        Vector3 h = size * 0.5f;
        float bv = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.9f);
        if (bv < 0.02f) bv = 0f;   // 2cm 아래 모따기는 게임 카메라에서 한 화소도 안 된다 — 세모만 늘린다 (폰)
        Vector3 gr = rot * (grain ?? Vector3.forward);
        Vector3 W(float x, float y, float z)
        {
            var l = new Vector3(x, y, z);
            if (jitter > 0f)
                l += new Vector3(Mathf.PerlinNoise(x * 3.1f + seed, y * 2.3f + z * 1.7f) - 0.5f,
                                 (Mathf.PerlinNoise(y * 3.7f + seed * 1.3f, z * 2.9f + x * 1.1f) - 0.5f) * 0.6f,
                                 Mathf.PerlinNoise(z * 3.3f + seed * 0.7f, x * 2.1f + y * 1.9f) - 0.5f) * (2f * jitter);
            return c + rot * l;
        }
        float ix = h.x - bv, iy = h.y - bv, iz = h.z - bv;
        bool Hidden(Vector3 localN) => hide.HasValue && Vector3.Dot(rot * localN, hide.Value) > 0.8f;   // 다른 것에 늘 가려지는 면 (담 속 쪽 등)
        foreach (int s in new[] { -1, 1 })
        {
            if (!Hidden(Vector3.right * s))
                Poly(g, m, new[] { W(s * h.x, -iy, -iz), W(s * h.x, iy, -iz), W(s * h.x, iy, iz), W(s * h.x, -iy, iz) }, gr, c, null, sub);
            if ((s > 0 || !skipBottom) && !Hidden(Vector3.up * s))
                Poly(g, s > 0 && top.HasValue ? top.Value : m, new[] { W(-ix, s * h.y, -iz), W(ix, s * h.y, -iz), W(ix, s * h.y, iz), W(-ix, s * h.y, iz) }, gr, c, null, sub);
            if (!Hidden(Vector3.forward * s))
                Poly(g, m, new[] { W(-ix, -iy, s * h.z), W(ix, -iy, s * h.z), W(ix, iy, s * h.z), W(-ix, iy, s * h.z) }, gr, c, null, sub);
        }
        if (bv <= 0f) return;
        foreach (int sa in new[] { -1, 1 })
            foreach (int sb in new[] { -1, 1 })
            {
                if (!(skipBottom && sb < 0)) Poly(g, m, new[] { W(sa * h.x, sb * iy, -iz), W(sa * ix, sb * h.y, -iz), W(sa * ix, sb * h.y, iz), W(sa * h.x, sb * iy, iz) }, gr, c, null, sub);
                if (!(skipBottom && sa < 0)) Poly(g, m, new[] { W(-ix, sa * h.y, sb * iz), W(-ix, sa * iy, sb * h.z), W(ix, sa * iy, sb * h.z), W(ix, sa * h.y, sb * iz) }, gr, c, null, sub);
                Poly(g, m, new[] { W(sa * h.x, -iy, sb * iz), W(sa * ix, -iy, sb * h.z), W(sa * ix, iy, sb * h.z), W(sa * h.x, iy, sb * iz) }, gr, c, null, sub);
            }
        foreach (int sx in new[] { -1, 1 })
            foreach (int sy in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                {
                    if (skipBottom && sy < 0) continue;
                    Poly(g, m, new[] { W(sx * h.x, sy * iy, sz * iz), W(sx * ix, sy * h.y, sz * iz), W(sx * ix, sy * iy, sz * h.z) }, gr, c, null, sub);
                }
    }

    /// <summary>a → b 로 놓인 각재 (널 · 들보 · 난간). up 은 단면의 위쪽, w = 폭 · t = 두께.</summary>
    public void Beam(G g, M m, Vector3 a, Vector3 b, float w, float t, Vector3 up, float bevel = 0.015f, M? top = null, bool skipBottom = false)
    {
        Vector3 d = b - a;
        if (d.sqrMagnitude < 1e-6f) return;
        Vector3 dn = d.normalized;
        if (Mathf.Abs(Vector3.Dot(dn, up.normalized)) > 0.99f) up = Mathf.Abs(dn.y) < 0.9f ? Vector3.up : Vector3.forward;
        Quaternion rot = Quaternion.LookRotation(dn, up);
        // 밑면이 땅 · 아래를 보는 눕힌 각재는 밑면을 뺀다 — 게임 카메라는 늘 위에서 본다 (폰 세모)
        bool flatLying = Vector3.Dot(rot * Vector3.up, Vector3.up) > 0.7f;
        Box(g, m, (a + b) * 0.5f, new Vector3(w, t, d.magnitude), rot, bevel, Vector3.forward, 0f, skipBottom || flatLying, top);
    }

    // ── 기둥 · 통 ────────────────────────────────────────────────

    /// <summary>n각 기둥 (아래 r0 → 위 r1). 옆면은 결이 기둥 방향. cap 이 있으면 윗면(마구리), point 면 위를 뾰족하게(말뚝).</summary>
    public void Prism(G g, M m, Vector3 bottom, Vector3 top, int sides, float r0, float r1, M? cap = null, float point = 0f, float twist = 0f, float wobble = 0f, RectInt? sub = null)
    {
        Vector3 ax = top - bottom;
        float len = ax.magnitude;
        if (len < 1e-4f) return;
        Vector3 up = ax / len;
        Vector3 s = Vector3.Cross(up, Mathf.Abs(up.y) < 0.95f ? Vector3.up : Vector3.right).normalized;
        Vector3 f = Vector3.Cross(s, up);
        var lo = new Vector3[sides]; var hi = new Vector3[sides];
        for (int i = 0; i < sides; i++)
        {
            float a = (i + 0.5f) / sides * Mathf.PI * 2f + twist;
            float j0 = 1f + (wobble > 0f ? F(-wobble, wobble) : 0f), j1 = 1f + (wobble > 0f ? F(-wobble, wobble) : 0f);
            Vector3 dir = s * Mathf.Cos(a) + f * Mathf.Sin(a);
            lo[i] = bottom + dir * r0 * j0;
            hi[i] = top + dir * r1 * j1;
        }
        Vector3 mid = (bottom + top) * 0.5f;
        for (int i = 0; i < sides; i++)
        {
            int k = (i + 1) % sides;
            Poly(g, m, new[] { lo[i], lo[k], hi[k], hi[i] }, up, mid, null, sub);
        }
        if (point > 0f)
        {
            Vector3 tip = top + up * point;
            for (int i = 0; i < sides; i++) Poly(g, cap ?? m, new[] { hi[i], hi[(i + 1) % sides], tip }, up, mid, null, cap.HasValue && cap.Value != m ? (RectInt?)null : sub);
        }
        else if (cap.HasValue)
            Poly(g, cap.Value, hi, s, null, up, cap.Value == m ? sub : null);
    }

    /// <summary>
    /// 돌림 모양 (옹기 · 두레박 · 볏가리 · 갓). prof = (반지름, 높이) 아래 → 위. 매끈한 법선.
    /// UV — u 는 둘레(가장 넓은 둘레를 칸 폭에 맞춘다), v 는 옆선 길이. uFront(0 ~ 1)가 front 방향을 보도록 돌린다.
    /// </summary>
    public void Lathe(G g, M m, Vector3 c, IList<Vector2> prof, int seg, Vector3 front, float uFront = 0.5f, bool closeTop = false, M? topMat = null, float jitter = 0f, float vScale = 1f, RectInt? sub = null, Vector3? axis = null, float density = 1f)
    {
        RectInt r = sub ?? Full;
        float maxR = 0f; foreach (Vector2 q in prof) maxR = Mathf.Max(maxR, q.x);
        float circ = maxR * Mathf.PI * 2f * Ppm * density;
        vScale *= density;
        float uS = Mathf.Min(1f, (r.width - 1f) / Mathf.Max(1f, circ));
        var vs = new float[prof.Count];
        for (int i = 1; i < prof.Count; i++) vs[i] = vs[i - 1] + Vector2.Distance(prof[i], prof[i - 1]) * Ppm * vScale;
        float vS = Mathf.Min(1f, (r.height - 1f) / Mathf.Max(1f, vs[prof.Count - 1]));
        Vector3 up = (axis ?? Vector3.up).normalized;
        Vector3 ex = Vector3.Cross(up, Mathf.Abs(up.y) < 0.95f ? Vector3.up : Vector3.forward).normalized;
        if (Mathf.Abs(up.y) >= 0.95f) ex = Vector3.right;
        Vector3 ez = Vector3.Cross(ex, up);
        Vector3 fp = front - up * Vector3.Dot(front, up);
        float a0 = Mathf.Atan2(Vector3.Dot(fp, ez), Vector3.Dot(fp, ex)) - uFront * Mathf.PI * 2f;
        var p = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        int rows = prof.Count;
        var jit = new float[seg];
        for (int i = 0; i < seg; i++) jit[i] = jitter > 0f ? F(-jitter, jitter) : 0f;
        for (int i = 0; i <= seg; i++)
        {
            float a = a0 + i / (float)seg * Mathf.PI * 2f;
            Vector3 dir = ex * Mathf.Cos(a) + ez * Mathf.Sin(a);
            float jj = 1f + jit[i % seg];
            for (int k = 0; k < rows; k++)
            {
                Vector2 q = prof[k];
                p.Add(c + dir * q.x * jj + up * q.y);
                Vector2 d = prof[Mathf.Min(rows - 1, k + 1)] - prof[Mathf.Max(0, k - 1)];
                n.Add((dir * d.y - up * d.x).normalized);
                uv.Add(new Vector2(r.x + 0.5f + i / (float)seg * circ * uS, r.y + 0.5f + vs[k] * vS));
            }
        }
        for (int i = 0; i < seg; i++)
            for (int k = 0; k + 1 < rows; k++)
            {
                int a = i * rows + k, b2 = (i + 1) * rows + k;
                t.AddRange(new[] { a, b2, b2 + 1, a, b2 + 1, a + 1 });
            }
        Raw(g, m, p, n, uv, t);
        if (closeTop && prof[rows - 1].x > 0.001f)
        {
            var ring = new Vector3[seg];
            for (int i = 0; i < seg; i++)
            {
                float a = a0 + i / (float)seg * Mathf.PI * 2f;
                ring[i] = c + (ex * Mathf.Cos(a) + ez * Mathf.Sin(a)) * prof[rows - 1].x * (1f + jit[i]) + up * prof[rows - 1].y;
            }
            Poly(g, topMat ?? m, ring, ex, null, up, topMat.HasValue && topMat.Value != m ? (RectInt?)null : sub);
        }
    }

    // ── 돌 · 덩이 ────────────────────────────────────────────────

    private static readonly Dictionary<int, (Vector3[] v, int[] t)> icos = new();

    public static (Vector3[] v, int[] t) Ico(int subdiv)
    {
        if (icos.TryGetValue(subdiv, out var m)) return m;
        float t = (1f + Mathf.Sqrt(5f)) / 2f;
        var verts = new List<Vector3>
        {
            new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0), new(0, -1, t), new(0, 1, t), new(0, -1, -t), new(0, 1, -t),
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
        return icos[subdiv] = (verts.ToArray(), tris.ToArray());
    }

    /// <summary>
    /// 돌 — 각진 면(평면 법선), 밑은 납작 · 땅에 묻힌다(sink = 높이 중 땅 아래 비율, c.y 가 땅). wetBelow 보다 낮은 면은 젖은 돌 재질.
    /// </summary>
    public void Rock(G g, M m, Vector3 c, Vector3 size, float yaw, int subdiv = 1, float bump = 0.22f, float sink = 0.3f, float wetBelow = -99f, M wet = M.StoneWet, M? topMat = null)
    {
        var (v, tri) = Ico(subdiv);
        float seed = F(0f, 100f);
        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
        var pos = new Vector3[v.Length];
        for (int k = 0; k < v.Length; k++)
        {
            Vector3 n = v[k];
            float d = 1f + (Mathf.PerlinNoise(n.x * 1.9f + seed, n.z * 1.9f + n.y * 1.1f + seed) - 0.5f) * 2f * bump;
            Vector3 s = Vector3.Scale(n * d, size * 0.5f);
            if (s.y < -size.y * 0.2f) s.y = -size.y * 0.2f + (s.y + size.y * 0.2f) * 0.25f;   // 밑은 납작하게
            if (s.y > size.y * 0.3f) s.y = size.y * 0.3f + (s.y - size.y * 0.3f) * 0.7f;      // 위도 살짝 눌러 넓적하게
            pos[k] = c + rot * s + Vector3.up * ((0.275f - sink * 0.715f) * size.y);           // 밑 ≈ c.y - sink × 높이
        }
        for (int i = 0; i < tri.Length; i += 3)
        {
            Vector3 a = pos[tri[i]], b = pos[tri[i + 1]], d = pos[tri[i + 2]];
            if (Mathf.Max(a.y, Mathf.Max(b.y, d.y)) < c.y - 0.02f) continue;   // 땅 속 면은 버린다
            float cy = (a.y + b.y + d.y) / 3f;
            Vector3 nn = Vector3.Cross(b - a, d - a);
            M mm = cy < wetBelow ? wet : (topMat.HasValue && nn.normalized.y > 0.6f ? topMat.Value : m);
            Poly(g, mm, new[] { a, b, d }, Vector3.right, null, nn, null, false);
        }
    }

    /// <summary>둥근 덩이 (잎) — 매끈한 법선, 세모마다 칸 안 아무 데서 이어지게.</summary>
    public void Lump(G g, M m, Vector3 c, Vector3 size, float yaw, int subdiv = 1, float bump = 0.18f, float flatBottom = 0.35f)
    {
        var (v, tri) = Ico(subdiv);
        float seed = F(0f, 100f);
        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
        var pos = new Vector3[v.Length];
        for (int k = 0; k < v.Length; k++)
        {
            Vector3 n = v[k];
            float d = 1f + (Mathf.PerlinNoise(n.x * 2.3f + seed, n.z * 2.3f + n.y * 1.3f + seed) - 0.5f) * 2f * bump;
            Vector3 s = Vector3.Scale(n * d, size * 0.5f);
            if (s.y < -size.y * flatBottom) s.y = -size.y * flatBottom + (s.y + size.y * flatBottom) * 0.25f;
            pos[k] = c + rot * s;
        }
        var acc = new Vector3[v.Length];
        for (int i = 0; i < tri.Length; i += 3)
        {
            Vector3 nn = Vector3.Cross(pos[tri[i + 1]] - pos[tri[i]], pos[tri[i + 2]] - pos[tri[i]]);
            acc[tri[i]] += nn; acc[tri[i + 1]] += nn; acc[tri[i + 2]] += nn;
        }
        Buf b = Bufs[(int)g];
        Vector2 org = TileOrigin(m);
        for (int i = 0; i < tri.Length; i += 3)
        {
            int o = b.V.Count;
            Vector3 fn = Vector3.Cross(pos[tri[i + 1]] - pos[tri[i]], pos[tri[i + 2]] - pos[tri[i]]).normalized;
            Vector3 u = Vector3.Cross(fn, Mathf.Abs(fn.y) < 0.9f ? Vector3.up : Vector3.forward).normalized, vv = Vector3.Cross(fn, u);
            Vector2 baseUv = new(F(2f, Tile - 14f), F(2f, Tile - 14f));
            Vector2 q0 = new(Vector3.Dot(pos[tri[i]], u), Vector3.Dot(pos[tri[i]], vv));
            for (int k = 0; k < 3; k++)
            {
                Vector3 pp = pos[tri[i + k]];
                b.V.Add(pp); b.N.Add(acc[tri[i + k]].normalized);
                Vector2 q = (new Vector2(Vector3.Dot(pp, u), Vector3.Dot(pp, vv)) - q0) * Ppm;
                q.x = Mathf.Clamp(baseUv.x + q.x, 0.5f, Tile - 0.5f); q.y = Mathf.Clamp(baseUv.y + q.y, 0.5f, Tile - 0.5f);
                b.UV.Add((org + q) / Atlas);
            }
            b.T.Add(o); b.T.Add(o + 1); b.T.Add(o + 2);
        }
    }

    // ── 카드 (풀 · 모 · 갈대) ────────────────────────────────────

    /// <summary>
    /// 선 카드 — 밑동 at, yaw 로 돈 판 planes 장 (십자). 크기는 그림 칸 크기 그대로(1m = 23.5칸) × scale.
    /// 법선은 거의 위로 — 판이 앞 · 뒤 어느 쪽에서도 풀밭처럼 같은 밝기.
    /// </summary>
    public void Card(G g, M m, RectInt cell, Vector3 at, float yaw, float scale = 1f, int planes = 2, float lean = 0f)
    {
        float w = cell.width / Ppm * scale, h = cell.height / Ppm * scale;
        Vector2 org = TileOrigin(m);
        Buf b = Bufs[(int)g];
        for (int k = 0; k < planes; k++)
        {
            float a = (yaw + k * 180f / planes) * Mathf.Deg2Rad;
            var side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Vector3 fn = Vector3.Cross(side, Vector3.up);
            Vector3 top = Vector3.up * h + fn * lean * h;
            Vector3 n = (Vector3.up * 0.85f + fn * 0.15f).normalized;
            int o = b.V.Count;
            Vector3[] p = { at - side * w * 0.5f, at + side * w * 0.5f, at + side * w * 0.5f + top, at - side * w * 0.5f + top };
            Vector2[] uv = { new(cell.xMin + 0.01f, cell.yMin + 0.01f), new(cell.xMax - 0.01f, cell.yMin + 0.01f), new(cell.xMax - 0.01f, cell.yMax - 0.01f), new(cell.xMin + 0.01f, cell.yMax - 0.01f) };
            for (int i = 0; i < 4; i++) { b.V.Add(p[i]); b.N.Add(n); b.UV.Add((org + uv[i]) / Atlas); }
            b.T.AddRange(new[] { o, o + 2, o + 1, o, o + 3, o + 2 });
        }
    }

    /// <summary>바닥에 깐 판 (물 낯) — 세계 좌표 2.04m 칸마다 잘라 그림이 이음 없이 이어진다.</summary>
    public void FlatTiled(G g, M m, Rect r, float y)
    {
        float cell = Tile / Ppm;
        for (float x = Mathf.Floor(r.xMin / cell) * cell; x < r.xMax; x += cell)
            for (float z = Mathf.Floor(r.yMin / cell) * cell; z < r.yMax; z += cell)
            {
                float xa = Mathf.Max(x, r.xMin), xb = Mathf.Min(x + cell, r.xMax), za = Mathf.Max(z, r.yMin), zb = Mathf.Min(z + cell, r.yMax);
                if (xb - xa < 1e-3f || zb - za < 1e-3f) continue;
                Vector2 U(float px, float pz) => new(Mathf.Clamp((px - x) * Ppm, 0.25f, Tile - 0.25f), Mathf.Clamp((pz - z) * Ppm, 0.25f, Tile - 0.25f));
                Raw(g, m, new[] { new Vector3(xa, y, za), new Vector3(xa, y, zb), new Vector3(xb, y, zb), new Vector3(xb, y, za) }, new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
                    new[] { U(xa, za), U(xa, zb), U(xb, zb), U(xb, za) }, new[] { 0, 1, 2, 0, 2, 3 });
            }
    }

    /// <summary>
    /// 넓은 판 한 장 (p0 에서 u · v 두 변) — 2.04m 칸마다 잘라 재질을 원래 밀도로 이어 붙인다(넓은 지붕 · 둑마루). 결은 u.
    /// 같은 그림이 반복되므로 이음 없이 이어지는(가장자리가 맞는) 칸에만 쓴다.
    /// </summary>
    public void TiledQuad(G g, M m, Vector3 p0, Vector3 u, Vector3 v, Vector3 normal)
    {
        float cell = Tile / Ppm, lu = u.magnitude, lv = v.magnitude;
        Vector3 du = u / Mathf.Max(1e-4f, lu), dv = v / Mathf.Max(1e-4f, lv);
        float su = F(0f, cell), sv = F(0f, cell);   // 칸 이음 자리를 판마다 다르게
        for (float a = -su; a < lu; a += cell)
            for (float b = -sv; b < lv; b += cell)
            {
                float a0 = Mathf.Max(0f, a), a1 = Mathf.Min(lu, a + cell), b0 = Mathf.Max(0f, b), b1 = Mathf.Min(lv, b + cell);
                if (a1 - a0 < 1e-3f || b1 - b0 < 1e-3f) continue;
                Vector2 U(float x, float y) => new(Mathf.Clamp((x - a) * Ppm, 0.25f, Tile - 0.25f), Mathf.Clamp((y - b) * Ppm, 0.25f, Tile - 0.25f));
                Raw(g, m, new[] { p0 + du * a0 + dv * b0, p0 + du * a1 + dv * b0, p0 + du * a1 + dv * b1, p0 + du * a0 + dv * b1 },
                    new[] { normal, normal, normal, normal }, new[] { U(a0, b0), U(a1, b0), U(a1, b1), U(a0, b1) }, new[] { 0, 1, 2, 0, 2, 3 });
            }
    }

    // ── 줄 · 관 ──────────────────────────────────────────────────

    /// <summary>길을 따라 가는 관 (새끼줄 · 굽은 가지). 결은 길 방향.</summary>
    public void Tube(G g, M m, IList<Vector3> path, float r, int sides = 4)
    {
        if (path.Count < 2) return;
        Vector3[] prev = null;
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 d = (path[Mathf.Min(path.Count - 1, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized;
            Vector3 s = Vector3.Cross(d, Mathf.Abs(d.y) < 0.95f ? Vector3.up : Vector3.right).normalized;
            Vector3 f = Vector3.Cross(s, d);
            var ring = new Vector3[sides];
            for (int k = 0; k < sides; k++)
            {
                float a = (k + 0.5f) / sides * Mathf.PI * 2f;
                ring[k] = path[i] + (s * Mathf.Cos(a) + f * Mathf.Sin(a)) * r;
            }
            if (prev != null)
            {
                Vector3 mid = (path[i] + path[i - 1]) * 0.5f;
                for (int k = 0; k < sides; k++)
                    Poly(g, m, new[] { prev[k], prev[(k + 1) % sides], ring[(k + 1) % sides], ring[k] }, path[i] - path[i - 1], mid);
            }
            prev = ring;
        }
    }

    /// <summary>a → b 사이 처진 줄 (처짐 sag m).</summary>
    public static List<Vector3> Sag(Vector3 a, Vector3 b, float sag, int n = 6)
    {
        var l = new List<Vector3>();
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n;
            l.Add(Vector3.Lerp(a, b, t) + Vector3.down * sag * 4f * t * (1f - t));
        }
        return l;
    }

    // ── 길게 민 단면 (논두렁 · 이랑 · 둑 · 담 속) ──────────────────────

    /// <summary>
    /// path 를 따라 단면 prof(옆 거리 o, 높이 y)를 민다. side[i] 는 그 점의 옆 방향(+o 쪽). 띠(단면 두 점 사이)마다 재질 bandMat.
    /// 매끈한 법선(둥근 단면). UV — u 는 길이(23.5칸/m, 칸을 넘으면 그 자리에서 이음), v 는 단면 길이. widthMul 은 점마다 폭 배율.
    /// </summary>
    public void Loft(G g, IList<Vector3> path, IList<Vector3> side, IList<Vector2> prof, IList<M> bandMat, bool closed = false, IList<float> widthMul = null)
    {
        int n = path.Count, pc = prof.Count;
        if (n < 2) return;
        int segs = closed ? n : n - 1;
        var pv = new float[pc];
        for (int k = 1; k < pc; k++) pv[k] = pv[k - 1] + Vector2.Distance(prof[k], prof[k - 1]) * Ppm;
        for (int band = 0; band + 1 < pc; band++)
        {
            M m = bandMat[Mathf.Min(band, bandMat.Count - 1)];
            float bandV = pv[band + 1] - pv[band];
            float vS = Mathf.Min(1f, (Tile - 1f) / Mathf.Max(1f, bandV));
            float vOff = F(0f, Mathf.Max(0f, Tile - 1f - bandV * vS));
            float u = F(0f, 20f);
            var P = new List<Vector3>(); var N = new List<Vector3>(); var UV = new List<Vector2>(); var T = new List<int>();
            Vector3 At(int i, int k) { float wm = widthMul != null ? widthMul[i % n] : 1f; return path[i % n] + side[i % n] * prof[k].x * wm + Vector3.up * prof[k].y; }
            Vector3 Nrm(int i, int k)
            {
                Vector2 d = prof[Mathf.Min(pc - 1, k + 1)] - prof[Mathf.Max(0, k - 1)];
                return (-side[i % n] * d.y + Vector3.up * d.x).normalized;
            }
            for (int i = 0; i < segs; i++)
            {
                Vector3 a0 = At(i, band), a1 = At(i, band + 1), b0 = At(i + 1, band), b1 = At(i + 1, band + 1);
                float len = Vector3.Distance((a0 + a1) * 0.5f, (b0 + b1) * 0.5f) * Ppm;
                if (u + len > Tile - 1f) u = F(0f, Mathf.Max(0f, Tile - 1f - len));
                float u1 = u + Mathf.Min(len, Tile - 1f);
                int o = P.Count;
                P.Add(a0); P.Add(a1); P.Add(b1); P.Add(b0);
                N.Add(Nrm(i, band)); N.Add(Nrm(i, band + 1)); N.Add(Nrm(i + 1, band + 1)); N.Add(Nrm(i + 1, band));
                UV.Add(new Vector2(u + 0.5f, vOff + 0.5f)); UV.Add(new Vector2(u + 0.5f, vOff + 0.5f + bandV * vS));
                UV.Add(new Vector2(u1 + 0.5f, vOff + 0.5f + bandV * vS)); UV.Add(new Vector2(u1 + 0.5f, vOff + 0.5f));
                T.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
                u = u1;
            }
            Raw(g, m, P, N, UV, T);
        }
    }

    // ── 굽기 ─────────────────────────────────────────────────────

    /// <summary>재질 그림 — 저장된 PNG(atlas_gen.py)를 읽어 새 텍스처로 (가져오기 설정과 상관없이 읽힌다).</summary>
    public static Texture2D LoadAtlas()
    {
        var tex = new Texture2D(Atlas, Atlas, TextureFormat.RGBA32, false) { name = "Props3D_Atlas", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        string full = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), AtlasPath);
        if (System.IO.File.Exists(full)) tex.LoadImage(System.IO.File.ReadAllBytes(full), false);
        else Debug.LogError($"[Props3D] 재질 그림이 없다 — {AtlasPath}");
        tex.name = "Props3D_Atlas"; tex.filterMode = FilterMode.Point; tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    /// <summary>한옥과 같은 셰이더(SeeThroughLit · 양면 · 알파 잘라내기)의 소품 재질.</summary>
    public static Material SolidMaterial(Texture2D atlas)
    {
        var m = new Material(SeeThrough.LitShader()) { name = "Props3D_Solid" };
        m.SetTexture("_BaseMap", atlas); m.mainTexture = atlas;
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Cutoff", 0.5f);
        m.SetFloat("_Cull", 0f);
        m.doubleSidedGI = true;
        m.SetFloat("_Smoothness", 0f);
        m.SetFloat("_SpecularHighlights", 0f);
        m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        return m;
    }

    /// <summary>모은 것 → 메시 (무리 하나). 없으면 null.</summary>
    public Mesh ToMesh(G g, string name)
    {
        Buf b = Bufs[(int)g];
        if (b.T.Count == 0) return null;
        var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(b.V); mesh.SetNormals(b.N); mesh.SetUVs(0, b.UV); mesh.SetTriangles(b.T, 0);
        mesh.RecalculateBounds();
        return mesh;
    }
}
