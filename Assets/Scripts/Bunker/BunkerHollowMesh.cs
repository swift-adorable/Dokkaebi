using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 【고목 뿌리 굴 — 3D】 (2026-11-24 · 사용자 「이미지를 쓰는 것 보다 한옥 처럼 3d로」) — 굴의 서 있는 것을 한옥(HouseMesh)처럼 입체로 세운다.
///   · 고목 밑동: 울퉁불퉁한 굵은 줄기 + 땅으로 파고드는 판뿌리 열둘
///   · 뿌리 기둥 넷: 세 가닥이 꼬여 올라가며 가늘어지고, 밑동은 뿌리가 땅으로 퍼진다
///   · 뿌리벽: 굴 윤곽(BunkerHollow.OutlineLoop)을 따라 흙벽 + 겹친 뿌리 다발 · 아치 + 위에서 내려와 땅에 박히는 뿌리.
///     카메라 쪽(남쪽) 벽은 낮게 — 벽이 바닥을 가리지 않게 (단면 집처럼)
///   · 가장자리에 듬성듬성 늘어진 뿌리 가닥 · 매단 등잔(줄 + 흙 등잔) · 화로(돌 테 · 숯불 · 장작) · 멍석(두께 있는 짚 자리 + 말린 끝) · 돌문
///   · 고정 자리 표시 상자 대신: 곳간 = 나무 궤 · 출발 = 굴길 사다리 · 설계도 = 낮은 상 + 종이
///   · 판 밖 · 굴 밖은 어둠 판으로 덮는다(옛 네모의 회색 띠가 보이지 않게)
/// 재질: Dokkaebi/SeeThroughLit(한옥과 같은 빛 · 그림자) + 소굴 텍스처(뿌리 · 흙) · 한옥 텍스처(돌 · 나무 · 초가). UV 는 월드 미터 — 도트 밀도가 바닥과 같다.
/// 재질마다 메시 하나로 합친다(폰 그리기 횟수). 부딪힘은 BunkerHollowRoom 이 따로 — 여기는 보이는 것만.
/// 모양은 씨앗 고정 — 늘 같은 굴.
/// </summary>
public static partial class BunkerHollowMesh
{
    private const string RootName = "Bunker Hollow 3D";

    // ── 재질 ─────────────────────────────────────────────
    private sealed class Bag
    {
        public readonly List<Vector3> V = new();
        public readonly List<Vector3> N = new();
        public readonly List<Vector2> UV = new();
        public readonly List<int> T = new();
        public Material Mat;
        public float TileM = 6f;
        public bool Shadows = true;
    }

    private static Dictionary<string, Bag> bags = new();
    private static Dictionary<string, (Material mat, float tileM, bool shadows)> mats;

    private static Bag B(string key) => bags[key];

    private static Dictionary<string, Bag> NewBags()
    {
        EnsureMats();
        var d = new Dictionary<string, Bag>();
        foreach (var pair in mats) d[pair.Key] = new Bag { Mat = pair.Value.mat, TileM = pair.Value.tileM, Shadows = pair.Value.shadows };
        return d;
    }

    private static Material LitMat(string name, Texture2D tex, Color tint)
    {
        var m = new Material(SeeThrough.LitShader()) { name = $"Hollow_{name}" };
        if (tex != null)
        {
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
        }
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Cull", 0f);
        m.SetFloat("_SeeThrough", 0f);
        m.SetFloat("_Smoothness", 0f);
        m.SetFloat("_SpecularHighlights", 0f);
        m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        m.doubleSidedGI = true;
        return m;
    }

    private static void EnsureMats()
    {
        if (mats != null && mats.TryGetValue("root", out var probe) && probe.mat != null) return;
        mats = new Dictionary<string, (Material, float, bool)>();
        Texture2D roots = Resources.Load<Texture2D>($"Floor/{BunkerFloor.BlendCover}");
        Texture2D mud = Resources.Load<Texture2D>($"Floor/{BunkerFloor.BlendBase}");
        Texture2D wood = Resources.Load<Texture2D>("HouseTex/wood_post");
        Texture2D stone = Resources.Load<Texture2D>("HouseTex/floor_stone");
        Texture2D straw = Resources.Load<Texture2D>("HouseTex/roof_choga");
        float Tm(Texture2D t) => t != null ? t.width / BuildingSprite.PixelsPerMeter : 4f;
        void Add(string key, Material m, float tileM, bool shadows) => mats[key] = (m, tileM, shadows);
        Add("root", LitMat("Root", roots, RootTint), Tm(roots) * 0.6f, true);          // 뿌리 · 줄기 — 가닥이 촘촘하게
        Add("earth", LitMat("Earth", mud, EarthTint), Tm(mud), false);                // 흙벽
        Add("earthTop", LitMat("EarthTop", mud, EarthTint * 0.42f), Tm(mud), false);  // 벽 위 흙 지붕 — 굴 바닥보다 어둡게 잠긴다
        Add("wood", LitMat("Wood", wood, new Color(0.78f, 0.66f, 0.55f)), Tm(wood), true);
        Add("stone", LitMat("Stone", stone, new Color(0.82f, 0.8f, 0.76f)), Tm(stone), true);
        Add("straw", LitMat("Straw", straw, new Color(0.95f, 0.85f, 0.65f)), Tm(straw), false);
        Add("clay", LitMat("Clay", mud, new Color(0.95f, 0.7f, 0.5f)), Tm(mud), true);
        Add("paper", LitMat("Paper", null, new Color(0.86f, 0.82f, 0.7f)), 1f, false);
        Add("rope", LitMat("Rope", null, new Color(0.32f, 0.24f, 0.18f)), 1f, false);
        Add("cloth", LitMat("Cloth", mud, new Color(1.25f, 1.12f, 0.92f)), Tm(mud) * 0.5f, true);
        Add("dark", LitMat("Dark", null, new Color(0.16f, 0.13f, 0.11f)), 1f, true);
        // 숯불 · 어둠 판 — 빛을 받지 않는 그림 재질(스프라이트 기본 셰이더, 빌드에 늘 들어 있다)
        var unlit = Shader.Find("Sprites/Default");
        var ember = new Material(unlit) { name = "Hollow_Ember", color = new Color(1f, 0.55f, 0.2f) };
        Add("ember", ember, 1f, false);
        var voidM = new Material(unlit) { name = "Hollow_Void", color = VoidColor };
        Add("void", voidM, 1f, false);
        var water = new Material(unlit) { name = "Hollow_Water", color = new Color(0.09f, 0.16f, 0.145f) };   // 깊은 청록 (샘과 같은 빛깔)
        Add("water", water, 1f, false);
        // 가게 살림 · 돌문 (2026-11-25) — 쇠 · 놋 · 약초 · 천 · 곶감 · 밝은/어두운 돌 · 등 창(빛 받지 않음)
        Add("iron", LitMat("Iron", null, new Color(0.3f, 0.31f, 0.34f)), 1f, true);
        Add("ironLight", LitMat("IronLight", null, new Color(0.62f, 0.63f, 0.66f)), 1f, true);
        Add("brass", LitMat("Brass", null, new Color(0.86f, 0.64f, 0.26f)), 1f, true);
        Add("herb", LitMat("Herb", null, new Color(0.42f, 0.56f, 0.26f)), 1f, true);
        Add("herbDry", LitMat("HerbDry", null, new Color(0.62f, 0.52f, 0.3f)), 1f, true);
        Add("red", LitMat("Red", null, new Color(0.72f, 0.2f, 0.14f)), 1f, true);
        Add("blue", LitMat("Blue", null, new Color(0.26f, 0.38f, 0.62f)), 1f, true);
        Add("persim", LitMat("Persim", null, new Color(0.98f, 0.5f, 0.14f)), 1f, true);
        Add("stoneLight", LitMat("StoneLight", stone, new Color(1.18f, 1.14f, 1.06f)), Tm(stone), true);
        Add("stoneDark", LitMat("StoneDark", stone, new Color(0.5f, 0.49f, 0.47f)), Tm(stone), true);
        Texture2D granite = Resources.Load<Texture2D>("HouseTex/floor_yard");   // 고운 화강암 결 — 돌문 · 석등 (판돌 무늬 없이 한 덩이로 깎은 돌)
        Add("granite", LitMat("Granite", granite, new Color(0.66f, 0.65f, 0.62f)), Tm(granite), true);
        Add("graniteLight", LitMat("GraniteLight", granite, new Color(0.98f, 0.95f, 0.88f)), Tm(granite), true);
        Add("graniteDark", LitMat("GraniteDark", granite, new Color(0.4f, 0.39f, 0.38f)), Tm(granite), true);
        // 사신패 — 차분한 흑 · 청 · 적 · 백 돌 (원색 대신, 2026-11-25)
        Add("plaqueBlack", LitMat("PlaqueBlack", granite, new Color(0.3f, 0.29f, 0.29f)), Tm(granite), true);
        Add("plaqueBlue", LitMat("PlaqueBlue", granite, new Color(0.42f, 0.52f, 0.55f)), Tm(granite), true);
        Add("plaqueRed", LitMat("PlaqueRed", granite, new Color(0.66f, 0.4f, 0.33f)), Tm(granite), true);
        Add("plaqueWhite", LitMat("PlaqueWhite", granite, new Color(0.9f, 0.88f, 0.82f)), Tm(granite), true);
        Add("ropeStraw", LitMat("RopeStraw", null, new Color(0.5f, 0.38f, 0.22f)), 1f, true);   // 초가 새끼줄 — 짚빛
        Add("groove", LitMat("Groove", null, new Color(0.09f, 0.085f, 0.08f)), 1f, false);
        Add("woodDark", LitMat("WoodDark", wood, new Color(0.5f, 0.38f, 0.3f)), Tm(wood), true);
        var glow = new Material(unlit) { name = "Hollow_Glow", color = new Color(1f, 0.8f, 0.45f) };
        Add("glow", glow, 1f, false);
        var emberDeep = new Material(unlit) { name = "Hollow_EmberDeep", color = new Color(0.62f, 0.16f, 0.05f) };
        Add("emberDeep", emberDeep, 1f, false);
    }

    /// <summary>색 손잡이 — 화면을 보며 맞춘다.</summary>
    public static Color RootTint = new(1.24f, 1.06f, 0.88f), EarthTint = new(0.74f, 0.6f, 0.49f), VoidColor = new(0.055f, 0.045f, 0.04f);

    /// <summary>북쪽(카메라 반대쪽) 벽 높이 · 남쪽(카메라 쪽) 벽 높이 (m).</summary>
    public static float WallHigh = 2.8f, WallLow = 0.55f;

    // ── 세우기 ───────────────────────────────────────────

    public static void Ensure()
    {
        if (GameObject.Find(RootName) != null)
            return;
        bags = NewBags();
        var rnd = new System.Random(2411);

        Void();
        Walls(rnd);
        Trunk(rnd);
        for (int i = 0; i < BunkerHollow.Pillars.Length; i++)
            Pillar(BunkerHollow.Pillars[i], i, rnd);
        foreach (Vector2 l in BunkerDressPlan.Lamps)
            Lamp(new Vector3(l.x, BunkerProps.LampHang, l.y));
        Hearth(BunkerLayout.HearthPosition, rnd);
        foreach (Vector2[] run in RootRuns) RootRun(run);
        Mat(BunkerLayout.MatRect);
        Chest(BunkerLayout.StashPosition);
        StoreHouse(BunkerLayout.StashPosition);   // 곳간 — 들린 마루 · 판벽 · 널문 · 초가 (2026-11-25)
        Ladder(BunkerLayout.DeparturePosition);
        Table(BunkerLayout.BlueprintPosition);

        var root = new GameObject(RootName);
        foreach (var pair in bags)
        {
            Bag b = pair.Value;
            if (b.V.Count == 0) continue;
            var mesh = new Mesh { name = $"Hollow_{pair.Key}", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(b.V);
            mesh.SetNormals(b.N);
            mesh.SetUVs(0, b.UV);
            mesh.SetColors(White(b.V.Count));   // 스프라이트 셰이더(숯불 · 어둠)는 정점 색을 곱한다
            mesh.SetTriangles(b.T, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            var go = new GameObject(mesh.name);
            go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = b.Mat;
            r.shadowCastingMode = b.Shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = true;
        }
        bags = new Dictionary<string, Bag>();
    }

    // ── 3D 소품 (2026-11-24 · 사용자 「기존에 만들었던것도 3D로 가능하면」) ─────────────
    // 그림판이던 살림 소품을 낮은 폴리곤 3D 로. 종류마다 메시 하나(재질마다 서브메시)를 만들어 두고 자리마다 같은 메시를 쓴다.
    // 버섯 · 고사리 · 이끼 · 뿌리 엉킴은 그림이 더 나아 그림판 그대로 (BunkerProps).

    private static readonly Dictionary<string, (Mesh mesh, Material[] mats)> propCache = new();

    /// <summary>3D 로 세울 수 있는 소품인가.</summary>
    public static bool Has3D(string sprite) => sprite switch
    {
        "clay_jar_with_a_lid" or "cracked_clay_pot" or "clay_water_jug" or "patched_sack" or "small_sack_of_grain" or "small_wooden_crate"
            or "woven_basket" or "small_hay_bale" or "pile_of_straw" or "rusty_bucket" or "bucket_of_water" or "broken_wooden_stool"
            or "small_pile_of_dusty_books" or "mossy_log_piece" or "lichen_covered_stone" or "pile_of_pebbles"
            or "root_hump" or "surface_roots" or "firewood_stack" or "sitting_log" or "drying_rack" or "root_basket" or "stone_cluster" => true,
        _ => false,
    };

    /// <summary>소품 하나를 3D 로 세운다 — 못 하면 null (그림판으로).</summary>
    public static GameObject SpawnProp(Transform parent, string sprite, Vector3 at, int seed)
    {
        if (!Has3D(sprite)) return null;
        if (!propCache.TryGetValue(sprite, out var built) || built.mesh == null)
        {
            bags = NewBags();
            BuildProp(sprite);
            var subs = new List<Bag>();
            var subMats = new List<Material>();
            foreach (var pair in bags) if (pair.Value.V.Count > 0) { subs.Add(pair.Value); subMats.Add(pair.Value.Mat); }
            var mesh = new Mesh { name = $"Prop3D_{sprite}" };
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>();
            var tris = new List<List<int>>();
            foreach (Bag b in subs)
            {
                int off = v.Count;
                v.AddRange(b.V); n.AddRange(b.N); uv.AddRange(b.UV);
                var t = new List<int>(b.T.Count);
                foreach (int i in b.T) t.Add(i + off);
                tris.Add(t);
            }
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetColors(White(v.Count));
            mesh.subMeshCount = tris.Count;
            for (int i = 0; i < tris.Count; i++) mesh.SetTriangles(tris[i], i);
            mesh.RecalculateBounds();
            built = (mesh, subMats.ToArray());
            propCache[sprite] = built;
            bags = new Dictionary<string, Bag>();
        }
        var go = new GameObject($"Prop3D_{sprite}");
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, (seed * 47) % 360, 0f));
        go.AddComponent<MeshFilter>().sharedMesh = built.mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterials = built.mats;
        r.shadowCastingMode = ShadowCastingMode.On;
        r.receiveShadows = true;
        return go;
    }

    private static List<Color32> White(int n)
    {
        var c = new List<Color32>(n);
        for (int i = 0; i < n; i++) c.Add(new Color32(255, 255, 255, 255));
        return c;
    }

    /// <summary>돌림 몸통 — (높이, 반지름) 쌍을 아래부터. 바닥 · 꼭대기는 반지름을 작게 주면 닫힌다.</summary>
    private static void Lathe(Bag b, Vector3 c, float[] h, float[] r, int sides = 10, float noise = 0.06f, int seed = 0)
    {
        var path = new List<Vector3>(); var rad = new List<float>();
        for (int i = 0; i < h.Length; i++) { path.Add(c + Vector3.up * h[i]); rad.Add(r[i]); }
        Tube(b, path, rad, sides, noise, seed);
    }

    private static void BuildProp(string sprite)
    {
        if (BuildGroundProp(sprite)) return;   // 뿌리 혹 · 얕은 뿌리 · 장작더미 · 앉는 통나무 (Stone.cs)
        Vector3 o = Vector3.zero;
        switch (sprite)
        {
            case "clay_jar_with_a_lid":   // 뚜껑 덮은 항아리
                Lathe(B("clay"), o, new[] { 0f, 0.03f, 0.2f, 0.36f, 0.52f, 0.58f }, new[] { 0.05f, 0.19f, 0.29f, 0.3f, 0.22f, 0.16f });
                Lathe(B("clay"), o, new[] { 0.56f, 0.6f, 0.64f, 0.7f }, new[] { 0.19f, 0.19f, 0.08f, 0.03f }, 10, 0f);
                break;
            case "cracked_clay_pot":      // 아가리 넓은 독
                Lathe(B("clay"), o, new[] { 0f, 0.04f, 0.18f, 0.32f, 0.4f }, new[] { 0.06f, 0.22f, 0.3f, 0.27f, 0.25f }, 10, 0.1f, 3);
                Disc(B("dark"), o + Vector3.up * 0.36f, 0.22f, 10);
                break;
            case "clay_water_jug":        // 목 좁은 물동이
                Lathe(B("clay"), o, new[] { 0f, 0.03f, 0.25f, 0.45f, 0.56f, 0.62f }, new[] { 0.05f, 0.18f, 0.23f, 0.12f, 0.08f, 0.11f });
                break;
            case "patched_sack":
            case "small_sack_of_grain":   // 자루 — 불룩한 몸통 + 묶은 목
                float k = sprite == "patched_sack" ? 1f : 0.8f;
                Lathe(B("cloth"), o, new[] { 0f, 0.04f, 0.24f * k, 0.42f * k, 0.52f * k, 0.6f * k, 0.66f * k }, new[] { 0.1f, 0.3f * k, 0.32f * k, 0.25f * k, 0.1f, 0.13f, 0.04f }, 9, 0.12f, (int)(k * 10));
                Lathe(B("rope"), o, new[] { 0.5f * k, 0.54f * k }, new[] { 0.115f, 0.115f }, 8, 0f);
                break;
            case "small_wooden_crate":    // 나무 상자 — 몸 + 모서리 띠
                BoxGeo(B("wood"), o, new Vector3(0.62f, 0.48f, 0.5f));
                BoxGeo(B("dark"), o + new Vector3(0f, 0.2f, 0f), new Vector3(0.64f, 0.07f, 0.52f));
                break;
            case "woven_basket":          // 짚 바구니 — 위가 열린 몸통
                Lathe(B("straw"), o, new[] { 0f, 0.03f, 0.2f, 0.34f }, new[] { 0.05f, 0.2f, 0.28f, 0.3f }, 10, 0.03f);
                Disc(B("dark"), o + Vector3.up * 0.22f, 0.26f, 10);
                break;
            case "small_hay_bale":        // 짚단 — 묶은 덩이
                BoxGeo(B("straw"), o, new Vector3(0.8f, 0.42f, 0.48f));
                BoxGeo(B("rope"), o + new Vector3(-0.2f, -0.005f, 0f), new Vector3(0.05f, 0.43f, 0.5f));
                BoxGeo(B("rope"), o + new Vector3(0.2f, -0.005f, 0f), new Vector3(0.05f, 0.43f, 0.5f));
                break;
            case "pile_of_straw":         // 짚 더미 — 낮은 무더기
                Lathe(B("straw"), o, new[] { 0f, 0.1f, 0.22f, 0.3f }, new[] { 0.5f, 0.42f, 0.24f, 0.04f }, 9, 0.18f, 5);
                break;
            case "rusty_bucket":
            case "bucket_of_water":       // 나무 물통 + 손잡이 줄
                Lathe(B("wood"), o, new[] { 0f, 0.02f, 0.38f, 0.4f }, new[] { 0.04f, 0.2f, 0.24f, 0.25f }, 10, 0f);
                Disc(sprite == "bucket_of_water" ? B("water") : B("dark"), o + Vector3.up * 0.32f, 0.22f, 10);
                var arc = new List<Vector3>(); var ar = new List<float>();
                for (int i = 0; i <= 6; i++) { float t = i / 6f; arc.Add(new Vector3(Mathf.Lerp(-0.24f, 0.24f, t), 0.4f + Mathf.Sin(t * Mathf.PI) * 0.22f, 0f)); ar.Add(0.015f); }
                Tube(B("rope"), arc, ar, 4, 0f, 0);
                break;
            case "broken_wooden_stool":   // 걸상 — 둥근 앉을 판 + 다리 셋
                Lathe(B("wood"), o + Vector3.up * 0.42f, new[] { 0f, 0.07f }, new[] { 0.28f, 0.28f }, 10, 0f);
                Disc(B("wood"), o + Vector3.up * 0.49f, 0.28f, 10);
                for (int i = 0; i < 3; i++)
                {
                    float a = i * Mathf.PI * 2f / 3f;
                    var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Tube(B("wood"), new List<Vector3> { d * 0.24f, d * 0.16f + Vector3.up * 0.43f }, new List<float> { 0.035f, 0.035f }, 5, 0f, i);
                }
                break;
            case "small_pile_of_dusty_books":   // 책 더미 — 엇갈려 쌓은 책 넷
                BoxGeo(B("clay"), o, new Vector3(0.5f, 0.08f, 0.36f));
                BoxGeo(B("paper"), o + new Vector3(0.03f, 0.08f, 0.01f), new Vector3(0.46f, 0.07f, 0.33f));
                BoxGeo(B("dark"), o + new Vector3(-0.02f, 0.15f, 0.02f), new Vector3(0.48f, 0.08f, 0.35f));
                BoxGeo(B("paper"), o + new Vector3(0.02f, 0.23f, -0.01f), new Vector3(0.42f, 0.06f, 0.3f));
                break;
            case "mossy_log_piece":       // 통나무 토막 — 누운 관 + 마구리
                Tube(B("root"), new List<Vector3> { new(-0.45f, 0.2f, 0f), new(0f, 0.21f, 0f), new(0.45f, 0.19f, 0f) }, new List<float> { 0.2f, 0.21f, 0.19f }, 9, 0.12f, 7);
                break;
            case "lichen_covered_stone":  // 돌
                Rock(B("stone"), o, new Vector3(0.34f, 0.32f, 0.3f), 0.3f);
                break;
            case "pile_of_pebbles":       // 자갈 무더기
                Rock(B("stone"), o + new Vector3(-0.15f, 0f, 0.05f), new Vector3(0.16f, 0.14f, 0.15f), 1f);
                Rock(B("stone"), o + new Vector3(0.14f, 0f, -0.02f), new Vector3(0.13f, 0.12f, 0.12f), 2f);
                Rock(B("stone"), o + new Vector3(0f, 0f, 0.18f), new Vector3(0.11f, 0.1f, 0.1f), 3f);
                Rock(B("stone"), o + new Vector3(0.02f, 0.1f, 0.04f), new Vector3(0.1f, 0.09f, 0.1f), 4f);
                break;
        }
    }

    /// <summary>고정 자리 표시 상자를 숨긴다 — 부딪힘 · 이름표 · 자리는 그대로 (3D 궤 · 사다리 · 상이 그 자리에 선다).</summary>
    public static void HideMarkerBoxes()
    {
        foreach (BunkerStation s in Object.FindObjectsByType<BunkerStation>(FindObjectsInactive.Include))
        {
            if (s.transform.parent != null) continue;
            if (s.StationKind != BunkerStation.Kind.Stash && s.StationKind != BunkerStation.Kind.Departure && s.StationKind != BunkerStation.Kind.Blueprint) continue;
            Transform body = s.transform.Find("Body");
            if (body != null && body.TryGetComponent(out Renderer r)) r.enabled = false;
            Transform label = s.transform.Find("Label");   // 이름표는 3D 위로 (곳간 지붕 · 사다리 · 상)
            if (label != null) label.position = new Vector3(label.position.x, s.StationKind == BunkerStation.Kind.Stash ? 3.4f : 2.2f, label.position.z);
        }
    }

    // ── 어둠 판 ─────────────────────────────────────────
    private static void Void()
    {
        Bag b = B("void");
        float e = 90f, y = -0.06f;
        Quad(b, new Vector3(-e, y, -e), new Vector3(-e, y, e), new Vector3(e, y, e), new Vector3(e, y, -e), Vector3.up);
    }

    // ── 뿌리벽 ──────────────────────────────────────────
    private static float WallHeightAt(Vector2 outward) => Mathf.Lerp(WallLow, WallHigh, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.35f, 0.45f, outward.y)));

    private static void Walls(System.Random rnd)
    {
        List<Vector2> loop = BunkerHollow.OutlineLoop(0.5f);
        int n = loop.Count;
        if (n < 8) return;
        var outN = new Vector2[n];
        var hgt = new float[n];
        for (int i = 0; i < n; i++)
        {
            outN[i] = BunkerHollow.Outward(loop[i]);
            hgt[i] = WallHeightAt(outN[i]) + (Mathf.PerlinNoise(i * 0.21f, 3.1f) - 0.5f) * 0.5f;
        }

        // 흙벽 — 윤곽에서 0.35m 바깥, 땅 밑 0.1m 부터 높이까지. 위는 바깥으로 3m 덮는 흙 지붕(어둡게 잠긴다)
        Bag earth = B("earth");
        for (int i = 0; i < n; i++)
        {
            int k = (i + 1) % n;
            Vector2 a = loop[i] + outN[i] * 0.35f, c = loop[k] + outN[k] * 0.35f;
            Vector3 a0 = new(a.x, -0.1f, a.y), a1 = new(a.x, hgt[i], a.y), c0 = new(c.x, -0.1f, c.y), c1 = new(c.x, hgt[k], c.y);
            Vector3 nrm = -new Vector3(outN[i].x + outN[k].x, 0f, outN[i].y + outN[k].y).normalized;
            QuadUV(earth, a0, a1, c1, c0, nrm);
            Vector2 a2 = a + outN[i] * 7f, c2 = c + outN[k] * 7f;
            Quad(B("earthTop"), a1, new Vector3(a2.x, hgt[i] + 0.5f, a2.y), new Vector3(c2.x, hgt[k] + 0.5f, c2.y), c1, Vector3.up);
        }

        Bag root = B("root");
        // 겹친 뿌리 다발 — 벽을 따라 누운 굵은 뿌리, 가운데가 처진 아치
        int bundles = n / 4;
        for (int b = 0; b < bundles; b++)
        {
            int start = rnd.Next(n), len = 8 + rnd.Next(22);
            float y0 = 0.1f + (float)rnd.NextDouble() * 1.4f, lift = (rnd.NextDouble() < 0.3 ? -0.5f : 1f) * (0.3f + (float)rnd.NextDouble() * 1.1f), r0 = 0.07f + (float)rnd.NextDouble() * 0.2f;
            var pts = new List<Vector3>(); var rad = new List<float>();
            for (int s = 0; s <= len; s++)
            {
                int i = (start + s) % n;
                float t = s / (float)len;
                float hMax = hgt[i] - 0.15f;
                float y = Mathf.Clamp(y0 * Mathf.Clamp01(hgt[i] / WallHigh) + lift * Mathf.Sin(Mathf.PI * t) * Mathf.Clamp01(hgt[i] / WallHigh), 0.05f, hMax);
                Vector2 p = loop[i] + outN[i] * (0.12f + 0.12f * Mathf.Sin(t * 7f + b));
                pts.Add(new Vector3(p.x, y, p.y));
                rad.Add(r0 * (0.55f + 0.45f * Mathf.Sin(Mathf.PI * t)) + 0.03f);
            }
            Tube(root, pts, rad, 6, 0.25f, b);
        }
        // 위에서 내려와 땅에 박히는 뿌리 — 2 ~ 3m 마다
        for (int i = 0; i < n; i += 3 + rnd.Next(6))
        {
            if (hgt[i] < 1.2f || rnd.NextDouble() < 0.25) continue;
            Vector2 p = loop[i] + outN[i] * 0.15f, inward = -outN[i];
            Vector2 side = new(-inward.y, inward.x);
            float lean = ((float)rnd.NextDouble() - 0.5f) * 1.6f;
            float r0 = 0.07f + (float)rnd.NextDouble() * 0.26f;
            float reach = 0.4f + (float)rnd.NextDouble() * 1.8f;
            var pts = new List<Vector3>(); var rad = new List<float>();
            for (int s = 0; s <= 8; s++)
            {
                float t = s / 8f;
                float y = Mathf.Lerp(hgt[i] + 0.2f, -0.25f, t);
                float outv = reach * Mathf.Pow(t, 2.2f);                     // 아래에서 안쪽으로 휘어 땅에 박힌다
                Vector2 q = p + inward * outv + side * (lean * t + Mathf.Sin(t * 4f + i) * 0.18f);
                pts.Add(new Vector3(q.x, y, q.y));
                rad.Add(r0 * Mathf.Lerp(1.15f, 0.55f, t));
            }
            Tube(root, pts, rad, 6, 0.3f, i);
        }
        // 가장자리에 듬성듬성 늘어진 가는 뿌리 (천장에서)
        for (int i = 2; i < n; i += 6 + rnd.Next(5))
        {
            if (hgt[i] < 1.8f) continue;
            Vector2 p = loop[i] - outN[i] * (0.4f + (float)rnd.NextDouble() * 0.6f);
            float bottom = 1.1f + (float)rnd.NextDouble() * 1.0f;
            var pts = new List<Vector3>(); var rad = new List<float>();
            for (int s = 0; s <= 6; s++)
            {
                float t = s / 6f;
                pts.Add(new Vector3(p.x + Mathf.Sin(t * 3f + i) * 0.08f, Mathf.Lerp(hgt[i] + 0.6f, bottom, t), p.y + Mathf.Cos(t * 3f + i) * 0.05f));
                rad.Add(Mathf.Lerp(0.07f, 0.02f, t));
            }
            Tube(root, pts, rad, 4, 0.1f, i);
        }
    }

    // ── 고목 밑동 ───────────────────────────────────────
    private static void Trunk(System.Random rnd)
    {
        Bag root = B("root");
        Vector2 c = BunkerHollow.TrunkCenter, rr = BunkerHollow.TrunkRadii;
        // 줄기 — 타원 고리를 위로 쌓는다 (밑은 넓고 위로 조금 좁게, 울퉁불퉁)
        const int sides = 36, rings = 9;
        // 돌문 자리 — 밑동을 파 돌문이 들어앉게 (2026-11-25). 문 폭 안 · 낮은 곳의 줄기 겉을 문 뒤로 밀어낸다.
        Vector3 gate = BunkerDressPlan.GateVisual;
        float gateHalf = 2.75f, gateTop = 5.4f, gateBack = gate.z + 0.45f;
        float height = 8f;
        int baseIdx = root.V.Count;
        for (int j = 0; j <= rings; j++)
        {
            float t = j / (float)rings, y = -0.2f + height * t;
            float shrink = j == rings ? 0.05f : Mathf.Lerp(1.0f, 0.72f, Mathf.Sqrt(t));
            for (int s = 0; s <= sides; s++)
            {
                float a = s / (float)sides * Mathf.PI * 2f;
                float bump = 1f + 0.12f * (Mathf.PerlinNoise(s * 0.55f * 22f / sides, j * 0.35f) - 0.5f) * 2f + 0.06f * Mathf.Sin(a * 5f + t * 3f);
                var d = new Vector2(Mathf.Cos(a) * rr.x, Mathf.Sin(a) * rr.y) * (shrink * bump * 0.92f);
                float vx = c.x + d.x, vz = c.y + d.y;
                float cut = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(gateHalf + 0.6f, gateHalf, Mathf.Abs(vx - gate.x)))
                          * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(gateTop + 1.4f, gateTop, y));
                if (cut > 0f && vz < gateBack) vz = Mathf.Lerp(vz, gateBack, cut);
                // 문 안 — 굴길이 들어갈 만큼 더 깊게 (문판이 내려앉으면 보이는 곳)
                float door = (Mathf.Abs(vx - gate.x) < 1.45f ? 1f : 0f) * (y < 4.2f ? 1f : 0f);
                if (door > 0f && vz < gate.z + 1.5f) vz = gate.z + 1.5f;
                root.V.Add(new Vector3(vx, y, vz));
                root.N.Add(new Vector3(Mathf.Cos(a) / rr.x, 0f, Mathf.Sin(a) / rr.y).normalized);
                root.UV.Add(new Vector2(s / (float)sides * (rr.x + rr.y) * 3.1f / root.TileM, y / root.TileM));
            }
        }
        for (int j = 0; j < rings; j++)
        for (int s = 0; s < sides; s++)
        {
            int a0 = baseIdx + j * (sides + 1) + s, a1 = a0 + 1, b0 = a0 + sides + 1, b1 = b0 + 1;
            root.T.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
        }
        // 판뿌리 — 남쪽 반바퀴(굴 쪽)로 열둘, 줄기 옆구리에서 나와 휘어 내려가 땅에 박힌다
        for (int k = 0; k < 12; k++)
        {
            // 동쪽 끝(돌문 쪽)은 비운다 — 판뿌리가 돌문을 가리지 않게 (2026-11-25)
            float a = Mathf.Lerp(Mathf.PI * 1.08f, Mathf.PI * 1.58f, k / 11f) + ((float)rnd.NextDouble() - 0.5f) * 0.12f;
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Vector2 start = c + new Vector2(dir.x * rr.x, dir.y * rr.y) * 0.85f;
            float reach = 2.2f + (float)rnd.NextDouble() * 2.6f, top = 1.4f + (float)rnd.NextDouble() * 1.4f, r0 = 0.45f + (float)rnd.NextDouble() * 0.35f;
            var pts = new List<Vector3>(); var rad = new List<float>();
            for (int s = 0; s <= 10; s++)
            {
                float t = s / 10f;
                Vector2 p = start + dir * reach * t + new Vector2(-dir.y, dir.x) * Mathf.Sin(t * 3f + k) * 0.35f;
                float y = Mathf.Lerp(top, -0.3f, Mathf.Pow(t, 0.7f)) + Mathf.Sin(t * Mathf.PI) * 0.25f;
                pts.Add(new Vector3(p.x, y, p.y));
                rad.Add(r0 * Mathf.Lerp(1f, 0.25f, t));
            }
            Tube(root, pts, rad, 7, 0.18f, 100 + k);
        }
        // 돌문을 넘는 뿌리 아치 — 줄기 옆구리에서 나와 지붕돌 위를 넘어 오른쪽 땅에 박힌다 (「고목 뿌리 아래 돌문」)
        {
            var pts = new List<Vector3>
            {
                new(gate.x - 3.2f, 6.0f, gate.z + 1.1f), new(gate.x - 1.6f, 5.75f, gate.z + 0.55f), new(gate.x, 5.5f, gate.z + 0.35f),
                new(gate.x + 1.7f, 5.25f, gate.z + 0.3f), new(gate.x + 3.0f, 4.1f, gate.z + 0.2f), new(gate.x + 3.45f, 2.1f, gate.z + 0.05f),
                new(gate.x + 3.6f, 0.5f, gate.z - 0.1f), new(gate.x + 3.9f, -0.3f, gate.z - 0.25f),
            };
            for (int pass = 0; pass < 2; pass++)   // 모서리를 둥글게 (Chaikin)
            {
                var sm = new List<Vector3> { pts[0] };
                for (int q = 0; q < pts.Count - 1; q++)
                {
                    sm.Add(Vector3.Lerp(pts[q], pts[q + 1], 0.25f));
                    sm.Add(Vector3.Lerp(pts[q], pts[q + 1], 0.75f));
                }
                sm.Add(pts[pts.Count - 1]);
                pts = sm;
            }
            var rad = new List<float>();
            for (int q = 0; q < pts.Count; q++) rad.Add(Mathf.Lerp(0.46f, 0.14f, q / (float)(pts.Count - 1)));
            Tube(root, pts, rad, 8, 0.2f, 211);
        }
    }

    // ── 뿌리 기둥 ───────────────────────────────────────
    private static void Pillar(Vector3 p, int index, System.Random rnd)
    {
        Bag root = B("root");
        var c = new Vector2(p.x, p.y);
        float r = p.z, height = 5.2f;
        // 세 가닥이 꼬여 올라간다
        for (int strand = 0; strand < 3; strand++)
        {
            float phase = strand * Mathf.PI * 2f / 3f + index;
            var pts = new List<Vector3>(); var rad = new List<float>();
            for (int s = 0; s <= 14; s++)
            {
                float t = s / 14f, y = Mathf.Lerp(-0.2f, height, t);
                float orbit = r * Mathf.Lerp(0.55f, 0.32f, t);
                float a = phase + t * 3.2f;
                pts.Add(new Vector3(c.x + Mathf.Cos(a) * orbit, y, c.y + Mathf.Sin(a) * orbit));
                rad.Add(r * Mathf.Lerp(0.55f, 0.3f, t));
            }
            Tube(root, pts, rad, 7, 0.15f, index * 10 + strand);
        }
        // 밑동 — 뿌리 다섯이 땅으로 퍼진다
        for (int k = 0; k < 5; k++)
        {
            float a = k * Mathf.PI * 2f / 5f + index * 0.7f + ((float)rnd.NextDouble() - 0.5f) * 0.5f;
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            float reach = r * (1.2f + (float)rnd.NextDouble() * 0.9f);
            var pts = new List<Vector3>(); var rad = new List<float>();
            for (int s = 0; s <= 7; s++)
            {
                float t = s / 7f;
                Vector2 q = c + dir * (r * 0.4f + reach * t);
                pts.Add(new Vector3(q.x, Mathf.Lerp(0.9f, -0.2f, Mathf.Sqrt(t)), q.y));
                rad.Add(r * Mathf.Lerp(0.42f, 0.08f, t));
            }
            Tube(root, pts, rad, 6, 0.12f, 300 + index * 10 + k);
        }
    }

    // ── 매단 등잔 ───────────────────────────────────────
    private static void Lamp(Vector3 at)
    {
        // 줄 — 천장(3.6m)에서 등잔 위까지
        Tube(B("rope"), new List<Vector3> { new(at.x, 3.8f, at.z), new(at.x, at.y + 0.3f, at.z) }, new List<float> { 0.02f, 0.02f }, 4, 0f, 0);
        // 등잔 — 흙 사발 (아래 좁고 위 넓게) + 걸이 줄 셋
        Tube(B("clay"), new List<Vector3> { new(at.x, at.y - 0.08f, at.z), new(at.x, at.y, at.z), new(at.x, at.y + 0.1f, at.z) }, new List<float> { 0.04f, 0.14f, 0.17f }, 8, 0f, 0);
        for (int k = 0; k < 3; k++)
        {
            float a = k * Mathf.PI * 2f / 3f;
            Tube(B("rope"), new List<Vector3> { new(at.x + Mathf.Cos(a) * 0.15f, at.y + 0.1f, at.z + Mathf.Sin(a) * 0.15f), new(at.x, at.y + 0.32f, at.z) }, new List<float> { 0.012f, 0.012f }, 3, 0f, 0);
        }
    }

    // ── 화로 · 멍석 ─────────────────────────────────────
    private static void Hearth(Vector3 c, System.Random rnd)
    {
        float r = 0.62f;
        for (int k = 0; k < 10; k++)   // 돌 테 — 납작한 돌 열
        {
            float a = k * Mathf.PI * 2f / 10f;
            var p = new Vector3(c.x + Mathf.Cos(a) * r, 0f, c.z + Mathf.Sin(a) * r);
            float s = 0.16f + (float)rnd.NextDouble() * 0.07f;
            Rock(B("stone"), p, new Vector3(s * 1.3f, s * 0.9f, s), a);
        }
        // 숯불 — 낮은 원판(빛 받지 않음) + 장작 셋
        Disc(B("ember"), new Vector3(c.x, 0.05f, c.z), r * 0.75f, 12);
        for (int k = 0; k < 3; k++)
        {
            float a = k * 2.1f + 0.4f;
            var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Tube(B("wood"), new List<Vector3> { c + d * 0.42f + Vector3.up * 0.06f, c - d * 0.1f + Vector3.up * 0.2f }, new List<float> { 0.06f, 0.05f }, 6, 0f, k);
        }
    }

    private static void Mat(Rect r)
    {
        Bag b = B("straw");
        float y = 0.04f;
        BoxGeo(b, new Vector3(r.center.x, 0f, r.center.y), new Vector3(r.width - 0.25f, y, r.height));
        // 한쪽 끝이 말려 있다
        float x = r.xMax - 0.12f;
        var pts = new List<Vector3> { new(x, 0.12f, r.yMin), new(x, 0.12f, r.yMax) };
        Tube(b, pts, new List<float> { 0.12f, 0.12f }, 8, 0f, 0);
    }

    // ── 고정 자리 ───────────────────────────────────────
    private static void Chest(Vector3 c)
    {
        Bag w = B("wood");
        BoxGeo(w, c + new Vector3(0f, 0f, 0.1f), new Vector3(1.5f, 0.75f, 0.9f));        // 궤 몸
        BoxGeo(w, c + new Vector3(0f, 0.75f, 0.1f), new Vector3(1.62f, 0.12f, 1.0f));    // 뚜껑
        Bag s = B("rope");
        BoxGeo(s, c + new Vector3(-0.5f, 0.05f, -0.36f), new Vector3(0.08f, 0.66f, 0.02f));   // 쇠 띠
        BoxGeo(s, c + new Vector3(0.5f, 0.05f, -0.36f), new Vector3(0.08f, 0.66f, 0.02f));
        BoxGeo(B("clay"), c + new Vector3(0f, 0.36f, -0.37f), new Vector3(0.18f, 0.18f, 0.02f));   // 자물쇠 판
    }

    private static void Ladder(Vector3 c)
    {
        Bag w = B("wood");
        // 굴길 끝 흙 비탈에 기댄 사다리 — 남쪽(위로 나가는 쪽)으로 기울어 올라간다
        Vector3 foot = c + new Vector3(0f, 0f, -0.6f), top = c + new Vector3(0f, 3.2f, -1.9f);
        foreach (float sx in new[] { -0.32f, 0.32f })
            Tube(w, new List<Vector3> { foot + Vector3.right * sx, top + Vector3.right * sx }, new List<float> { 0.05f, 0.05f }, 6, 0f, 0);
        for (int k = 1; k <= 6; k++)
        {
            Vector3 p = Vector3.Lerp(foot, top, k / 7f);
            Tube(w, new List<Vector3> { p + Vector3.left * 0.34f, p + Vector3.right * 0.34f }, new List<float> { 0.035f, 0.035f }, 5, 0f, 0);
        }
    }

    private static void Table(Vector3 c)
    {
        Bag w = B("wood");
        BoxGeo(w, c + new Vector3(0f, 0.5f, 0f), new Vector3(1.5f, 0.08f, 0.9f));
        foreach (var (x, z) in new[] { (-0.65f, -0.35f), (0.65f, -0.35f), (-0.65f, 0.35f), (0.65f, 0.35f) })
            BoxGeo(w, c + new Vector3(x, 0f, z), new Vector3(0.08f, 0.5f, 0.08f));
        BoxGeo(B("paper"), c + new Vector3(-0.1f, 0.58f, 0.02f), new Vector3(0.9f, 0.01f, 0.6f));      // 펼친 설계도
        Tube(B("paper"), new List<Vector3> { c + new Vector3(0.42f, 0.63f, -0.28f), c + new Vector3(0.42f, 0.63f, 0.3f) }, new List<float> { 0.05f, 0.05f }, 6, 0f, 0);   // 말린 끝
        BoxGeo(B("stone"), c + new Vector3(0.55f, 0.58f, 0.25f), new Vector3(0.18f, 0.05f, 0.24f));     // 벼루
    }

    // ── 도형 ─────────────────────────────────────────────

    /// <summary>관 — 선을 따라 고리를 잇는다. 단면 반지름에 잡음(noise 0 ~ 0.3)으로 울퉁불퉁하게. UV 는 둘레 · 길이 미터 ÷ 타일.</summary>
    private static void Tube(Bag b, List<Vector3> path, List<float> radius, int sides, float noise, int seed)
    {
        int n = path.Count;
        if (n < 2) return;
        int baseIdx = b.V.Count;
        Vector3 prevN = Vector3.zero;
        float along = 0f;
        for (int i = 0; i < n; i++)
        {
            Vector3 tdir = (i == 0 ? path[1] - path[0] : i == n - 1 ? path[n - 1] - path[n - 2] : path[i + 1] - path[i - 1]).normalized;
            Vector3 nrm;
            if (i == 0)
            {
                nrm = Vector3.Cross(tdir, Mathf.Abs(tdir.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            }
            else
            {
                nrm = (prevN - tdir * Vector3.Dot(prevN, tdir));
                nrm = nrm.sqrMagnitude < 1e-6f ? Vector3.Cross(tdir, Vector3.up).normalized : nrm.normalized;
                along += Vector3.Distance(path[i], path[i - 1]);
            }
            prevN = nrm;
            Vector3 bin = Vector3.Cross(tdir, nrm);
            float rr = radius[i];
            for (int s = 0; s <= sides; s++)
            {
                float a = s / (float)sides * Mathf.PI * 2f;
                Vector3 d = nrm * Mathf.Cos(a) + bin * Mathf.Sin(a);
                float bump = 1f + noise * (Mathf.PerlinNoise(i * 0.83f + seed * 1.7f, s * 1.31f + seed * 0.37f) - 0.5f) * 2f;
                b.V.Add(path[i] + d * rr * bump);
                b.N.Add(d);
                b.UV.Add(new Vector2(s / (float)sides * Mathf.Max(0.2f, rr * 6.28f) / b.TileM, along / b.TileM));
            }
        }
        for (int i = 0; i < n - 1; i++)
        for (int s = 0; s < sides; s++)
        {
            int a0 = baseIdx + i * (sides + 1) + s, a1 = a0 + 1, b0 = a0 + sides + 1, b1 = b0 + 1;
            b.T.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
        }
    }

    private static void Quad(Bag b, Vector3 a, Vector3 c, Vector3 d, Vector3 e, Vector3 nrm)
    {
        int i0 = b.V.Count;
        foreach (Vector3 p in new[] { a, c, d, e })
        {
            b.V.Add(p); b.N.Add(nrm);
            b.UV.Add(new Vector2(p.x / b.TileM, p.z / b.TileM));
        }
        b.T.AddRange(new[] { i0, i0 + 1, i0 + 2, i0, i0 + 2, i0 + 3 });
    }

    /// <summary>선 벽 판 — UV 는 벽을 따라 가로 · 높이 세로.</summary>
    private static void QuadUV(Bag b, Vector3 a0, Vector3 a1, Vector3 c1, Vector3 c0, Vector3 nrm)
    {
        int i0 = b.V.Count;
        float ua = (a0.x + a0.z) / b.TileM, uc = (c0.x + c0.z) / b.TileM;
        b.V.Add(a0); b.V.Add(a1); b.V.Add(c1); b.V.Add(c0);
        for (int k = 0; k < 4; k++) b.N.Add(nrm);
        b.UV.Add(new Vector2(ua, a0.y / b.TileM)); b.UV.Add(new Vector2(ua, a1.y / b.TileM));
        b.UV.Add(new Vector2(uc, c1.y / b.TileM)); b.UV.Add(new Vector2(uc, c0.y / b.TileM));
        b.T.AddRange(new[] { i0, i0 + 1, i0 + 2, i0, i0 + 2, i0 + 3 });
    }

    /// <summary>상자 — 바닥 가운데 기준(y = 아래면).</summary>
    private static void BoxGeo(Bag b, Vector3 c, Vector3 size)
    {
        Vector3 h = new(size.x * 0.5f, 0f, size.z * 0.5f);
        float y0 = c.y, y1 = c.y + size.y;
        Vector3 P(float x, float y, float z) => new(c.x + x, y, c.z + z);
        void F(Vector3 a, Vector3 d, Vector3 e, Vector3 f, Vector3 n, int ua, int va)
        {
            int i0 = b.V.Count;
            foreach (Vector3 p in new[] { a, d, e, f })
            {
                b.V.Add(p); b.N.Add(n);
                b.UV.Add(new Vector2(p[ua] / b.TileM, p[va] / b.TileM));
            }
            b.T.AddRange(new[] { i0, i0 + 1, i0 + 2, i0, i0 + 2, i0 + 3 });
        }
        F(P(-h.x, y0, -h.z), P(-h.x, y1, -h.z), P(h.x, y1, -h.z), P(h.x, y0, -h.z), Vector3.back, 0, 1);
        F(P(h.x, y0, h.z), P(h.x, y1, h.z), P(-h.x, y1, h.z), P(-h.x, y0, h.z), Vector3.forward, 0, 1);
        F(P(-h.x, y0, h.z), P(-h.x, y1, h.z), P(-h.x, y1, -h.z), P(-h.x, y0, -h.z), Vector3.left, 2, 1);
        F(P(h.x, y0, -h.z), P(h.x, y1, -h.z), P(h.x, y1, h.z), P(h.x, y0, h.z), Vector3.right, 2, 1);
        F(P(-h.x, y1, -h.z), P(-h.x, y1, h.z), P(h.x, y1, h.z), P(h.x, y1, -h.z), Vector3.up, 0, 2);
    }

    /// <summary>돌 — 위가 둥근 납작한 덩이 (여덟모 두 겹).</summary>
    private static void Rock(Bag b, Vector3 p, Vector3 size, float yaw)
    {
        var path = new List<Vector3> { p + Vector3.down * 0.02f, p + Vector3.up * size.y * 0.6f, p + Vector3.up * size.y };
        Tube(b, path, new List<float> { size.x, size.x * 0.85f, size.x * 0.3f }, 6, 0.25f, Mathf.RoundToInt(yaw * 10f));
    }

    private static void Disc(Bag b, Vector3 c, float r, int sides)
    {
        int i0 = b.V.Count;
        b.V.Add(c); b.N.Add(Vector3.up); b.UV.Add(Vector2.zero);
        for (int s = 0; s <= sides; s++)
        {
            float a = s / (float)sides * Mathf.PI * 2f;
            b.V.Add(c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r); b.N.Add(Vector3.up); b.UV.Add(Vector2.zero);
        }
        for (int s = 0; s < sides; s++) b.T.AddRange(new[] { i0, i0 + s + 2, i0 + s + 1 });
    }
}
