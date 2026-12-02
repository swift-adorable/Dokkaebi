using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 【소굴 가게 앞 살림 · 돌문 — 3D】 (2026-11-25 · 결정 2-167 ⑧ ⑨)
/// 가게마다 처마 밖 앞마당에 쓰임새를 내놓는다 — 폰 카메라(55°)에서 지붕 · 기둥 · 상인에 가리지 않고 한눈에 읽히게.
///   · 대장간 — 돌 화덕(숯불 · 굴뚝) · 숯 바구니 · 그루터기 위 큰 모루(뿔 · 망치 · 집게) · 담금 물통 · 칼 둘 · 도끼 · 낫을 건 널판
///   · 잡화 가게 — 평상 좌판(곶감 바구니 · 채소 바구니 · 항아리 · 천 필 · 자루) · 처마에 곶감 줄 · 오른쪽 부뚜막(가마솥 · 아궁이 불)
///   · 약탕간 — 서랍 약장(놋 고리) · 약연 · 약초 채반 · 처마에 약초 다발 · 오른쪽 약탕(화로 + 약탕기)
///   · 장부방 — 서안(펼친 장부 · 주판 · 벼루 · 붓) · 책 더미 · 돈궤(엽전 꾸러미)
///   · 작업대 — 긴 작업상(톱 · 대패 · 망치 · 판재 · 대팻밥) · 모탕 위 통나무 · 기대 세운 판재 · 처마에 탕개톱
/// 돌문 = 깎은 돌(모서리 빗면 · 흔들린 꼭짓점 — Stone.cs) 두 단 돌계단 · 주춧돌 · 새긴 판을 두른 돌기둥 · 이맛돌(현판 · 둥근 무늬) · 받침 두 단 + 귀 들린 옥개석(기왓골 · 치미) · 물때 · 틈 이끼 · 밝은 문틀 · 어두운 문판(테 · 가운데 이음 · 사신패 홈 넷 · 둥근 무늬 · 쇠고리) + 석등 둘(빛 받지 않는 등 창).
/// 재질은 굴과 같은 가방(재질마다 서브메시 하나).
/// </summary>
public static partial class BunkerHollowMesh
{
    /// <summary>local(부모 기준) 좌표로 그린 것을 메시 하나(재질마다 서브메시)로 세운다.</summary>
    public static GameObject Piece(Transform parent, string name, System.Action draw)
    {
        Dictionary<string, Bag> saved = bags;
        bags = NewBags();
        draw();
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>();
        var tris = new List<List<int>>(); var subMats = new List<Material>(); var shadowAny = false;
        foreach (var pair in bags)
        {
            Bag b = pair.Value;
            if (b.V.Count == 0) continue;
            int off = v.Count;
            v.AddRange(b.V); n.AddRange(b.N); uv.AddRange(b.UV);
            var t = new List<int>(b.T.Count);
            foreach (int i in b.T) t.Add(i + off);
            tris.Add(t); subMats.Add(b.Mat);
            shadowAny |= b.Shadows;
        }
        bags = saved;
        if (v.Count == 0) return go;
        var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetColors(White(v.Count));
        mesh.subMeshCount = tris.Count;
        for (int i = 0; i < tris.Count; i++) mesh.SetTriangles(tris[i], i);
        mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterials = subMats.ToArray();
        r.shadowCastingMode = shadowAny ? ShadowCastingMode.On : ShadowCastingMode.Off;
        r.receiveShadows = true;
        return go;
    }

    // ── 작은 도형 ─────────────────────────────────────────

    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    /// <summary>공 — 위아래가 닫힌 돌림 몸통.</summary>
    private static void Ball(Bag b, Vector3 c, float r, int sides = 8)
        => Lathe(b, c - Vector3.up * r, new[] { 0f, r * 0.3f, r, r * 1.7f, r * 2f }, new[] { r * 0.05f, r * 0.72f, r, r * 0.72f, r * 0.05f }, sides, 0f);

    /// <summary>선 원판 — 앞(-z)을 본다.</summary>
    private static void VDisc(Bag b, Vector3 c, float r, int sides = 14)
    {
        int i0 = b.V.Count;
        b.V.Add(c); b.N.Add(Vector3.back); b.UV.Add(Vector2.zero);
        for (int s = 0; s <= sides; s++)
        {
            float a = s / (float)sides * Mathf.PI * 2f;
            b.V.Add(c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r); b.N.Add(Vector3.back);
            b.UV.Add(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r));
        }
        for (int s = 0; s < sides; s++) b.T.AddRange(new[] { i0, i0 + s + 1, i0 + s + 2 });
    }

    /// <summary>선 고리 — 앞(-z)을 보는 둥근 테(쇠고리 · 새긴 동그라미).</summary>
    private static void VRing(Bag b, Vector3 c, float r, float thick, int seg = 16)
    {
        var path = new List<Vector3>(); var rad = new List<float>();
        for (int i = 0; i <= seg; i++)
        {
            float a = i / (float)seg * Mathf.PI * 2f;
            path.Add(c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r); rad.Add(thick);
        }
        Tube(b, path, rad, 5, 0f, 0);
    }

    /// <summary>두 점을 잇는 막대.</summary>
    private static void Stick(Bag b, Vector3 a, Vector3 c, float r, int sides = 6)
        => Tube(b, new List<Vector3> { a, c }, new List<float> { r, r }, sides, 0f, 0);

    /// <summary>판 테두리 — 앞면에 붙은 네 줄 (x0..x1, y0..y1, z 앞면).</summary>
    private static void Frame(Bag b, float x0, float x1, float y0, float y1, float z, float w, float depth)
    {
        float cx = (x0 + x1) * 0.5f, lx = x1 - x0;
        BoxGeo(b, V(cx, y0, z), V(lx, w, depth));
        BoxGeo(b, V(cx, y1 - w, z), V(lx, w, depth));
        BoxGeo(b, V(x0 + w * 0.5f, y0, z), V(w, y1 - y0, depth));
        BoxGeo(b, V(x1 - w * 0.5f, y0, z), V(w, y1 - y0, depth));
    }

    /// <summary>줄에 꿰어 처마에 매단 것 — 위(top)에서 아래로 count 알.</summary>
    private static void Strand(Bag rope, Bag bead, Vector3 top, float len, int count, float r)
    {
        Stick(rope, top, top + Vector3.down * len, 0.012f, 4);
        for (int i = 0; i < count; i++)
        {
            float t = (i + 0.7f) / count;
            Ball(bead, top + Vector3.down * (len * t) + new Vector3((i % 2 == 0 ? 1f : -1f) * r * 0.35f, 0f, 0f), r, 7);
        }
    }

    /// <summary>약초 · 곡식 다발 — 묶은 목이 위, 아래로 퍼진다(거꾸로 매단 다발).</summary>
    private static void Bundle(Bag rope, Bag herb, Vector3 top, float len, float r)
    {
        Stick(rope, top, top + Vector3.down * 0.18f, 0.012f, 4);
        Lathe(herb, top + Vector3.down * (0.18f + len), new[] { 0f, len * 0.25f, len * 0.8f, len }, new[] { r * 0.6f, r, r * 0.45f, r * 0.3f }, 7, 0.25f, Mathf.RoundToInt(top.x * 10f));
        Lathe(rope, top + Vector3.down * 0.22f, new[] { 0f, 0.05f }, new[] { r * 0.34f, r * 0.34f }, 7, 0f);
    }

    // ── 가게 앞마당 ─────────────────────────────────────────

    /// <summary>
    /// 가게 앞 살림을 세운다. house 좌표: 바닥 y = 0, 앞(-z). hx · hz = 건물 반폭 · 반깊이(기단 안쪽), zf = 앞 기둥 줄(앞마당은 -hz ~ zf),
    /// beamY = 앞 도리 아래(처마 밑에 매다는 높이).
    /// </summary>
    public static void ShopFront(Transform house, string id, float hx, float hz, float zf, float beamY)
    {
        Piece(house, "ShopFront", () =>
        {
            float zy = (-hz + zf) * 0.5f;   // 앞마당 가운데
            switch (id)
            {
                case BuildingTable.Smithy: Smithy(hx, hz, zf, zy, beamY); break;
                case BuildingTable.GeneralStore: Store(hx, hz, zf, zy, beamY); break;
                case BuildingTable.Apothecary: Apothecary(hx, hz, zf, zy, beamY); break;
                case BuildingTable.LedgerRoom: Ledger(hx, hz, zf, zy); break;
                case BuildingTable.Workbench: Workshop(hx, hz, zf, zy, beamY); break;
            }
        });
    }

    /// <summary>불꽃 그림을 둘 자리(house 좌표) — 화덕 · 아궁이 · 약탕 화로.</summary>
    public static IEnumerable<(Vector3 at, float scale)> ShopFlames(string id, float hx, float hz, float zf)
    {
        float zy = (-hz + zf) * 0.5f;
        switch (id)
        {
            case BuildingTable.Smithy: yield return (V(-hx + 1.0f, 0.72f, zy - 0.12f), 1.1f); break;
            case BuildingTable.GeneralStore: yield return (V(hx - 0.42f, 0.02f, zy - 0.62f), 0.7f); break;
            case BuildingTable.Apothecary: yield return (V(hx - 0.9f, 0.22f, -hz + 0.3f), 0.55f); break;
        }
    }

    private static void Smithy(float hx, float hz, float zf, float zy, float beamY)
    {
        // 돌 화덕 — 왼쪽. 몸 · 밝은 테 · 숯불 · 앞 재받이 아궁이 · 뒤 굴뚝
        Vector3 f = V(-hx + 1.0f, 0f, zy);
        BoxGeo(B("stone"), f, V(1.45f, 0.68f, 1.05f));
        BoxGeo(B("stoneLight"), f + V(0f, 0.68f, -0.46f), V(1.55f, 0.1f, 0.14f));
        BoxGeo(B("stoneLight"), f + V(0f, 0.68f, 0.3f), V(1.55f, 0.1f, 0.46f));
        BoxGeo(B("stoneLight"), f + V(-0.7f, 0.68f, -0.08f), V(0.16f, 0.1f, 0.62f));
        BoxGeo(B("stoneLight"), f + V(0.7f, 0.68f, -0.08f), V(0.16f, 0.1f, 0.62f));
        // 숯 바닥 — 검은 숯 사이로 붉은 불 · 가운데 노란 불땀 (평평한 판 대신 덩이들)
        BoxGeo(B("emberDeep"), f + V(0f, 0.69f, -0.08f), V(1.24f, 0.02f, 0.62f));
        var coal = new System.Random(5);
        for (int cxi = 0; cxi < 13; cxi++)
        for (int czi = 0; czi < 6; czi++)
        {
            float px = -0.55f + cxi * 0.092f + ((float)coal.NextDouble() - 0.5f) * 0.05f;
            float pz = -0.3f + czi * 0.105f + ((float)coal.NextDouble() - 0.5f) * 0.04f;
            float centre = 1f - Mathf.Clamp01(new Vector2(px / 0.6f, pz / 0.32f).magnitude);
            double roll = coal.NextDouble();
            string mk = roll < centre * 0.35 ? "glow" : roll < 0.25 + centre * 0.55 ? "ember" : "dark";
            float sz = 0.03f + (float)coal.NextDouble() * 0.02f;
            Rock(B(mk), f + V(px, 0.7f, -0.08f + pz), V(sz, 0.03f + (float)coal.NextDouble() * 0.03f, sz * 0.9f), cxi * 5 + czi);
        }
        BoxGeo(B("groove"), f + V(0f, 0.08f, -0.53f), V(0.56f, 0.34f, 0.02f));
        BoxGeo(B("ember"), f + V(0f, 0.1f, -0.545f), V(0.42f, 0.14f, 0.02f));
        BoxGeo(B("stoneLight"), f + V(0f, 0.42f, -0.55f), V(0.7f, 0.08f, 0.05f));
        float cy = 0.78f;
        float[] cw = { 0.95f, 0.8f, 0.66f };
        for (int k = 0; k < 3; k++)
        {
            BoxGeo(B(k % 2 == 0 ? "stone" : "stoneDark"), f + V(0f, cy, 0.38f), V(cw[k], 0.5f, 0.34f));
            cy += 0.5f;
        }
        BoxGeo(B("stoneLight"), f + V(0f, cy, 0.38f), V(0.78f, 0.08f, 0.44f));
        // 숯 바구니 — 화덕 왼쪽 앞
        Vector3 cb = f + V(-0.95f, 0f, -0.3f);
        Lathe(B("straw"), cb, new[] { 0f, 0.03f, 0.22f, 0.3f }, new[] { 0.16f, 0.22f, 0.26f, 0.27f }, 12, 0.03f);
        Lathe(B("rope"), cb + Vector3.up * 0.27f, new[] { 0f, 0.03f }, new[] { 0.275f, 0.275f }, 12, 0f);
        for (int k = 0; k < 7; k++) Rock(B("dark"), cb + V(Mathf.Cos(k * 0.9f) * 0.13f * (k % 2 + 0.3f), 0.27f, Mathf.Sin(k * 0.9f) * 0.12f * (k % 2 + 0.3f)), V(0.07f, 0.05f, 0.06f), k);

        // 모루 — 그루터기 위. 발 · 허리 · 윗면(밝은 쇠) · 뿔 · 뒤꿈치 + 망치 · 집게
        const float ak = 1.35f;   // 모루는 대장간의 얼굴 — 폰에서 읽히게 크게
        Vector3 S(float x, float y, float z) => V(x, y, z) * ak;
        Vector3 a = V(-0.18f, 0f, zy - 0.08f);
        Lathe(B("woodDark"), a, new[] { 0f, 0.06f, 0.4f, 0.46f }, new[] { 0.34f, 0.31f, 0.29f, 0.28f }, 10, 0.08f, 2);
        Disc(B("straw"), a + Vector3.up * 0.46f, 0.28f, 10);
        Vector3 m = a + Vector3.up * 0.46f;   // 그루터기 윗면 — 모루는 여기서부터 ak 배
        BoxGeo(B("iron"), m, S(0.4f, 0.1f, 0.3f));
        BoxGeo(B("iron"), m + S(0f, 0.1f, 0f), S(0.24f, 0.14f, 0.2f));
        BoxGeo(B("iron"), m + S(-0.02f, 0.24f, 0f), S(0.64f, 0.14f, 0.28f));
        BoxGeo(B("ironLight"), m + S(-0.02f, 0.38f, 0f), S(0.6f, 0.012f, 0.24f));
        Tube(B("iron"), new List<Vector3> { m + S(0.3f, 0.33f, 0f), m + S(0.45f, 0.34f, 0f), m + S(0.6f, 0.36f, 0f) }, new List<float> { 0.075f * ak, 0.045f * ak, 0.01f }, 7, 0f, 0);
        BoxGeo(B("iron"), m + S(-0.4f, 0.28f, 0f), S(0.16f, 0.1f, 0.2f));
        // 망치 — 윗면에 비스듬히 + 집게 — 그루터기에 기대
        Stick(B("wood"), m + S(-0.02f, 0.45f, -0.02f), m + S(0.3f, 0.45f, -0.3f), 0.028f);
        BoxGeo(B("iron"), m + S(-0.08f, 0.39f, 0.02f), S(0.1f, 0.09f, 0.18f));
        Stick(B("iron"), a + V(-0.36f, 0.02f, -0.34f), a + V(-0.24f, 0.7f, -0.2f), 0.02f, 4);
        Stick(B("iron"), a + V(-0.3f, 0.02f, -0.37f), a + V(-0.22f, 0.7f, -0.2f), 0.02f, 4);

        // 담금 물통 — 모루 오른쪽 앞
        Vector3 t = V(0.62f, 0f, -hz + 0.22f);
        Lathe(B("wood"), t, new[] { 0f, 0.02f, 0.4f, 0.42f }, new[] { 0.2f, 0.25f, 0.27f, 0.27f }, 12, 0f);
        Disc(B("water"), t + Vector3.up * 0.37f, 0.25f, 12);
        foreach (float hy in new[] { 0.08f, 0.32f }) Lathe(B("iron"), t + Vector3.up * hy, new[] { 0f, 0.035f }, new[] { 0.265f, 0.27f }, 12, 0f);

        // 연장 · 무기 판 — 모루와 상인 사이, 앞기둥 앞에 세운 밝은 널판에 칼 둘 · 도끼 · 낫을 건다
        Vector3 r = V(0.78f, 0f, zy + 0.18f);
        foreach (float sx in new[] { -0.46f, 0.46f }) BoxGeo(B("woodDark"), r + V(sx, 0f, 0.04f), V(0.08f, 1.75f, 0.08f));
        BoxGeo(B("wood"), r + V(0f, 0.3f, 0f), V(0.88f, 1.35f, 0.04f));
        BoxGeo(B("woodDark"), r + V(0f, 1.58f, 0f), V(1.04f, 0.08f, 0.1f));
        float bz0 = r.z - 0.03f;
        foreach (float x in new[] { -0.26f, -0.08f })   // 칼 — 밝은 날 · 놋 코등이 · 검은 자루 · 놋 고리
        {
            BoxGeo(B("ironLight"), V(r.x + x, 0.45f, bz0), V(0.085f, 0.85f, 0.015f));
            Tube(B("ironLight"), new List<Vector3> { V(r.x + x, 0.45f, bz0), V(r.x + x, 0.36f, bz0) }, new List<float> { 0.04f, 0.005f }, 4, 0f, 0);
            BoxGeo(B("brass"), V(r.x + x, 1.3f, bz0 - 0.005f), V(0.19f, 0.04f, 0.04f));
            BoxGeo(B("dark"), V(r.x + x, 1.34f, bz0), V(0.045f, 0.22f, 0.04f));
            Ball(B("brass"), V(r.x + x, 1.59f, bz0 - 0.01f), 0.03f, 6);
        }
        Stick(B("wood"), V(r.x + 0.2f, 0.5f, bz0 - 0.02f), V(r.x + 0.2f, 1.45f, bz0 - 0.02f), 0.025f, 5);   // 도끼
        BoxGeo(B("iron"), V(r.x + 0.29f, 1.22f, bz0 - 0.02f), V(0.2f, 0.2f, 0.035f));
        BoxGeo(B("ironLight"), V(r.x + 0.385f, 1.2f, bz0 - 0.025f), V(0.03f, 0.24f, 0.03f));
        Stick(B("wood"), V(r.x + 0.33f, 0.5f, bz0 - 0.02f), V(r.x + 0.33f, 0.85f, bz0 - 0.02f), 0.02f, 5);   // 낫
        Tube(B("ironLight"), new List<Vector3> { V(r.x + 0.33f, 0.85f, bz0 - 0.02f), V(r.x + 0.24f, 0.98f, bz0 - 0.02f), V(r.x + 0.12f, 0.96f, bz0 - 0.02f) }, new List<float> { 0.022f, 0.02f, 0.008f }, 4, 0f, 0);
        // 처마 밑 — 걸어 둔 낫 · 쇠사슬 (앞 도리)
        for (int k = 0; k < 3; k++)
        {
            Vector3 h = V(-hx + 0.6f + k * 0.42f, beamY, zf + 0.05f);
            Stick(B("rope"), h, h + Vector3.down * 0.25f, 0.01f, 4);
            BoxGeo(B("woodDark"), h + V(0f, -0.65f, 0f), V(0.04f, 0.4f, 0.04f));
            BoxGeo(B("ironLight"), h + V(0.1f, -0.3f, 0f), V(0.22f, 0.05f, 0.015f));
        }
    }

    private static void Store(float hx, float hz, float zf, float zy, float beamY)
    {
        // 평상 좌판 — 왼쪽 2.6m. 판 · 다리 넷 · 앞 띠
        float px = -hx + 1.45f, pw = 2.65f, pd = 1.0f, ph = 0.42f;
        Vector3 p = V(px, 0f, zy);
        BoxGeo(B("wood"), p + V(0f, ph - 0.07f, 0f), V(pw, 0.07f, pd));
        BoxGeo(B("woodDark"), p + V(0f, ph - 0.16f, -pd * 0.5f + 0.03f), V(pw - 0.1f, 0.09f, 0.04f));
        foreach (float sx in new[] { -1f, 1f })
        foreach (float sz in new[] { -1f, 1f })
            BoxGeo(B("woodDark"), p + V(sx * (pw * 0.5f - 0.08f), 0f, sz * (pd * 0.5f - 0.08f)), V(0.09f, ph - 0.07f, 0.09f));
        float top = ph;
        // 곶감 바구니 · 채소 바구니
        void Basket(Vector3 c, string fruit, float fr)
        {
            Lathe(B("straw"), c, new[] { 0f, 0.02f, 0.14f, 0.2f }, new[] { 0.16f, 0.22f, 0.27f, 0.28f }, 12, 0.03f);
            Lathe(B("rope"), c + Vector3.up * 0.18f, new[] { 0f, 0.03f }, new[] { 0.285f, 0.285f }, 12, 0f);
            Vector3[] spots = { V(0f, 0f, 0f), V(0.13f, 0f, 0.05f), V(-0.12f, 0f, 0.07f), V(0.04f, 0f, -0.13f), V(-0.07f, 0.02f, -0.1f), V(0.03f, 0.1f, 0.02f) };
            foreach (Vector3 s in spots) Ball(B(fruit), c + V(s.x, 0.2f + fr * 0.6f + s.y, s.z), fr);
        }
        Basket(p + V(-pw * 0.5f + 0.38f, top, -0.12f), "persim", 0.075f);
        Basket(p + V(-pw * 0.5f + 1.0f, top, -0.2f), "herb", 0.08f);
        // 항아리 둘 (큰 것 뒤 · 작은 것 앞)
        Lathe(B("clay"), p + V(0.35f, top, 0.22f), new[] { 0f, 0.03f, 0.18f, 0.34f, 0.46f, 0.5f }, new[] { 0.05f, 0.16f, 0.25f, 0.26f, 0.18f, 0.14f }, 12, 0f);
        Lathe(B("woodDark"), p + V(0.35f, top + 0.49f, 0.22f), new[] { 0f, 0.03f, 0.06f }, new[] { 0.17f, 0.15f, 0.04f }, 12, 0f);
        Lathe(B("clay"), p + V(0.62f, top, -0.2f), new[] { 0f, 0.02f, 0.12f, 0.22f, 0.28f, 0.31f }, new[] { 0.04f, 0.11f, 0.15f, 0.14f, 0.08f, 0.09f }, 10, 0f);
        // 천 필 — 붉은 · 푸른 · 흰 필을 눕혀 쌓는다
        string[] cloth = { "red", "blue", "paper" };
        for (int k = 0; k < 3; k++)
        {
            float y = top + 0.07f + (k == 2 ? 0.11f : 0f), z = (k == 2 ? -0.02f : -0.16f + k * 0.15f) - 0.02f;
            Vector3 c = p + V(0.0f, y, z + 0.05f);
            Stick(B(cloth[k]), c + V(-0.24f, 0f, 0f), c + V(0.24f, 0f, 0f), 0.07f, 10);
        }
        // 땅 — 자루 둘 · 큰 독 (좌판 오른쪽 끝)
        Vector3 sk = V(px + pw * 0.5f + 0.15f, 0f, -hz + 0.25f);
        Lathe(B("cloth"), sk, new[] { 0f, 0.04f, 0.2f, 0.36f, 0.44f, 0.5f, 0.55f }, new[] { 0.1f, 0.25f, 0.27f, 0.21f, 0.09f, 0.11f, 0.03f }, 10, 0.1f, 4);
        Lathe(B("rope"), sk + Vector3.up * 0.42f, new[] { 0f, 0.03f }, new[] { 0.1f, 0.1f }, 8, 0f);
        Lathe(B("clay"), V(px - pw * 0.5f + 0.05f, 0f, zf - 0.22f), new[] { 0f, 0.04f, 0.25f, 0.45f, 0.6f, 0.66f }, new[] { 0.1f, 0.24f, 0.34f, 0.34f, 0.25f, 0.24f }, 12, 0f);
        Disc(B("dark"), V(px - pw * 0.5f + 0.05f, 0.64f, zf - 0.22f), 0.22f, 12);
        // 처마 밑 — 곶감 줄 넷
        for (int k = 0; k < 4; k++)
            Strand(B("rope"), B("persim"), V(-hx + 0.45f + k * 0.48f, beamY, zf + 0.04f), 0.95f, 7, 0.055f);

        // 부뚜막 — 오른쪽 끝 (결정 2-71). 흙 몸 · 밝은 윗돌 · 가마솥(뚜껑 · 꼭지) · 아궁이 불 · 뒤 굴뚝 · 앞 장작
        Vector3 h = V(hx - 0.42f, 0f, zy);
        BoxGeo(B("clay"), h, V(1.05f, 0.62f, 0.95f));
        BoxGeo(B("stoneLight"), h + V(0f, 0.62f, 0f), V(1.12f, 0.07f, 1.02f));
        Lathe(B("iron"), h + Vector3.up * 0.6f, new[] { 0f, 0.1f, 0.2f, 0.25f, 0.27f }, new[] { 0.16f, 0.32f, 0.4f, 0.47f, 0.47f }, 14, 0f);
        Lathe(B("woodDark"), h + Vector3.up * 0.86f, new[] { 0f, 0.04f, 0.09f }, new[] { 0.4f, 0.36f, 0.12f }, 14, 0f);
        Lathe(B("wood"), h + Vector3.up * 0.94f, new[] { 0f, 0.06f, 0.08f }, new[] { 0.05f, 0.06f, 0.02f }, 6, 0f);
        BoxGeo(B("groove"), h + V(0f, 0.03f, -0.48f), V(0.46f, 0.36f, 0.02f));
        BoxGeo(B("ember"), h + V(0f, 0.05f, -0.495f), V(0.34f, 0.16f, 0.02f));
        BoxGeo(B("stoneLight"), h + V(0f, 0.39f, -0.5f), V(0.6f, 0.07f, 0.05f));
        Lathe(B("clay"), h + V(0.32f, 0.6f, 0.38f), new[] { 0f, 0.6f, 0.95f, 1.0f }, new[] { 0.13f, 0.11f, 0.1f, 0.13f }, 8, 0.05f, 1);
        for (int k = 0; k < 3; k++)
        {
            Vector3 c = h + V(-0.62f, 0.07f + (k == 2 ? 0.11f : 0f), -0.38f + (k == 2 ? 0.06f : k * 0.12f));
            Stick(B("woodDark"), c + V(-0.2f, 0f, 0f), c + V(0.15f, 0f, 0f), 0.065f, 7);
        }
    }

    private static void Apothecary(float hx, float hz, float zf, float zy, float beamY)
    {
        // 약장 — 왼쪽. 어두운 몸 · 밝은 서랍 4 × 4 · 놋 고리 · 발 · 위에 약첩
        Vector3 c = V(-hx + 0.75f, 0f, zy + 0.05f);
        float cw = 1.3f, ch = 1.12f, cd = 0.45f;
        foreach (float sx in new[] { -1f, 1f }) BoxGeo(B("woodDark"), c + V(sx * (cw * 0.5f - 0.07f), 0f, 0f), V(0.1f, 0.12f, cd - 0.04f));
        BoxGeo(B("woodDark"), c + V(0f, 0.12f, 0f), V(cw, ch, cd));
        BoxGeo(B("woodDark"), c + V(0f, 0.12f + ch, 0f), V(cw + 0.08f, 0.05f, cd + 0.06f));
        float dz = c.z - cd * 0.5f - 0.012f;
        for (int row = 0; row < 4; row++)
        for (int col = 0; col < 4; col++)
        {
            float x = c.x - cw * 0.5f + 0.17f + col * 0.32f, y = 0.2f + row * 0.26f;
            BoxGeo(B("wood"), V(x, y, dz), V(0.28f, 0.22f, 0.025f));
            BoxGeo(B("paper"), V(x, y + 0.15f, dz - 0.014f), V(0.12f, 0.04f, 0.005f));
            Ball(B("brass"), V(x, y + 0.08f, dz - 0.025f), 0.022f, 6);
        }
        for (int k = 0; k < 3; k++)
        {
            Vector3 pk = c + V(-0.38f + k * 0.3f, 0.12f + ch + 0.05f, -0.04f + (k % 2) * 0.06f);
            BoxGeo(B("paper"), pk, V(0.2f, 0.1f, 0.15f));
            BoxGeo(B("red"), pk + V(0f, -0.002f, 0f), V(0.03f, 0.105f, 0.155f));
        }
        // 낮은 상 — 약연(쇠 배 + 바퀴) · 약초 채반
        Vector3 t = V(-hx + 1.82f, 0f, -hz + 0.42f);
        BoxGeo(B("wood"), t + V(0f, 0.36f, 0f), V(0.82f, 0.06f, 0.5f));
        foreach (float sx in new[] { -0.34f, 0.34f }) BoxGeo(B("woodDark"), t + V(sx, 0f, 0f), V(0.06f, 0.36f, 0.42f));
        Vector3 g = t + V(-0.16f, 0.42f, -0.04f);
        BoxGeo(B("iron"), g, V(0.4f, 0.09f, 0.13f));
        BoxGeo(B("groove"), g + V(0f, 0.085f, 0f), V(0.3f, 0.01f, 0.05f));
        var wheel = new List<Vector3>(); var wr = new List<float>();
        wheel.Add(g + V(0f, 0.13f, -0.012f)); wheel.Add(g + V(0f, 0.13f, 0.012f)); wr.Add(0.1f); wr.Add(0.1f);
        Tube(B("ironLight"), wheel, wr, 12, 0f, 0);
        Stick(B("wood"), g + V(-0.2f, 0.13f, 0f), g + V(0.2f, 0.13f, 0f), 0.016f, 5);
        Vector3 sb = t + V(0.2f, 0.42f, 0.03f);
        Lathe(B("straw"), sb, new[] { 0f, 0.02f, 0.05f }, new[] { 0.16f, 0.2f, 0.21f }, 12, 0f);
        for (int k = 0; k < 6; k++)
            Rock(B(k % 2 == 0 ? "herb" : "herbDry"), sb + V(Mathf.Cos(k * 1.05f) * 0.09f, 0.03f, Mathf.Sin(k * 1.05f) * 0.09f), V(0.055f, 0.04f, 0.05f), k);
        // 처마 밑 — 약초 다발 다섯
        for (int k = 0; k < 5; k++)
            Bundle(B("rope"), B(k % 2 == 0 ? "herb" : "herbDry"), V(-hx + 0.35f + k * 0.3f, beamY, zf + 0.05f), 0.5f, 0.11f);

        // 약탕 — 오른쪽 끝 (결정 2-97). 흙 화로(숯불) + 약탕기(뚜껑 · 귀때 · 자루)
        Vector3 p = V(hx - 0.9f, 0f, -hz + 0.4f);
        Lathe(B("clay"), p, new[] { 0f, 0.03f, 0.22f, 0.26f }, new[] { 0.22f, 0.26f, 0.28f, 0.3f }, 12, 0f);
        Disc(B("ember"), p + Vector3.up * 0.25f, 0.24f, 12);
        Vector3 k0 = p + Vector3.up * 0.27f;
        Lathe(B("woodDark"), k0, new[] { 0f, 0.04f, 0.14f, 0.25f, 0.29f }, new[] { 0.1f, 0.17f, 0.2f, 0.15f, 0.13f }, 12, 0f);
        Lathe(B("clay"), k0 + Vector3.up * 0.28f, new[] { 0f, 0.03f, 0.06f, 0.09f }, new[] { 0.14f, 0.12f, 0.04f, 0.03f }, 12, 0f);
        Tube(B("woodDark"), new List<Vector3> { k0 + V(-0.17f, 0.18f, 0f), k0 + V(-0.3f, 0.26f, 0f) }, new List<float> { 0.035f, 0.02f }, 5, 0f, 0);
        Stick(B("wood"), k0 + V(0.17f, 0.16f, 0f), k0 + V(0.42f, 0.2f, 0f), 0.025f);
    }

    private static void Ledger(float hx, float hz, float zf, float zy)
    {
        // 서안 — 왼쪽. 판 · 옆널 · 말린 끝 · 펼친 장부 · 주판 · 벼루 · 붓
        Vector3 d = V(-hx + 0.92f, 0f, zy);
        BoxGeo(B("woodDark"), d + V(0f, 0.36f, 0f), V(1.3f, 0.06f, 0.6f));
        foreach (float sx in new[] { -0.5f, 0.5f })
        {
            BoxGeo(B("woodDark"), d + V(sx * 1.15f, 0f, 0f), V(0.06f, 0.36f, 0.52f));
            Stick(B("woodDark"), d + V(sx * 1.3f, 0.43f, -0.3f), d + V(sx * 1.3f, 0.43f, 0.3f), 0.04f, 6);
        }
        Vector3 bk = d + V(-0.2f, 0.42f, 0f);
        foreach (float sx in new[] { -0.18f, 0.18f })
        {
            BoxGeo(B("paper"), bk + V(sx, 0f, 0f), V(0.34f, 0.03f, 0.46f));
            for (int k = 0; k < 6; k++) BoxGeo(B("groove"), bk + V(sx - 0.13f + k * 0.052f, 0.03f, 0.02f), V(0.014f, 0.002f, 0.34f));
        }
        BoxGeo(B("blue"), bk + V(0f, -0.005f, 0f), V(0.74f, 0.02f, 0.5f));
        Vector3 ab = d + V(0.44f, 0.42f, -0.1f);
        BoxGeo(B("woodDark"), ab, V(0.36f, 0.03f, 0.22f));
        for (int row = 0; row < 4; row++)
        for (int k = 0; k < 5; k++)
            BoxGeo(B(k == 0 ? "brass" : "dark"), V(ab.x - 0.13f + k * 0.065f, ab.y + 0.03f, ab.z - 0.075f + row * 0.05f), V(0.04f, 0.025f, 0.035f));
        BoxGeo(B("woodDark"), ab + V(0f, 0.03f, 0.01f), V(0.36f, 0.03f, 0.015f));
        Vector3 ink = d + V(0.44f, 0.42f, 0.17f);
        BoxGeo(B("stoneDark"), ink, V(0.22f, 0.04f, 0.13f));
        BoxGeo(B("groove"), ink + V(0f, 0.035f, 0.02f), V(0.16f, 0.01f, 0.07f));
        Stick(B("wood"), bk + V(0.22f, 0.05f, -0.2f), bk + V(0.36f, 0.05f, -0.02f), 0.01f, 4);
        Stick(B("groove"), bk + V(0.36f, 0.05f, -0.02f), bk + V(0.39f, 0.05f, 0.02f), 0.012f, 4);
        // 책 더미 — 서안 왼쪽 땅
        Vector3 bs = V(-hx + 0.1f, 0f, -hz + 0.3f);
        string[] covers = { "woodDark", "blue", "red", "woodDark" };
        for (int k = 0; k < 4; k++)
        {
            BoxGeo(B(covers[k]), bs + V((k % 2) * 0.03f, k * 0.075f, (k % 3) * 0.02f), V(0.42f, 0.06f, 0.3f));
            BoxGeo(B("paper"), bs + V((k % 2) * 0.03f + 0.005f, k * 0.075f + 0.012f, (k % 3) * 0.02f - 0.005f), V(0.4f, 0.036f, 0.29f));
        }
        // 돈궤 — 오른쪽. 몸 · 쇠 띠 · 놋 자물쇠 · 위에 엽전 꾸러미
        Vector3 m = V(hx - 0.5f, 0f, zy);
        BoxGeo(B("woodDark"), m, V(0.82f, 0.5f, 0.52f));
        BoxGeo(B("wood"), m + V(0f, 0.5f, 0f), V(0.88f, 0.08f, 0.58f));
        foreach (float sx in new[] { -0.3f, 0.3f }) BoxGeo(B("iron"), m + V(sx, 0f, -0.27f), V(0.07f, 0.58f, 0.02f));
        BoxGeo(B("brass"), m + V(0f, 0.25f, -0.275f), V(0.16f, 0.2f, 0.02f));
        BoxGeo(B("groove"), m + V(0f, 0.3f, -0.29f), V(0.03f, 0.06f, 0.01f));
        for (int s = 0; s < 2; s++)
        {
            Vector3 c0 = m + V(-0.2f + s * 0.16f, 0.62f, -0.08f + s * 0.12f);
            Stick(B("brass"), c0 + V(-0.02f, 0f, 0f), c0 + V(0.4f, 0f, 0f), 0.04f, 10);
            for (int k = 0; k < 8; k++) BoxGeo(B("woodDark"), c0 + V(0.02f + k * 0.05f, -0.042f, 0f), V(0.008f, 0.084f, 0.085f));
            Stick(B("red"), c0 + V(-0.05f, 0f, 0f), c0 + V(-0.02f, 0f, 0f), 0.02f, 5);
        }
    }

    private static void Workshop(float hx, float hz, float zf, float zy, float beamY)
    {
        // 긴 작업상 — 가운데. 두꺼운 판 · 다리 넷 · 아래 가로대
        Vector3 t = V(-0.3f, 0f, zy);
        float tw = 2.3f, td = 0.78f, th = 0.72f;
        BoxGeo(B("wood"), t + V(0f, th - 0.12f, 0f), V(tw, 0.12f, td));
        foreach (float sx in new[] { -1f, 1f })
        {
            foreach (float sz in new[] { -1f, 1f })
                BoxGeo(B("woodDark"), t + V(sx * (tw * 0.5f - 0.12f), 0f, sz * (td * 0.5f - 0.08f)), V(0.12f, th - 0.12f, 0.12f));
            BoxGeo(B("woodDark"), t + V(sx * (tw * 0.5f - 0.12f), 0.16f, 0f), V(0.08f, 0.08f, td - 0.1f));
        }
        BoxGeo(B("woodDark"), t + V(0f, 0.16f, 0f), V(tw - 0.3f, 0.07f, 0.07f));
        float y = th;
        // 판재(밝은 새 나무) 위에 톱 · 대패 · 망치 · 끌
        BoxGeo(B("straw"), t + V(-0.25f, y, 0.05f), V(1.4f, 0.05f, 0.3f));
        Vector3 saw = t + V(-0.6f, y + 0.05f, -0.2f);
        BoxGeo(B("ironLight"), saw, V(0.8f, 0.014f, 0.17f));
        for (int k = 0; k < 13; k++) BoxGeo(B("iron"), saw + V(-0.37f + k * 0.062f, 0f, -0.09f), V(0.03f, 0.014f, 0.03f));
        BoxGeo(B("woodDark"), saw + V(0.5f, 0f, 0f), V(0.24f, 0.06f, 0.07f));
        Vector3 pl = t + V(0.22f, y + 0.05f, 0.08f);
        BoxGeo(B("woodDark"), pl, V(0.32f, 0.09f, 0.1f));
        BoxGeo(B("ironLight"), pl + V(-0.02f, 0.09f, 0f), V(0.04f, 0.04f, 0.09f));
        Stick(B("wood"), pl + V(0.06f, 0.1f, -0.08f), pl + V(0.06f, 0.1f, 0.08f), 0.015f, 4);
        Vector3 hm = t + V(0.72f, y, -0.18f);
        Stick(B("wood"), hm, hm + V(0.32f, 0f, -0.06f), 0.02f, 5);
        Lathe(B("woodDark"), hm + V(-0.02f, -0.06f, 0.0f), new[] { 0f, 0.13f }, new[] { 0.055f, 0.055f }, 8, 0f);
        Stick(B("ironLight"), t + V(0.6f, y + 0.015f, 0.2f), t + V(0.85f, y + 0.015f, 0.22f), 0.012f, 4);
        Stick(B("wood"), t + V(0.85f, y + 0.02f, 0.22f), t + V(0.98f, y + 0.02f, 0.23f), 0.022f, 5);
        for (int k = 0; k < 6; k++)   // 대팻밥
        {
            Vector3 s = t + V(0.35f + (k % 3) * 0.1f, y, -0.02f - (k / 3) * 0.12f);
            var arc = new List<Vector3>(); var ar = new List<float>();
            for (int i = 0; i <= 5; i++) { float a = i / 5f * Mathf.PI * 1.4f; arc.Add(s + V(Mathf.Cos(a) * 0.04f + i * 0.012f, Mathf.Sin(a) * 0.035f + 0.035f, 0f)); ar.Add(0.012f); }
            Tube(B("paper"), arc, ar, 4, 0f, k);
        }
        for (int k = 0; k < 7; k++)
            Rock(B("straw"), t + V(-0.9f + k * 0.28f, 0f, -td * 0.5f - 0.05f + (k % 2) * 0.12f), V(0.07f, 0.03f, 0.06f), k);

        // 모탕 — 오른쪽. X 다리 두 벌(앞 · 뒤) 위에 가로로 누운 통나무(밝은 마구리)
        Vector3 h = V(hx - 0.55f, 0f, zy - 0.05f);
        foreach (float sx in new[] { -0.32f, 0.32f })
        {
            Stick(B("woodDark"), h + V(sx, 0f, -0.28f), h + V(sx, 0.6f, 0.22f), 0.04f);
            Stick(B("woodDark"), h + V(sx, 0f, 0.28f), h + V(sx, 0.6f, -0.22f), 0.04f);
        }
        Tube(B("wood"), new List<Vector3> { h + V(-0.55f, 0.62f, 0f), h + V(0f, 0.64f, 0f), h + V(0.5f, 0.62f, 0f) }, new List<float> { 0.17f, 0.18f, 0.17f }, 10, 0.05f, 3);
        Stick(B("ironLight"), h + V(0.1f, 0.78f, -0.02f), h + V(0.1f, 0.92f, -0.02f), 0.05f, 4);
        Stick(B("wood"), h + V(0.1f, 0.92f, -0.02f), h + V(0.1f, 1.3f, -0.1f), 0.025f, 5);
        // 기대 세운 판재 — 왼쪽 기둥 앞
        for (int k = 0; k < 4; k++)
        {
            float x = -hx + 0.12f + k * 0.12f;
            Vector3 foot = V(x, 0f, -hz + 0.55f), head = V(x - 0.02f, 1.55f - k * 0.08f, zf - 0.08f);
            Tube(B(k % 2 == 0 ? "wood" : "straw"), new List<Vector3> { foot, head }, new List<float> { 0.045f, 0.045f }, 4, 0f, k);
        }
        // 처마 밑 — 탕개톱(틀 · 날 · 꼰 줄) · 도끼 · 낫
        Vector3 fs = V(-0.6f, beamY - 0.2f, zf + 0.05f);
        Stick(B("rope"), V(fs.x, beamY, fs.z), fs, 0.01f, 4);
        Stick(B("woodDark"), fs + V(-0.32f, -0.05f, 0f), fs + V(-0.32f, -0.75f, 0f), 0.025f, 5);
        Stick(B("woodDark"), fs + V(0.32f, -0.05f, 0f), fs + V(0.32f, -0.75f, 0f), 0.025f, 5);
        Stick(B("woodDark"), fs + V(-0.32f, -0.4f, 0f), fs + V(0.32f, -0.4f, 0f), 0.02f, 5);
        BoxGeo(B("ironLight"), fs + V(0f, -0.78f, 0f), V(0.7f, 0.06f, 0.01f));
        Stick(B("rope"), fs + V(-0.32f, -0.08f, 0f), fs + V(0.32f, -0.08f, 0f), 0.012f, 4);
        Vector3 ax = V(0.5f, beamY - 0.15f, zf + 0.05f);
        Stick(B("rope"), V(ax.x, beamY, ax.z), ax, 0.01f, 4);
        Stick(B("wood"), ax, ax + V(0f, -0.7f, 0f), 0.025f, 5);
        BoxGeo(B("ironLight"), ax + V(0.08f, -0.7f, 0f), V(0.2f, 0.16f, 0.03f));
    }

    // ── 돌문 ─────────────────────────────────────────────

    /// <summary>사신패 홈 가운데 (돌문 문판 기준) — 받은 패가 여기 들어앉는다.</summary>
    public static Vector3 GateSlot(int i) => V(-0.84f + i * 0.56f, 1.55f, -0.13f - SlotDepth * 0.5f);

    private const float SlotW = 0.34f, SlotH = 0.54f, SlotDepth = 0.08f;

    /// <summary>
    /// 사신패 — 홈에 들어앉은 새긴 돌패 (2026-11-25 · 원색 네모 대신). 차분한 빛깔(흑 · 청 · 적 · 백) 돌에 테를 새기고 가운데 작은 무늬:
    /// 0 현무 = 거북 등 육각 · 1 청룡 = 굽이치는 몸 · 2 주작 = 펼친 날개 · 3 백호 = 줄무늬. slab = 문판(같이 내려앉는다).
    /// </summary>
    public static GameObject TabletPlaque(Transform slab, int i)
    {
        string[] stone = { "plaqueBlack", "plaqueBlue", "plaqueRed", "plaqueWhite" };
        GameObject go = Piece(slab, $"Tablet_{i}", () =>
        {
            Vector3 s = GateSlot(i);
            float w = SlotW - 0.05f, h = SlotH - 0.05f, d = SlotDepth - 0.02f;
            float front = s.z - d * 0.5f - 0.002f;
            string line = i == 0 ? "graniteLight" : "groove";   // 새긴 줄 — 검은 패는 밝게 닳은 줄, 나머지는 어두운 홈
            BoxGeo(B(stone[i]), V(s.x, s.y - h * 0.5f, s.z + 0.005f), V(w, h, d));
            Frame(B(line), s.x - w * 0.5f + 0.025f, s.x + w * 0.5f - 0.025f, s.y - h * 0.5f + 0.025f, s.y + h * 0.5f - 0.025f, front, 0.012f, 0.006f);
            Vector3 c = V(s.x, s.y + 0.02f, front - 0.004f);
            switch (i)
            {
                case 0:   // 현무 — 육각 등딱지 + 가운데 점
                    VRing(B(line), c, 0.075f, 0.011f, 6);
                    VDisc(B(line), c, 0.025f, 6);
                    break;
                case 1:   // 청룡 — 위아래로 굽이치는 몸
                {
                    var path = new List<Vector3>(); var rad = new List<float>();
                    for (int k = 0; k <= 10; k++) { float t = k / 10f; path.Add(c + V(Mathf.Sin(t * Mathf.PI * 2f) * 0.05f, -0.11f + t * 0.22f, 0f)); rad.Add(Mathf.Lerp(0.014f, 0.007f, t)); }
                    Tube(B(line), path, rad, 4, 0f, 0);
                    VDisc(B(line), c + V(0f, 0.12f, 0f), 0.02f, 6);
                    break;
                }
                case 2:   // 주작 — 펼친 날개 둘 + 머리
                    Stick(B(line), c + V(0f, -0.03f, 0f), c + V(-0.09f, 0.05f, 0f), 0.011f, 4);
                    Stick(B(line), c + V(0f, -0.03f, 0f), c + V(0.09f, 0.05f, 0f), 0.011f, 4);
                    Stick(B(line), c + V(0f, -0.03f, 0f), c + V(0f, -0.11f, 0f), 0.009f, 4);
                    VDisc(B(line), c + V(0f, 0.04f, 0f), 0.022f, 6);
                    break;
                default:  // 백호 — 비스듬한 범 줄무늬 셋 (양쪽에서 들어와 가운데서 끊긴다)
                    for (int k = 0; k < 3; k++)
                    {
                        float y = -0.08f + k * 0.075f;
                        Stick(B(line), c + V(-0.1f, y + 0.02f, 0f), c + V(-0.02f, y - 0.015f, 0f), 0.01f, 4);
                        Stick(B(line), c + V(0.1f, y + 0.02f, 0f), c + V(0.02f, y - 0.015f, 0f), 0.01f, 4);
                    }
                    break;
            }
        });
        return go;
    }

    /// <summary>돌문을 세운다. root = 돌문 자리(문 가운데 바닥 · 앞 -z). 움직이는 문판(GameObject)을 돌려준다.</summary>
    public static GameObject StoneGate(Transform root)
    {
        const float px = 1.85f, pw = 0.72f, plinthH = 0.42f, postTop = 3.32f, capH = 0.22f, linH = 0.62f;
        float linY = postTop + capH, corY = linY + linH;
        Piece(root, "StoneGateFrame", () =>
        {
            // 두 단 돌계단
            ChamferBox(B("graniteDark"), V(0f, 0f, -0.78f), V(5.6f, 0.16f, 1.7f), 0.05f, 0.025f, 1);
            ChamferBox(B("granite"), V(0f, 0.15f, -0.48f), V(4.5f, 0.16f, 1.0f), 0.05f, 0.025f, 2);
            foreach (float sx in new[] { -1f, 1f })
            {
                float x = sx * px;
                // 주춧돌 · 기둥 · 머리돌
                ChamferBox(B("graniteDark"), V(x, 0f, 0f), V(pw + 0.28f, plinthH, pw + 0.28f), 0.07f, 0.025f, 3 + (int)sx);
                ChamferBox(B("graniteLight"), V(x, plinthH - 0.02f, 0f), V(pw + 0.16f, 0.08f, pw + 0.16f), 0.03f, 0.01f, 5 + (int)sx);
                ChamferBox(B("granite"), V(x, plinthH, 0f), V(pw, postTop - plinthH, pw), 0.06f, 0.02f, 7 + (int)sx);
                ChamferBox(B("graniteLight"), V(x, postTop, 0f), V(pw + 0.2f, capH, pw + 0.2f), 0.05f, 0.015f, 9 + (int)sx);
                // 앞면 새긴 판 — 어두운 홈 테 · 밝은 돋음 판 · 구름 띠 · 둥근 꽃
                float fz = -pw * 0.5f;
                BoxGeo(B("groove"), V(x, 0.75f, fz - 0.005f), V(0.5f, 2.3f, 0.01f));
                BoxGeo(B("graniteLight"), V(x, 0.8f, fz - 0.015f), V(0.4f, 2.2f, 0.02f));
                for (int k = 0; k < 4; k++)
                {
                    float y = 1.05f + k * 0.36f;
                    BoxGeo(B("groove"), V(x - 0.06f, y, fz - 0.03f), V(0.2f, 0.035f, 0.01f));
                    BoxGeo(B("groove"), V(x + 0.06f, y + 0.12f, fz - 0.03f), V(0.2f, 0.035f, 0.01f));
                }
                VDisc(B("groove"), V(x, 2.72f, fz - 0.03f), 0.15f);
                VDisc(B("granite"), V(x, 2.72f, fz - 0.035f), 0.1f);
                VDisc(B("groove"), V(x, 2.72f, fz - 0.04f), 0.035f, 8);
            }
            // 이맛돌 — 몸 · 앞 새긴 띠 · 가운데 현판(어두운 판 + 밝은 테 · 둥근 무늬) · 양끝 꽃
            ChamferBox(B("granite"), V(0f, linY, 0f), V(4.95f, linH, 0.92f), 0.07f, 0.025f, 11);
            float lz = -0.46f;
            BoxGeo(B("groove"), V(0f, linY + 0.08f, lz - 0.005f), V(4.5f, 0.46f, 0.01f));
            BoxGeo(B("graniteLight"), V(0f, linY + 0.11f, lz - 0.015f), V(4.4f, 0.4f, 0.02f));
            // 띠 — 위아래 새긴 줄 + 현판 양쪽에 고른 둥근 꽃(구름 고리) 셋씩
            BoxGeo(B("groove"), V(0f, linY + 0.15f, lz - 0.03f), V(4.2f, 0.025f, 0.01f));
            BoxGeo(B("groove"), V(0f, linY + 0.45f, lz - 0.03f), V(4.2f, 0.025f, 0.01f));
            foreach (float sx in new[] { -1f, 1f })
            for (int k = 0; k < 3; k++)
            {
                float x = sx * (0.95f + k * 0.42f);
                VRing(B("groove"), V(x, linY + 0.3f, lz - 0.03f), 0.1f, 0.018f, 12);
                VDisc(B("groove"), V(x, linY + 0.3f, lz - 0.03f), 0.035f, 8);
            }
            BoxGeo(B("graniteLight"), V(0f, linY + 0.04f, lz - 0.04f), V(1.36f, 0.54f, 0.04f));
            BoxGeo(B("graniteDark"), V(0f, linY + 0.08f, lz - 0.06f), V(1.24f, 0.46f, 0.04f));
            VRing(B("graniteLight"), V(0f, linY + 0.31f, lz - 0.085f), 0.16f, 0.025f);
            VDisc(B("brass"), V(0f, linY + 0.31f, lz - 0.085f), 0.07f, 10);
            foreach (float sx in new[] { -0.42f, 0.42f })
            {
                VRing(B("graniteLight"), V(sx, linY + 0.31f, lz - 0.085f), 0.08f, 0.018f, 10);
            }
            // 받침 두 단 + 옥개석(오목하게 휘고 네 귀가 들린 돌 지붕, 앞 비탈 기왓골) + 용마루 · 끝 들린 치미
            ChamferBox(B("graniteDark"), V(0f, corY, 0f), V(4.9f, 0.12f, 0.98f), 0.035f, 0.015f, 21);
            ChamferBox(B("granite"), V(0f, corY + 0.12f, 0f), V(5.25f, 0.12f, 1.12f), 0.035f, 0.015f, 22);
            StoneRoof(B("granite"), B("graniteLight"), B("graniteDark"), V(0f, corY + 0.24f, 0f), 3.05f, 0.82f, 0.5f, 0.2f, 0.13f);
            float ry = corY + 0.24f + 0.13f + 0.5f;
            ChamferBox(B("graniteLight"), V(0f, ry - 0.06f, 0f), V(2.5f, 0.14f, 0.24f), 0.04f, 0.01f, 23);
            foreach (float sx in new[] { -1f, 1f })
                Tube(B("graniteLight"), new List<Vector3> { V(sx * 1.2f, ry + 0.02f, 0f), V(sx * 1.38f, ry + 0.12f, 0f), V(sx * 1.45f, ry + 0.3f, 0f), V(sx * 1.38f, ry + 0.4f, 0f) },
                    new List<float> { 0.1f, 0.09f, 0.07f, 0.03f }, 6, 0.05f, 24 + (int)sx);
            // 물때 — 기둥 아래 · 이맛돌 밑에 어두운 얼룩 (평평한 회색 대신 오래된 돌의 값 차이)
            foreach (float sx in new[] { -1f, 1f })
            {
                BoxGeo(B("graniteDark"), V(sx * px + sx * 0.1f, plinthH, -pw * 0.5f - 0.004f), V(0.42f, 0.32f, 0.006f));
                BoxGeo(B("graniteDark"), V(sx * px - sx * 0.2f, plinthH + 0.32f, -pw * 0.5f - 0.004f), V(0.18f, 0.2f, 0.006f));
                BoxGeo(B("graniteDark"), V(sx * (px + 0.6f), linY, -0.465f), V(0.6f, 0.08f, 0.006f));
            }
            // 이끼 — 틈마다 (주춧돌과 기둥 사이 · 계단 귀 · 이맛돌 위 · 지붕돌 처마 밑에 늘어진 가닥)
            Vector3[] crev = { V(-px - 0.4f, plinthH + 0.02f, -0.3f), V(px + 0.38f, plinthH + 0.02f, -0.28f), V(-px + 0.36f, plinthH + 0.02f, -0.36f),
                               V(-2.5f, 0.31f, -0.55f), V(2.45f, 0.31f, -0.5f), V(-2.7f, 0.16f, -1.55f), V(2.6f, 0.16f, -1.4f), V(-1.2f, 0.31f, -0.95f),
                               V(-2.2f, linY + linH, -0.5f), V(2.0f, linY + linH, -0.5f), V(0.9f, linY + linH, -0.5f) };
            for (int k = 0; k < crev.Length; k++)
                Rock(B(k % 3 == 2 ? "herbDry" : "herb"), crev[k], V(0.13f + (k % 3) * 0.05f, 0.04f, 0.1f), k + 0.5f);
            foreach (float x in new[] { -2.6f, -2.35f, 2.4f, 2.7f, -0.8f })
                Tube(B("herb"), new List<Vector3> { V(x, corY + 0.24f, -0.84f), V(x + 0.02f, corY + 0.06f, -0.86f), V(x - 0.01f, corY - 0.12f - (x > 0f ? 0.06f : 0f), -0.85f) },
                    new List<float> { 0.035f, 0.025f, 0.01f }, 4, 0.2f, (int)(x * 10f));
            // 문틀 — 밝은 돌 테(문판보다 앞) + 문지방
            float ox = px - pw * 0.5f;   // 안쪽 기둥면
            ChamferBox(B("graniteLight"), V(-ox + 0.12f, 0.3f, -0.12f), V(0.24f, linY - 0.3f, 0.3f), 0.03f, 0.008f, 31);
            ChamferBox(B("graniteLight"), V(ox - 0.12f, 0.3f, -0.12f), V(0.24f, linY - 0.3f, 0.3f), 0.03f, 0.008f, 32);
            ChamferBox(B("graniteLight"), V(0f, linY - 0.24f, -0.12f), V(ox * 2f, 0.24f, 0.3f), 0.03f, 0.008f, 33);
            BoxGeo(B("groove"), V(-ox + 0.245f, 0.3f, -0.12f), V(0.015f, linY - 0.54f, 0.31f));
            BoxGeo(B("groove"), V(ox - 0.245f, 0.3f, -0.12f), V(0.015f, linY - 0.54f, 0.31f));
            ChamferBox(B("graniteLight"), V(0f, 0.3f, -0.2f), V(ox * 2f, 0.1f, 0.44f), 0.03f, 0.01f, 34);
            // 문 뒤 — 문판이 내려앉으면 보이는 굴길: 내려가는 돌계단 셋 + 어둠
            for (int k = 0; k < 4; k++)
                BoxGeo(B(k < 2 ? "graniteDark" : "groove"), V(0f, 0.28f - k * 0.09f, 0.32f + k * 0.28f), V(ox * 2f - 0.1f, 0.06f, 0.28f));
            foreach (float sx in new[] { -1f, 1f })
                BoxGeo(B("graniteDark"), V(sx * (ox - 0.04f), 0f, 0.75f), V(0.08f, linY - 0.1f, 1.2f));
            BoxGeo(B("groove"), V(0f, 0f, 1.35f), V(ox * 2f, linY, 0.04f));
            BoxGeo(B("groove"), V(0f, linY - 0.3f, 0.75f), V(ox * 2f, 0.04f, 1.2f));
        });

        GameObject slab = Piece(root, "StoneGateSlab", () =>
        {
            float ox = px - pw * 0.5f - 0.24f, y0 = 0.4f, y1 = postTop + capH - 0.24f;
            float cz = 0.02f, back = -0.13f, sz = back - SlotDepth;   // sz = 앞판 앞면 · back = 홈 바닥(문판 몸 앞면)
            ChamferBox(B("graniteDark"), V(0f, y0, cz), V(ox * 2f, y1 - y0, 0.3f), 0.03f, 0.008f, 35);
            // 앞판 — 홈 넷 자리를 비우고 두른다(홈이 진짜로 파여 들어가 보이게): 아래 · 위 판 + 홈 사이 기둥
            float sy0 = GateSlot(0).y - SlotH * 0.5f, sy1 = GateSlot(0).y + SlotH * 0.5f, pz = back - SlotDepth * 0.5f;
            BoxGeo(B("graniteDark"), V(0f, y0, pz), V(ox * 2f, sy0 - y0, SlotDepth));
            BoxGeo(B("graniteDark"), V(0f, sy1, pz), V(ox * 2f, y1 - sy1, SlotDepth));
            var cuts = new List<float> { -ox };
            for (int i = 0; i < 4; i++) { cuts.Add(GateSlot(i).x - SlotW * 0.5f); cuts.Add(GateSlot(i).x + SlotW * 0.5f); }
            cuts.Add(ox);
            for (int k = 0; k + 1 < cuts.Count; k += 2)
                BoxGeo(B("graniteDark"), V((cuts[k] + cuts[k + 1]) * 0.5f, sy0, pz), V(cuts[k + 1] - cuts[k], sy1 - sy0, SlotDepth));
            // 밝은 안 테 · 가운데 이음
            Frame(B("granite"), -ox + 0.1f, ox - 0.1f, y0 + 0.1f, y1 - 0.1f, sz - 0.01f, 0.06f, 0.02f);
            BoxGeo(B("groove"), V(0f, y0 + 0.16f, sz - 0.015f), V(0.04f, y1 - y0 - 0.32f, 0.01f));
            // 사신패 홈 넷 — 파인 홈: 어두운 바닥 · 빛 받는 아래 턱 · 그늘진 위 턱 · 홈 둘레 밝은 깎은 테
            for (int i = 0; i < 4; i++)
            {
                Vector3 s = GateSlot(i);
                BoxGeo(B("groove"), V(s.x, sy0, back - 0.005f), V(SlotW, SlotH, 0.01f));
                BoxGeo(B("graniteLight"), V(s.x, sy0, pz), V(SlotW, 0.012f, SlotDepth));
                BoxGeo(B("groove"), V(s.x, sy1 - 0.035f, pz + 0.01f), V(SlotW, 0.035f, SlotDepth - 0.02f));
                Frame(B("graniteLight"), s.x - SlotW * 0.5f - 0.035f, s.x + SlotW * 0.5f + 0.035f, sy0 - 0.035f, sy1 + 0.035f, sz - 0.005f, 0.035f, 0.012f);
            }
            // 둥근 무늬 — 홈 위 (밝은 고리 · 어두운 안 · 네 갈래)
            float my = 2.62f;
            VRing(B("graniteLight"), V(0f, my, sz - 0.03f), 0.34f, 0.035f, 20);
            VDisc(B("groove"), V(0f, my, sz - 0.02f), 0.3f, 20);
            VRing(B("granite"), V(0f, my, sz - 0.03f), 0.18f, 0.025f, 16);
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                Vector3 d = new(Mathf.Cos(a), Mathf.Sin(a), 0f);
                Stick(B("graniteLight"), V(0f, my, sz - 0.035f) + d * 0.2f, V(0f, my, sz - 0.035f) + d * 0.3f, 0.025f, 4);
            }
            VDisc(B("graniteLight"), V(0f, my, sz - 0.04f), 0.07f, 10);
            // 쇠고리 둘 — 홈 아래
            foreach (float sx in new[] { -0.32f, 0.32f })
            {
                VDisc(B("iron"), V(sx, 1.0f, sz - 0.02f), 0.07f, 10);
                VRing(B("ironLight"), V(sx, 0.88f, sz - 0.05f), 0.12f, 0.02f, 14);
            }
        });
        return slab;
    }

}
