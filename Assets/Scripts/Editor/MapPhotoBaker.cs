using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// 【지도 사진 굽기】 (결정 2-121) — 장 맵 씬을 바로 위에서 내려다본 그림으로 굽는다. 전체 지도가 이 그림을 쓴다.
/// 참고 그림(사용자 2026-10-13)처럼 「실제 장면을 위에서 찍은 지도」다.
/// 【지금은 모형을 찍는다】 (결정 2-122) — 씬이 그레이박스라 그대로 찍으면 색 판뿐이라, 같은 표로 풀밭 · 흙길 · 나무 덩이 · 지붕 ·
/// 숲을 세운 모형(MapDiorama)을 찍는다. 아트가 들어오면 UseSceneArt를 켜고 씬을 찍는다.
///
///   · 화면 1m에 PixelsPerMeter 화소 · 북쪽이 위 · 맵 가운데가 월드 원점 (MapRaster와 같은 자리)
///   · 금줄(Gate_)은 끄고 찍는다 — 닫힌 금줄은 지도가 덮개로 따로 그린다(열리면 사라져야 하므로)
///   · UI 층 · 픽셀 인형 층은 찍지 않는다
///   · Resources/MapPhotos/Chapter{n}.png — 다시 구우면 덮어쓴다
/// </summary>
public static class MapPhotoBaker
{
    public const int PixelsPerMeter = 8;

    /// <summary>씬 자체를 찍는가 — 아트가 들어오면 켠다. 꺼져 있으면 표로 세운 모형을 찍는다.</summary>
    public static bool UseSceneArt = true;   // 결정 2-127 — 장 꾸미기(2.5D)가 들어가 씬을 찍는다

    /// <summary>
    /// 【그린 지도】 (2026-11-23 · MapPainter) — 켜면 땅 · 길 · 숲 · 물은 맵 표로 덕코프 지도처럼 그리고, 집터 · 건물만 씬 사진에서 오려 붙인다.
    /// 끄면 예전처럼 씬 사진을 흐리고 밝혀(Clean) 쓴다 — 나란히 비교할 때.
    /// </summary>
    public static bool PaintedMap = true;

    /// <summary>
    /// 【찍는 지도】 (결정 2-157 ⑦ · MapRender3D) — 켜면 맵 표로 잠깐 3D 모형(땅 그림 · 입체 나무 · 바위 · 꾸밈)을 세우고
    /// 씬의 3D 집과 함께 북서 해 · 그림자로 2배 크기로 찍어 줄인다. 끄면 위의 PaintedMap(평면에 칠한 지도) · 씬 사진으로 돌아간다.
    /// </summary>
    public static bool Rendered3D = true;
    private const int MaxSize = 4096;   // 2026-11-24 — 0장이 커져(남해도 · 약 530m) 2048 이면 1m 4화소로 흐려졌다. 이제 1m 7화소
    private const string Folder = "Assets/Resources/" + MapRuntime.PhotoFolder;

    [MenuItem("Dokkaebi/Map/지도 사진 굽기 (전부)")]
    public static void BakeAll() => BakeSome(-1);

    /// <summary>0장만 — 찍는 지도를 고치며 여러 번 볼 때 (1 ~ 6장 그림을 건드리지 않는다).</summary>
    [MenuItem("Dokkaebi/Debug/지도 사진 굽기 (0장만)")]
    public static void BakeChapter0() => BakeSome(0);

    private static void BakeSome(int only)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[MapPhoto] 플레이 중에는 굽지 않는다.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        string back = SceneManager.GetActiveScene().path;
        Directory.CreateDirectory(Folder);

        var written = new List<string>();

        foreach (ChapterMap map in ZoneMapTable.All)
        {
            if (only >= 0 && map.Chapter != only) continue;
            string scenePath = $"Assets/Scenes/{map.SceneName}.unity";
            if (!File.Exists(scenePath))
            {
                Debug.LogWarning($"[MapPhoto] {scenePath} 없음 — 「장 맵 굽기」부터");
                continue;
            }

            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            string path = Bake(map);
            if (path != null)
                written.Add(path);
        }

        AssetDatabase.Refresh();

        foreach (string path in written)
            Configure(path);

        if (!string.IsNullOrEmpty(back))
            EditorSceneManager.OpenScene(back, OpenSceneMode.Single);

        Debug.Log($"[MapPhoto] {written.Count}장 구움 — {string.Join(", ", written)}");
    }

    private static string Bake(ChapterMap map)
    {
        int ppm = PixelsPerMeter;
        while (MapRaster.WidthOf(map, ppm) > MaxSize || MapRaster.HeightOf(map, ppm) > MaxSize)
            ppm--;

        int w = MapRaster.WidthOf(map, ppm), h = MapRaster.HeightOf(map, ppm);

        // 【집도 찍는다】 (2026-11-20) — 집터(3D 한옥)와 들어가지 못하는 한옥(헛간 · 방앗간)은 판이 시작될 때 세워져 씬에 없다.
        // 지도에는 지붕 덮인 모습으로 나와야 하니 구역마다 잠깐 세워 찍고 지운다. 상자는 세우지 않는다(PreviewOnly).
        var houses = new List<GameObject>();
        LockedSite.PreviewOnly = true;
        try
        {
            foreach (ZoneArea area in map.Areas)
                foreach (LockSite site in LockSiteTable.OpenHouses(map, area.ZoneId))
                    houses.Add(LockedSite.Create(site).gameObject);
            ClosedHanok.SpawnFor(map);
            GameObject closed = GameObject.Find("ClosedHanok");
            if (closed != null) houses.Add(closed);
        }
        finally { LockedSite.PreviewOnly = false; }
        Debug.Log($"[MapPhoto] {map.SceneName} 집 {houses.Count}채 세워 찍음");

        if (Rendered3D)
        {
            Texture2D shot = null;
            try { shot = Render3D(map, w, h, houses); }
            finally
            {
                foreach (GameObject g in houses)
                    if (g != null)
                        Object.DestroyImmediate(g);
            }
            string outPath = $"{Folder}/{MapRuntime.PhotoName(map.Chapter)}.png";
            File.WriteAllBytes(outPath, shot.EncodeToPNG());
            Object.DestroyImmediate(shot);
            Debug.Log($"[MapPhoto] {map.SceneName} → {outPath} ({w} × {h}, 1m {ppm}화소 · 찍는 지도)");
            return outPath;
        }

        // 금줄은 끄고 찍는다.
        var hidden = new List<GameObject>();
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
            if (t.name.StartsWith("Gate_"))
            {
                hidden.Add(t.gameObject);
                t.gameObject.SetActive(false);
            }

        // 【비스듬한 해】 — 바로 위에서만 비추면 덩어리가 납작한 색 판으로 찍힌다. 남동쪽으로 그림자를 떨어뜨려 높이가 읽히게.
        // 씬의 해는 잠시 끈다(밤 · 비 빛깔이 지도에 묻지 않게).
        var lights = new List<Light>();
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            if (l.type == LightType.Directional && l.enabled)
            {
                lights.Add(l);
                l.enabled = false;
            }

        var sunObject = new GameObject("MapPhotoSun (bake)") { hideFlags = HideFlags.HideAndDontSave };
        var sun = sunObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.96f, 0.88f);
        sun.intensity = 1.7f;   // 2026-11-23 덕코프 지도 대비 절반 밝기라 1.25 → 1.7 (+ 아래 레벨 보정)
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.7f;
        sunObject.transform.rotation = Quaternion.Euler(50f, 140f, 0f);   // 그림자는 오른쪽 아래(남동)로

        // 그림자 거리 — 렌더 설정의 값은 화면 둘레만 덮는다. 장 전체가 들어가게 잠시 늘린다(반사로 — Editor 어셈블리는 URP를 모른다).
        object pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
        System.Reflection.PropertyInfo shadowProp = pipeline?.GetType().GetProperty("shadowDistance");
        object shadowBefore = shadowProp?.GetValue(pipeline);
        shadowProp?.SetValue(pipeline, Mathf.Max(map.HalfSize.x, map.HalfSize.y) * 1.6f + 60f);

        var go = new GameObject("MapPhotoCamera (bake)") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = map.HalfSize.y;
        cam.aspect = map.HalfSize.x / map.HalfSize.y;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 120f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = (Color)MapRaster.OutOfZone;
        // 낮게 — 그림자 거리(렌더 설정) 안에 땅이 들어오게. 덩어리는 이보다 낮다.
        go.transform.SetPositionAndRotation(new Vector3(0f, 40f, 0f), Quaternion.Euler(90f, 0f, 0f));

        int mask = ~0;
        int ui = LayerMask.NameToLayer("UI");
        int pixel = LayerMask.NameToLayer("PixelChar");
        if (ui >= 0) mask &= ~(1 << ui);
        if (pixel >= 0) mask &= ~(1 << pixel);
        mask &= ~(1 << MapDiorama.Layer);

        MapDiorama diorama = null;
        if (!UseSceneArt)
        {
            diorama = new MapDiorama(map);
            mask = 1 << MapDiorama.Layer;
            cam.backgroundColor = new Color(0.16f, 0.24f, 0.14f);
        }

        cam.cullingMask = mask;

        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        Levels(tex);
        if (PaintedMap)
            MapPainter.Paint(tex, map, DressCards(map));
        else
            Clean(tex, map);
        tex.Apply(false);
        RenderTexture.active = previous;

        cam.targetTexture = null;
        rt.Release();
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(sunObject);
        diorama?.Dispose();

        if (shadowProp != null && shadowBefore != null)
            shadowProp.SetValue(pipeline, shadowBefore);

        foreach (Light l in lights)
            if (l != null)
                l.enabled = true;

        foreach (GameObject g in hidden)
            if (g != null)
                g.SetActive(true);

        foreach (GameObject g in houses)
            if (g != null)
                Object.DestroyImmediate(g);

        string path = $"{Folder}/{MapRuntime.PhotoName(map.Chapter)}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        Debug.Log($"[MapPhoto] {map.SceneName} → {path} ({w} × {h}, 1m {ppm}화소)");
        return path;
    }

    /// <summary>
    /// 【찍는 지도】 MapRender3D 모형 + 씬의 3D 집을 위에서 찍는다. 해 · 주변광 · 그림자 설정은 찍는 동안만 바꾸고 되돌린다.
    /// </summary>
    private static Texture2D Render3D(ChapterMap map, int w, int h, List<GameObject> houses)
    {
        const int Ss = 2;
        using var model = new MapRender3D(map, DressCards(map));

        // 집 — 도트 인형 · UI 층은 빼고 모형 층으로 옮긴다 (곧 지운다)
        int ui = LayerMask.NameToLayer("UI"), pixel = LayerMask.NameToLayer("PixelChar");
        foreach (GameObject g in houses)
            if (g != null)
                foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
                    if (t.gameObject.layer != ui && t.gameObject.layer != pixel)
                        t.gameObject.layer = MapRender3D.Layer;
        var bakeMats = HouseBakeMaterials(houses);
        foreach (ZoneArea area in map.Areas)
            foreach (LockSite site in LockSiteTable.OpenHouses(map, area.ZoneId))
                model.YardShade(site.Footprint);

        var lights = new List<Light>();
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            if (l.enabled) { lights.Add(l); l.enabled = false; }

        var sunObject = new GameObject("MapPhotoSun (bake)") { hideFlags = HideFlags.HideAndDontSave };
        var sun = sunObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.95f, 0.84f);
        sun.intensity = 1.85f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.78f;
        sun.shadowBias = 0.05f;
        sun.shadowNormalBias = 0.4f;
        sunObject.transform.rotation = Quaternion.Euler(HouseSunElevation, 135f, 0f);   // 북서에서 비춰 그림자는 남동으로 — 낮게 비춰 지붕 비탈 · 담 그림자가 읽히게

        // 주변광 — 위(하늘)는 밝고 푸르게, 아래는 어둡게 (갓 밑이 저절로 그늘진다)
        AmbientMode ambMode = RenderSettings.ambientMode;
        SphericalHarmonicsL2 ambProbe = RenderSettings.ambientProbe;
        float ambIntensity = RenderSettings.ambientIntensity;
        bool fog = RenderSettings.fog;
        RenderSettings.ambientMode = AmbientMode.Custom;
        var sh = new SphericalHarmonicsL2();
        sh.AddAmbientLight(new Color(0.22f, 0.23f, 0.22f));
        sh.AddDirectionalLight(Vector3.up, new Color(0.38f, 0.42f, 0.50f), 1f);
        RenderSettings.ambientProbe = sh;
        RenderSettings.fog = false;

        // 그림자 — 장 전체를 한 칸(cascade)에 · 4096 · 부드럽게 (반사로 — Editor 어셈블리는 URP 를 모른다)
        object pipeline = GraphicsSettings.currentRenderPipeline;
        var saved = new List<(System.Reflection.PropertyInfo p, object v)>();
        void Set(string name, object value)
        {
            System.Reflection.PropertyInfo prop = pipeline?.GetType().GetProperty(name);
            if (prop == null || prop.GetSetMethod(true) == null) { Debug.LogWarning($"[MapPhoto] 렌더 설정 {name} 없음"); return; }
            saved.Add((prop, prop.GetValue(pipeline)));
            prop.GetSetMethod(true).Invoke(pipeline, new[] { value });
        }
        Set("shadowDistance", 90f);
        Set("shadowCascadeCount", 1);
        Set("mainLightShadowmapResolution", 4096);
        Set("supportsSoftShadows", true);

        var go = new GameObject("MapPhotoCamera (bake)") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 60f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.035f, 0.045f, 0.035f);
        cam.cullingMask = 1 << MapRender3D.Layer;
        go.transform.SetPositionAndRotation(new Vector3(0f, 30f, 0f), Quaternion.Euler(90f, 0f, 0f));

        // 2 × 2 조각으로 나눠 찍는다 — 조각마다 그림자 지도를 따로 써서 그림자가 4배 촘촘하다
        const int Tiles = 2;
        int tw = w * Ss / Tiles, th = h * Ss / Tiles;
        var big = new Color32[w * Ss * h * Ss];
        int bw = w * Ss;
        var rt = new RenderTexture(tw, th, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };   // 렌더 설정의 MSAA(4) 와 같아야 한다 — 8 이면 검게 나온다
        var tile = new Texture2D(tw, th, TextureFormat.RGBA32, false);
        RenderTexture previous = RenderTexture.active;
        try
        {
            cam.targetTexture = rt;
            cam.orthographicSize = map.HalfSize.y / Tiles;
            cam.aspect = (float)tw / th;
            for (int ty = 0; ty < Tiles; ty++)
                for (int tx = 0; tx < Tiles; tx++)
                {
                    float cx = -map.HalfSize.x + map.HalfSize.x * 2f * (tx + 0.5f) / Tiles;
                    float cz = -map.HalfSize.y + map.HalfSize.y * 2f * (ty + 0.5f) / Tiles;
                    go.transform.position = new Vector3(cx, 30f, cz);
                    cam.Render();
                    RenderTexture.active = rt;
                    tile.ReadPixels(new Rect(0, 0, tw, th), 0, 0);
                    tile.Apply(false);
                    Color32[] tp = tile.GetPixels32();
                    for (int y = 0; y < th; y++)
                        System.Array.Copy(tp, y * tw, big, (ty * th + y) * bw + tx * tw, tw);
                }
        }
        finally
        {
            RenderTexture.active = previous;
            cam.targetTexture = null;
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tile);
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(sunObject);
            for (int i = saved.Count - 1; i >= 0; i--) saved[i].p.GetSetMethod(true).Invoke(pipeline, new[] { saved[i].v });
            RenderSettings.ambientMode = ambMode;
            RenderSettings.ambientProbe = ambProbe;
            RenderSettings.ambientIntensity = ambIntensity;
            RenderSettings.fog = fog;
            foreach (Light l in lights) if (l != null) l.enabled = true;
            foreach (Object o in bakeMats) if (o != null) Object.DestroyImmediate(o);
        }

        // 2배 → 1배 (2 × 2 평균)
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int r = 0, g = 0, b = 0;
                for (int k = 0; k < Ss * Ss; k++)
                {
                    Color32 c = big[(y * Ss + k / Ss) * bw + x * Ss + k % Ss];
                    r += c.r; g += c.g; b += c.b;
                }
                px[y * w + x] = new Color32((byte)(r / (Ss * Ss)), (byte)(g / (Ss * Ss)), (byte)(b / (Ss * Ss)), 255);
            }
        model.ApplyDarkness(px, w, h);

        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.SetPixels32(px);
        tex.Apply(false);
        return tex;
    }

    /// <summary>찍는 해 높이(도) — 2026-11-23 집이 입체로 읽히게 52 → 40.</summary>
    private const float HouseSunElevation = 40f;

    /// <summary>
    /// 【집을 입체로】 (결정 2-157 ⑧) — 찍으려고 잠깐 세운 집의 재질만 복제해 바꾼다. 게임이 쓰는 공유 재질(HouseMesh)은 건드리지 않는다.
    ///   · 기와(거의 검정)는 밝혀 지붕 비탈의 밝은 쪽 · 그늘 쪽이 갈리게
    ///   · 마당(밝은 돌)은 흙빛으로 낮춰 흰 판처럼 보이지 않게
    ///   · 지붕 메시는 복제해 법선만 더 눕힌다 — 얕은 비탈도 해 쪽 · 그늘 쪽이 갈리게
    /// 돌려준 복제 재질은 찍은 뒤 지운다.
    /// </summary>
    private static List<Object> HouseBakeMaterials(List<GameObject> houses)
    {
        var clones = new Dictionary<Material, Material>();
        var bakeMeshes = new List<Object>();
        foreach (GameObject g in houses)
        {
            if (g == null) continue;
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true))
            {
                if (r.gameObject.layer != MapRender3D.Layer || r.HasPropertyBlock()) continue;
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    if (m == null || !m.HasProperty("_BaseColor")) continue;
                    Color tint = TintFor(m.name);
                    if (tint == Color.white) continue;
                    if (!clones.TryGetValue(m, out Material c))
                    {
                        c = new Material(m) { hideFlags = HideFlags.HideAndDontSave, name = m.name + " (map bake)" };
                        Color bc = m.GetColor("_BaseColor");
                        c.SetColor("_BaseColor", new Color(bc.r * tint.r, bc.g * tint.g, bc.b * tint.b, bc.a));
                        clones[m] = c;
                    }
                    mats[i] = c;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;

                // 지붕 비탈 — 기울기가 얕아(17° 안팎) 밝은 쪽 · 그늘 쪽이 거의 같다. 복제한 메시의 법선만 더 눕혀 비탈 빛이 갈리게 (모양 · 그림자는 그대로)
                if (r is MeshRenderer && IsRoof(r.sharedMaterials) && r.TryGetComponent(out MeshFilter mf) && mf.sharedMesh != null && mf.sharedMesh.isReadable)
                {
                    Mesh copy = Object.Instantiate(mf.sharedMesh);
                    copy.hideFlags = HideFlags.HideAndDontSave;
                    Vector3[] n = copy.normals;
                    for (int k = 0; k < n.Length; k++)
                        if (n[k].y > 0.5f && n[k].y < 0.995f)
                            n[k] = new Vector3(n[k].x * RoofSlopeBoost, n[k].y, n[k].z * RoofSlopeBoost).normalized;
                    copy.normals = n;
                    mf.sharedMesh = copy;
                    bakeMeshes.Add(copy);
                }
            }
        }
        Debug.Log($"[MapPhoto] 집 재질 {clones.Count}개 · 지붕 메시 {bakeMeshes.Count}개를 찍는 동안만 바꿈 (게임 재질 · 메시는 그대로)");
        var owned = new List<Object>(clones.Values);
        owned.AddRange(bakeMeshes);
        return owned;
    }

    /// <summary>HouseMesh.HipRoof 의 회 띠 재질 이름 (BoxColor · 색 0.90 / 0.88 / 0.82).</summary>
    private const string RidgeLime = "House_#E6E0D1";
    private static readonly Color RidgeLimeTint = new(0.60f, 0.58f, 0.55f);

    /// <summary>지붕 법선을 얼마나 더 눕히나 (수평 성분 배수).</summary>
    private const float RoofSlopeBoost = 2.4f;

    private static bool IsRoof(Material[] mats)
    {
        foreach (Material m in mats)
            if (m != null && (m.name.StartsWith("House_roof") || m.name.StartsWith(RidgeLime)))   // 회 띠도 — 추녀마루가 지붕처럼 남동 쪽이 그늘지게
                return true;
        return false;
    }

    private static Color TintFor(string material) => material switch
    {
        "House_roof_giwa" => new Color(1.75f, 1.75f, 1.8f),
        "House_floor_yard" => new Color(0.78f, 0.72f, 0.62f),   // 밝은 돌 마당 → 흙빛
        RidgeLime => RidgeLimeTint,   // 용마루 · 추녀마루의 흰 회 띠 — 선처럼 튀지 않게 지붕 가까운 따뜻한 회색으로 (결정 2-157 ⑨)
        _ => Color.white,
    };

    /// <summary>도트 꾸밈이 세우는 막는 그림(나무 · 대 · 큰 바위) 자리 — 같은 씨앗으로 다시 만들어 읽고 바로 치운다.</summary>
    private static List<(string sprite, Vector3 pos, float ppm)> DressCards(ChapterMap map)
    {
        if (!PixelDress.Has(map.Chapter)) return null;
        var temp = new GameObject("MapPhotoDress (bake)") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            PixelDress.Build(map.Chapter, temp.transform);
            return new List<(string, Vector3, float)>(PixelDress.LastCards);
        }
        finally
        {
            foreach (MeshFilter f in temp.GetComponentsInChildren<MeshFilter>(true))
                if (f.sharedMesh != null) Object.DestroyImmediate(f.sharedMesh);
            Object.DestroyImmediate(temp);
        }
    }

    /// <summary>
    /// 레벨 보정 (2026-11-23 · 덕코프 지도 평균 밝기 V 142 ~ 163, 우리 75) — 밝기 1% ~ 99% 를 0 ~ 1 로 늘리고 감마 0.8.
    /// 길 · 풀 · 숲이 어두운 초록 하나로 뭉치지 않게. 맵 바깥 바탕색(OutOfZone)은 그대로 둔다.
    /// </summary>
    private static void Levels(Texture2D tex)
    {
        Color32[] px = tex.GetPixels32();
        Color32 outside = MapRaster.OutOfZone;
        var hist = new int[256];
        int n = 0;
        foreach (Color32 c in px)
        {
            if (c.r == outside.r && c.g == outside.g && c.b == outside.b) continue;
            hist[Mathf.Max(c.r, Mathf.Max(c.g, c.b))]++; n++;
        }
        if (n == 0) return;
        int lo = 0, hi = 255, acc = 0;
        for (int i = 0; i < 256; i++) { acc += hist[i]; if (acc >= n * 0.01f) { lo = i; break; } }
        acc = 0;
        for (int i = 255; i >= 0; i--) { acc += hist[i]; if (acc >= n * 0.01f) { hi = i; break; } }
        if (hi <= lo + 8) return;
        var lut = new byte[256];
        for (int i = 0; i < 256; i++)
            lut[i] = (byte)Mathf.RoundToInt(255f * Mathf.Pow(Mathf.Clamp01((i - lo) / (float)(hi - lo)), 0.8f));
        for (int k = 0; k < px.Length; k++)
        {
            Color32 c = px[k];
            if (c.r == outside.r && c.g == outside.g && c.b == outside.b) continue;
            px[k] = new Color32(lut[c.r], lut[c.g], lut[c.b], 255);
        }
        tex.SetPixels32(px);
        Debug.Log($"[MapPhoto] 레벨 보정 {lo} ~ {hi} → 0 ~ 255 · 감마 0.8");
    }

    /// <summary>
    /// 【덕코프 지도처럼 깔끔하게】 (2026-11-23 사용자 「참고전용_Duckov_맵 의 전체 지도들처럼 깔끔하게」)
    ///   ① 도트 풀 · 흙의 자잘한 무늬를 5×5 상자 흐림으로 뭉개 면으로 읽히게
    ///   ② 밝기 평균을 V 135 안팎으로 · 채도 1.15배 (덕코프 V 142 ~ 163)
    ///   ③ 맵 가장자리 28m 를 부드럽게 어둡게 — 걸을 수 있는 땅만 밝은 섬처럼 (덕코프 지도의 검은 비네트)
    /// </summary>
    private static void Clean(Texture2D tex, ChapterMap map)
    {
        int w = tex.width, h = tex.height;
        Color32[] px = tex.GetPixels32();
        Color32 outside = MapRaster.OutOfZone;
        var r = new float[w * h]; var g = new float[w * h]; var b = new float[w * h];
        for (int i = 0; i < px.Length; i++) { r[i] = px[i].r; g[i] = px[i].g; b[i] = px[i].b; }
        BoxBlur(r, w, h, 2); BoxBlur(g, w, h, 2); BoxBlur(b, w, h, 2);

        double sumV = 0; int n = 0;
        for (int i = 0; i < px.Length; i++)
        {
            if (px[i].r == outside.r && px[i].g == outside.g && px[i].b == outside.b) continue;
            sumV += Mathf.Max(r[i], Mathf.Max(g[i], b[i])); n++;
        }
        float gain = n > 0 ? Mathf.Clamp(135f / (float)(sumV / n), 1f, 1.8f) : 1f;

        float ppmX = w / (map.HalfSize.x * 2f), ppmZ = h / (map.HalfSize.y * 2f);
        const float Edge = 28f;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                if (px[i].r == outside.r && px[i].g == outside.g && px[i].b == outside.b) continue;
                Color.RGBToHSV(new Color(r[i] / 255f, g[i] / 255f, b[i] / 255f), out float hh, out float ss, out float vv);
                ss = Mathf.Clamp01(ss * 1.15f);
                vv *= gain;
                if (vv > 0.8f) vv = 0.8f + (vv - 0.8f) * 0.35f;   // 밝은 곳(지붕 · 마당)이 하얗게 날아가지 않게 어깨를 둥글게
                vv = Mathf.Clamp01(vv);
                float dx = Mathf.Min(x, w - 1 - x) / ppmX, dz = Mathf.Min(y, h - 1 - y) / ppmZ;
                float edge = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(dx, dz) / Edge));
                vv *= Mathf.Lerp(0.18f, 1f, edge);
                Color c = Color.HSVToRGB(hh, ss, vv);
                px[i] = new Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), 255);
            }
        tex.SetPixels32(px);
        Debug.Log($"[MapPhoto] 깔끔하게 — 흐림 5×5 · 밝기 ×{gain:0.00} · 채도 ×1.15 · 가장자리 {Edge}m 어둡게");
    }

    /// <summary>가로 · 세로로 나눠 하는 상자 흐림 (반지름 rad).</summary>
    private static void BoxBlur(float[] a, int w, int h, int rad)
    {
        var tmp = new float[a.Length];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float sum = 0; int cnt = 0;
                for (int k = -rad; k <= rad; k++) { int xx = x + k; if (xx < 0 || xx >= w) continue; sum += a[y * w + xx]; cnt++; }
                tmp[y * w + x] = sum / cnt;
            }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float sum = 0; int cnt = 0;
                for (int k = -rad; k <= rad; k++) { int yy = y + k; if (yy < 0 || yy >= h) continue; sum += tmp[yy * w + x]; cnt++; }
                a[y * w + x] = sum / cnt;
            }
    }

    private static void Configure(string path)
    {
        if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
            return;

        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = true;
        importer.mipmapEnabled = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Trilinear;
        importer.maxTextureSize = MaxSize;
        importer.isReadable = false;
        importer.SaveAndReimport();
    }
}
