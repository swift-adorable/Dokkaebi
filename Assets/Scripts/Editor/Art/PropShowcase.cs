using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static PropKit;

/// <summary>
/// 【개발용 · 0장 소품 견본 찍기】 (결정 2-168) — 소품 하나씩 멀리 떨어진 빈 자리(3000, 3000)에 세우고, 곁에 닫힌 한옥(초가 헛간)을 같은 빛으로 세워
/// 가까이 3/4 두 장(앞 · 뒤) + 게임 카메라(원근 35° · 거리 31m · 1920×1080) 한 장 + 같은 자리 밤빛 한 장을 찍는다.
/// Temp/propshots/{이름}_{close_a|close_b|game|night}.png · 세모 수는 로그. Edit mode 에서만 (씬은 바꾸지 않는다 — 다 지운다).
/// </summary>
public static class PropShowcase
{
    private static readonly Vector3 Origin = new(3000f, 0f, 3000f);
    internal static readonly Quaternion GameRot = new(0.44037747f, 0.2667293f, -0.13885048f, 0.8459572f);

    private static readonly (string name, System.Action<PropKit> build, float radius)[] Items =
    {
        ("bridge", k => { PropCraft.Bridge(k, Vector2.zero, Vector2.up, 7.5f, 4.4f); }, 5f),
        ("stepping", k => { for (int i = 0; i < 7; i++) PropCraft.SteppingStone(k, new Vector2(Mathf.Sin(i) * 0.06f, -2.1f + i * 0.7f), i, Vector2.up); }, 3.2f),
        ("sluice", k => PropCraft.Sluice(k, Vector2.zero, Vector2.up, 1.25f), 2.6f),
        ("dam", k => PropCraft.DamRun(k, new Vector2(-5f, 0f), new Vector2(5f, 0f), Vector2.down), 5f),
        ("paddy", k => { PropCraft.Paddy(k, new Vector2(-6f, 0f), new Vector2(12f, 7f)); PropCraft.Paddy(k, new Vector2(5.5f, 0f), new Vector2(11f, 7f)); }, 8f),
        ("field", k => { PropCraft.Field(k, new Vector2(-3f, 0f), new Vector2(5f, 9f), false, 0); PropCraft.Field(k, new Vector2(3f, 0f), new Vector2(5f, 9f), false, 1);
                         PropCraft.WattleFence(k, new Vector2(-5.8f, 5f), new Vector2(5.8f, 5f)); PropCraft.WattleFence(k, new Vector2(-5.8f, -5f), new Vector2(-5.8f, 5f)); }, 6.5f),
        ("dock", k => { PropCraft.Dock(k, new Vector2(0f, -4f), Vector2.up, out Vector3 bt);
                        Vector3 bow = PropCraft.Boat(k, new Vector3(2.5f, -0.14f, 1.5f), 8f);
                        k.Tube(G.Solid, M.Rope, Sag(bt, bow, 0.25f, 8), 0.02f, 4);
                        PropCraft.Boat(k, new Vector3(-2.6f, -0.14f, 2.2f), -10f);
                        PropCraft.NetRack(k, new Vector2(-3.5f, -6.5f), 90f); }, 7f),
        ("reeds", k => { PropCraft.ReedBed(k, new Vector2(-1.2f, 0f), 0f); PropCraft.ReedBed(k, new Vector2(1.4f, 0.6f), 0f); PropCraft.GrassClump(k, new Vector2(0.2f, -1.8f), 1.1f, 1.0f, 0); PropCraft.GrassClump(k, new Vector2(-2.2f, -1.6f), 0.6f, 0.6f, 1); }, 3.2f),
        ("boat", k => PropCraft.Boat(k, new Vector3(0f, 0f, 0f), 60f, 7f), 3f),
        ("cart", k => { PropCraft.OxCart(k, new Vector2(-1.2f, -0.5f), 20f); PropCraft.HandCart(k, new Vector2(2.2f, 0.5f), -60f); }, 3.6f),
        ("jangseung", k => { PropCraft.Jangseung(k, new Vector2(-0.6f, 0f), new Vector2(-0.3f, -1f), true); PropCraft.Jangseung(k, new Vector2(0.6f, 0f), new Vector2(-0.3f, -1f), false); }, 2.0f),
        ("haystack", k => { PropCraft.Haystack(k, new Vector2(-1f, 0f)); PropCraft.Haystack(k, new Vector2(1.2f, 0.5f)); }, 2.4f),
        ("jangdok", k => PropCraft.Jangdokdae(k, Vector2.zero), 1.9f),
        ("well", k => PropCraft.Well(k, Vector2.zero), 2.0f),
        ("shed", k => { PropCraft.Shed(k, Vector2.zero, 0f); PropCraft.Outhouse(k, new Vector2(3.4f, -0.8f), 0f); }, 4.0f),
        ("wall", k => { var pts = new List<Vector2>(); for (int i = 0; i <= 8; i++) pts.Add(new Vector2(-6f + i * 1.5f, Mathf.Sin(i * 0.5f) * 0.8f)); PropCraft.StoneWall(k, pts);
                        var pts2 = new List<Vector2>(); for (int i = 0; i <= 6; i++) pts2.Add(new Vector2(-6f + i * 1.8f, -4.5f + Mathf.Sin(i * 0.4f) * 0.5f)); PropCraft.StoneWall(k, pts2); }, 6.5f),
        ("coast", k => { PropCraft.Shrub(k, new Vector2(-2.5f, 0.5f), 1.3f, false, 0); PropCraft.Shrub(k, new Vector2(0.2f, 1.8f), 0.8f, false, 1); PropCraft.Shrub(k, new Vector2(2.4f, -0.5f), 1.0f, true, 2);
                         PropCraft.CoastRock(k, new Vector2(0f, -1.6f), new Vector3(1.1f, 0.6f, 0.9f), 0); PropCraft.CoastRock(k, new Vector2(3.2f, 2f), new Vector3(0.7f, 0.4f, 0.6f), 1);
                         PropCraft.GrassClump(k, new Vector2(-1f, -2.5f), 1f, 0.8f, 0); PropCraft.GrassClump(k, new Vector2(1.4f, 0.6f), 0.8f, 0.8f, 1);
                         for (int i = 0; i < 7; i++) PropCraft.Reed(k, new Vector3(-4f + i * 0.35f, 0f, -2.6f + Mathf.Sin(i) * 0.3f), 0.6f + 0.1f * i, i); }, 4.5f),
        ("misc", k => { PropCraft.PepperRack(k, new Vector2(-3f, 1f), 10f); PropCraft.Firewood(k, new Vector2(0f, 2f), 70f); k.Seed(Vector2.one, 1); PropCraft.Basket(k, new Vector3(1.2f, 0f, 0.4f));
                        PropCraft.Onggi(k, new Vector3(1.9f, 0f, 1.2f), 0.75f, 0.34f, 1); PropCraft.Crate(k, new Vector3(2.4f, 0f, -0.4f), 20f, 0.75f);
                        PropCraft.FireRing(k, new Vector2(-1f, -2.5f)); PropCraft.LogSeat(k, new Vector2(-1f, -4.6f), 10f); PropCraft.LeanTo(k, new Vector2(2.6f, -3.6f), 30f); }, 5f),
        ("persimmon", k => PropCraft.PersimmonTree(k, Vector2.zero), 3f),
    };

    /// <summary>
    /// 【분홍 찾기】 셰이더 · 재질이 빠져 분홍(오류 셰이더)으로 그려지는 것을 찾아 이름 · 자리를 남긴다 (Edit · Play 모두).
    /// </summary>
    [MenuItem("Dokkaebi/Debug/분홍(셰이더 · 재질 없음) 찾기")]
    public static void FindPink()
    {
        int n = 0;
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
        {
            foreach (Material m in r.sharedMaterials)
            {
                string sn = m == null || m.shader == null ? "" : m.shader.name;
                // URP 가 못 그리는 내장 셰이더(Standard 등)도 분홍으로 나온다 · 자홍 빛깔 재질도 함께 본다
                bool builtin = sn.Length > 0 && sn != "GUI/Text Shader" && !(sn.StartsWith("Universal Render Pipeline") || sn.StartsWith("Dokkaebi") || sn.StartsWith("Sprites") || sn.StartsWith("UI/") || sn.StartsWith("Hidden/Universal") || sn.StartsWith("Shader Graphs") || sn.StartsWith("TextMeshPro") || sn.StartsWith("Universal Render") || sn.StartsWith("Hidden/TerrainEngine") || sn.StartsWith("Skybox"));
                Color bc = m != null && m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : (m != null && m.HasProperty("_Color") ? m.GetColor("_Color") : Color.black);
                bool pinkColor = bc.r > 0.75f && bc.g < 0.35f && bc.b > 0.7f;
                if (r is SpriteRenderer sr && sr.color.r > 0.75f && sr.color.g < 0.35f && sr.color.b > 0.7f) pinkColor = true;
                bool bad = m == null || m.shader == null || !m.shader.isSupported || sn == "Hidden/InternalErrorShader" || builtin || pinkColor;
                if (!bad) continue;
                n++;
                Transform t = r.transform; string path = t.name; while (t.parent != null) { t = t.parent; path = t.name + "/" + path; }
                Debug.Log($"[Pink] {path} · {r.GetType().Name} · 재질 {(m == null ? "없음" : m.name)} · 셰이더 {(m == null || m.shader == null ? "없음" : m.shader.name)} · 자리 {r.bounds.center} · 층 {LayerMask.LayerToName(r.gameObject.layer)}");
                break;
            }
        }
        Debug.Log($"[Pink] 분홍 후보 {n}개");
    }

    /// <summary>【점검】 0장 두 자리(저수지 남쪽 둑 · 서쪽 헛간 마을) 둘레 14m 안 그려지는 것 목록 — 분홍 덩이가 무엇인지 찾으려고.</summary>
    [MenuItem("Dokkaebi/Debug/분홍 자리 둘레 물체 목록 (0장)")]
    public static void ListAround()
    {
        foreach (Vector2 at in new[] { new Vector2(-201f, -2f), new Vector2(-204f, -15f) })
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                Vector3 c = r.bounds.center;
                if ((new Vector2(c.x, c.z) - at).magnitude > 4f || r.bounds.size.magnitude > 40f) continue;
                Material m = r.sharedMaterial;
                Transform t = r.transform; string path = t.name; while (t.parent != null) { t = t.parent; path = t.name + "/" + path; }
                Color bc = m != null && m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.clear;
                string tex = m != null && m.mainTexture != null ? m.mainTexture.name : "-";
                Debug.Log($"[Around] {at} {path} · {(m == null ? "재질 없음" : m.name)} · {(m == null || m.shader == null ? "-" : m.shader.name)} · 빛깔 {bc} · 그림 {tex} · 크기 {r.bounds.size} · 자리 {c} · 켜짐 {r.enabled}");
            }
    }

    /// <summary>【점검】 0장 게임 소품 조각마다 범위 · 가장 큰 세모 — 64m 칸을 넘는 큰 세모(잘못 늘어난 면)를 찾는다.</summary>
    [MenuItem("Dokkaebi/Debug/0장 소품 조각 크기 점검")]
    public static void CheckChunks()
    {
        GameObject root = GameObject.Find("Props3D_Ch0");
        if (root == null) { Debug.Log("[Chunks] 없음"); return; }
        foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>())
        {
            Mesh m = mf.sharedMesh; if (m == null) continue;
            Vector3[] v = m.vertices; int[] t = m.triangles;
            float big = 0f; int bi = -1; bool nan = false;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                if (float.IsNaN(a.x + b.x + c.x + a.y + b.y + c.y)) nan = true;
                float e = Mathf.Max((a - b).magnitude, Mathf.Max((b - c).magnitude, (c - a).magnitude));
                if (e > big) { big = e; bi = i; }
            }
            int odd = 0; Vector3 oddAt = Vector3.zero;
            var nrm = new List<Vector3>(); m.GetNormals(nrm); var uvs = new List<Vector2>(); m.GetUVs(0, uvs);
            for (int i = 0; i < v.Length; i++)
            {
                bool bad = float.IsNaN(v[i].x + v[i].y + v[i].z) || Mathf.Abs(v[i].y) > 50f
                           || (i < nrm.Count && (float.IsNaN(nrm[i].x + nrm[i].y + nrm[i].z) || nrm[i].sqrMagnitude < 0.2f))
                           || (i < uvs.Count && (float.IsNaN(uvs[i].x + uvs[i].y) || uvs[i].x < -0.01f || uvs[i].x > 1.01f || uvs[i].y < -0.01f || uvs[i].y > 1.01f));
                if (bad) { odd++; oddAt = v[i]; }
            }
            if (odd > 0) Debug.Log($"[Chunks] {m.name} 이상한 정점 {odd} 예 {oddAt} 법선 {(nrm.Count > 0 ? nrm[0].ToString() : "-")}");
            if (big > 12f || nan || m.bounds.size.y > 20f)
                if (!m.name.EndsWith("water")) Debug.Log($"[Chunks] {m.name} 범위 {m.bounds.size} 가장 긴 변 {big:F1}m 세모 {bi / 3} 자리 {(bi >= 0 ? v[t[bi]].ToString() : "-")} NaN {nan}");
        }
        Debug.Log("[Chunks] 끝");
    }

    /// <summary>【점검】 열린 0장 씬을 게임 카메라로 한 자리 찍되, 소품 무리(단단 · 카드 · 물)를 하나씩 꺼 가며 — 무엇이 화면을 덮는지.</summary>
    [MenuItem("Dokkaebi/Debug/0장 소품 무리별 찍기 (다리 자리)")]
    public static void ShootGroups()
    {
        GameObject root = GameObject.Find("Props3D_Ch0");
        // 씬의 진짜 카메라를 복사 — 후처리(블룸 등)까지 같게
        GameObject main = GameObject.Find("Main Camera");
        GameObject camGo = main != null ? Object.Instantiate(main) : new GameObject("GroupCam");
        camGo.hideFlags = HideFlags.HideAndDontSave;
        foreach (MonoBehaviour mb in camGo.GetComponents<MonoBehaviour>()) if (mb != null && !mb.GetType().Name.Contains("UniversalAdditional")) Object.DestroyImmediate(mb);
        var cam = camGo.GetComponent<Camera>() ?? camGo.AddComponent<Camera>(); cam.fieldOfView = 35f; cam.farClipPlane = 200f;
        Vector3 target = new(-146f, 0f, 6f);
        camGo.transform.SetPositionAndRotation(target - GameRot * Vector3.forward * 30.9f, GameRot);
        var rs = root != null ? root.GetComponentsInChildren<MeshRenderer>() : new MeshRenderer[0];
        foreach (string off in new[] { "none", "water", "fine", "solid", "all" })
        {
            foreach (MeshRenderer r in rs) r.enabled = off == "none" || (off != "all" && !r.name.EndsWith("_" + off));
            Save(cam, $"Temp/propshots/grp_{off}.png", 1280, 720);
        }
        foreach (MeshRenderer r in rs) r.enabled = true;
        Object.DestroyImmediate(camGo);
        Debug.Log("[Groups] 끝");
    }

    /// <summary>【점검】 화면을 크게 덮는 UI 그림(밝은 · 반투명 포함)과 화면 효과 카메라를 적는다 — 둘러보기 사진이 하얗게 덮인 까닭 찾기.</summary>
    [MenuItem("Dokkaebi/Debug/화면 덮는 것 찾기")]
    public static void FindOverlays()
    {
        foreach (UnityEngine.UI.Graphic gr in Object.FindObjectsByType<UnityEngine.UI.Graphic>(FindObjectsInactive.Exclude))
        {
            if (!gr.enabled || gr.color.a < 0.05f) continue;
            Canvas cv = gr.canvas; if (cv == null || !cv.enabled) continue;
            var rt = gr.rectTransform; var corners = new Vector3[4]; rt.GetWorldCorners(corners);
            float area = Mathf.Abs((corners[2].x - corners[0].x) * (corners[2].y - corners[0].y));
            if (area < Screen.width * Screen.height * 0.3f) continue;
            Transform t = gr.transform; string path = t.name; while (t.parent != null) { t = t.parent; path = t.name + "/" + path; }
            Debug.Log($"[Overlay] {path} · {gr.GetType().Name} · 빛깔 {gr.color} · 캔버스 순서 {cv.sortingOrder} · 넓이 {area / (Screen.width * Screen.height):P0}");
        }
        foreach (Camera c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude))
            Debug.Log($"[Overlay] 카메라 {c.name} · 깊이 {c.depth} · 지우기 {c.clearFlags} · 대상 {(c.targetTexture != null ? c.targetTexture.name : "화면")}");
        Debug.Log("[Overlay] 끝");
    }

    /// <summary>【점검 · Play】 지금 자리에서 소품 무리를 하나씩 꺼 가며 게임 화면을 찍는다 (Temp/screens/tog_*.png).</summary>
    [MenuItem("Dokkaebi/Debug/0장 소품 무리 꺼 가며 찍기 (Play)")]
    public static void ToggleShots()
    {
        if (!EditorApplication.isPlaying) return;
        GameObject root = GameObject.Find("Props3D_Ch0");
        if (root == null) { Debug.Log("[Tog] 없음"); return; }
        var rs = root.GetComponentsInChildren<MeshRenderer>(true);
        string[] states = { "on", "solid", "fine", "water", "alloff", "on2" };
        int step = 0; double at = EditorApplication.timeSinceStartup + 0.3;
        void Tick()
        {
            if (EditorApplication.timeSinceStartup < at || !EditorApplication.isPlaying) return;
            int i = step / 2;
            if (i >= states.Length) { EditorApplication.update -= Tick; foreach (var r in rs) r.enabled = true; Debug.Log("[Tog] 끝"); return; }
            string st = states[i];
            if (step % 2 == 0) { foreach (var r in rs) r.enabled = st == "on" || st == "on2" || (st != "alloff" && !r.name.EndsWith("_" + st)); at = EditorApplication.timeSinceStartup + 0.6; }
            else { ScreenCapture.CaptureScreenshot($"Temp/screens/tog_{st}.png"); at = EditorApplication.timeSinceStartup + 0.4; }
            step++;
        }
        EditorApplication.update += Tick;
    }

    /// <summary>【점검 · Play】 0장 방앗간 집 앞(-106, 98)에 서서, 씬 뿌리 물체를 하나씩 꺼 가며 찍는다 — 화면을 하얗게 덮는 범인 찾기 (Temp/screens/root_*.png).</summary>
    [MenuItem("Dokkaebi/Debug/하얀 화면 범인 찾기 (Play · 방앗간 집 앞)")]
    public static void FindWhiteCulprit()
    {
        if (!EditorApplication.isPlaying) return;
        var movement = Object.FindAnyObjectByType<PlayerMovement>();
        if (movement == null) return;
        var p = new Vector3(-106f, movement.transform.position.y, 92f);
        if (movement.TryGetComponent(out Rigidbody rb)) { rb.position = p; rb.linearVelocity = Vector3.zero; }
        movement.transform.position = p;
        var roots = new List<GameObject>();
        GameObject props = GameObject.Find("Props3D_Ch0");
        if (props != null) foreach (Transform t in props.transform) if (t.gameObject.activeSelf && (t.position - p).sqrMagnitude < 1e9f) roots.Add(t.gameObject);   // 소품 조각마다
        int step = -1; double at = EditorApplication.timeSinceStartup + 2.0;
        void Tick()
        {
            if (EditorApplication.timeSinceStartup < at || !EditorApplication.isPlaying) return;
            if (step >= 0 && step < roots.Count) roots[step].SetActive(true);
            step++;
            if (step > roots.Count) { EditorApplication.update -= Tick; Debug.Log("[White] 끝"); return; }
            if (step == roots.Count) { ScreenCapture.CaptureScreenshot("Temp/screens/root__all.png"); at = EditorApplication.timeSinceStartup + 0.5; return; }
            roots[step].SetActive(false);
            Debug.Log($"[White] {step} {roots[step].name}");
            int s2 = step;
            EditorApplication.delayCall += () => { };
            at = EditorApplication.timeSinceStartup + 0.5;
            ScreenCapture.CaptureScreenshot($"Temp/screens/root_{s2:00}.png");
        }
        EditorApplication.update += Tick;
    }

    [MenuItem("Dokkaebi/Debug/0장 소품 견본 찍기 (Temp·propshots)")]
    public static void Run() => Shoot(null);

    /// <summary>only 가 있으면 그 이름들만 (쉼표).</summary>
    public static void Shoot(string only)
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("[PropShow] Edit mode 에서만"); return; }
        System.IO.Directory.CreateDirectory("Temp/propshots");
        var wanted = string.IsNullOrEmpty(only) ? null : new HashSet<string>(only.Split(','));
        if (wanted == null && System.IO.File.Exists("Temp/propshots/only.txt")) { string o = System.IO.File.ReadAllText("Temp/propshots/only.txt").Trim(); if (o.Length > 0) wanted = new HashSet<string>(o.Split(',')); }

        var made = new List<Object>();
        var lights = new List<Light>();
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.enabled) { l.enabled = false; lights.Add(l); }
        var amb = (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor, RenderSettings.fog);
        object pipeline = GraphicsSettings.currentRenderPipeline;
        System.Reflection.PropertyInfo shadowProp = pipeline?.GetType().GetProperty("shadowDistance");
        object shadowBefore = shadowProp?.GetValue(pipeline);
        shadowProp?.SetValue(pipeline, 60f);
        Shader.SetGlobalVector("_VisionCenter", Vector4.zero);
        Shader.SetGlobalVector("_SeeThroughPos", Vector4.zero);
        try
        {
            Texture2D atlas = LoadAtlas(); made.Add(atlas);
            Material solid = SolidMaterial(atlas); made.Add(solid);
            Material water = WaterMaterial(atlas); made.Add(water);

            var sunGo = new GameObject("PropShowSun") { hideFlags = HideFlags.HideAndDontSave }; made.Add(sunGo);
            var sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(50f, 140f, 0f);

            // 바닥 — 게임 풀빛 · 물(물가 소품) · 한옥 한 채
            Material groundMat = Flat(new Color(0.34f, 0.39f, 0.17f)); made.Add(groundMat);
            Material waterFlat = Flat(new Color(0.16f, 0.26f, 0.36f), 0.86f); made.Add(waterFlat);
            // HouseMesh 가 재질을 정적으로 붙잡아 두는데, Play 에서 만든 것은 Play 를 나오면 지워져 분홍이 된다 — 비우고 새로 만들게
            foreach (string fld in new[] { "materials", "tileMeters" })
                (typeof(HouseMesh).GetField(fld, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.GetValue(null) as System.Collections.IDictionary)?.Clear();
            var hanokRoot = new GameObject("PropShowHanok"); made.Add(hanokRoot);
            ClosedHanok.Build(hanokRoot.transform, new MapBlock(MapBlockKind.Building, 0f, 0f, 8f, 3f, 5f), 0);

            var camGo = new GameObject("PropShowCam") { hideFlags = HideFlags.HideAndDontSave }; made.Add(camGo);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.1f, 0.12f, 0.1f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 200f;

            foreach (var (name, build, radius) in Items)
            {
                if (wanted != null && !wanted.Contains(name)) continue;
                var k = new PropKit();
                build(k);
                var root = new GameObject("PropShow_" + name) { hideFlags = HideFlags.HideAndDontSave };
                root.transform.position = Origin;
                foreach (G g in new[] { G.Solid, G.Fine, G.Water })
                {
                    Mesh m = k.ToMesh(g, name + g); if (m == null) continue;
                    made.Add(m);
                    var go = new GameObject(g.ToString()) { hideFlags = HideFlags.HideAndDontSave };
                    go.transform.SetParent(root.transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = m;
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = g == G.Water ? water : solid;
                    r.shadowCastingMode = g == G.Solid ? ShadowCastingMode.On : ShadowCastingMode.Off;
                }
                // 바닥 · 물 · 한옥 자리
                var ground = Quad(groundMat, Origin + new Vector3(0f, -0.01f, 0f), 80f); ground.transform.SetParent(root.transform, true);
                bool wet = name is "bridge" or "stepping" or "sluice" or "dam" or "dock";
                if (wet)
                {
                    Vector3 wc = name == "dam" ? new Vector3(0f, 0.04f, -6f) : name == "dock" ? new Vector3(0f, 0.05f, 12f) : new Vector3(0f, 0.04f, 0f);
                    Vector3 ws = name == "dam" ? new Vector3(30f, 1f, 11.6f) : name == "dock" ? new Vector3(40f, 1f, 30f) : name == "bridge" ? new Vector3(30f, 1f, 4.5f) : new Vector3(2.4f, 1f, 30f);
                    if (name is "bridge") ws = new Vector3(4.6f, 1f, 30f);
                    var wq = Quad(waterFlat, Origin + wc, 1f); wq.transform.localScale = new Vector3(ws.x, ws.z, 1f); wq.transform.SetParent(root.transform, true);
                }
                hanokRoot.transform.position = Origin + new Vector3(radius + 6f, 0f, radius + 2f);

                Debug.Log($"[PropShow] {name} 세모 {k.Tris} (단단 {k.Bufs[0].T.Count / 3} · 카드 {k.Bufs[1].T.Count / 3} · 물 {k.Bufs[2].T.Count / 3})");
                Vector3 c = Origin + Vector3.up * Mathf.Min(1.0f, radius * 0.25f);
                float dist = radius / Mathf.Sin(15f * Mathf.Deg2Rad) * 1.05f;
                Day(sun);
                cam.orthographic = false; cam.fieldOfView = 30f;
                foreach (var (tag, yaw) in new[] { ("close_a", 35f), ("close_b", 215f) })
                {
                    Quaternion q = Quaternion.Euler(32f, yaw, 0f);
                    camGo.transform.SetPositionAndRotation(c - q * Vector3.forward * dist, q);
                    Save(cam, $"Temp/propshots/{name}_{tag}.png", 1200, 900);
                }
                // 게임 카메라 — 소품 · 한옥이 함께 들어오게 가운데를 둘 사이로
                cam.fieldOfView = 35f;
                Vector3 target = Origin + new Vector3((radius + 6f) * 0.38f, 0f, (radius + 2f) * 0.38f);
                camGo.transform.SetPositionAndRotation(target - GameRot * Vector3.forward * 30.9f, GameRot);
                Save(cam, $"Temp/propshots/{name}_game.png", 1920, 1080);
                Night(sun);
                Save(cam, $"Temp/propshots/{name}_night.png", 1920, 1080);
                Object.DestroyImmediate(root);
            }
        }
        finally
        {
            foreach (Object o in made) if (o != null) Object.DestroyImmediate(o);
            foreach (Light l in lights) if (l != null) l.enabled = true;
            (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor, RenderSettings.fog) = amb;
            if (shadowProp != null && shadowBefore != null) shadowProp.SetValue(pipeline, shadowBefore);
        }
        Debug.Log("[PropShow] 끝 → Temp/propshots");
    }

    internal static void Day(Light sun)
    {
        sun.color = new Color(1f, 0.97f, 0.9f); sun.intensity = 1.6f; sun.shadowStrength = 0.6f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.66f, 0.72f);
        RenderSettings.ambientEquatorColor = new Color(0.5f, 0.52f, 0.5f);
        RenderSettings.ambientGroundColor = new Color(0.36f, 0.34f, 0.3f);
        RenderSettings.fog = false;
    }

    internal static void Night(Light sun)
    {
        sun.color = new Color(0.55f, 0.66f, 0.95f); sun.intensity = 0.45f; sun.shadowStrength = 0.5f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.16f, 0.19f, 0.28f);
        RenderSettings.ambientEquatorColor = new Color(0.12f, 0.14f, 0.2f);
        RenderSettings.ambientGroundColor = new Color(0.07f, 0.08f, 0.1f);
    }

    /// <summary>물 재질 — 같은 재질 그림, 반들반들 (URP Lit).</summary>
    public static Material WaterMaterial(Texture2D atlas)
    {
        // 시야 어둠을 받는 물 셰이더 (2026-11-26 — URP Lit 그대로일 땐 밤에 물만 파랗게 빛났다)
        var m = new Material(Shader.Find("Dokkaebi/WaterLit")) { name = "Props3D_Water" };
        m.SetTexture("_BaseMap", atlas); m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", 0f);   // 결정 2-180 — 0.86 은 하늘 반사가 비 · 밤 조명에서 물을 잿빛 판으로 덮었다. 물빛은 띠 · 잔물결이 낸다

        return m;
    }

    private static Material Flat(Color c, float smooth = 0f)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { hideFlags = HideFlags.HideAndDontSave };
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth);
        return m;
    }

    private static GameObject Quad(Material m, Vector3 at, float size)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.hideFlags = HideFlags.HideAndDontSave;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetPositionAndRotation(at, Quaternion.Euler(90f, 0f, 0f));
        go.transform.localScale = new Vector3(size, size, 1f);
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    internal static void Save(Camera cam, string path, int w, int h)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
        cam.targetTexture = rt;
        cam.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(false);
        RenderTexture.active = prev; cam.targetTexture = null;
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
    }
}
