using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// 【점검 · 시안】 매끈한 3D 결 (2026-11-26 사용자 「도트를 버리고 매끈한 3D」 → 「시안부터」).
/// 0장 저수지 구역(서쪽 산골 저수지 · 둑 · 다리 · 논 · 숲 가장자리)만 잠깐 매끈한 3D 로 바꿔 게임 카메라로 찍고 되돌린다 (씬은 바꾸지 않는다).
///   · 땅 = 0.5m 격자 지형 — 물가는 비탈로 내려가 물 낯과 만나는 곳이 곧 물가(그어 놓은 테가 아니다) · 길은 살짝 꺼지고 · 숲 바닥은 도톰
///     빛깔은 정점에 칠한다(풀 얼룩 · 마른 풀 · 흙길 · 물가 진흙 · 물 밑 바닥 · 나무 밑 그늘) + 셰이더 노이즈 결 (SmoothLit)
///   · 물 = 비치는 물(SmoothWater) — 깊이로 맑음 · 짙음, 물가 흰 띠, 잔물결 · 빗방울. 저수지 · 냇물 · 논물 · 바다 낯은 소품 애셋의 물 메시를 그대로 쓴다
///   · 나무 = 줄기 + 울퉁불퉁한 잎 덩이(아래는 어둡고 위는 밝게) · 솔은 겹친 원뿔 · 대숲은 가는 대 + 잎 · 바위는 이끼 낀 돌 — 자리는 지도 사진과 같은 갓 목록(MapPainter.Crowns)
///   · 풀 = 풀잎 포기(밑은 짙고 끝은 밝게) — 길 · 물 · 집터 · 논 · 숲 속은 비운다
///   · 소품 = 0장 소품 메시 그대로, 도트 재질 그림만 부드럽게(4배 · 겹선형) — 칠 자체는 다음 단계
///   · 크기 비교 = 코드로 지은 3D 도깨비
/// Temp/smoothlook/*.png
/// </summary>
public static class SmoothLookTrial
{
    private static readonly Rect Region = new(-210f, -30f, 145f, 110f);   // 서쪽 끝 숲 ~ 논 동쪽, 남쪽 큰길 ~ 저수지 북쪽 골짜기
    private const float Step = 0.5f;
    private const string Out = "Temp/smoothlook";
    private const string CC0 = "Assets/Art/CC0_Trial";   // Poly Haven CC0 (받은 곳 · 조건: ~/Dokkaebi-art/inbox/종합팩/polyhaven_cc0/LICENSE_출처.txt)
    private static Color grassTint = new(0.36f, 0.42f, 0.22f);
    private const float LakeY = -0.32f;   // 민물 낯 — 땅(0)보다 낮게, 물가는 비탈 · 둑은 돌 쌓은 벽으로 내려간다

    // ── 빛깔 ──
    private static readonly Color GrassLo = Hex(0x4E5F33), GrassHi = Hex(0x76844A), GrassDry = Hex(0x958B5A), GrassDeep = Hex(0x3C4A2C);   // 올리브 · 마른 풀 (형광 연두였다)
    private static readonly Color ForestFloor = Hex(0x3A4724), Litter = Hex(0x5C4A2E);
    private static readonly Color Dirt = Hex(0x8C7356), DirtLight = Hex(0x9C8466), DirtDark = Hex(0x75604A);   // 젖은 황토 · 얼룩 폭을 줄였다(위장 무늬처럼 보였다)   // 젖은 황토 (주황이었다)
    private static readonly Color Mud = Hex(0x524536), Bed = Hex(0x44463A), BedDeep = Hex(0x262C28), Yard = Hex(0x8E7A5E);
    private static readonly Color Bark = Hex(0x4E3B2B), BarkLight = Hex(0x6E5640);
    private static readonly Color[] Leaf = { Hex(0x3D5130), Hex(0x465B33), Hex(0x506436), Hex(0x394C30), Hex(0x56683A) };   // 풀보다 짙게 — 숲이 풀밭과 갈리게
    private static readonly Color[] PineLeaf = { Hex(0x2F4D30), Hex(0x355536), Hex(0x2B4630) };
    private static readonly Color BambooCulm = Hex(0x7A8550), BambooLeaf = Hex(0x435E3C);
    private static readonly Color RockA = Hex(0x83806F), RockB = Hex(0x6C6A5E), Moss = Hex(0x5E6E36);

    private static Color Hex(int h) => new(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);

    /// <summary>정점 빛깔 메시 모음 (색 · 접지 그늘 = 알파).</summary>
    private sealed class Buf
    {
        public readonly List<Vector3> V = new(); public readonly List<Vector3> N = new(); public readonly List<Color> C = new(); public readonly List<int> T = new();
        public int Tris => T.Count / 3;
        public Mesh ToMesh(string name, bool recalcNormals)
        {
            var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            var lin = new List<Color>(C.Count);
            foreach (Color c in C) { Color l = c.linear; l.a = c.a; lin.Add(l); }   // 빛깔은 감마 값으로 적었다 — 리니어 공간이라 바꿔 넣는다 (안 바꾸면 물 빠진 듯 허옇다)
            m.SetVertices(V); m.SetColors(lin); m.SetTriangles(T, 0);
            if (recalcNormals || N.Count != V.Count) m.RecalculateNormals(); else m.SetNormals(N);
            m.RecalculateBounds();
            return m;
        }
    }

    private static MapPainter.Fields F;
    private static ChapterMap map;
    private static System.Random rnd;
    private static float Rf(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

    [MenuItem("Dokkaebi/Debug/매끈한 3D 시안 찍기 (저수지 · Temp·smoothlook)")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("[SmoothLook] Edit mode 에서만"); return; }
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "Chapter0") { Debug.LogWarning("[SmoothLook] Chapter0 씬을 열고"); return; }
        System.IO.Directory.CreateDirectory(Out);
        var sw = System.Diagnostics.Stopwatch.StartNew();

        map = ZoneMapTable.Of(0);
        F = MapPainter.Measure(map, MapRaster.WidthOf(map, 8), MapRaster.HeightOf(map, 8), null);
        rnd = new System.Random(2611);

        var made = new List<Object>();
        var hidden = new List<Renderer>();
        var swapped = new List<(Renderer r, Material[] mats)>();
        var lights = new List<Light>();
        var amb = (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor, RenderSettings.fog);
        Shader.SetGlobalVector("_VisionCenter", Vector4.zero);
        Shader.SetGlobalVector("_SeeThroughPos", Vector4.zero);
        try
        {
            // ── 지금 도트 그림 · 바닥 · 장면 조명을 잠깐 끈다 ──
            foreach (GameObject r in scene.GetRootGameObjects())
            {
                if (r.name.StartsWith("Art_Ch") || r.name == "Floor")
                    foreach (Renderer x in r.GetComponentsInChildren<Renderer>()) if (x.enabled) { x.enabled = false; hidden.Add(x); }
            }
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.enabled) { l.enabled = false; lights.Add(l); }

            var ground = new Material(Shader.Find("Dokkaebi/SmoothLit")) { name = "Smooth_Ground" }; made.Add(ground);
            ground.SetFloat("_Detail", 0.38f); ground.SetFloat("_DetailScale", 0.9f); ground.SetFloat("_Smoothness", 0.1f);
            var leaf = new Material(ground) { name = "Smooth_Leaf" }; made.Add(leaf);
            leaf.SetFloat("_Detail", 0.25f); leaf.SetFloat("_DetailScale", 2.2f);
            var blade = new Material(ground) { name = "Smooth_Grass" }; made.Add(blade);
            blade.SetFloat("_Cull", 0f); blade.SetFloat("_Detail", 0.2f); blade.SetFloat("_DetailScale", 0.5f);
            var water = new Material(Shader.Find("Dokkaebi/SmoothWater")) { name = "Smooth_Water" }; made.Add(water);
            water.SetColor("_Shallow", new Color(0.32f, 0.42f, 0.4f)); water.SetColor("_Deep", new Color(0.08f, 0.15f, 0.21f)); water.SetFloat("_Clarity", 2.4f);   // 청록 · 남색을 흙빛 쪽으로


            // ── 0장 소품: 같은 코드로 다시 지은 메시(둑은 빼고 · 민물 낯은 낮게) · 재질 그림만 부드럽게 · 물은 비치는 물로 ──
            foreach (GameObject r in scene.GetRootGameObjects())
                if (r.name.StartsWith("Props3D_Ch"))
                    foreach (Renderer x in r.GetComponentsInChildren<Renderer>()) if (x.enabled) { x.enabled = false; hidden.Add(x); }
            Texture2D smoothAtlas = Smooth(PropKit.LoadAtlas()); made.Add(smoothAtlas);
            Material propMat = PropKit.SolidMaterial(smoothAtlas); made.Add(propMat);
            var (kSolid, kFine, kWater) = MapRender3D.TrialKit(map, LakeY);
            SpawnMesh(kSolid, propMat, "~Smooth_Props", made, ShadowCastingMode.On);
            SpawnMesh(kFine, propMat, "~Smooth_PropCards", made, ShadowCastingMode.Off);
            SpawnMesh(kWater, water, "~Smooth_Water", made, ShadowCastingMode.Off);
            Spawn(DamWalls(), leaf, "~Smooth_DamWalls", made, ShadowCastingMode.On);
            var groundTerrain = Terrain();
            var terrainMat = new Material(Shader.Find("Dokkaebi/SmoothTerrain")) { name = "Smooth_Terrain" }; made.Add(terrainMat);
            string[] layers = { "sparse_grass", "leafy_grass", "dirt_floor", "brown_mud_leaves_01", "forest_leaves_04", "river_small_rocks" };   // 주 풀밭은 짙은 풀(leafy 는 누렇게 말라 얼룩으로)
            for (int i = 0; i < layers.Length; i++)
            {
                terrainMat.SetTexture("_L" + i, AssetDatabase.LoadAssetAtPath<Texture2D>($"{CC0}/textures/{layers[i]}/{layers[i]}_diff_1k.jpg"));
                terrainMat.SetTexture("_N" + i, AssetDatabase.LoadAssetAtPath<Texture2D>($"{CC0}/textures/{layers[i]}/{layers[i]}_nor_gl_1k.jpg"));
            }
            var (sp0, sp1) = Splats(); made.Add(sp0); made.Add(sp1);
            terrainMat.SetTexture("_Splat0", sp0); terrainMat.SetTexture("_Splat1", sp1);
            terrainMat.SetVector("_Rect", new Vector4(Region.xMin, Region.yMin, 1f / Region.width, 1f / Region.height));
            terrainMat.SetVector("_Tile", new Vector4(2.6f, 3.0f, 2.4f, 2.2f));
            terrainMat.SetVector("_Tile2", new Vector4(2.6f, 1.6f, 0f, 0f));
            Color[] tints = { new(1.05f, 1.25f, 0.85f), new(0.92f, 1.02f, 0.82f), new(0.78f, 0.7f, 0.62f), new(0.95f, 0.95f, 0.95f), new(0.85f, 0.85f, 0.8f), new(0.55f, 0.55f, 0.52f) };
            for (int i = 0; i < 6; i++) terrainMat.SetColor("_T" + i, tints[i]);
            int tTerrain = Spawn(groundTerrain, terrainMat, "~Smooth_Ground", made, ShadowCastingMode.Off);
            grassTint = MeanColor($"{CC0}/textures/sparse_grass/sparse_grass_diff_1k.jpg") * new Color(1.15f, 1.45f, 0.9f);
            int tModels = Models(made);
            Spawn(clutterBlades ?? new Buf(), blade, "~Smooth_ClutterBlades", made, ShadowCastingMode.On);
            var (trees, rocks) = Trees();
            int tTrees = Spawn(trees, leaf, "~Smooth_Trees", made, ShadowCastingMode.On) + Spawn(rocks, leaf, "~Smooth_Rocks", made, ShadowCastingMode.On);
            int tGrass = Spawn(Grass(), blade, "~Smooth_Grass", made, ShadowCastingMode.Off);

            // ── 크기 비교 — 코드로 지은 3D 도깨비 ──
            Texture2D charAtlas = Smooth(CharCraft.LoadAtlas()); made.Add(charAtlas);
            Material charMat = PropKit.SolidMaterial(charAtlas); made.Add(charMat);
            var spots = new (string name, Vector2 at)[]
            {
                ("dam_south", new Vector2(-142f, 13f)), ("reservoir", new Vector2(-150f, 28f)), ("dam_east", new Vector2(-118f, 33f)),
                ("forest_edge", new Vector2(-178f, 22f)), ("paddies", new Vector2(-104f, 18f)),
            };
            foreach (var (_, at) in spots)
            {
                GameObject ch = CharCraft.Build(CharCraft.Dokkaebi(), charMat, "~Smooth_Dokkaebi", made); made.Add(ch);
                Vector2 p = at + new Vector2(1.2f, -1.5f);
                for (int k = 0; k < 20 && Sample(F.Water, p) < 0.8f; k++) p += new Vector2(0f, -1f);   // 물 밖에 세운다
                ch.transform.SetPositionAndRotation(new Vector3(p.x, 0f, p.y), Quaternion.Euler(0f, 200f, 0f));
            }

            // ── 빛 · 카메라 ──
            var sunGo = new GameObject("~SmoothSun"); made.Add(sunGo);
            var sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(48f, 150f, 0f);
            var camGo = new GameObject("~SmoothCam"); made.Add(camGo);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.08f, 0.1f, 0.12f);
            cam.nearClipPlane = 0.3f; cam.farClipPlane = 300f; cam.fieldOfView = 35f;
            var data = cam.GetUniversalAdditionalCameraData();
            data.requiresDepthOption = CameraOverrideOption.On;
            data.renderShadows = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.renderPostProcessing = true;
            data.volumeLayerMask = ~0;
            // 색 보정 — 톤 매핑 · 채도 낮춤 · 그늘은 차게 밝은 곳은 따뜻하게 · 가장자리 어둡게 (날것의 원색이 촌스러웠다)
            var volGo = new GameObject("~SmoothVolume"); made.Add(volGo);
            var vol = volGo.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 1000f;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>(); made.Add(prof); vol.sharedProfile = prof;
            var tm = prof.Add<Tonemapping>(true); tm.mode.value = TonemappingMode.ACES;
            var ca = prof.Add<ColorAdjustments>(true); ca.postExposure.value = 0.3f; ca.contrast.value = 8f; ca.saturation.value = -4f;
            var lgg = prof.Add<LiftGammaGain>(true); lgg.lift.value = new Vector4(0.98f, 1f, 1.03f, 0f); lgg.gain.value = new Vector4(1.03f, 1.01f, 0.97f, 0f);
            var vg = prof.Add<Vignette>(true); vg.intensity.value = 0.14f; vg.smoothness.value = 0.5f;
            var bl = prof.Add<Bloom>(true); bl.threshold.value = 1.1f; bl.intensity.value = 0.25f;
            var dof = prof.Add<DepthOfField>(true); dof.mode.value = DepthOfFieldMode.Off;

            // 낮 — 해는 조금 낮게(그림자가 길어 입체가 산다) · 주변광은 줄여 그늘 대비를 준다
            sunGo.transform.rotation = Quaternion.Euler(40f, 145f, 0f);
            sun.color = new Color(1f, 0.92f, 0.8f); sun.intensity = 1.9f; sun.shadowStrength = 0.85f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.42f, 0.5f, 0.6f);
            RenderSettings.ambientEquatorColor = new Color(0.33f, 0.35f, 0.34f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.18f, 0.16f);
            RenderSettings.fog = false;
            water.SetFloat("_Rain", 0f);
            foreach (var (name, at) in spots)
            {
                Vector3 target = new(at.x, 0f, at.y);
                camGo.transform.SetPositionAndRotation(target - PropShowcase.GameRot * Vector3.forward * 30.9f, PropShowcase.GameRot);
                PropShowcase.Save(cam, $"{Out}/day_{name}.png", 1920, 1080);
            }
            {   // 가까이 (게임 카메라 각도 그대로)
                Vector3 target = new(-142f, 0.8f, 11.5f);
                camGo.transform.SetPositionAndRotation(target - PropShowcase.GameRot * Vector3.forward * 13f, PropShowcase.GameRot);
                PropShowcase.Save(cam, $"{Out}/day_close.png", 1920, 1080);
            }

            // 밤 · 비 — 달빛 + 주인공 등불 하나
            PropShowcase.Night(sun);
            water.SetFloat("_Rain", 1f);
            var lampGo = new GameObject("~SmoothLamp"); made.Add(lampGo);
            var lamp = lampGo.AddComponent<Light>(); lamp.type = LightType.Point; lamp.color = new Color(1f, 0.78f, 0.5f); lamp.range = 11f; lamp.intensity = 4f; lamp.shadows = LightShadows.Soft;
            foreach (var (name, at) in new[] { spots[0], spots[2] })
            {
                Vector3 target = new(at.x, 0f, at.y);
                lampGo.transform.position = target + new Vector3(1.2f, 1.6f, -1.5f);
                camGo.transform.SetPositionAndRotation(target - PropShowcase.GameRot * Vector3.forward * 30.9f, PropShowcase.GameRot);
                PropShowcase.Save(cam, $"{Out}/night_{name}.png", 1920, 1080);
            }
            Debug.Log($"[SmoothLook] 세모 — 땅 {tTerrain} · 나무 · 바위 {tTrees} · 풀 {tGrass} · 촬영 모델 {tModels} · {sw.ElapsedMilliseconds}ms");
        }
        finally
        {
            foreach (var (r, mats) in swapped) if (r != null) r.sharedMaterials = mats;
            foreach (Renderer r in hidden) if (r != null) r.enabled = true;
            foreach (Light l in lights) if (l != null) l.enabled = true;
            for (int i = made.Count - 1; i >= 0; i--) if (made[i] != null) Object.DestroyImmediate(made[i]);
            (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor, RenderSettings.fog) = amb;
        }
        Debug.Log($"[SmoothLook] 끝 → {Out}");
    }

    private static int Spawn(Buf b, Material m, string name, List<Object> made, ShadowCastingMode shadows)
    {
        if (b.V.Count == 0) return 0;
        var go = new GameObject(name) { hideFlags = HideFlags.DontSave }; made.Add(go);
        Mesh mesh = b.ToMesh(name, false); made.Add(mesh);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = shadows; r.receiveShadows = true;
        return b.Tris;
    }

    private static void SpawnMesh(Mesh mesh, Material m, string name, List<Object> made, ShadowCastingMode shadows)
    {
        if (mesh == null) return;
        made.Add(mesh);
        var go = new GameObject(name) { hideFlags = HideFlags.DontSave }; made.Add(go);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = shadows; r.receiveShadows = true;
    }

    /// <summary>둑 — 물 쪽 0.35m 를 벽으로 잡아 둑 바깥(길)은 땅 높이, 물 쪽은 돌 쌓은 벽으로 물 낯 아래까지. lateral 양수 = 뭍 쪽.</summary>
    private static float DamLateral(Vector2 p, out float along01)
    {
        float best = float.MaxValue; along01 = -1f;
        foreach (var (a, b, nrm) in MapRender3D.TrialDamRuns)
        {
            Vector2 ab = b - a; float len = ab.magnitude; if (len < 0.1f) continue;
            Vector2 t = ab / len;
            float s = Vector2.Dot(p - a, t);
            if (s < -1.5f || s > len + 1.5f) continue;
            float lat = Vector2.Dot(p - a, nrm);
            if (Mathf.Abs(lat) < Mathf.Abs(best)) { best = lat; along01 = Mathf.Clamp01(Mathf.Min(s + 1.5f, len + 1.5f - s) / 1.5f); }
        }
        return best;
    }

    private static Buf DamWalls()
    {
        var b = new Buf();
        foreach (var (a, e, nrm) in MapRender3D.TrialDamRuns)
        {
            Vector2 ab = e - a; float len = ab.magnitude; if (len < 0.5f) continue;
            if (a.x < Region.xMin - 5f || a.x > Region.xMax + 5f || a.y < Region.yMin - 5f || a.y > Region.yMax + 5f) continue;
            Vector2 t = ab / len;
            float yaw = Mathf.Atan2(t.x, t.y) * Mathf.Rad2Deg;
            for (int row = 0; row < 3; row++)
            {
                float y = LakeY - 0.18f + row * 0.17f, lat = -0.22f + row * 0.07f;
                for (float s = Rf(0f, 0.3f); s < len; s += Rf(0.42f, 0.62f))
                {
                    Vector2 q = a + t * s + nrm * (lat + Rf(-0.03f, 0.03f));
                    Color col = Color.Lerp(RockB, Hex(0x575850), Rf(0f, 1f)) * (row == 0 ? 0.7f : Rf(0.85f, 1f));
                    float sz = Rf(0.8f, 1.25f);
                    Lump(b, new Vector3(q.x, y, q.y), new Vector3(0.27f, 0.11f, 0.17f) * sz, col, 0.2f, yaw + 90f + Rf(-12f, 12f), 1, 0.2f, 0.55f);
                }
            }
        }
        return b;
    }

    /// <summary>도트 재질 그림 → 4배 겹선형 (칠은 다음 단계 — 지금은 계단만 지운다).</summary>
    private static Texture2D Smooth(Texture2D src)
    {
        FilterMode was = src.filterMode;
        src.filterMode = FilterMode.Bilinear;
        int w = src.width * 4, h = src.height * 4;
        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(src, rt);
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = src.name + "_smooth", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
        t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(true);
        RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
        src.filterMode = was;
        return t;
    }

    // ── 마당 읽기 (8칸/m 마당을 겹선형으로) ──
    private static float Sample(float[] a, Vector2 p)
    {
        float fx = (p.x + map.HalfSize.x) * F.Ppm - 0.5f, fy = (p.y + map.HalfSize.y) * F.Ppm - 0.5f;
        int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, F.W - 2), y0 = Mathf.Clamp(Mathf.FloorToInt(fy), 0, F.H - 2);
        float tx = Mathf.Clamp01(fx - x0), ty = Mathf.Clamp01(fy - y0);
        float a0 = Mathf.Lerp(a[y0 * F.W + x0], a[y0 * F.W + x0 + 1], tx), a1 = Mathf.Lerp(a[(y0 + 1) * F.W + x0], a[(y0 + 1) * F.W + x0 + 1], tx);
        return Mathf.Lerp(a0, a1, ty);
    }

    private static float Ss(float e0, float e1, float x) { float t = Mathf.Clamp01((x - e0) / (e1 - e0)); return t * t * (3f - 2f * t); }
    private static float Fbm(Vector2 p, float s, float o = 0f) => Mathf.PerlinNoise(p.x * s + o, p.y * s + o * 1.7f) * 0.6f + Mathf.PerlinNoise(p.x * s * 2.3f + 31f + o, p.y * s * 2.3f + 7f) * 0.4f;

    private static bool InPaddy(Vector2 p, float m = 0f)
    {
        foreach (MapBlock b in map.Blocks)
            if (b.Kind == MapBlockKind.Paddy && Mathf.Abs(p.x - b.Center.x) < b.Size.x * 0.5f + m && Mathf.Abs(p.y - b.Center.y) < b.Size.z * 0.5f + m) return true;
        return false;
    }

    private static List<MapPainter.Crown> crownsNear;

    /// <summary>땅 높이 — 물가 비탈 · 물 밑 · 길 꺼짐 · 숲 바닥 도톰.</summary>
    private static float Height(Vector2 p)
    {
        float w = Sample(F.Water, p), pe = Sample(F.PathE, p), bl = Sample(F.Block, p);
        float h = 0f;
        if (w < 1.8f) h = (LakeY + 0.06f) * Ss(1.8f, 0f, w);
        if (w < 0f) h -= 1.2f * Ss(0f, 3.5f, -w) + 0.1f * Ss(0f, 0.5f, -w);
        float lat = DamLateral(p, out float along);
        if (along >= 0f && Mathf.Abs(lat) < 2.5f)
        {
            float target = lat > 0.05f ? 0f : Mathf.Lerp(0f, LakeY - 0.5f, Ss(0.05f, -0.4f, lat));   // 뭍 쪽은 땅 높이(둑 위 길), 물 쪽은 곧은 벽
            h = Mathf.Lerp(h, target, along * Ss(2.5f, 1.5f, Mathf.Abs(lat)));
        }
        h -= 0.035f * Ss(0.5f, -0.5f, pe);
        if (bl > 0f) h += 0.35f * Ss(0f, 5f, bl) * Fbm(p, 0.15f, 3f);
        if (w > 1.6f && pe > 1f) h += (Fbm(p, 0.06f, 11f) - 0.5f) * 0.1f * Ss(1.6f, 4f, w) * Ss(1f, 3f, pe);
        return h;
    }

    private static float GroundAO(Vector2 p)
    {
        float ao = 1f;
        foreach (MapPainter.Crown cr in crownsNear)
        {
            float d = (cr.C - p).magnitude;
            if (d < cr.R * 1.1f) ao = Mathf.Min(ao, Mathf.Lerp(0.55f, 1f, Ss(0f, cr.R * 1.1f, d)));
        }
        return Mathf.Min(ao, Mathf.Lerp(1f, 0.8f, Ss(-2.5f, 1.5f, Sample(F.Block, p))));
    }

    private static Color GroundColor(Vector2 p, out float ao)
    {
        float w = Sample(F.Water, p), pe = Sample(F.PathE, p), bl = Sample(F.Block, p);
        float n1 = Fbm(p, 0.09f), n2 = Fbm(p, 0.35f, 5f), n3 = Fbm(p, 1.1f, 9f);
        Color c = Color.Lerp(GrassLo, GrassHi, Ss(0.25f, 0.75f, n1));
        c = Color.Lerp(c, GrassDry, Ss(0.62f, 0.8f, Fbm(p, 0.05f, 21f)) * 0.7f);
        c = Color.Lerp(c, GrassDeep, Ss(0.55f, 0.25f, n2) * 0.35f);
        // 숲 바닥
        float forest = Ss(-2.5f, 1.5f, bl);
        c = Color.Lerp(c, Color.Lerp(ForestFloor, Litter, Ss(0.4f, 0.7f, n2)), forest * 0.85f);
        // 흙길 — 가장자리는 노이즈로 해지게
        float edge = pe + (n3 - 0.5f) * 0.7f + (Fbm(p, 2.6f, 50f) - 0.5f) * 0.35f;
        Color dirt = Color.Lerp(Color.Lerp(Dirt, DirtLight, Ss(0.3f, 0.8f, n1)), DirtDark, Ss(0.62f, 0.85f, n3) * 0.6f);
        c = Color.Lerp(c, dirt, Ss(0.18f, -0.12f, edge));
        c = Color.Lerp(c, Color.Lerp(c, DirtDark, 0.3f), Ss(0.9f, 0.2f, edge) * 0.45f);   // 길가 밟힌 풀
        // 집터 마당
        if (F.InPatch(p, 0f)) c = Color.Lerp(Yard, DirtLight, n3 * 0.4f);
        // 논 아래 진흙
        if (InPaddy(p, 0.5f)) c = Mud;
        // 물가 · 물 밑
        c = Color.Lerp(c, c * 0.72f, Ss(1.8f, 0.8f, w));                     // 젖어 짙은 풀
        c = Color.Lerp(c, Mud, Ss(0.7f, 0.0f, w) * 0.8f);                    // 물에 닿는 곳만 진흙
        if (w < 0f) c = Color.Lerp(Color.Lerp(Mud, Bed, Ss(0f, 1f, -w)), BedDeep, Ss(1f, 3.5f, -w));
        ao = 1f;   // 그늘은 GroundAO (정점) — 여기서는 빛깔만
        return c;
    }

    public const int MapPpm = 8;

    /// <summary>땅 빛깔 그림 — 1m 8칸 (정점 0.5m 로는 흙길 가장자리가 번졌다). 리니어로 바꿔 담는다.</summary>
    private static Texture2D GroundMap()
    {
        int w = Mathf.RoundToInt(Region.width * MapPpm), h = Mathf.RoundToInt(Region.height * MapPpm);
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = GroundColor(new Vector2(Region.xMin + (x + 0.5f) / MapPpm, Region.yMin + (y + 0.5f) / MapPpm), out _);
        var t = new Texture2D(w, h, TextureFormat.RGBA32, true, false) { name = "SmoothGroundMap", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 };
        t.SetPixels(px); t.Apply(true);
        return t;
    }

    private static Buf Terrain()
    {
        crownsNear = new List<MapPainter.Crown>();
        foreach (MapPainter.Crown cr in F.Crowns)
            if (cr.C.x > Region.xMin - 5f && cr.C.x < Region.xMax + 5f && cr.C.y > Region.yMin - 5f && cr.C.y < Region.yMax + 5f) crownsNear.Add(cr);
        var b = new Buf();
        int nx = Mathf.RoundToInt(Region.width / Step), nz = Mathf.RoundToInt(Region.height / Step);
        for (int j = 0; j <= nz; j++)
            for (int i = 0; i <= nx; i++)
            {
                var p = new Vector2(Region.xMin + i * Step, Region.yMin + j * Step);
                b.V.Add(new Vector3(p.x, Height(p), p.y));
                b.C.Add(new Color(1f, 1f, 1f, GroundAO(p)));
            }
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int a = j * (nx + 1) + i, c = a + nx + 1;
                b.T.Add(a); b.T.Add(c); b.T.Add(a + 1);
                b.T.Add(a + 1); b.T.Add(c); b.T.Add(c + 1);
            }
        return b;
    }

    // ── 나무 · 바위 ──

    private static void Lump(Buf b, Vector3 c, Vector3 size, Color col, float bump, float yaw, int subdiv = 2, float flatBottom = 0.25f, float shadeLo = 0.55f)
    {
        var (iv, it) = PropKit.Ico(subdiv);
        int start = b.V.Count;
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        float o = Rf(0f, 100f);
        foreach (Vector3 u in iv)
        {
            float d = 1f + (Mathf.PerlinNoise(u.x * 1.6f + o, u.y * 1.6f + u.z * 1.3f + o) - 0.5f) * 2f * bump;
            Vector3 v = Vector3.Scale(u * d, size);
            if (v.y < -size.y * (1f - flatBottom)) v.y = Mathf.Lerp(v.y, -size.y * (1f - flatBottom), 0.8f);
            b.V.Add(c + q * v);
            float up = u.y * 0.5f + 0.5f;
            Color k = col * Mathf.Lerp(shadeLo, 1.15f, up);
            k = Color.Lerp(k, k * new Color(1.05f, 1.08f, 0.85f), Ss(0.6f, 1f, up) * 0.6f);
            k.a = Mathf.Lerp(0.6f, 1f, up);
            b.C.Add(k);
        }
        foreach (int t in it) b.T.Add(start + t);
    }

    private static void Cyl(Buf b, Vector3 a, Vector3 top, float r0, float r1, int sides, Color c0, Color c1)
    {
        int start = b.V.Count;
        Vector3 ax = (top - a).normalized, s = Vector3.Cross(ax, Vector3.forward).sqrMagnitude < 0.01f ? Vector3.right : Vector3.Cross(ax, Vector3.forward).normalized, t2 = Vector3.Cross(ax, s);
        for (int k = 0; k <= sides; k++)
        {
            float ang = k * Mathf.PI * 2f / sides;
            Vector3 d = s * Mathf.Cos(ang) + t2 * Mathf.Sin(ang);
            b.V.Add(a + d * r0); var cl = c0; cl.a = 0.7f; b.C.Add(cl);
            b.V.Add(top + d * r1); var ch = c1; ch.a = 1f; b.C.Add(ch);
        }
        for (int k = 0; k < sides; k++)
        {
            int i0 = start + k * 2;
            b.T.Add(i0); b.T.Add(i0 + 1); b.T.Add(i0 + 2);
            b.T.Add(i0 + 1); b.T.Add(i0 + 3); b.T.Add(i0 + 2);
        }
    }

    private static void Cone(Buf b, Vector3 baseC, float r, float h, int sides, Color col, float droop)
    {
        int start = b.V.Count;
        float o = Rf(0f, 6.28f);
        for (int k = 0; k <= sides; k++)
        {
            float ang = o + k * Mathf.PI * 2f / sides;
            float rr = r * (1f + (k % 2 == 0 ? 0.12f : -0.08f));
            b.V.Add(baseC + new Vector3(Mathf.Cos(ang) * rr, -droop, Mathf.Sin(ang) * rr));
            var c = col * 0.62f; c.a = 0.6f; b.C.Add(c);
        }
        b.V.Add(baseC + Vector3.up * h); var ct = col * 1.12f; ct.a = 1f; b.C.Add(ct);
        int tip = b.V.Count - 1;
        for (int k = 0; k < sides; k++) { b.T.Add(start + k); b.T.Add(tip); b.T.Add(start + k + 1); }
    }

    private static (Buf trees, Buf rocks) Trees()
    {
        var b = new Buf(); var rocks = new Buf();
        foreach (MapPainter.Crown cr in F.Crowns)
        {
            if (cr.C.x < Region.xMin || cr.C.x > Region.xMax || cr.C.y < Region.yMin || cr.C.y > Region.yMax) continue;
            Vector3 c = new(cr.C.x, Height(cr.C), cr.C.y);
            switch (cr.K)
            {
                case MapPainter.Kind.Rock:
                {
                    float r = cr.R * Rf(0.55f, 0.85f);
                    Color col = Color.Lerp(RockA, RockB, Rf(0f, 1f));
                    int s0 = rocks.V.Count;
                    Lump(rocks, c + Vector3.up * r * 0.25f, new Vector3(r, r * Rf(0.5f, 0.75f), r * Rf(0.7f, 1f)), col, 0.28f, Rf(0f, 360f), 2, 0.4f, 0.6f);
                    for (int i = s0; i < rocks.V.Count; i++)   // 윗면 이끼
                    {
                        Vector3 d = (rocks.V[i] - c).normalized;
                        float m = Ss(0.45f, 0.85f, d.y) * Ss(0.35f, 0.6f, Mathf.PerlinNoise(rocks.V[i].x * 0.8f, rocks.V[i].z * 0.8f));
                        Color k = Color.Lerp(rocks.C[i], Moss * (rocks.C[i].grayscale * 1.6f), m); k.a = rocks.C[i].a; rocks.C[i] = k;
                    }
                    break;
                }
                case MapPainter.Kind.Bamboo:
                {
                    int n = rnd.Next(9, 15);
                    float top = Rf(5.5f, 8f);
                    for (int k = 0; k < n; k++)
                    {
                        Vector3 a = c + new Vector3(Rf(-0.7f, 0.7f), 0f, Rf(-0.7f, 0.7f)) * cr.R;
                        Vector3 tp = a + new Vector3(Rf(-0.5f, 0.5f), top * Rf(0.78f, 0.92f), Rf(-0.5f, 0.5f));
                        Cyl(b, a, tp, 0.07f, 0.045f, 5, BambooCulm * 0.62f, BambooCulm * 1.05f);
                    }
                    for (int k = 0; k < 14; k++)
                    {
                        float rr = Rf(0.35f, 0.6f);
                        float ang = Rf(0f, Mathf.PI * 2f), rad = cr.R * Rf(0.2f, 0.85f);
                        Vector3 at = c + new Vector3(Mathf.Cos(ang) * rad, top * Rf(0.55f, 0.97f), Mathf.Sin(ang) * rad);
                        Lump(b, at, new Vector3(rr * 1.7f, rr * 0.55f, rr * 0.9f), BambooLeaf * Rf(0.8f, 1.12f), 0.35f, ang * Mathf.Rad2Deg + Rf(-20f, 20f), 1, 0.4f, 0.45f);
                    }
                    break;
                }
                case MapPainter.Kind.Hedge:
                    Lump(b, c + Vector3.up * 0.5f, new Vector3(cr.R, cr.R * 0.7f, cr.R), Leaf[rnd.Next(Leaf.Length)] * 0.85f, 0.22f, Rf(0f, 360f));
                    break;
                default:
                {
                    if (Mathf.PerlinNoise(cr.C.x * 0.035f + 17f, cr.C.y * 0.035f + 3f) > 0.56f)
                    {
                        // 솔 — 줄기 + 겹친 원뿔 셋 ~ 넷
                        float r = cr.R * Rf(0.6f, 0.85f), h = Rf(5f, 7.5f);
                        Cyl(b, c, c + Vector3.up * h * 0.9f, 0.2f, 0.08f, 6, Bark, BarkLight);
                        Color pc = PineLeaf[rnd.Next(PineLeaf.Length)];
                        int layers = rnd.Next(3, 5);
                        for (int k = 0; k < layers; k++)
                        {
                            float t = k / (float)layers;
                            float lr = r * Mathf.Lerp(1.15f, 0.45f, t);
                            Cone(b, c + Vector3.up * (h * Mathf.Lerp(0.3f, 0.78f, t)), lr, lr * 1.5f, 9, pc * Mathf.Lerp(0.95f, 1.1f, t), 0.25f);
                        }
                        break;
                    }
                    // 넓은잎 — 줄기 + 잎 덩이
                    Color lc = Leaf[rnd.Next(Leaf.Length)] * Rf(0.9f, 1.08f);
                    float cr2 = cr.R * Rf(0.65f, 1f);
                    float trunkH = Rf(1.6f, 3.0f);
                    Vector3 lean = new(Rf(-0.3f, 0.3f), 0f, Rf(-0.3f, 0.3f));
                    Cyl(b, c, c + Vector3.up * (trunkH + cr2 * 0.5f) + lean, Mathf.Clamp(cr2 * 0.13f, 0.14f, 0.32f), 0.09f, 7, Bark, BarkLight);
                    Vector3 mid = c + Vector3.up * (trunkH + cr2 * 0.75f) + lean;
                    Lump(b, mid, new Vector3(cr2, cr2 * 0.8f, cr2), lc, 0.3f, Rf(0f, 360f), 2, 0.25f, 0.42f);
                    int m = rnd.Next(3, 6);
                    for (int k = 0; k < m; k++)
                    {
                        float a = Rf(0f, Mathf.PI * 2f), rr = cr2 * Rf(0.5f, 0.72f);
                        Vector3 o = new(Mathf.Cos(a) * cr2 * 0.62f, Rf(-0.25f, 0.45f) * cr2, Mathf.Sin(a) * cr2 * 0.62f);
                        Lump(b, mid + o, new Vector3(rr, rr * 0.85f, rr), lc * Rf(0.88f, 1.1f), 0.3f, Rf(0f, 360f), 2, 0.25f, 0.42f);
                    }
                    break;
                }
            }
        }
        return (b, rocks);
    }

    // ── 잔 꾸밈 — 도트 꾸밈(PixelDress)과 같은 자리를 입체로: 덤불 · 고사리 · 억새 · 꽃 · 돌무더기 · 이끼 돌 · 통나무 ──
    private static Buf clutterBlades;

    private static Buf Clutter()
    {
        var b = new Buf();
        clutterBlades = new Buf();   // 잎 · 풀 줄기 — 양면 재질 · 위를 보는 법선 (한 정점을 앞뒤가 나눠 쓰면 법선이 상쇄돼 까맸다)
        var temp = new GameObject("~SmoothDress (temp)") { hideFlags = HideFlags.HideAndDontSave };
        List<(string sprite, Vector3 pos, float ppm)> cards;
        try { PixelDress.Build(0, temp.transform); cards = new List<(string, Vector3, float)>(PixelDress.LastCards); }
        finally
        {
            foreach (MeshFilter f in temp.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null) Object.DestroyImmediate(f.sharedMesh);
            Object.DestroyImmediate(temp);
        }
        Color[] fl = { Hex(0xE8E4D8), Hex(0xE2C24E), Hex(0xD6849C), Hex(0xB89AD8) };
        foreach (var (sprite, pos, _) in cards)
        {
            var p = new Vector2(pos.x, pos.z);
            if (!Region.Contains(p) || F.InPatch(p, 0f) || Sample(F.Water, p) < 0.2f) continue;
            string s = sprite;
            int us = s.LastIndexOf('_'); if (us > 0 && int.TryParse(s.Substring(us + 1), out _)) s = s.Substring(0, us);
            Vector3 c = new(p.x, Height(p), p.y);
            switch (s)
            {
                case "bush":
                {
                    Color col = Leaf[rnd.Next(Leaf.Length)] * Rf(0.85f, 1f);
                    float r = Rf(0.5f, 0.8f);
                    Lump(b, c + Vector3.up * r * 0.55f, new Vector3(r, r * 0.75f, r), col, 0.3f, Rf(0f, 360f), 2, 0.3f, 0.45f);
                    for (int k = 0; k < 2; k++) Lump(b, c + new Vector3(Rf(-0.5f, 0.5f), r * 0.4f, Rf(-0.5f, 0.5f)), Vector3.one * r * Rf(0.5f, 0.7f), col * Rf(0.9f, 1.1f), 0.3f, Rf(0f, 360f), 1, 0.3f, 0.45f);
                    break;
                }
                case "fern":
                case "grass":
                case "silvergrass":
                {
                    bool silver = s == "silvergrass";
                    Color col = silver ? Hex(0xB9B07E) : s == "fern" ? Hex(0x4E7032) : GroundColor(p, out _);
                    int n = silver ? 14 : 11;
                    float len = silver ? Rf(0.8f, 1.2f) : s == "fern" ? Rf(0.45f, 0.65f) : Rf(0.35f, 0.55f);
                    for (int k = 0; k < n; k++)
                    {
                        float ang = k * Mathf.PI * 2f / n + Rf(-0.2f, 0.2f);
                        Vector3 dir = new(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                        float spread = s == "fern" ? 0.75f : 0.35f;
                        Vector3 mid = c + dir * len * spread * 0.5f + Vector3.up * len * (s == "fern" ? 0.45f : 0.6f);
                        Vector3 tip = c + dir * len * spread + Vector3.up * len * (s == "fern" ? 0.35f : 1f);
                        Vector3 side = Vector3.Cross(dir, Vector3.up) * (s == "fern" ? 0.07f : 0.03f);
                        Buf g = clutterBlades;
                        int st = g.V.Count;
                        g.V.Add(c - side * 0.6f); g.V.Add(c + side * 0.6f); g.V.Add(mid - side); g.V.Add(mid + side); g.V.Add(tip);
                        Color c0 = col * 0.7f; c0.a = 0.6f; Color c1 = col; c1.a = 0.9f; Color c2 = col * 1.18f; c2.a = 1f;
                        g.C.Add(c0); g.C.Add(c0); g.C.Add(c1); g.C.Add(c1); g.C.Add(c2);
                        Vector3 nn = Vector3.Lerp(Vector3.up, -dir, 0.3f).normalized;
                        for (int q = 0; q < 5; q++) g.N.Add(nn);
                        g.T.Add(st); g.T.Add(st + 2); g.T.Add(st + 1); g.T.Add(st + 1); g.T.Add(st + 2); g.T.Add(st + 3); g.T.Add(st + 2); g.T.Add(st + 4); g.T.Add(st + 3);
                    }
                    break;
                }
                case "flowers":
                {
                    Color petal = fl[rnd.Next(fl.Length)];
                    for (int k = 0; k < 7; k++)
                    {
                        Vector3 at = c + new Vector3(Rf(-0.35f, 0.35f), 0f, Rf(-0.35f, 0.35f));
                        float h = Rf(0.18f, 0.35f);
                        Cyl(b, at, at + Vector3.up * h, 0.012f, 0.01f, 3, Hex(0x3E5A26), Hex(0x5E7E34));
                        Lump(b, at + Vector3.up * h, new Vector3(0.06f, 0.035f, 0.06f), petal * Rf(0.9f, 1.05f), 0.1f, Rf(0f, 360f), 0, 0.4f, 0.8f);
                    }
                    break;
                }
                case "rock_pile":
                case "rock_moss":
                {
                    int n = s == "rock_pile" ? rnd.Next(3, 6) : 1;
                    for (int k = 0; k < n; k++)
                    {
                        float r = s == "rock_pile" ? Rf(0.15f, 0.35f) : Rf(0.4f, 0.65f);
                        Vector3 at = c + (n > 1 ? new Vector3(Rf(-0.5f, 0.5f), 0f, Rf(-0.5f, 0.5f)) : Vector3.zero);
                        int s0 = b.V.Count;
                        Lump(b, at + Vector3.up * r * 0.3f, new Vector3(r, r * 0.65f, r * Rf(0.75f, 1f)), Color.Lerp(RockA, RockB, Rf(0f, 1f)), 0.3f, Rf(0f, 360f), 1, 0.4f, 0.55f);
                        if (s == "rock_moss")
                            for (int i = s0; i < b.V.Count; i++)
                            {
                                float up = (b.V[i].y - at.y) / (r * 0.65f);
                                Color k2 = Color.Lerp(b.C[i], Moss, Ss(0.2f, 0.7f, up) * 0.8f); k2.a = b.C[i].a; b.C[i] = k2;
                            }
                    }
                    break;
                }
                case "log":
                {
                    float yaw = Rf(0f, 180f) * Mathf.Deg2Rad;
                    Vector3 d = new(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
                    float l = Rf(1.0f, 1.6f), r = Rf(0.16f, 0.24f);
                    Cyl(b, c - d * l * 0.5f + Vector3.up * r * 0.8f, c + d * l * 0.5f + Vector3.up * r * 0.8f, r, r * 0.9f, 8, Bark, BarkLight);
                    break;
                }
            }
        }
        return b;
    }

    // ── 촬영 재질 섞는 비율 (1m 8칸) ──
    private static (Texture2D, Texture2D) Splats()
    {
        int w = Mathf.RoundToInt(Region.width * MapPpm), h = Mathf.RoundToInt(Region.height * MapPpm);
        var a = new Color[w * h]; var c = new Color[w * h];
        var wt = new float[6];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(Region.xMin + (x + 0.5f) / MapPpm, Region.yMin + (y + 0.5f) / MapPpm);
                float wd = Sample(F.Water, p), pe = Sample(F.PathE, p), bl = Sample(F.Block, p);
                float n3 = Fbm(p, 1.1f, 9f);
                for (int k = 0; k < 6; k++) wt[k] = k == 0 ? 1f : 0f;
                void To(int k, float t) { t = Mathf.Clamp01(t); for (int j = 0; j < 6; j++) wt[j] = Mathf.Lerp(wt[j], j == k ? 1f : 0f, t); }
                To(1, Ss(0.5f, 0.78f, Fbm(p, 0.05f, 21f)) * 0.85f);                 // 마른 풀 얼룩
                To(4, Ss(-2.5f, 1.2f, bl));                                          // 숲 바닥
                float edge = pe + (n3 - 0.5f) * 0.7f + (Fbm(p, 2.6f, 50f) - 0.5f) * 0.35f;
                To(2, Ss(0.25f, -0.2f, edge));                                       // 흙길
                To(2, Ss(0.9f, 0.3f, edge) * 0.35f);                                 // 길가 밟힌 곳
                if (F.InPatch(p, 0f)) To(2, 1f);
                if (InPaddy(p, 0.5f)) To(3, 1f);
                To(3, Ss(0.8f, 0.0f, wd) * 0.9f);                                    // 물가 진흙
                if (wd < 0f) To(5, Ss(0f, 0.8f, -wd));                               // 물 밑 자갈
                float wet = Ss(1.6f, 0.2f, wd);
                a[y * w + x] = new Color(wt[0], wt[1], wt[2], wt[3]);
                c[y * w + x] = new Color(wt[4], wt[5], wet, 0f);
            }
        Texture2D Make(Color[] px, string n) { var t = new Texture2D(w, h, TextureFormat.RGBA32, false, true) { name = n, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; t.SetPixels(px); t.Apply(false); return t; }
        return (Make(a, "Splat0"), Make(c, "Splat1"));
    }

    private static Color MeanColor(string path)
    {
        var t = new Texture2D(2, 2);
        if (!t.LoadImage(System.IO.File.ReadAllBytes(path))) return grassTint;
        Color sum = Color.black; Color[] px = t.GetPixels(0); for (int i = 0; i < px.Length; i += 7) sum += px[i];
        Object.DestroyImmediate(t);
        Color m = sum / (px.Length / 7f); m.a = 1f; return m;
    }

    // ── 촬영 모델 (Poly Haven CC0) ──
    private sealed class Model
    {
        public string Id; public List<Mesh> Variants = new(); public List<Matrix4x4> Node = new(); public Material Mat;
        public readonly Dictionary<int, List<CombineInstance>> Put = new();
    }

    private static Model LoadModel(string id, bool foliage, List<Object> made)
    {
        string dir = $"{CC0}/models/{id}";
        var m = new Model { Id = id };
        // FBX 노드의 크기 · 회전(cm 단위 · Z 위)을 그대로 — 갈래마다 LOD1 이 있으면 그것(게임 카메라 거리 · 세모 줄이기), 없으면 LOD0 · 원본
        var root = AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/{id}_1k.fbx");
        var best = new Dictionary<string, (int lod, Mesh mesh, Matrix4x4 node)>();
        foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh mesh = mf.sharedMesh; if (mesh == null || mesh.vertexCount == 0) continue;
            string n = mf.name; int lod = 0;
            int li = n.LastIndexOf("_LOD"); if (li > 0 && int.TryParse(n.Substring(li + 4), out lod)) n = n.Substring(0, li);
            int want = lod == 1 ? 0 : lod == 0 ? 1 : 2 + lod;   // LOD1 먼저, 다음 LOD0
            Matrix4x4 node = mf.transform.localToWorldMatrix;   // 뿌리 자신에 크기 · 회전이 걸린 FBX(한 덩이)도 있다
            node.SetColumn(3, new Vector4(0f, 0f, 0f, 1f));   // 자리는 버리고 크기 · 회전만
            if (!best.TryGetValue(n, out var cur) || want < cur.lod) best[n] = (want, mesh, node);
        }
        foreach (var v in best.Values) { m.Variants.Add(v.mesh); m.Node.Add(v.node); }
        var diff = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/textures/{id}_diff_1k.jpg");
        var alpha = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/textures/{id}_alpha_1k.png");
        var nor = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/textures/{id}_nor_gl_1k.exr");
        Texture2D baseMap = diff;
        if (alpha != null && diff != null)
        {
            // 빛깔 + 알파 합치기 (잎 모양으로 잘라 그린다)
            var px = diff.GetPixels32(); var ap = alpha.GetPixels32();
            for (int i = 0; i < px.Length && i < ap.Length; i++) px[i].a = ap[i].r;
            baseMap = new Texture2D(diff.width, diff.height, TextureFormat.RGBA32, true) { name = id + "_rgba", wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
            baseMap.SetPixels32(px); baseMap.Apply(true); made.Add(baseMap);
        }
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "CC0_" + id }; made.Add(mat);
        mat.SetTexture("_BaseMap", baseMap); mat.SetColor("_BaseColor", Color.white);
        if (nor != null) { mat.SetTexture("_BumpMap", nor); mat.EnableKeyword("_NORMALMAP"); }
        mat.SetFloat("_Smoothness", 0.15f);
        if (alpha != null)
        {
            mat.SetFloat("_AlphaClip", 1f); mat.SetFloat("_Cutoff", 0.45f); mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetFloat("_Cull", 0f); mat.doubleSidedGI = true; mat.renderQueue = (int)RenderQueue.AlphaTest;
        }
        m.Mat = mat;
        var sizes = new List<string>();
        for (int i = 0; i < m.Variants.Count; i++) { Bounds bb = Xform(m.Variants[i].bounds, m.Node[i]); sizes.Add($"{m.Variants[i].name} {bb.size.x:F2}×{bb.size.y:F2}×{bb.size.z:F2} ({m.Variants[i].vertexCount}정점)"); }
        Debug.Log($"[SmoothLook] 모델 {id} — 갈래 {m.Variants.Count} · " + string.Join(", ", sizes));
        return m;
    }

    private static void Place(Model m, Vector3 at, float yaw, float scale, int variant = -1)
    {
        if (m.Variants.Count == 0) return;
        int v = variant >= 0 ? variant % m.Variants.Count : rnd.Next(m.Variants.Count);
        if (!m.Put.TryGetValue(v, out var list)) m.Put[v] = list = new List<CombineInstance>();
        Mesh mesh = m.Variants[v];
        Bounds bb = Xform(mesh.bounds, m.Node[v]);
        Vector3 off = new(-bb.center.x, -bb.min.y, -bb.center.z);   // 밑동 가운데를 땅에
        Matrix4x4 tr = Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), Vector3.one * scale) * Matrix4x4.Translate(off) * m.Node[v];
        list.Add(new CombineInstance { mesh = mesh, transform = tr });
    }

    private static Bounds Xform(Bounds b, Matrix4x4 t)
    {
        var r = new Bounds(t.MultiplyPoint3x4(b.center), Vector3.zero);
        for (int i = 0; i < 8; i++)
            r.Encapsulate(t.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))));
        return r;
    }

    private static int Flush(Model m, List<Object> made, ShadowCastingMode shadows)
    {
        int tris = 0;
        foreach (var kv in m.Put)
        {
            for (int s = 0; s < kv.Value.Count; s += 400)   // 400 개씩 묶음
            {
                var part = kv.Value.GetRange(s, Mathf.Min(400, kv.Value.Count - s));
                var mesh = new Mesh { name = $"{m.Id}_{kv.Key}_{s}", indexFormat = IndexFormat.UInt32 }; made.Add(mesh);
                mesh.CombineMeshes(part.ToArray(), true, true);
                var go = new GameObject("~CC0_" + m.Id) { hideFlags = HideFlags.DontSave }; made.Add(go);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m.Mat; r.shadowCastingMode = shadows;
                tris += (int)(mesh.GetIndexCount(0) / 3);
            }
        }
        return tris;
    }

    /// <summary>
    /// 도트 꾸밈(PixelDress)과 같은 자리에 촬영 모델을 세운다 — 덤불 · 고사리 · 꽃 · 돌무더기 · 이끼 돌 · 쓰러진 줄기 ·
    /// 막힌 바위 자리엔 큰 바위, 숲 가장자리엔 덤불 · 고사리 · 그루터기를 더 둔다. 풀 · 억새 자리는 코드 풀잎(clutterBlades).
    /// </summary>
    private static int Models(List<Object> made)
    {
        var shrub = new[] { LoadModel("shrub_02", true, made), LoadModel("shrub_03", true, made), LoadModel("shrub_04", true, made) };
        Model fern = LoadModel("fern_02", true, made), flower = LoadModel("dandelion_01", true, made);
        Model stone = LoadModel("stone_01", false, made), mossA = LoadModel("rock_moss_set_01", false, made), mossB = LoadModel("rock_moss_set_02", false, made);
        Model boulder = LoadModel("boulder_01", false, made), stump = LoadModel("tree_stump_01", false, made), trunk = LoadModel("dead_tree_trunk", false, made);

        var temp = new GameObject("~SmoothDress (temp)") { hideFlags = HideFlags.HideAndDontSave };
        List<(string sprite, Vector3 pos, float ppm)> cards;
        try { PixelDress.Build(0, temp.transform); cards = new List<(string, Vector3, float)>(PixelDress.LastCards); }
        finally
        {
            foreach (MeshFilter f in temp.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null) Object.DestroyImmediate(f.sharedMesh);
            Object.DestroyImmediate(temp);
        }
        clutterBlades = new Buf();
        foreach (var (sprite, pos, _) in cards)
        {
            var p = new Vector2(pos.x, pos.z);
            if (!Region.Contains(p) || F.InPatch(p, 0f) || Sample(F.Water, p) < 0.2f) continue;
            string s = sprite;
            int us = s.LastIndexOf('_'); if (us > 0 && int.TryParse(s.Substring(us + 1), out _)) s = s.Substring(0, us);
            Vector3 c = new(p.x, Height(p) - 0.03f, p.y);
            float yaw = Rf(0f, 360f);
            switch (s)
            {
                case "bush": Place(shrub[rnd.Next(shrub.Length)], c, yaw, Rf(0.9f, 1.3f)); break;
                case "fern": Place(fern, c, yaw, Rf(0.9f, 1.3f)); break;
                case "flowers": for (int k = 0; k < 4; k++) Place(flower, c + new Vector3(Rf(-0.4f, 0.4f), 0f, Rf(-0.4f, 0.4f)), Rf(0f, 360f), Rf(1f, 1.4f)); break;
                case "rock_pile": for (int k = 0; k < 5; k++) Place(stone, c + new Vector3(Rf(-0.5f, 0.5f), -0.02f, Rf(-0.5f, 0.5f)), Rf(0f, 360f), Rf(1.8f, 3.2f)); break;
                case "rock_moss": Place(rnd.NextDouble() < 0.5 ? mossA : mossB, c + Vector3.down * 0.08f, yaw, Rf(0.8f, 1.2f)); break;
                case "log": Place(trunk, c, yaw, Rf(0.8f, 1.1f)); break;
                case "grass": case "silvergrass": GrassTuft(p, s == "silvergrass"); break;
            }
        }
        // 막힌 바위 자리 · 숲 가장자리 (지도 갓 자리 그대로)
        foreach (MapPainter.Crown cr in F.Crowns)
        {
            if (!Region.Contains(cr.C)) continue;
            Vector3 c = new(cr.C.x, Height(cr.C) - 0.1f, cr.C.y);
            if (cr.K == MapPainter.Kind.Rock) { Place(boulder, c, Rf(0f, 360f), cr.R * Rf(0.7f, 1.0f)); continue; }
            if (cr.K != MapPainter.Kind.Forest) continue;
            float bl = Sample(F.Block, cr.C);
            if (bl > 3f) continue;   // 숲 속 깊은 곳은 안 보인다
            for (int k = 0; k < 1; k++)
            {
                Vector2 q = cr.C + new Vector2(Rf(-1f, 1f), Rf(-1f, 1f)) * cr.R * 1.3f;
                if (Sample(F.PathE, q) < 0.8f || Sample(F.Water, q) < 0.5f || F.InPatch(q, 0.5f)) continue;
                Vector3 at = new(q.x, Height(q) - 0.03f, q.y);
                double r = rnd.NextDouble();
                if (r < 0.45) Place(fern, at, Rf(0f, 360f), Rf(0.9f, 1.4f));
                else if (r < 0.85) Place(shrub[rnd.Next(shrub.Length)], at, Rf(0f, 360f), Rf(0.9f, 1.4f));
                else if (r < 0.92) Place(stump, at, Rf(0f, 360f), Rf(0.7f, 1f));
            }
        }
        int tris = 0;
        foreach (Model m in new[] { shrub[0], shrub[1], shrub[2], fern, flower }) tris += Flush(m, made, ShadowCastingMode.On);
        foreach (Model m in new[] { stone, mossA, mossB, boulder, stump, trunk }) tris += Flush(m, made, ShadowCastingMode.On);
        return tris;
    }

    private static void GrassTuft(Vector2 p, bool silver)
    {
        Buf g = clutterBlades;
        Color col = silver ? Hex(0xB2A878) : grassTint * 1.1f;
        Vector3 c = new(p.x, Height(p) - 0.02f, p.y);
        int n = silver ? 16 : 13;
        float len = silver ? Rf(0.8f, 1.2f) : Rf(0.4f, 0.6f);
        for (int k = 0; k < n; k++)
        {
            float ang = k * Mathf.PI * 2f / n + Rf(-0.25f, 0.25f);
            Vector3 dir = new(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
            Vector3 mid = c + dir * len * 0.18f + Vector3.up * len * 0.6f, tip = c + dir * len * 0.38f + Vector3.up * len;
            Vector3 side = Vector3.Cross(dir, Vector3.up) * 0.03f;
            int st = g.V.Count;
            g.V.Add(c - side * 0.6f); g.V.Add(c + side * 0.6f); g.V.Add(mid - side); g.V.Add(mid + side); g.V.Add(tip);
            Color c0 = col * 0.7f; c0.a = 0.6f; Color c1 = col; c1.a = 0.9f; Color c2 = col * 1.18f; c2.a = 1f;
            g.C.Add(c0); g.C.Add(c0); g.C.Add(c1); g.C.Add(c1); g.C.Add(c2);
            Vector3 nn = Vector3.Lerp(Vector3.up, -dir, 0.3f).normalized;
            for (int q = 0; q < 5; q++) g.N.Add(nn);
            g.T.Add(st); g.T.Add(st + 2); g.T.Add(st + 1); g.T.Add(st + 1); g.T.Add(st + 2); g.T.Add(st + 3); g.T.Add(st + 2); g.T.Add(st + 4); g.T.Add(st + 3);
        }
    }

    // ── 풀 ──
    private static Buf Grass()
    {
        var b = new Buf();
        const float cell = 0.3f;
        for (float z = Region.yMin; z < Region.yMax; z += cell)
            for (float x = Region.xMin; x < Region.xMax; x += cell)
            {
                var p = new Vector2(x + Rf(0f, cell), z + Rf(0f, cell));
                float w = Sample(F.Water, p), pe = Sample(F.PathE, p), bl = Sample(F.Block, p);
                if (w < 0.25f || pe < 0.15f || F.InPatch(p, 0.3f) || InPaddy(p, 0.6f)) continue;
                float clump = Fbm(p, 0.22f, 40f);
                float dens = Ss(0.18f, 0.5f, clump) * Ss(0.15f, 1.2f, pe) * Ss(0.25f, 0.9f, w) * (bl > -1f ? 0.35f : 1f);
                if (rnd.NextDouble() > dens) continue;
                Color baseC = Color.Lerp(grassTint, GroundColor(p, out _), 0.25f);
                float tall = Mathf.Lerp(0.18f, 0.55f, Ss(0.3f, 0.8f, Fbm(p, 0.12f, 77f))) * Mathf.Lerp(0.6f, 1f, Ss(0.2f, 1.5f, pe));
                float y0 = Height(p) - 0.02f;
                int blades = rnd.Next(6, 11);
                for (int k = 0; k < blades; k++)
                {
                    Vector3 at = new(p.x + Rf(-0.16f, 0.16f), y0, p.y + Rf(-0.16f, 0.16f));
                    float ang = Rf(0f, Mathf.PI * 2f);
                    Vector3 side = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * Rf(0.03f, 0.05f);
                    Vector3 lean = new Vector3(Rf(-1f, 1f), 0f, Rf(-1f, 1f)) * 0.12f;
                    float h = tall * Rf(0.6f, 1.1f);
                    Vector3 mid = at + Vector3.up * h * 0.55f + lean * 0.4f, tip = at + Vector3.up * h + lean;
                    int s = b.V.Count;
                    b.V.Add(at - side); b.V.Add(at + side); b.V.Add(mid - side * 0.7f); b.V.Add(mid + side * 0.7f); b.V.Add(tip);
                    Color cb = baseC * 0.82f; cb.a = 0.7f;
                    Color cm = Color.Lerp(baseC, GrassHi, 0.3f); cm.a = 0.85f;
                    Color ct = Color.Lerp(baseC * 1.22f, GrassDry, 0.18f); ct.a = 1f;
                    b.C.Add(cb); b.C.Add(cb); b.C.Add(cm); b.C.Add(cm); b.C.Add(ct);
                    for (int i = 0; i < 5; i++) b.N.Add(Vector3.Lerp(Vector3.up, new Vector3(side.z, 0f, -side.x).normalized, 0.25f).normalized);
                    b.T.Add(s); b.T.Add(s + 2); b.T.Add(s + 1);
                    b.T.Add(s + 1); b.T.Add(s + 2); b.T.Add(s + 3);
                    b.T.Add(s + 2); b.T.Add(s + 4); b.T.Add(s + 3);
                }
            }
        return b;
    }
}
