using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 【벙커 바닥 그림】 — 기본은 고목 뿌리 굴 바닥(Blend — 흙 · 뿌리 · 샘물을 한 장으로, 2026-11-24 시안 A-a + A-d).
/// 아래는 시험 메뉴(PlaytestTools)로 바꿔 볼 수 있는 옛 방식 — PixelLab 바닥 타일(Resources/Floor/)을 이어 붙여 방 바닥 한 장을 만든다.
///   · 타일 두 벌: 흙↔이끼(earth_moss) · 흙↔돌길(earth_stone, 흙을 이어 뽑음). 타일 픽셀은 그린 그대로 옮기기만 한다
///   · 꼭짓점마다 땅 종류(흙 · 이끼 · 돌)를 정하고, 칸의 네 모서리에 맞는 Wang 타일을 메타데이터(corners)에서 골라 붙인다
///   · 돌길 — 출발 자리 → 고목 앞 → 곳간 · 샘 · 돌문. 이끼 — 벽가에 많고 가운데는 드문드문(고정 시드)
///   · 이끼와 돌이 한 칸에 같이 오지 않게 돌 둘레는 흙으로 비운다 (타일 한 벌은 땅 두 종류만 잇는다)
///   · 도트 밀도는 캐릭터 · 건물 그림과 같다 (그림 한 칸 = 캐릭터 한 칸)
/// 원래 바닥 상자는 겉모습만 끄고 부딪힘은 그대로 둔다. 타일이 없으면 아무것도 하지 않는다.
/// </summary>
public static class BunkerFloor
{
    private const string Folder = "Floor";
    private const int Earth = 0, Moss = 1, Stone = 2;

    /// <summary>바닥 타일 두 벌 이름 — 흙 ↔ 덮개(이끼 · 뿌리), 흙 ↔ 길. 이어 뽑아 흙이 같다.</summary>
    public static string CoverSheet = "den_roots", PathSheet = "den_path";

    /// <summary>
    /// 이어 까는 바닥 텍스처(Resources/Floor/&lt;이름&gt;) — 비우면 위 타일 두 벌로 짠다.
    /// 텍스처 한 장이 TextureMeters m 마다 되풀이된다. 시험 중 (2026-11-17, 무료 텍스처 팩 Roots 10).
    /// </summary>
    public static string TextureName = "";
    public static float TextureMeters = 6f;

    /// <summary>
    /// 섞어 까는 바닥 — 바탕 흙(BlendBase) 위에 벽가 · 구석에만 덮개(BlendCover, 뿌리)를 얹는다. 둘 다 도트 밀도 텍스처(tex_px_*).
    /// BlendBase 를 비우면 쓰지 않는다. 사용자 「뿌리가 너무 도배 되서 좀 징그러워」 (2026-11-17).
    /// </summary>
    public static string BlendBase = "tex_px_mud1", BlendCover = "tex_px_roots10";

    /// <summary>벽에서 이 거리(m) 안쪽까지 뿌리가 뻗는다.</summary>
    public static float CoverReach = 3.5f;

    /// <summary>
    /// 섞은 바닥의 톤 — 1 이면 텍스처 그대로. 사용자 「살짝만 더 차분하게」: 조금 어둡게 · 채도를 조금 뺀다.
    /// </summary>
    public static float Brightness = 0.9f, Saturation = 0.8f;   // 0.85 → 0.9 (2026-11-25 · 폰에서 어둡다)

    /// <summary>
    /// 고목 뿌리 옆 샘물 (본문 300 「고목 뿌리 옆의 샘물」 · 결정 2-73) — 섞은 바닥에 물웅덩이를 그려 넣고, 둘레에 뿌리를 모은다.
    /// 물 텍스처(SpringWater)가 있으면 샘의 임시 원판은 숨긴다.
    /// </summary>
    public static string SpringWater = "tex_px_water8";
    public static float SpringRadius = 2f;

    /// <summary>샘을 옆(x)으로 늘이는 비 — 북쪽 벽과 약탕간 사이에 들어가게 옆으로 길쭉하게.</summary>
    public static float SpringStretch = 1.35f;

    /// <summary>샘물을 바닥에 그렸는가 — 그렸으면 샘의 임시 원판을 숨긴다.</summary>
    public static bool PaintsSpring => !string.IsNullOrEmpty(BlendBase) && Resources.Load<Texture2D>($"{Folder}/{SpringWater}") != null;

    /// <summary>샘 임시 원판을 바닥 그림에 맞춰 켜고 끈다.</summary>
    public static void SyncSpring()
    {
        GameObject body = GameObject.Find("Spring/Body");
        if (body != null && body.TryGetComponent(out Renderer r))
            r.enabled = !PaintsSpring;
    }

    /// <summary>바닥을 지우고 다시 깐다 — 시험용으로 바닥 종류를 바꿀 때.</summary>
    public static void Rebuild()
    {
        GameObject floor = GameObject.Find("Bunker Room/Floor");
        Transform art = floor != null && floor.transform.parent != null ? floor.transform.parent.Find("FloorArt") : null;
        if (art != null)
            UnityEngine.Object.DestroyImmediate(art.gameObject);
        texture = null;   // 만든 바닥 한 장을 버리고 다시 만든다
        Ensure();
    }

    private static Texture2D texture;

    /// <summary>지금 깐 바닥 한 장 (타일 · 섞은 바닥일 때) — 확인용.</summary>
    public static Texture2D Current => texture;
    private static Material material;

    public static void Ensure()
    {
        GameObject floor = GameObject.Find("Bunker Room/Floor");
        if (floor == null || floor.transform.parent == null || floor.transform.parent.Find("FloorArt") != null)
            return;

        Texture2D tiled = string.IsNullOrEmpty(TextureName) ? null : Resources.Load<Texture2D>($"{Folder}/{TextureName}");
        float widthM = BunkerLayout.RoomWidth, depthM = BunkerLayout.RoomDepth;
        Texture2D tex = tiled != null ? tiled
            : !string.IsNullOrEmpty(BlendBase) ? Blend(out widthM, out depthM)
            : Build(out widthM, out depthM);
        if (tex == null)
            return;

        if (floor.TryGetComponent(out Renderer box))
            box.enabled = false;

        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "FloorArt";
        UnityEngine.Object.Destroy(quad.GetComponent<Collider>());
        // 바닥 상자는 크기가 방 크기라 그 옆(방 뿌리 아래)에 둔다.
        quad.transform.SetPositionAndRotation(new Vector3(0f, 0.002f, 0f), Quaternion.Euler(90f, 0f, 0f));
        quad.transform.localScale = new Vector3(widthM, depthM, 1f);
        quad.transform.SetParent(floor.transform.parent, true);

        var r = quad.GetComponent<MeshRenderer>();
        if (tiled != null)
        {
            tiled.wrapMode = TextureWrapMode.Repeat;   // 되풀이해 깐다 (가져오기 설정과 상관없이)
            var m = new Material(Material(tex)) { name = "BunkerFloorTexture" };
            var repeat = new Vector2(widthM / TextureMeters, depthM / TextureMeters);
            m.SetTextureScale("_BaseMap", repeat);
            m.SetTextureScale("_MainTex", repeat);
            r.sharedMaterial = m;
        }
        else
            r.sharedMaterial = Material(tex);
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = true;
        SyncSpring();
    }

    private static Texture2D Build(out float widthM, out float depthM)
    {
        widthM = depthM = 0f;
        if (texture != null)
            return Size(texture, out widthM, out depthM);

        var grass = Sheet.Load(CoverSheet);
        var path = Sheet.Load(PathSheet);
        if (grass == null || path == null)
            return null;

        int t = grass.TileSize;
        float tileM = t / BuildingSprite.PixelsPerMeter;
        int nx = Mathf.CeilToInt(BunkerLayout.RoomWidth / tileM);
        int nz = Mathf.CeilToInt(BunkerLayout.RoomDepth / tileM);
        int[,] v = Terrain(nx + 1, nz + 1, tileM);

        texture = new Texture2D(nx * t, nz * t, TextureFormat.RGBA32, false, false)
        {
            name = "BunkerFloor",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                int nw = v[i, j + 1], ne = v[i + 1, j + 1], sw = v[i, j], se = v[i + 1, j];
                bool stone = nw == Stone || ne == Stone || sw == Stone || se == Stone;
                Sheet sheet = stone ? path : grass;
                int up = stone ? Stone : Moss;
                texture.SetPixels(i * t, j * t, t, t, sheet.Tile(nw == up, ne == up, sw == up, se == up));
            }
        texture.Apply(false, true);
        return Size(texture, out widthM, out depthM);
    }

    /// <summary>
    /// 【고목 뿌리 굴 바닥】 (2026-11-24 · 시안 A-a + A-d · .claude/rules/map-dressing.md) — 소굴 흙 · 뿌리 · 샘물을 한 장으로 부드럽게 섞는다.
    ///   · 흙: 흙 그림의 큰 얼룩(6m 마다 되풀이돼 물결로 보이던 것)은 버리고 잔결만, 세 벌(엇갈림 · 90° 돌림 · 뒤집기)을 잡음으로 섞는다.
    ///     큰 밝기 · 색 얼룩은 낮은 주파수 잡음(약 20m · 7m). 잔결은 A-a 대로 줄여 매끈하게
    ///   · 길(BunkerHollow.Paths): 밟혀 밝고 매끈, 가장자리는 잡음으로 해진다. 젖은 흙: 큰 얼룩 + 샘 둘레(A-a 로 넓게) + 가운데 낮은 단
    ///   · 가운데 낮은 단: 북쪽 턱은 그늘, 남쪽 턱은 밝은 입술 (부딪힘 없음 — 그림만)
    ///   · 뿌리: 굴 벽에서 손가락처럼 뻗고 고목 · 기둥 밑동을 감싼다. 벽 쪽은 부드럽게 어두워진다
    ///   · 굴 밖: 뿌리벽 — 카메라에 보이는 벽면 띠(굴 바로 북쪽)는 밝게, 그 위는 어둠 속으로
    ///   · 샘물 웅덩이 · 가는 물줄기(A-d) · 스폰 서쪽 작은 화로 돌 테 · 숯불 · 멍석(A-d) · 화로와 매단 등잔 아래 불빛(점 빛 대신 구움)
    /// 느린 값은 4칸(약 0.17m) 격자에서만 재고 사이는 겹선형으로 — 폰에서 소굴에 들어올 때 한 번 돈다.
    /// </summary>
    private static Texture2D Blend(out float widthM, out float depthM)
    {
        widthM = depthM = 0f;
        if (texture != null)
            return Size(texture, out widthM, out depthM);
        var a = Resources.Load<Texture2D>($"{Folder}/{BlendBase}");
        var b = Resources.Load<Texture2D>($"{Folder}/{BlendCover}");
        if (a == null || b == null || !a.isReadable || !b.isReadable)
            return null;

        float ppm = BuildingSprite.PixelsPerMeter;
        int w = Mathf.CeilToInt(BunkerLayout.RoomWidth * ppm), h = Mathf.CeilToInt(BunkerLayout.RoomDepth * ppm);
        float halfW = BunkerLayout.RoomWidth * 0.5f, halfD = BunkerLayout.RoomDepth * 0.5f;
        Color[] pa = a.GetPixels(), pb = b.GetPixels();
        int aw = a.width, ah = a.height, bw = b.width, bh = b.height;
        var water = Resources.Load<Texture2D>($"{Folder}/{SpringWater}");
        Color[] pw = water != null && water.isReadable ? water.GetPixels() : null;
        float waterLum = 0f;
        if (pw != null) { foreach (Color q in pw) waterLum += (q.r + q.g + q.b) / 3f; waterLum /= pw.Length; }

        Color mean = Color.black;
        foreach (Color px in pa) mean += px;
        mean /= pa.Length;
        Color[] blur = WrapBlur(WrapBlur(pa, aw, ah, GrainBlur), aw, ah, GrainBlur);
        var grain = new Color[pa.Length];
        for (int i = 0; i < pa.Length; i++) grain[i] = pa[i] - blur[i];

        Vector2 hearth = new(BunkerLayout.HearthPosition.x, BunkerLayout.HearthPosition.z);
        Vector2 gatePool = new(BunkerDressPlan.GateVisual.x, BunkerDressPlan.GateVisual.z - 2.3f);
        Rect mat = BunkerLayout.MatRect;

        // 느린 값 — 4칸 격자
        const int G = 4;
        int lw = w / G + 2, lh = h / G + 2;
        int n = lw * lh;
        var fWarm = new float[n]; var fTone = new float[n]; var fMixA = new float[n]; var fMixB = new float[n]; var fRootMix = new float[n];
        var fPath = new float[n]; var fDamp = new float[n]; var fRoot = new float[n]; var fShade = new float[n]; var fLip = new float[n];
        var fGlow = new float[n]; var fRoom = new float[n]; var fWater = new float[n];
        var fMoss = new float[n]; var fLine = new float[n]; var fWet = new float[n]; var fPeb = new float[n];
        var fPacked = new float[n]; var fWorn = new float[n];
        Vector2 spawnP = new(BunkerLayout.Spawn.x, BunkerLayout.Spawn.z);
        for (int j = 0; j < lh; j++)
        for (int i = 0; i < lw; i++)
        {
            float px = (i * G + 0.5f) / ppm - halfW, pz = (j * G + 0.5f) / ppm - halfD;
            var p = new Vector2(px, pz);
            int k = j * lw + i;
            float room = BunkerHollow.RoomSd(p), block = BunkerHollow.BlockSd(p);
            fRoom[k] = room;
            fWarm[k] = Fbm(px, pz, 0.045f, 21f, 3);
            fTone[k] = 0.8f + 0.34f * Fbm(px, pz, 0.14f, 31f, 3);   // 큰 흐름의 얼룩을 조금 더 (가운데가 밋밋한 갈색 판으로 보이지 않게, 2026-11-25)
            fMixA[k] = Smooth(0.3f, 0.7f, N(px, pz, 0.08f, 51f));
            fMixB[k] = Smooth(0.3f, 0.7f, N(px, pz, 0.08f, 52f));
            fRootMix[k] = Smooth(0.35f, 0.65f, N(px, pz, 0.1f, 83f));

            // 물 — 샘 웅덩이 · 물줄기
            float sq = BunkerHollow.SpringQ(p) + (N(px, pz, 0.9f, 4f) - 0.5f) * 0.2f;
            float td = BunkerHollow.TrickleDistance(p) + (N(px, pz, 0.9f, 21f) - 0.5f) * 0.15f;
            fWater[k] = sq < 1f ? Mathf.Clamp01(1f - sq) : td < TrickleWidth ? 0.4f : -1f;   // 물 깊이 (음수 = 물 아님)
            fWet[k] = fWater[k] >= 0f ? 0f : Mathf.Max(Smooth(1.4f, 1.0f, sq), Smooth(TrickleWidth + 0.35f, TrickleWidth, td));   // 물가 젖은 돌 · 흙

            // 길 — 잔 비틀기로 가장자리가 해진다
            float wx = px + (Fbm(px, pz, 0.35f, 73f, 2) - 0.5f) * 0.9f, wz = pz + (Fbm(px, pz, 0.35f, 74f, 2) - 0.5f) * 0.9f;
            float road = BunkerHollow.PathDistance(new Vector2(wx, wz));
            float path = Smooth(1.1f + 1.2f, 1.1f - 0.4f, road + (Fbm(px, pz, 0.5f, 72f, 2) - 0.5f) * 0.9f);
            if (fWater[k] >= 0f) path = 0f;
            fPath[k] = path;

            // 가운데 낮은 단 (그림만)
            float basin = (new Vector2(px / 12f, (pz + 1.5f) / 7.2f).magnitude - 1f) * 7.2f + (Fbm(px, pz, 0.25f, 9f, 2) - 0.5f) * 1.6f;
            float lower = Smooth(0.4f, -0.6f, basin);
            float lip = Smooth(0.55f, 0f, Mathf.Abs(basin)) * (1f - Smooth(2.6f, 1.6f, road));
            fLip[k] = pz > -1.5f ? -lip * 0.45f : lip * 0.18f;   // 북쪽 턱 그늘 · 남쪽 입술

            // 젖은 흙 — 큰 얼룩 · 낮은 단 · 샘 둘레(A-a 로 넓게) · 물줄기 둘레
            float damp = Mathf.Max(Smooth(0.6f, 0.8f, Fbm(px, pz, 0.1f, 61f, 4)), lower * 0.55f);
            Vector2 s = new(BunkerLayout.SpringPosition.x, BunkerLayout.SpringPosition.z);
            damp = Mathf.Max(damp, Smooth(3.5f * SpringDamp, 0.5f, new Vector2((px - s.x) / 1.3f, pz - s.y).magnitude - 2f));
            damp = Mathf.Max(damp, Smooth(1.6f, 0.3f, td) * 0.8f);
            fDamp[k] = damp * (1f - path * 0.5f);

            // 뿌리 — 굴 벽 · 막이 둘레
            float din = -room;
            float reach = RootReach * (0.5f + Fbm(px, pz, 0.09f, 81f, 3));
            float fingers = Smooth(0.55f, 0.8f, N(px, pz, 0.45f, 82f)) * Smooth(reach * 2.4f, reach, din);
            float root = Mathf.Max(Smooth(reach, reach * 0.2f, din), fingers * 0.75f) * 0.9f;
            root = Mathf.Max(root, Smooth(1.1f, -0.1f, block) * 0.85f);
            fRoot[k] = root * (1f - path * 0.6f);

            // 이끼 — 뿌리 기둥 · 고목 밑동 둘레, 벽가 그늘에 띄엄띄엄 (2026-11-25)
            fMoss[k] = Mathf.Max(Smooth(3.2f, 0.3f, block) * Smooth(0.3f, 0.6f, N(px, pz, 0.55f, 201f)),
                                 Smooth(2.2f, 0.6f, din) * Smooth(0.55f, 0.75f, N(px, pz, 0.5f, 202f)) * 0.7f) * (1f - path);
            // 얕은 뿌리 줄 · 자갈 — 길 밖 너른 바닥에 드문드문 (벽 · 막이 바로 곁은 뿌리 그림이 이미 덮는다)
            fLine[k] = Smooth(0.64f, 0.8f, N(px, pz, 0.11f, 211f)) * (1f - Smooth(0.25f, 0.6f, path)) * Smooth(0.8f, 2.2f, din) * Smooth(0.3f, 1.2f, block);
            fPeb[k] = (1f - Smooth(0.3f, 0.8f, path)) * Smooth(0.3f, 1.0f, din) * (0.4f + 0.6f * N(px, pz, 0.2f, 221f));
            // 큰 얼룩 (2026-11-25 · 가운데가 빈 갈색 벌판으로 보이지 않게) — 어둡게 다져진 흙 덩이 · 화로 · 스폰 둘레 밝게 닳은 땅 · 젖은 자리
            fPacked[k] = Smooth(0.56f, 0.76f, Fbm(px, pz, 0.075f, 231f, 3)) * (1f - path * 0.7f);
            fWorn[k] = Mathf.Max(Mathf.Exp(-(p - hearth).sqrMagnitude / (2f * 2.4f * 2.4f)), Mathf.Exp(-(p - spawnP).sqrMagnitude / (2f * 2.2f * 2.2f)) * 0.8f)
                       * (0.7f + 0.3f * N(px, pz, 0.6f, 232f));
            fDamp[k] = Mathf.Max(fDamp[k], Smooth(0.7f, 0.84f, Fbm(px, pz, 0.16f, 233f, 3)) * 0.8f * (1f - path));

            // 어둠 — 굴 벽 쪽 · 막이 밑동
            fShade[k] = (0.76f + 0.24f * Smooth(0f, 3.0f, din + (N(px, pz, 0.3f, 91f) - 0.5f) * 1.0f)) * (0.8f + 0.2f * Smooth(0f, 1.4f, block));   // 벽가가 검게 꺼지지 않게 (2026-11-25)

            // 구운 불빛 — 화로(크게) · 매단 등잔(작게)
            float glow = HearthGlow * Mathf.Exp(-(p - hearth).sqrMagnitude / (2f * 2.6f * 2.6f));
            foreach (Vector2 l in BunkerDressPlan.Lamps)
                glow += LampGlow * Mathf.Exp(-(p - l).sqrMagnitude / (2f * LampSpread * LampSpread));
            // 돌문 앞 — 석등 둘 + 문 앞 넓은 불빛 웅덩이 (2026-11-25)
            foreach (Vector2 l in BunkerDressPlan.GateLanterns)
                glow += GateLanternGlow * Mathf.Exp(-(p - l).sqrMagnitude / (2f * 1.5f * 1.5f));
            glow += GatePoolGlow * Mathf.Exp(-(p - gatePool).sqrMagnitude / (2f * 2.0f * 2.0f));
            fGlow[k] = glow;
        }

        float S(float[] f, int x, int y)
        {
            float fx = x / (float)G, fy = y / (float)G;
            int i0 = Mathf.Min((int)fx, lw - 2), j0 = Mathf.Min((int)fy, lh - 2);
            float tx = fx - i0, ty = fy - j0;
            return Mathf.Lerp(Mathf.Lerp(f[j0 * lw + i0], f[j0 * lw + i0 + 1], tx), Mathf.Lerp(f[(j0 + 1) * lw + i0], f[(j0 + 1) * lw + i0 + 1], tx), ty);
        }

        // 굴 밖 벽면 띠 — 열마다 아래(남)에서 마지막으로 본 굴 안 칸까지의 거리. 굴 바로 북쪽 띠가 카메라에 보이는 벽면이다.
        int faceRows = Mathf.RoundToInt(FaceMeters * ppm);
        var face = new float[w * h];
        for (int x = 0; x < w; x++)
        {
            int since = 9999;
            for (int y = 0; y < h; y++)
            {
                float rs = S(fRoom, x, y);
                if (Mathf.Abs(rs) < 0.4f) rs = BunkerHollow.RoomSd(new Vector2(x / ppm - halfW, y / ppm - halfD));   // 굴 가장자리는 화소마다 — 굵은 격자 계단 없이 (2026-11-25)
                bool inside = rs < 0f;
                since = inside ? 0 : since + 1;
                face[y * w + x] = inside ? -1f : Mathf.Clamp01(1f - since / (float)faceRows);
            }
        }

        var warm = new Color(1.06f, 0.98f, 0.90f); var cool = new Color(0.88f, 0.88f, 0.90f);
        var outPx = new Color32[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float px = x / ppm - halfW, pz = y / ppm - halfD;
            Color r1 = pb[((y + 37) % bh) * bw + (x + 53) % bw];
            Color r2 = pb[((x + 11) % bh) * bw + (y + 77) % bw];
            Color rootC = Color.Lerp(r1, r2, S(fRootMix, x, y));
            Color c;
            float fc = face[y * w + x];
            if (fc >= 0f)
            {
                // 굴 밖 — 뿌리벽 (벽면 띠는 밝게, 그 위는 어둠)
                c = rootC * FaceLift * (0.55f + 0.45f * fc);   // 굴 밖 — 3D 흙벽 · 흙 지붕 아래로 잠기되, 폰에서 검게 꺼지지 않게 (2026-11-25)
                float fg = S(fGlow, x, y) * fc;
                c *= new Color(1f + fg * GlowColor.r, 1f + fg * GlowColor.g, 1f + fg * GlowColor.b);
            }
            else
            {
                float path = S(fPath, x, y), damp = S(fDamp, x, y), root = S(fRoot, x, y);
                Color col = mean * Color.Lerp(cool, warm, S(fWarm, x, y)) * S(fTone, x, y);
                col *= new Color(1f - damp * 0.30f, 1f - damp * 0.28f, 1f - damp * 0.22f);
                col *= new Color(1f + path * 0.22f * PathStrength, 1f + path * 0.18f * PathStrength, 1f + path * 0.11f * PathStrength);
                col *= 1f - 0.5f * path * (1f - path) * TrailEdge;   // 밟혀 다져진 길 가장자리 — 살짝 어두운 띠

                Color g1 = grain[(y % ah) * aw + x % aw];
                Color g2 = grain[((x + 61) % ah) * aw + (y + 23) % aw];
                Color g3 = grain[((y + 90) % ah) * aw + (aw - 1 - (x + 37) % aw)];
                Color detail = Color.Lerp(Color.Lerp(g1, g2, S(fMixA, x, y)), g3, S(fMixB, x, y) * 0.5f);
                c = col + detail * (GrainAmount * (1f - 0.5f * path - 0.3f * damp));

                float lip = S(fLip, x, y);
                c *= 1f + lip;
                float packed = S(fPacked, x, y), worn = S(fWorn, x, y);
                c *= new Color(1f - packed * 0.22f, 1f - packed * 0.22f, 1f - packed * 0.18f);
                c = Color.Lerp(c, c * new Color(1.16f, 1.1f, 1.02f), worn);

                // 화로 · 멍석 (A-d) — 땅 위에 굽는다
                float dh = Vector2.Distance(new Vector2(px, pz), hearth);
                if (dh < HearthRadius)
                {
                    c = dh > HearthRadius * 0.68f
                        ? (N(px, pz, 3.5f, 111f) > 0.45f ? new Color(0.47f, 0.43f, 0.39f) * (0.8f + 0.3f * N(px, pz, 2f, 112f)) : new Color(0.27f, 0.24f, 0.22f))
                        : new Color(0.24f, 0.12f, 0.08f) + new Color(0.78f, 0.35f, 0.12f) * Smooth(0.45f, 0.8f, N(px, pz, 4f, 113f));
                }
                else if (mat.Contains(new Vector2(px, pz)))
                {
                    int u = (((x + y) / 3) % 2) ^ (((x - y + 9999) / 3) % 2);
                    Color straw = new Color(0.59f, 0.48f, 0.31f) * (0.88f + 0.12f * u) * (0.92f + 0.16f * N(px, pz, 0.8f, 101f));
                    bool border = px < mat.xMin + 0.16f || px > mat.xMax - 0.16f || pz < mat.yMin + 0.16f || pz > mat.yMax - 0.16f;
                    c = border ? straw * 0.7f : straw;
                }

                c = Color.Lerp(c, rootC * 0.9f, root);

                // 이끼 — 어두운 올리브 얼룩 (잔결은 남긴다)
                float moss = S(fMoss, x, y);
                if (moss > 0.01f) c = Color.Lerp(c, MossColor * (0.85f + 0.3f * N(px, pz, 2.5f, 203f)), moss * 0.72f);

                // 얕은 뿌리 줄 — 땅을 뚫고 지나는 가는 뿌리: 가운데 뿌리 빛, 북쪽 가장자리 밝게, 남쪽(카메라 쪽)에 그늘
                float lm = S(fLine, x, y);
                if (lm > 0.02f && N(px, pz, 1.1f, 213f) > 0.42f)   // 군데군데 끊겨 땅속으로 들어간다 (철사처럼 이어지지 않게)
                {
                    float w2 = 0.015f + 0.016f * lm, step = 1f / ppm;
                    bool On(float zz) => Mathf.Abs(Mathf.PerlinNoise(px * 0.62f + 311f, zz * 0.62f + 97f) - 0.5f) < w2;
                    if (On(pz)) c = Color.Lerp(c, RootLine, 0.85f);
                    else if (On(pz + step)) c *= 0.62f;
                    else if (On(pz - step)) c = Color.Lerp(c, RootLine * 1.45f, 0.5f);
                }

                // 자갈 — 0.3m 칸마다 드물게 한 알 (밝은 윗면 · 남쪽 그늘)
                float pm = S(fPeb, x, y);
                if (pm > 0.05f)
                {
                    int gx = Mathf.FloorToInt(px / 0.3f), gz = Mathf.FloorToInt(pz / 0.3f);
                    float h0 = Hash01(gx, gz, 1);
                    if (h0 < PebbleChance * pm)
                    {
                        float cx = (gx + 0.2f + 0.6f * Hash01(gx, gz, 2)) * 0.3f, cz = (gz + 0.2f + 0.6f * Hash01(gx, gz, 3)) * 0.3f;
                        float r = (1.0f + 1.0f * Hash01(gx, gz, 4)) / ppm;
                        float dx = px - cx, dz = pz - cz, d = Mathf.Sqrt(dx * dx + dz * dz * 1.4f);
                        if (d < r) c = Color.Lerp(c, Color.Lerp(PebbleColor * (0.8f + 0.3f * Hash01(gx, gz, 5)), PebbleColor * 1.25f, Mathf.Clamp01(dz / r * 0.8f + 0.3f)), 0.75f);
                        else if (d < r + 1.0f / ppm && dz < 0f) c *= 0.8f;
                    }
                }

                // 물가 젖은 돌 · 흙 — 어둡고 살짝 차갑게
                float wet = S(fWet, x, y);
                c *= new Color(1f - wet * 0.42f, 1f - wet * 0.38f, 1f - wet * 0.32f);

                c *= S(fShade, x, y);

                // 물 — 샘 웅덩이(가운데 깊고 어둡게) · 물줄기
                // 물 — 물가 가까이는 화소마다 다시 재어 매끈한 물가(굵은 격자 계단이 보이지 않게), 한 화소 남짓 부드럽게 섞는다
                float wd = S(fWater, x, y), shore = wd >= 0f ? 1f : 0f;
                if (S(fWet, x, y) > 0.02f || wd > -0.99f)
                {
                    var pp = new Vector2(px, pz);
                    float sqf = BunkerHollow.SpringQ(pp) + (N(px, pz, 0.9f, 4f) - 0.5f) * 0.2f;
                    float tdf = BunkerHollow.TrickleDistance(pp) + (N(px, pz, 0.9f, 21f) - 0.5f) * 0.15f;
                    float inPool = Smooth(-0.02f, 0.03f, 1f - sqf), inTrickle = Smooth(0.03f, -0.02f, tdf - TrickleWidth);
                    shore = Mathf.Max(inPool, inTrickle);
                    wd = Mathf.Max(Mathf.Clamp01(1f - sqf), inTrickle * 0.4f);
                }
                if (shore > 0f)
                {
                    Color ground = c;
                    // 깊은 청록 물 — 굴의 따뜻하고 어두운 빛깔에 맞춘다(원색 파랑 대신, 2026-11-25): 가운데 깊고 어둡게 · 물결 결은 은은하게 ·
                    // 가장자리는 젖은 어두운 돌로 · 등잔 · 화로 불빛이 따뜻하게 비친다
                    Color tx = pw != null ? pw[(y % water.height) * water.width + x % water.width] : mean;
                    float lum = (tx.r + tx.g + tx.b) / 3f - waterLum;
                    Color cw = Color.Lerp(WaterShallow, WaterDeep, Mathf.Clamp01(wd * 1.3f));
                    cw += WaterRipple * Mathf.Clamp01(lum * 2.4f);
                    cw = Color.Lerp(cw, WetStone, Smooth(0.18f, 0.02f, wd) * 0.85f);
                    float gw = S(fGlow, x, y);
                    cw += WaterReflect * gw * (0.3f + 0.7f * Mathf.Clamp01(lum * 3f + 0.35f));
                    c = Color.Lerp(ground, cw, shore);
                }

                float glow = S(fGlow, x, y);
                c *= new Color(1f + glow * GlowColor.r, 1f + glow * GlowColor.g, 1f + glow * GlowColor.b);
            }

            float grey = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            c = Color.Lerp(new Color(grey, grey, grey), c, Saturation) * Brightness;
            c.a = 1f;
            outPx[y * w + x] = c;
        }

        texture = new Texture2D(w, h, TextureFormat.RGBA32, false, false)
        {
            name = "BunkerFloorBlend",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
        texture.SetPixels32(outPx);
        texture.Apply(false, false);   // 확인용으로 다시 읽을 수 있게 둔다
        return Size(texture, out widthM, out depthM);
    }

    /// <summary>굴 바닥 손잡이 (A-a) — 잔결 세기 · 길 밝기 · 샘 둘레 젖은 흙 폭 · 뿌리 뻗는 거리(m) · 벽면 띠 높이(m).</summary>
    public static float GrainAmount = 0.62f, PathStrength = 1.45f, SpringDamp = 1.45f, RootReach = 2.6f, FaceMeters = 1.9f;

    /// <summary>A-d — 화로 반지름(m) · 물줄기 반폭(m).</summary>
    public static float HearthRadius = 0.75f, TrickleWidth = 0.32f;

    /// <summary>구운 불빛 — 화로 · 매단 등잔 세기, 색마다 더하는 양.</summary>
    public static float HearthGlow = 0.9f, LampGlow = 0.34f, LampSpread = 2.4f, GateLanternGlow = 0.8f, GatePoolGlow = 0.7f;

    /// <summary>
    /// 2026-11-25 · 폰에서 굴이 어둡다 · 가운데가 밋밋하다 · 샘이 너무 파랗다 — 벽면 띠 밝기 · 밟힌 길 가장자리 · 이끼 · 얕은 뿌리 줄 · 자갈 · 물빛.
    /// </summary>
    public static float FaceLift = 0.46f, TrailEdge = 0.35f, PebbleChance = 0.07f;
    public static Color MossColor = new(0.24f, 0.29f, 0.13f), RootLine = new(0.3f, 0.2f, 0.13f), PebbleColor = new(0.38f, 0.35f, 0.31f);
    public static Color WaterDeep = new(0.04f, 0.09f, 0.085f), WaterShallow = new(0.12f, 0.205f, 0.185f), WaterRipple = new(0.18f, 0.25f, 0.21f),
                        WetStone = new(0.1f, 0.088f, 0.078f), WaterReflect = new(0.55f, 0.3f, 0.1f);

    private static float Hash01(int a, int b, int c)
    {
        unchecked
        {
            uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ (uint)(c * 83492791);
            h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
            return (h & 0xFFFFFF) / 16777216f;
        }
    }
    public static Color GlowColor = new(0.45f, 0.28f, 0.1f);

    private const int GrainBlur = 4;

    /// <summary>Perlin 을 0~1 에 고르게 펴서 (Unity Perlin 은 0.5 둘레에 몰린다).</summary>
    private static float N(float x, float z, float freq, float seed)
        => Mathf.Clamp01((Mathf.PerlinNoise(x * freq + seed, z * freq + seed * 0.37f) - 0.5f) * 1.8f + 0.5f);

    private static float Fbm(float x, float z, float freq, float seed, int octaves)
    {
        float s = 0f, amp = 1f, tot = 0f;
        for (int o = 0; o < octaves; o++, amp *= 0.5f, freq *= 2f)
        {
            s += (Mathf.PerlinNoise(x * freq + seed + o * 17.3f, z * freq + seed * 0.37f + o * 9.1f) - 0.5f) * amp;
            tot += amp;
        }
        return Mathf.Clamp01(s / tot * 2.2f + 0.5f);
    }

    /// <summary>e0 → e1 사이 부드러운 0→1 (e0 &gt; e1 이면 거꾸로).</summary>
    private static float Smooth(float e0, float e1, float x)
    {
        float t = Mathf.Clamp01((x - e0) / (e1 - e0));
        return t * t * (3f - 2f * t);
    }

    /// <summary>감싸는 상자 흐림 — 가로 · 세로 한 번씩.</summary>
    private static Color[] WrapBlur(Color[] src, int w, int h, int r)
    {
        var tmp = new Color[src.Length];
        var dst = new Color[src.Length];
        float n = r * 2 + 1;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            Color acc = Color.clear;
            for (int k = -r; k <= r; k++) acc += src[y * w + ((x + k) % w + w) % w];
            tmp[y * w + x] = acc / n;
        }
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            Color acc = Color.clear;
            for (int k = -r; k <= r; k++) acc += tmp[(((y + k) % h + h) % h) * w + x];
            dst[y * w + x] = acc / n;
        }
        return dst;
    }

    private static Texture2D Size(Texture2D tex, out float widthM, out float depthM)
    {
        widthM = tex.width / BuildingSprite.PixelsPerMeter;
        depthM = tex.height / BuildingSprite.PixelsPerMeter;
        return tex;
    }

    /// <summary>꼭짓점 (i, j) 의 땅 — 세계 위치는 방 남서 모서리에서 타일 크기 간격. j 가 커질수록 북쪽(화면 위).</summary>
    private static int[,] Terrain(int cx, int cz, float tileM)
    {
        float halfW = (cx - 1) * tileM * 0.5f, halfD = (cz - 1) * tileM * 0.5f;
        Vector2 depart = new(0f, -BunkerLayout.RoomDepth * 0.5f + 1f);
        Vector2 hub = new(0f, BunkerLayout.RoomDepth * 0.5f - 4f);
        Vector2 stash = new(BunkerLayout.StashPosition.x, BunkerLayout.StashPosition.z);
        Vector2 spring = new(BunkerLayout.SpringPosition.x, BunkerLayout.SpringPosition.z);
        Vector2 gate = new(0f, BunkerLayout.RoomDepth * 0.5f - 1f);
        (Vector2 a, Vector2 b)[] paths =
        {
            (depart, hub), (hub, gate),
            (new Vector2(stash.x, hub.y), new Vector2(spring.x, hub.y)),
            (new Vector2(stash.x, hub.y), stash), (new Vector2(spring.x, hub.y), spring),
        };
        const float pathHalf = 0.8f, clear = 1.6f;

        var v = new int[cx, cz];
        for (int i = 0; i < cx; i++)
            for (int j = 0; j < cz; j++)
            {
                var p = new Vector2(i * tileM - halfW, j * tileM - halfD);
                float d = float.MaxValue;
                foreach (var (a, b) in paths)
                    d = Mathf.Min(d, Distance(p, a, b));
                if (d <= pathHalf) { v[i, j] = Stone; continue; }
                if (d <= clear) { v[i, j] = Earth; continue; }

                float wall = Mathf.Min(halfW - Mathf.Abs(p.x), halfD - Mathf.Abs(p.y));
                float edge = Mathf.Clamp01(1f - wall / 4f);
                float noise = Mathf.PerlinNoise(p.x * 0.22f + 31.7f, p.y * 0.22f + 7.3f);
                v[i, j] = noise * 0.8f + edge * 0.45f > 0.62f ? Moss : Earth;
            }
        return v;
    }

    private static float Distance(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float k = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * k);
    }

    private static Material Material(Texture2D tex)
    {
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "BunkerFloor" };
            material.SetFloat("_Smoothness", 0f);
            material.SetColor("_BaseColor", Color.white);
        }
        material.SetTexture("_BaseMap", tex);
        material.SetTexture("_MainTex", tex);
        return material;
    }

    /// <summary>PixelLab 타일 한 벌 — 그림 + 메타데이터(타일마다 네 모서리 땅 · 그림 속 자리).</summary>
    private sealed class Sheet
    {
        private readonly Texture2D image;
        private readonly Dictionary<int, RectInt> tiles = new();
        public int TileSize { get; private set; }

        private Sheet(Texture2D image) => this.image = image;

        public static Sheet Load(string name)
        {
            var image = Resources.Load<Texture2D>($"{Folder}/{name}");
            var json = Resources.Load<TextAsset>($"{Folder}/{name}");
            if (image == null || json == null)
                return null;

            var meta = JsonUtility.FromJson<Meta>(json.text);
            var sheet = new Sheet(image);
            foreach (MetaTile tile in meta.tileset_data.tiles)
            {
                Box b = tile.bounding_box;
                // 메타데이터는 위에서부터 y, 텍스처는 아래에서부터.
                sheet.tiles[Key(tile.corners.NW == "upper", tile.corners.NE == "upper",
                                tile.corners.SW == "upper", tile.corners.SE == "upper")]
                    = new RectInt(b.x, image.height - b.y - b.height, b.width, b.height);
                sheet.TileSize = b.width;
            }
            return sheet.tiles.Count == 16 ? sheet : null;
        }

        public Color[] Tile(bool nw, bool ne, bool sw, bool se)
        {
            RectInt r = tiles[Key(nw, ne, sw, se)];
            return image.GetPixels(r.x, r.y, r.width, r.height);
        }

        private static int Key(bool nw, bool ne, bool sw, bool se) =>
            (nw ? 8 : 0) | (ne ? 4 : 0) | (sw ? 2 : 0) | (se ? 1 : 0);
    }

    [Serializable] private class Meta { public MetaData tileset_data; }
    [Serializable] private class MetaData { public MetaTile[] tiles; }
    [Serializable] private class MetaTile { public Corners corners; public Box bounding_box; }
    [Serializable] private class Corners { public string NW, NE, SW, SE; }
    [Serializable] private class Box { public int x, y, width, height; }
}
