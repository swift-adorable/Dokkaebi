using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 【점검】 한옥 도트로 굽기 비교 (2026-11-26 사용자 「2D 도트로 지금 3D 한옥 구조 다 구현 가능해?」 → 「우선 비교해보게」).
/// Play 중 0장 가운데 마을 한옥(LockedSite) 앞에 서서 ① 지금 3D 그대로 찍고, ② 같은 한옥을 게임 카메라 각도 · 직교로 1m 23.5칸(캐릭터와 같은 도트 굵기) 그림으로 구워
/// 3D 를 숨기고 그 그림 판을 같은 자리에 세워 찍는다. Temp/hanokpx/*.png
/// </summary>
public static class HanokPixelBakeProbe
{
    private const float Ppm = 23.5f;
    private const int Layer = 31;
    private static readonly Vector2 Spot = new(-111f, -64f);   // 둘러보기 house_center
    private const string Out = "Temp/hanokpx";
    private static readonly Vector3 FrameCenter = new(-111f, 0f, -42.8f);   // 첫 비교 때 한옥 테두리 가운데 (대문 길 판 포함)
    private const float FrameBack = 20.585f;

    private static double at;
    private static int step;
    private static LockedSite site;
    private static readonly List<(GameObject go, int layer)> layers = new();
    private static readonly List<Renderer> hidden = new();
    private static readonly List<Object> made = new();
    private static readonly List<Canvas> canvases = new();

    private static bool ortho, night;
    private static (bool on, float size) camWas;
    private static string tag = "";

    [MenuItem("Dokkaebi/Debug/한옥 도트로 굽기 비교 (Play · 밝게 · Temp·hanokpx)")]
    public static void Run() => Start(false);

    /// <summary>게임 카메라를 직교로 바꿔(같은 넓이 — 30.9m · 화각 35° 의 땅 높이 19.5m) 3D · 도트를 찍는다 — 2D 로 가면 카메라도 직교라서.</summary>
    [MenuItem("Dokkaebi/Debug/한옥 도트로 굽기 비교 — 직교 카메라 (Play · 밝게 · Temp·hanokpx)")]
    public static void RunOrtho() => Start(true);

    /// <summary>
    /// 직교 · 장 조명 그대로(밤 · 비 · 시야 어둠 · 주인공 등불). 도트 판은 해 없이 고른 빛으로 「바탕빛」만 굽고,
    /// 게임에서는 캐릭터 판과 같은 빛 받는 재질(SeeThroughLit)로 세워 밤빛 · 등불 · 시야 어둠을 받게 한다 — 2D 로 가면 이렇게 쓴다.
    /// </summary>
    [MenuItem("Dokkaebi/Debug/한옥 도트로 굽기 비교 — 직교 · 밤 (조명 · 날씨 그대로 · Temp·hanokpx)")]
    public static void RunOrthoNight() => Start(true, true);

    private static void Start(bool useOrtho, bool atNight = false)
    {
        ortho = useOrtho; night = atNight; tag = (useOrtho ? "_ortho" : "") + (atNight ? "_night" : "");
        if (!EditorApplication.isPlaying) { Debug.LogWarning("[HanokPx] Play 중에만"); return; }
        System.IO.Directory.CreateDirectory(Out);
        if (!night) NamhaeTourProbe.Bright();
        site = null; float best = float.MaxValue;
        foreach (LockedSite s in Object.FindObjectsByType<LockedSite>(FindObjectsInactive.Exclude))
        {
            float d = (new Vector2(s.transform.position.x, s.transform.position.z) - Spot).sqrMagnitude;
            if (d < best) { best = d; site = s; }
        }
        if (site == null) { Debug.LogWarning("[HanokPx] 한옥 없음"); return; }
        Bounds b = HouseBounds();
        // 주인공은 한옥 남쪽 바깥 (판보다 카메라 쪽 — 그림 판에 가리지 않게)
        var mv = Object.FindAnyObjectByType<PlayerMovement>();
        // 카메라가 주인공을 화면 가운데에 두니, 한옥 가운데가 화면 위쪽 가운데에 오게 — 카메라 앞쪽(땅에 눕힌)으로 한옥 가운데에서 물러선 자리
        Vector3 flat = Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized;
        // 화면 자리는 고정 — 한옥 테두리로 잡으면 바닥 판(대문 길)을 걷을 때 테두리가 줄어 주인공이 집 안으로 들어갔다 (2026-11-26 전 · 후 비교)
        Vector3 p = FrameCenter - flat * FrameBack; p.y = 0f;
        if (mv != null)
        {
            p.y = mv.transform.position.y;
            if (mv.TryGetComponent(out Rigidbody rb)) { rb.position = p; rb.linearVelocity = Vector3.zero; }
            mv.transform.position = p;
            // 순간이동하면 비 입자가 먼 거리 속도를 물려받아 하얗게 늘어진다 — 비운다
            foreach (ParticleSystem ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude))
                if (ps.transform.root.name.StartsWith("Weather")) ps.Clear(true);
        }
        Camera mc = Camera.main;
        camWas = (mc.orthographic, mc.orthographicSize);
        if (ortho) { mc.orthographic = true; mc.orthographicSize = 30.9f * Mathf.Tan(35f * 0.5f * Mathf.Deg2Rad); }
        canvases.Clear();
        foreach (Canvas cv in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude)) if (cv.enabled) { cv.enabled = false; canvases.Add(cv); }
        step = 0; at = EditorApplication.timeSinceStartup + 1.8;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
        Debug.Log($"[HanokPx] {site.name} {b.center} 크기 {b.size}");
    }

    private static Bounds HouseBounds()
    {
        bool any = false; var b = new Bounds();
        foreach (Renderer r in site.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        return b;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
        if (EditorApplication.timeSinceStartup < at) return;
        if (step == 0)
        {
            ScreenCapture.CaptureScreenshot($"{Out}/hanok_3d{tag}.png", 2);
            step = 1; at = EditorApplication.timeSinceStartup + 1.0;
        }
        else if (step == 1)
        {
            try { Bake(); }
            catch (System.Exception e) { Debug.LogException(e); Restore(); EditorApplication.update -= Tick; return; }
            step = 2; at = EditorApplication.timeSinceStartup + 1.0;
        }
        else if (step == 2)
        {
            ScreenCapture.CaptureScreenshot($"{Out}/hanok_px{tag}.png", 2);
            step = 3; at = EditorApplication.timeSinceStartup + 1.0;
        }
        else
        {
            Restore();
            EditorApplication.update -= Tick;
            Debug.Log($"[HanokPx] 끝 → {Out}");
        }
    }

    private static void Bake()
    {
        Camera main = Camera.main;
        Bounds b = HouseBounds();
        Quaternion rot = main.transform.rotation;
        Vector3 fwd = rot * Vector3.forward, right = rot * Vector3.right, up = rot * Vector3.up;
        // 테두리 상자 여덟 꼭짓점을 카메라 평면에 — 그림 크기
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
        for (int i = 0; i < 8; i++)
        {
            Vector3 c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            Vector3 d = c - b.center;
            float x = Vector3.Dot(d, right), y = Vector3.Dot(d, up);
            minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
        }
        float halfW = Mathf.Max(-minX, maxX) + 0.3f, halfH = Mathf.Max(-minY, maxY) + 0.3f;
        int w = Mathf.CeilToInt(halfW * 2f * Ppm), h = Mathf.CeilToInt(halfH * 2f * Ppm);

        // 한옥만 따로 찍게 층을 옮긴다
        layers.Clear();
        foreach (Renderer r in site.GetComponentsInChildren<Renderer>())
            if (r.enabled) { layers.Add((r.gameObject, r.gameObject.layer)); r.gameObject.layer = Layer; }

        var camGo = new GameObject("~HanokPxCam"); made.Add(camGo);
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = false;   // 손으로 한 번만 그린다 — 켜 두면 게임 화면 위를 검게 덮었다
        cam.orthographic = true; cam.orthographicSize = halfH; cam.aspect = halfW / halfH;
        cam.cullingMask = 1 << Layer; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        cam.allowHDR = false; cam.allowMSAA = false; cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f;
        camGo.transform.SetPositionAndRotation(b.center - fwd * 150f, rot);
        var data = cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = false; data.antialiasing = AntialiasingMode.None; data.renderShadows = true;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1, filterMode = FilterMode.Point };
        cam.targetTexture = rt;
        if (night)
        {
            // 바탕빛만 — 장 조명(달 · 등불) · 시야 어둠을 끄고 고른 빛 + 위에서 약한 해(지붕 면이 갈리게)
            var off = new List<Light>();
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.enabled) { l.enabled = false; off.Add(l); }
            var amb = (RenderSettings.ambientMode, RenderSettings.ambientLight, RenderSettings.ambientIntensity, RenderSettings.fog);
            Vector4 vis = Shader.GetGlobalVector("_VisionCenter");
            Shader.SetGlobalVector("_VisionCenter", Vector4.zero);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.78f, 0.78f, 0.8f); RenderSettings.fog = false;
            var keyGo = new GameObject("~HanokPxKey"); var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional; key.intensity = 0.45f; key.shadows = LightShadows.Soft; keyGo.transform.rotation = Quaternion.Euler(60f, 150f, 0f);
            cam.Render();
            Object.DestroyImmediate(keyGo);
            foreach (Light l in off) if (l != null) l.enabled = true;
            (RenderSettings.ambientMode, RenderSettings.ambientLight, RenderSettings.ambientIntensity, RenderSettings.fog) = amb;
            Shader.SetGlobalVector("_VisionCenter", vis);
        }
        else cam.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "HanokPx" };
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(false);
        RenderTexture.active = prev; cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt);
        foreach (var (go, l) in layers) if (go != null) go.layer = l;
        layers.Clear();
        System.IO.File.WriteAllBytes($"{Out}/sprite_raw{tag}.png", tex.EncodeToPNG());

        Pixelize(tex);   // 알파만 둘로 — 외곽선 · 빛깔 줄이기는 하지 않는다 (2026-11-26 사용자 「도트처럼 안 보여도 되니까 넣지마 어색해지니까」)
        made.Add(tex);
        System.IO.File.WriteAllBytes($"{Out}/sprite_px{tag}.png", tex.EncodeToPNG());

        // 3D 를 숨기고 같은 자리에 그림 판 — 한옥 맨 앞 꼭짓점보다 카메라 쪽에 세우고, 가까워진 만큼 줄여 화면 크기를 맞춘다
        hidden.Clear();
        foreach (Renderer r in site.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
        Vector3 camPos = main.transform.position;
        float dc = Vector3.Dot(b.center - camPos, fwd), dmin = float.MaxValue;
        for (int i = 0; i < 8; i++)
        {
            Vector3 c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            dmin = Mathf.Min(dmin, Vector3.Dot(c - camPos, fwd));
        }
        float s = (dmin - 0.3f) / dc;
        Vector3 cardPos = camPos + (b.center - camPos) * s;
        if (main.orthographic) { s = 1f; cardPos = b.center + fwd * ((dmin - 0.3f) - dc); }   // 직교 — 앞으로 당겨도 크기가 같다
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad); made.Add(quad);
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.name = "~HanokPxCard";
        quad.transform.SetPositionAndRotation(cardPos, rot);
        quad.transform.localScale = new Vector3(halfW * 2f * s, halfH * 2f * s, 1f);
        Material mat;
        if (night)
        {
            mat = new Material(SeeThrough.LitShader()) { name = "HanokPxLit" };   // 캐릭터 · 적 판과 같은 셰이더 — 밤빛 · 등불 · 시야 어둠을 받는다
            mat.SetTexture("_BaseMap", tex); mat.SetFloat("_Cutoff", 0.5f); mat.SetFloat("_Cull", 0f); mat.SetFloat("_SeeThrough", 0f); mat.SetFloat("_FlatDepth", 0f);
        }
        else
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "HanokPxMat" };
            mat.SetTexture("_BaseMap", tex); mat.SetFloat("_AlphaClip", 1f); mat.SetFloat("_Cutoff", 0.5f); mat.EnableKeyword("_ALPHATEST_ON");
        }
        made.Add(mat);
        mat.renderQueue = (int)RenderQueue.AlphaTest;
        var mr = quad.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
        Debug.Log($"[HanokPx] 구움 {w}×{h} (1m {Ppm}칸) · 판 줄임 {s:F2}");
    }

    /// <summary>알파만 둘로(잘라 그리기) — 외곽선 · 빛깔 줄이기는 넣지 않는다: 땅까지 테가 생기고 회벽이 지붕빛에 묻혀 어색했다 (2026-11-26 사용자).</summary>
    private static void Pixelize(Texture2D t)
    {
        Color[] px = t.GetPixels();
        for (int i = 0; i < px.Length; i++) px[i].a = px[i].a >= 0.5f ? 1f : 0f;
        t.SetPixels(px); t.Apply(false);
    }

    private static void Restore()
    {
        foreach (var (go, l) in layers) if (go != null) go.layer = l;
        layers.Clear();
        foreach (Renderer r in hidden) if (r != null) r.enabled = true;
        hidden.Clear();
        foreach (Canvas cv in canvases) if (cv != null) cv.enabled = true;
        canvases.Clear();
        Camera mc = Camera.main;
        if (mc != null) { mc.orthographic = camWas.on; mc.orthographicSize = camWas.size; }
        foreach (Object o in made) if (o != null) Object.Destroy(o);
        made.Clear();
    }
}
