using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static PropKit;

/// <summary>
/// 【점검】 네모 소품(평상 · 궤짝 · 장독대) 3D 굽기 — 비교 시트용 (2026-12-03 사용자 「네모 소품 비교 시트 만들어 주세요」).
/// 지금 도트 그림은 한 방향으로 그려져 35° 돌린 땅 · 집 모서리와 어긋난다. 같은 소품을 3D 로 짓고
/// 게임 카메라 각도(내려다봄 55° · 돌림 35°) · 직교 · 1m 23.5칸(캐릭터와 같은 도트 굵기)으로 투명 바탕 그림을 굽는다.
/// 외곽선 · 빛깔 줄이기는 넣지 않는다 (알파만 둘로). Edit mode 에서만 · 씬은 바꾸지 않는다 (다 지운다).
/// 결과: Temp/squareprops/{이름}_y{돌림}.png + info.json (월드 축이 그림에서 어느 쪽인지 — 시트에 땅 격자를 그리려고)
/// </summary>
public static class SquarePropSheet
{
    private const float Ppm = 23.5f;
    private const int Layer = 31;
    /// <summary>그림 작업장(저장소 밖)이 있으면 거기 — batchmode 로 돌리면 Unity 가 닫히며 Temp 를 지운다.</summary>
    private static string Out
    {
        get
        {
            string art = System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile), "Dokkaebi-art");
            return System.IO.Directory.Exists(art) ? System.IO.Path.Combine(art, "out/square_props/bake") : "Temp/squareprops";
        }
    }
    private static readonly Vector3 Origin = new(4000f, 0f, 4000f);

    /// <summary>지금 그림(① PixelLab)과 같은 물건 · 같은 크기로 — 각도만 비교되게 (visual-verifier 12-03: 장독대 · 궤짝이 다른 물건이었다).</summary>
    private static readonly (string name, System.Action<PropKit, float> build, Vector3 half)[] Items =
    {
        ("pyeongsang", (k, y) => PropCraft.Pyeongsang(k, Vector2.zero, y), new Vector3(1.2f, 0.5f, 1.2f)),
        ("bandaji", Bandaji, new Vector3(0.55f, 0.5f, 0.55f)),
        ("jangdok_small", JangdokSmall, new Vector3(1.25f, 1.4f, 1.25f)),
        ("pyeongsang_flat", PyeongsangFlat, new Vector3(1.2f, 0.6f, 1.2f)),
        ("jangdok_flat", JangdokFlat, new Vector3(1.25f, 1.7f, 1.25f)),
        ("jangdok_base", JangdokBase, new Vector3(1.25f, 1.7f, 1.25f)),
    };

    // ── 단색 밑그림 (12-03 사용자 「더 다듬고 넣기」) ──
    //   재질 그림(못 자국 · 잔결)은 PixelLab 을 거치면 점 · 얼룩으로 남았다. 부분마다 한 빛깔 · 매끈한 면으로 지어
    //   큰 덩어리와 명암만 넘긴다 — 도트 결은 PixelLab 이 그린다.
    private static readonly List<(PropKit kit, Color color)> Flats = new();

    private static PropKit Flat(Color c) { var k = new PropKit { R = new System.Random(7) }; Flats.Add((k, c)); return k; }

    /// <summary>
    /// 평상 (단색) — 2.2 × 1.5m · 높이 0.6m. 틀 옆면(앞판) 0.16m · 다리 넷 0.2m 를 틀 바깥 모서리에 맞춰 굵고 듬직하게
    /// (visual-verifier 12-03 — 가는 다리가 상판 밖으로 삐죽하고 바닥에 깐 판처럼 납작했다). 널 다섯 · 틈 6cm · 돗자리는 넓은 두 빛깔 띠.
    /// 한 도트(4.3cm)보다 좁은 줄 · 틈 · 맞닿는 면은 점선 · 점으로 끊겨 잡티가 되므로 두지 않는다.
    /// </summary>
    private static void PyeongsangFlat(PropKit _, float yaw)
    {
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 P(float x, float y, float z) => q * new Vector3(x, y, z);
        const float L = 2.2f, W = 1.5f, H = 0.6f, rail = 0.12f, apron = 0.16f, leg = 0.2f;
        // 나무는 예전 그림처럼 어둡고 붉은 갈색 — 밝은 빛깔은 게임 조명에서 주황으로 바랬다. 널 틈은 널보다 한 단계만 어둡게(검으면 점 · 토막으로 튄다)
        PropKit legs = Flat(new Color(0.2f, 0.11f, 0.08f)), frame = Flat(new Color(0.27f, 0.15f, 0.1f)), under = Flat(new Color(0.23f, 0.13f, 0.09f));
        PropKit board = Flat(new Color(0.37f, 0.21f, 0.14f)), board2 = Flat(new Color(0.34f, 0.19f, 0.13f)), mat = Flat(new Color(0.74f, 0.6f, 0.37f)), mat2 = Flat(new Color(0.68f, 0.54f, 0.32f));
        foreach (float sz in new[] { -1f, 1f })
            foreach (float tx in new[] { -1f, 1f })   // 다리 넷 — 바깥 면이 틀 바깥 면과 한 면
                legs.Box(G.Solid, M.WoodDark, P(tx * (L - leg) * 0.5f, (H - apron) * 0.5f, sz * (W - leg) * 0.5f), new Vector3(leg, H - apron + 0.02f, leg), q, 0f, Vector3.up);
        foreach (float sz in new[] { -1f, 1f })
            frame.Box(G.Solid, M.WoodDark, P(0f, H - apron * 0.5f, sz * (W - rail) * 0.5f), new Vector3(L, apron, rail), q, 0f, Vector3.right);
        foreach (float sx in new[] { -1f, 1f })
            frame.Box(G.Solid, M.WoodDark, P(sx * (L - rail) * 0.5f, H - apron * 0.5f, 0f), new Vector3(rail, apron, W - rail * 2f + 0.002f), q, 0f, Vector3.forward);
        float inner = W - rail * 2f, innerL = L - rail * 2f;
        under.Box(G.Solid, M.WoodDark, P(0f, H - 0.06f, 0f), new Vector3(innerL + 0.02f, 0.02f, inner + 0.02f), q, 0f, Vector3.right);
        // 널은 틀 밑으로 2cm 씩 묻어 틀 · 널 사이에 실틈이 없게, 윗면은 틀보다 1cm 낮게(한 도트 안 — 옆면이 보이지 않는다)
        const int n = 5; const float gap = 0.06f; float bw = (inner - gap * (n - 1)) / n;
        for (int i = 0; i < n; i++)
        {
            float z = -inner * 0.5f + bw * 0.5f + (bw + gap) * i, w = bw + (i == 0 || i == n - 1 ? 0.04f : 0f), zc = z + (i == 0 ? -0.02f : i == n - 1 ? 0.02f : 0f);
            (i % 2 == 0 ? board : board2).Box(G.Solid, M.Plank, P(0f, H - 0.0275f, zc), new Vector3(innerL + 0.04f, 0.035f, w), q, 0f, Vector3.right);
        }
        // 돗자리 — 길이 56% · 폭 가득, 결 방향으로 넓은 띠 넷(두 빛깔 엇갈림)
        // 오른쪽 끝 · 양옆 틀까지 붙인다 — 돗자리와 틀 사이 몇 cm 남은 널 · 틈이 점처럼 끊겨 보였다
        float ml = L * 0.56f, mx = innerL * 0.5f - ml * 0.5f + 0.01f, mw = inner + 0.02f;
        for (int i = 0; i < 4; i++)
            (i % 2 == 0 ? mat : mat2).Box(G.Solid, M.Mat, P(mx, H + 0.0f, -mw * 0.5f + mw * (i + 0.5f) / 4f), new Vector3(ml, 0.02f, mw / 4f + 0.002f), q, 0f, Vector3.right);
    }

    /// <summary>장독대 돌 받침만 — 독은 둥글어 어느 쪽에서 봐도 같으니 지금 도트 그림의 독을 얹는다 (3D 독은 달걀처럼 보였다).</summary>
    private static void JangdokBase(PropKit _, float yaw)
    {
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        const float Wd = 1.8f, D = 1.2f, H = 0.45f;
        PropKit stone = Flat(new Color(0.33f, 0.34f, 0.38f)), stoneTop = Flat(new Color(0.47f, 0.48f, 0.52f));   // 윗면 밝게 · 옆면 어둡게 — 비슷하면 모서리가 흐렸다 (visual-verifier 12-03)
        stone.Box(G.Solid, M.Stone, q * new Vector3(0f, H * 0.5f - 0.01f, 0f), new Vector3(Wd, H - 0.02f, D), q, 0f, Vector3.right);
        stoneTop.Box(G.Solid, M.Stone, q * new Vector3(0f, H - 0.01f, 0f), new Vector3(Wd - 0.02f, 0.02f, D - 0.02f), q, 0f, Vector3.right);
    }

    /// <summary>장독대 (단색) — 푸른 회색 돌 받침(윗면 조금 밝게) 위 독 여섯, 독은 둥근 어깨 · 좁은 목 · 밝은 입술 · 어두운 입.</summary>
    private static void JangdokFlat(PropKit _, float yaw)
    {
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        const float Wd = 1.8f, D = 1.2f, H = 0.34f;
        PropKit stone = Flat(new Color(0.36f, 0.38f, 0.43f)), stoneTop = Flat(new Color(0.42f, 0.44f, 0.49f));
        PropKit jar = Flat(new Color(0.6f, 0.35f, 0.25f)), lip = Flat(new Color(0.74f, 0.48f, 0.34f)), mouth = Flat(new Color(0.16f, 0.09f, 0.07f));
        stone.Box(G.Solid, M.Stone, q * new Vector3(0f, H * 0.5f - 0.01f, 0f), new Vector3(Wd, H - 0.02f, D), q, 0f, Vector3.right);
        stoneTop.Box(G.Solid, M.Stone, q * new Vector3(0f, H - 0.01f, 0f), new Vector3(Wd - 0.02f, 0.02f, D - 0.02f), q, 0f, Vector3.right);
        (float x, float z, float h, float r)[] jars =
        {
            (-0.36f, 0.27f, 1.0f, 0.36f), (0.34f, 0.29f, 0.92f, 0.34f), (0f, 0f, 0.8f, 0.31f),
            (-0.55f, -0.3f, 0.62f, 0.26f), (0.06f, -0.34f, 0.56f, 0.24f), (0.56f, -0.25f, 0.64f, 0.26f),
        };
        Vector3 toCam = new(-0.55f, 0f, -0.83f);
        foreach (var jj in jars)
        {
            var j = (jj.x, jj.z, h: jj.h * 1.35f, jj.r);   // 55° 로 내려다보면 키가 0.57 배로 줄어 독이 납작한 공처럼 보였다
            Vector3 at = q * new Vector3(j.x, H, j.z);
            var body = new[] { new Vector2(0.5f, 0f), new Vector2(0.86f, 0.2f), new Vector2(1.0f, 0.46f), new Vector2(0.9f, 0.7f), new Vector2(0.55f, 0.86f), new Vector2(0.42f, 0.9f) };
            for (int i = 0; i < body.Length; i++) body[i] = new Vector2(body[i].x * j.r, body[i].y * j.h);
            jar.Lathe(G.Solid, M.Onggi, at, body, 14, toCam);
            var rim = new[] { new Vector2(0.42f * j.r, 0.9f * j.h), new Vector2(0.5f * j.r, 0.95f * j.h), new Vector2(0.46f * j.r, 1.0f * j.h) };
            lip.Lathe(G.Solid, M.Onggi, at, rim, 14, toCam);
            mouth.Prism(G.Solid, M.Onggi, at + Vector3.up * (0.97f * j.h), at + Vector3.up * (0.985f * j.h), 14, 0.36f * j.r, 0.36f * j.r);
        }
    }

    /// <summary>반닫이 — 가로로 긴 나무 궤(0.9 × 0.45 × 0.5m), 귀 · 모서리 무쇠 장식, 앞판 위 절반이 여닫이 (지금 bandaji 그림).</summary>
    private static void Bandaji(PropKit k, float yaw)
    {
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 P(float x, float y, float z) => q * new Vector3(x, y, z);
        const float Wd = 0.9f, D = 0.45f, H = 0.5f;
        k.Box(G.Solid, M.WoodDark, P(0f, H * 0.5f + 0.04f, 0f), new Vector3(Wd, H, D), q, 0.012f, Vector3.right);   // 짙은 몸 — 옅은 널빛은 종이 상자처럼 보였다
        // 발 — 낮은 굽
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                k.Box(G.Solid, M.WoodDark, P(sx * (Wd * 0.5f - 0.05f), 0.02f, sz * (D * 0.5f - 0.05f)), new Vector3(0.08f, 0.05f, 0.08f), q, 0.005f, Vector3.up);
        // 모서리 무쇠 — 세로 귀 넷 · 윗 테
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                k.Box(G.Solid, M.Iron, P(sx * Wd * 0.5f, H * 0.5f + 0.04f, sz * D * 0.5f), new Vector3(0.05f, H + 0.01f, 0.05f), q, 0.004f, Vector3.up);
        foreach (float sz in new[] { -1f, 1f })
            k.Box(G.Solid, M.Iron, P(0f, H + 0.04f, sz * D * 0.5f), new Vector3(Wd + 0.01f, 0.035f, 0.035f), q, 0.004f, Vector3.right);
        // 앞판 위 절반 — 여닫이 문판(몸과 다른 널빛 — 짙게 하면 열린 구멍처럼 보였다) · 가운데 앞바탕 쇠
        k.Box(G.Solid, M.PlankWarm, P(0f, H * 0.72f + 0.04f, -D * 0.5f - 0.006f), new Vector3(Wd * 0.86f, H * 0.42f, 0.012f), q, 0f, Vector3.right);
        k.Box(G.Solid, M.Iron, P(0f, H * 0.72f + 0.04f, -D * 0.5f - 0.014f), new Vector3(0.13f, 0.11f, 0.01f), q, 0f, Vector3.right);
    }

    /// <summary>작은 장독대 — 회색 돌 받침(1.8 × 1.2 × 0.34m) 위 독 여섯 (뒤 큰 독 둘 · 가운데 하나 · 앞 작은 독 셋 — 지금 jangdokdae 그림).</summary>
    /// <summary>물들여 그릴 둘째 무리(독) — 다 그리면 비운다.</summary>
    private static PropKit Tinted, StoneKit;
    private static readonly Color StoneTint = new(0.92f, 0.98f, 1.12f);   // 돌 받침 — ① 처럼 푸른 회색
    private static readonly Color JarTint = new(2.05f, 1.65f, 1.5f);

    private static void JangdokSmall(PropKit k, float yaw)
    {
        k.R = new System.Random(7);
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        const float Wd = 1.8f, D = 1.2f, H = 0.34f;
        StoneKit = new PropKit { R = new System.Random(7) };
        StoneKit.Box(G.Solid, M.Stone, q * new Vector3(0f, H * 0.5f, 0f), new Vector3(Wd, H, D), q, 0.03f, Vector3.right);
        (float x, float z, float h, float r, int kind)[] jars =
        {
            (-0.36f, 0.27f, 1.0f, 0.36f, 0), (0.34f, 0.29f, 0.92f, 0.34f, 1), (0f, 0f, 0.8f, 0.31f, 1),
            (-0.55f, -0.3f, 0.62f, 0.26f, 2), (0.06f, -0.34f, 0.56f, 0.24f, 2), (0.56f, -0.25f, 0.64f, 0.26f, 0),
        };
        // 독은 따로 모아 붉은 갈색으로 물들인다 — 옹기 재질 그대로는 거의 검어 ① 과 다른 물건처럼 보였다 (visual-verifier 12-03 2차)
        Tinted = new PropKit { R = new System.Random(7) };
        // 독 — 어깨가 둥글고 목이 좁아 위에서도 독으로 읽히게 (옹기 함수의 넓은 입은 55° 로 내려다보면 통처럼 보였다 · ① 그림 꼴)
        foreach (var j in jars)
        {
            var prof = new[] { new Vector2(0.5f, 0f), new Vector2(0.86f, 0.2f), new Vector2(1.0f, 0.46f), new Vector2(0.9f, 0.7f), new Vector2(0.55f, 0.86f), new Vector2(0.4f, 0.9f), new Vector2(0.46f, 0.96f), new Vector2(0.42f, 1.0f) };
            for (int i = 0; i < prof.Length; i++) prof[i] = new Vector2(prof[i].x * j.r, prof[i].y * j.h);
            Tinted.Lathe(G.Solid, M.Onggi, q * new Vector3(j.x, H, j.z), prof, 12, new Vector3(-0.55f, 0f, -0.83f), 0.33f, true, M.WaterDark);   // 입 안은 어둡게 (물들임에 짙은 나무는 주황으로 떴다)
        }
    }

    [MenuItem("Dokkaebi/Debug/네모 소품 3D 굽기 — 평상 · 궤짝 · 장독대 (Temp·squareprops)")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("[SquareProps] Edit mode 에서만"); return; }
        System.IO.Directory.CreateDirectory(Out);
        var made = new List<Object>();
        var lights = new List<Light>();
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.enabled) { l.enabled = false; lights.Add(l); }
        var amb = (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor, RenderSettings.fog);
        Shader.SetGlobalVector("_VisionCenter", Vector4.zero);
        Shader.SetGlobalVector("_SeeThroughPos", Vector4.zero);
        Quaternion rot = Quaternion.Euler(ArtCatalog.Pitch, ArtCatalog.Yaw, 0f);
        Vector3 right = rot * Vector3.right, up = rot * Vector3.up, fwd = rot * Vector3.forward;
        var info = new System.Text.StringBuilder();
        info.Append("{\"ppm\":").Append(Ppm).Append(",\"xAxis\":[").Append(F(right.x)).Append(',').Append(F(up.x)).Append("],\"zAxis\":[")
            .Append(F(right.z)).Append(',').Append(F(up.z)).Append("],\"yAxis\":[").Append(F(right.y)).Append(',').Append(F(up.y)).Append("],\"items\":{");
        bool first = true;
        try
        {
            Texture2D atlas = LoadAtlas(); made.Add(atlas);
            Material solid = SolidMaterial(atlas); made.Add(solid);
            Material tinted = SolidMaterial(atlas); tinted.SetColor("_BaseColor", JarTint); made.Add(tinted);
            Material stoneMat = SolidMaterial(atlas); stoneMat.SetColor("_BaseColor", StoneTint); made.Add(stoneMat);
            Material FlatMat(Color c)
            {
                Material m = SolidMaterial(Texture2D.whiteTexture);   // 같은 셰이더 · 양면 — 재질 그림 대신 흰 칸에 빛깔만
                m.SetColor("_BaseColor", c);
                made.Add(m); return m;
            }
            var sunGo = new GameObject("SquareSun") { hideFlags = HideFlags.HideAndDontSave }; made.Add(sunGo);
            var sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(50f, 140f, 0f);
            PropShowcase.Day(sun);

            var camGo = new GameObject("SquareCam") { hideFlags = HideFlags.HideAndDontSave }; made.Add(camGo);
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false; cam.orthographic = true;
            cam.cullingMask = 1 << Layer; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.allowHDR = false; cam.allowMSAA = false; cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f;
            var data = cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = false; data.antialiasing = AntialiasingMode.None; data.renderShadows = true;

            foreach (var (name, build, half) in Items)
                foreach (float yaw in new[] { 0f, 90f })
                {
                    var k = new PropKit();
                    Flats.Clear();
                    build(k, yaw);
                    var root = new GameObject("Square_" + name) { hideFlags = HideFlags.HideAndDontSave, layer = Layer };
                    root.transform.position = Origin;
                    made.Add(root);
                    var draws = new List<(PropKit, Material)> { (k, solid) };
                    if (Tinted != null) { draws.Add((Tinted, tinted)); draws.Add((StoneKit, stoneMat)); }
                    foreach (var (fk, fc) in Flats) draws.Add((fk, FlatMat(fc)));
                    foreach (var (kit, mat) in draws)
                        foreach (G g in new[] { G.Solid, G.Fine })
                        {
                            Mesh m = kit.ToMesh(g, name + g); if (m == null) continue;
                            made.Add(m);
                            var go = new GameObject(g.ToString()) { hideFlags = HideFlags.HideAndDontSave, layer = Layer };
                            go.transform.SetParent(root.transform, false);
                            go.AddComponent<MeshFilter>().sharedMesh = m;
                            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
                            r.shadowCastingMode = ShadowCastingMode.On;
                            if (Flats.Count > 0) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }   // 단색 밑그림 — 그림자 잡티가 널 · 돗자리에 검은 점으로 찍혔다 (visual-verifier 12-03)
                        }
                    Tinted = null; StoneKit = null;
                    // 그림 크기 — 소품 상자 여덟 꼭짓점을 카메라 평면에
                    Vector3 c = Origin + Vector3.up * half.y;
                    float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 d = Vector3.Scale(half, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                        minX = Mathf.Min(minX, Vector3.Dot(d, right)); maxX = Mathf.Max(maxX, Vector3.Dot(d, right));
                        minY = Mathf.Min(minY, Vector3.Dot(d, up)); maxY = Mathf.Max(maxY, Vector3.Dot(d, up));
                    }
                    float halfW = Mathf.Max(-minX, maxX) + 0.15f, halfH = Mathf.Max(-minY, maxY) + 0.15f;
                    int w = Mathf.CeilToInt(halfW * 2f * Ppm), h = Mathf.CeilToInt(halfH * 2f * Ppm);
                    cam.orthographicSize = h / Ppm * 0.5f; cam.aspect = (float)w / h;
                    camGo.transform.SetPositionAndRotation(c - fwd * 150f, rot);
                    var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1, filterMode = FilterMode.Point };
                    cam.targetTexture = rt; cam.Render(); cam.Render();   // 두 번 — batchmode 첫 그리기가 비어 나왔다(셰이더 준비 전)
                    var prev = RenderTexture.active; RenderTexture.active = rt;
                    var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                    tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(false);
                    RenderTexture.active = prev; cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt);
                    Color[] px = tex.GetPixels();
                    for (int i = 0; i < px.Length; i++) px[i].a = px[i].a >= 0.5f ? 1f : 0f;   // 알파만 둘로 — 외곽선 · 빛깔 줄이기는 하지 않는다
                    tex.SetPixels(px); tex.Apply(false);
                    string file = $"{name}_y{yaw:0}";
                    System.IO.File.WriteAllBytes($"{Out}/{file}.png", tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                    // 바닥 가운데(소품 발 자리)가 그림 어디인지 — 위가 0 인 픽셀
                    Vector3 o = Origin - c;
                    float ox = w * 0.5f + Vector3.Dot(o, right) * Ppm, oy = h * 0.5f - Vector3.Dot(o, up) * Ppm;
                    info.Append(first ? "" : ",").Append('"').Append(file).Append("\":{\"w\":").Append(w).Append(",\"h\":").Append(h)
                        .Append(",\"ox\":").Append(F(ox)).Append(",\"oy\":").Append(F(oy)).Append(",\"tris\":").Append(k.Tris).Append('}');
                    first = false;
                    Debug.Log($"[SquareProps] {file} {w}×{h} · 세모 {k.Tris}");
                    Object.DestroyImmediate(root);
                }
        }
        finally
        {
            foreach (Object o in made) if (o != null) Object.DestroyImmediate(o);
            foreach (Light l in lights) if (l != null) l.enabled = true;
            (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor, RenderSettings.fog) = amb;
        }
        info.Append("}}");
        System.IO.File.WriteAllText($"{Out}/info.json", info.ToString());
        Debug.Log($"[SquareProps] 끝 → {Out}");
    }

    private static string F(float v) => v.ToString("0.#####", System.Globalization.CultureInfo.InvariantCulture);
}
