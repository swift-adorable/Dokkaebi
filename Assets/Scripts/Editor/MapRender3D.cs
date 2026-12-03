using UnityEditor;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 【찍는 지도】 (결정 2-157 ⑦ · 2026-11-23 사용자 「그린 지도가 저품질 · 대충 만든 것 같다 — 진짜 지도처럼」)
/// 덕코프 지도는 「위에서 비춰 찍은 3D 장면」이다. 그래서 평면에 칠하지(MapPainter) 않고, 굽는 동안 잠깐 모형을 세워 실제로 찍는다.
///   · 땅 = 한 장의 큰 바닥 그림 — 풀은 여러 크기의 얼룩 · 흙길은 폭이 들쭉날쭉하고 가장자리가 해진 길 · 길가 흙 자국 · 숲 바닥은 어둡게
///     나무 밑동 둘레는 미리 어둡게(접지 그늘 — SSAO 대신. 굽는 카메라에만 SSAO 를 켜려면 렌더러 설정을 바꿔야 해서)
///   · 나무 = 울퉁불퉁한 공 몇 개로 만든 3D 갓 — 크기 · 빛깔이 제각각 · 북서 해 하나에 부드러운 그림자 · 하늘빛(위) 주변광
///     대숲은 가늘고 푸르게 · 바위는 각진 회색 돌 · 고목은 큰 한 그루 · 울타리는 덤불 줄
///   · 꾸밈 그림(덤불 · 풀 · 꽃 · 돌 · 통나무 · 장독 …)은 그 자리에 작은 입체로 — 빈 풀밭이 초록 판으로 보이지 않게(걸음은 막지 않는 것들만)
///   · 집 = 씬의 진짜 3D 집(LockedSite · ClosedHanok)을 같은 빛 · 그림자로 함께 찍는다 — 오려 붙인 네모 없음
///   · 가장자리 = 판 끝에 닿은 막힌 땅을 따라 걷는 땅에서 멀어질수록 검게 (네모 비네트 아님)
/// 2배로 찍어 줄인다. 만든 것은 Dispose 로 전부 지운다.
/// </summary>
public sealed partial class MapRender3D : System.IDisposable
{
    public const int Layer = MapDiorama.Layer;
    private const int GroundPpm = 8;   // 판이 커져(0장 약 530m) 10 이면 바닥 그림이 3천만 화소를 넘는다

    private readonly ChapterMap map;
    private readonly CountingRandom rnd;
    private readonly GameObject root;
    private readonly List<Object> owned = new();
    public MapPainter.Fields F { get; private set; }

    // ── 빛깔 (바탕빛 — 해 · 주변광을 받아 밝아진다) ─────────────────
    private static readonly Color GrassA = Hex(0x56632A), GrassB = Hex(0x6A7632), GrassDry = Hex(0x7A7238), GrassDeep = Hex(0x435226);
    private static readonly Color Dirt = Hex(0xA07A47), DirtLight = Hex(0xB08C5A), DirtDark = Hex(0x7C5F3B), Trampled = Hex(0x7F713C);   // 11-24 길이 지도에서 읽히게 조금 진하게
    private static readonly Color FloorA = Hex(0x2A3417), FloorB = Hex(0x36401C);
    private static readonly Color RockGround = Hex(0x6E6A58);
    private static readonly Color PaddyWater = Hex(0x587C8C), PaddyRice = Hex(0x6E8A3A), Bund = Hex(0xA48E5E);
    private static readonly Color WaterDeep = Hex(0x1E2D52), WaterShallow = Hex(0x3C5A80), Shore = Hex(0x9C9466);

    private static readonly Color[] Leaf =
    {
        Hex(0x7A8C48), Hex(0x85964C), Hex(0x6E8243), Hex(0x90A052), Hex(0x667A40), Hex(0x9AA858),
    };
    private static readonly Color[] BambooLeaf = { Hex(0x4B6E4A), Hex(0x547850), Hex(0x436444) };
    private static readonly Color[] Stone = { Hex(0x7A766A), Hex(0x6A675D), Hex(0x878274) };
    private static readonly Color HedgeLeaf = Hex(0x55693A);
    private static readonly Color OldLeaf = Hex(0x889A4C);

    private readonly Dictionary<Color, Builder> builders = new();
    /// <summary>결정 2-168 — 다시 지은 소품(한옥 결 · 도트 재질 한 장). Details 가 채운다.</summary>
    private readonly PropKit kit = new();

    /// <summary>옛 덩이 모양이 뽑던 배치 난수를 그대로 뽑아 버린다 — 모양을 바꿔도 뒤 소품 자리가 그대로.</summary>
    private void Burn(int n) { for (int i = 0; i < n; i++) rnd.NextDouble(); }

    public MapRender3D(ChapterMap map, List<(string sprite, Vector3 pos, float ppm)> cards)
    {
        this.map = map;
        rnd = new CountingRandom(7300 + map.Chapter);
        root = new GameObject("MapRender3D (bake)") { hideFlags = HideFlags.HideAndDontSave };

        int gw = MapRaster.WidthOf(map, GroundPpm), gh = MapRaster.HeightOf(map, GroundPpm);
        F = MapPainter.Measure(map, gw, gh, cards);
        PlanDetails();   // 해안선 · 흙마당 · 오솔길 · 밭 (MapRender3D.Details)

        Rect oldTree = Rect.zero;
        foreach (MapBlock b in map.Blocks)
            if (b.Kind == MapBlockKind.Tree)
                oldTree = new Rect(b.Center - new Vector2(b.Size.x, b.Size.z) * 0.5f, new Vector2(b.Size.x, b.Size.z));

        var contact = new List<(Vector2 c, float r)>();
        int trees = 0;
        foreach (MapPainter.Crown cr in F.Crowns)
        {
            if (oldTree.width > 0f && oldTree.Contains(cr.C) && cr.K == MapPainter.Kind.Forest) continue;
            if (Darkness(cr.C) > 0.97f || IsSea(cr.C)) continue;   // 검게 잠기는 곳 · 바다에는 세우지 않는다
            Tree(cr);
            contact.Add((cr.C, cr.R));
            trees++;
        }
        if (oldTree.width > 0f)
        {
            OldTree(oldTree.center, Mathf.Min(oldTree.width, oldTree.height) * 0.5f);
            contact.Add((oldTree.center, oldTree.width * 0.5f));
        }

        int props = 0;
        if (cards != null)
            foreach (var (sprite, pos, _) in cards)
                if (Prop(sprite, new Vector2(pos.x, pos.z))) props++;
        int details = Details();

        BuildGround(contact);
        foreach (Builder b in builders.Values)
            b.Flush(root.transform, owned);
        FlushKit();
        foreach (var fd in fields) Debug.Log($"[MapPhotoField] {fd.c.x:F1} {fd.c.y:F1} {fd.size.x:F1} {fd.size.y:F1} {(fd.alongX ? 1 : 0)}");
        Debug.Log($"[MapPhoto] 찍는 지도 — 나무 {trees}그루 · 꾸밈 {props}개 · 잔 디테일 {details}곳 · 밭 {fields.Count} · 바닥 {gw}×{gh}");
    }

    // ── 게임 판 소품 (결정 2-166 · 사용자 「지도에는 있는데 실제로 맵을 돌아보면 없는것들이 너무 많은데?」) ──
    //   지도 사진의 잔 디테일(다리 · 징검돌 · 갈대 · 나루와 배 · 길가 수레 · 장승 · 야영지 · 마을 살림 · 밭 울타리 · 볏단 · 바닷가 덤불 · 둑 돌)과
    //   논 · 밭 · 저수지 입체를 같은 코드 · 같은 씨앗으로 게임 장면에도 세운다 — 지도와 게임이 늘 같다.
    //   막지 않는 꾸밈이라 콜라이더는 없고(길찾기 · 걸음에 영향 없음), 메시 · 재질은 한 애셋에 묶어 저장한다.
    private readonly bool gameProps;

    private MapRender3D(ChapterMap map, bool gameProps)
    {
        this.map = map;
        this.gameProps = gameProps;
        rnd = new CountingRandom(7300 + map.Chapter);
        root = new GameObject("MapRender3D (game props)") { hideFlags = HideFlags.HideAndDontSave };
        int gw = MapRaster.WidthOf(map, GroundPpm), gh = MapRaster.HeightOf(map, GroundPpm);
        F = MapPainter.Measure(map, gw, gh, null);
        PlanDetails();
        Details();
    }

    /// <summary>
    /// 게임 장면에 지도와 같은 소품을 세운다 — 뿌리 「Props3D_Ch{n}」 · 메시와 재질은 assetPath 한 파일.
    /// 결정 2-168 — 소품은 한옥과 같은 셰이더(SeeThroughLit · 시야 어둠 · 비쳐 보이기)와 도트 재질 그림 한 장(Props3D_Atlas)으로.
    /// 재질 그림 아래 32줄은 단색 팔레트(호수 · 바다 물 낯). 재질은 둘(단단한 것 · 물), 메시는 64m 칸 × 무리(단단 · 잔 카드 · 물)마다 합친다.
    /// </summary>
    public static int BuildGameProps(UnityEngine.SceneManagement.Scene scene, ChapterMap map, string assetPath)
    {
        string rootName = $"Props3D_Ch{map.Chapter}";
        foreach (GameObject r in scene.GetRootGameObjects())
            if (r.name == rootName) Object.DestroyImmediate(r);
        AssetDatabase.DeleteAsset(assetPath);
        using var model = new MapRender3D(map, true);
        model.WriteWaterMask();   // 결정 2-180 — 걸음 · 길찾기가 물 낯과 같은 물을 막는다 (길찾기 굽기 전에 이 함수를 먼저 돌린다)

        Texture2D src = PropKit.LoadAtlas();
        var atlas = new Texture2D(PropKit.Atlas, PropKit.Atlas, TextureFormat.RGBA32, false) { name = $"Props3D_Ch{map.Chapter}_Atlas", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        atlas.SetPixels32(src.GetPixels32());
        Object.DestroyImmediate(src);
        var slots = new Dictionary<Color, Vector2>();
        Vector2 Slot(Color c)
        {
            c.a = 1f;
            if (slots.TryGetValue(c, out Vector2 uv)) return uv;
            int i = Mathf.Min(slots.Count, PropKit.Atlas * PropKit.Strip - 1);
            int x = i % PropKit.Atlas, y = i / PropKit.Atlas;
            atlas.SetPixel(x, y, c);
            return slots[c] = new Vector2((x + 0.5f) / PropKit.Atlas, (y + 0.5f) / PropKit.Atlas);
        }

        // 64m 칸마다 무리(0 단단 · 1 잔 카드 · 2 물)로 모은다
        const float Chunk = 64f;
        var acc = new Dictionary<(int, int, int), (List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t)>();
        void Put(int group, Vector3 a0, Vector3 a1, Vector3 a2, Vector3 n0, Vector3 n1, Vector3 n2, Vector2 u0, Vector2 u1, Vector2 u2)
        {
            Vector3 c = (a0 + a1 + a2) / 3f;
            var key = (Mathf.FloorToInt(c.x / Chunk), Mathf.FloorToInt(c.z / Chunk), group);
            if (!acc.TryGetValue(key, out var a)) acc[key] = a = (new List<Vector3>(), new List<Vector3>(), new List<Vector2>(), new List<int>());
            int o = a.v.Count;
            a.v.Add(a0); a.v.Add(a1); a.v.Add(a2); a.n.Add(n0); a.n.Add(n1); a.n.Add(n2); a.uv.Add(u0); a.uv.Add(u1); a.uv.Add(u2);
            a.t.Add(o); a.t.Add(o + 1); a.t.Add(o + 2);
        }
        // 옛 덩이 짓기(물 낯 · 남은 단색) — 팔레트 칸
        foreach (Builder b in model.AllBuilders())
        {
            Material sm = b.Material;
            int group = sm.HasProperty("_Smoothness") && sm.GetFloat("_Smoothness") > 0.6f ? 2 : 0;
            Vector2 uv = Slot(sm.HasProperty("_BaseColor") ? sm.GetColor("_BaseColor") : sm.color);
            foreach (Mesh m in b.Meshes())
            {
                Vector3[] mv = m.vertices; Vector3[] mn = m.normals; int[] mt = m.triangles;
                for (int i = 0; i < mt.Length; i += 3)
                    Put(group, mv[mt[i]], mv[mt[i + 1]], mv[mt[i + 2]], mn[mt[i]], mn[mt[i + 1]], mn[mt[i + 2]], uv, uv, uv);
            }
        }
        // 다시 지은 소품 — 세모가 칸마다 갈 때 원래 정점을 칸 안에서 나눠 쓴다 (면 하나의 네 점이 한 번씩만)
        int[] kitTris = new int[3];
        for (int g = 0; g < 3; g++)
        {
            PropKit.Buf kb = model.kit.Bufs[g];
            kitTris[g] = kb.T.Count / 3;
            var remap = new Dictionary<(int, int, int), int>();
            for (int i = 0; i < kb.T.Count; i += 3)
            {
                Vector3 c = (kb.V[kb.T[i]] + kb.V[kb.T[i + 1]] + kb.V[kb.T[i + 2]]) / 3f;
                var key = (Mathf.FloorToInt(c.x / Chunk), Mathf.FloorToInt(c.z / Chunk), g);
                if (!acc.TryGetValue(key, out var a)) acc[key] = a = (new List<Vector3>(), new List<Vector3>(), new List<Vector2>(), new List<int>());
                for (int j = 0; j < 3; j++)
                {
                    int si = kb.T[i + j];
                    var rk = (key.Item1, key.Item2, si);
                    if (!remap.TryGetValue(rk, out int dst))
                    {
                        dst = a.v.Count; remap[rk] = dst;
                        a.v.Add(kb.V[si]); a.n.Add(kb.N[si]); a.uv.Add(kb.UV[si]);
                    }
                    a.t.Add(dst);
                }
            }
        }
        atlas.Apply(false);

        var holder = new Mesh { name = $"Props3D_Ch{map.Chapter}" };   // 애셋 뿌리 — 런타임에도 읽히는 형(메시)으로
        AssetDatabase.CreateAsset(holder, assetPath);
        AssetDatabase.AddObjectToAsset(atlas, holder);
        Material solidMat = PropKit.SolidMaterial(atlas), waterMat = PropShowcase.WaterMaterial(atlas);
        AssetDatabase.AddObjectToAsset(solidMat, holder);
        AssetDatabase.AddObjectToAsset(waterMat, holder);

        var go = new GameObject(rootName);   // 정적 배칭 끔 — 이미 64m 칸으로 합쳤고, 줄인 정점 형식(snorm8 · half · 16비트 번호)을 Play 의 정적 배칭이 깨뜨려 화면이 하얗게 덮였다 (결정 2-168)
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
        int pieces = 0, tris = 0, badNormals = 0;
        var groupTris = new int[3];
        foreach (var kv in acc)
        {
            var (cx, cz, group) = kv.Key; var a = kv.Value;
            string gname = group == 0 ? "solid" : group == 1 ? "fine" : "water";
            var mesh = new Mesh { name = $"Props_{cx}_{cz}_{gname}", indexFormat = a.v.Count < 65000 ? IndexFormat.UInt16 : IndexFormat.UInt32 };
            // 정점 형식 — 자리 float32 · 법선 snorm8 · UV half · 정점 6.5만 아래면 16비트 번호 (애셋 · 폰 메모리 줄이기)
            mesh.SetVertexBufferParams(a.v.Count,
                new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Position, UnityEngine.Rendering.VertexAttributeFormat.Float32, 3),
                new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Normal, UnityEngine.Rendering.VertexAttributeFormat.SNorm8, 4),
                new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.TexCoord0, UnityEngine.Rendering.VertexAttributeFormat.Float16, 2));
            var verts = new PropVertex[a.v.Count];
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 nn = a.n[i];
                // 길이 0 · NaN 법선은 화면에서 NaN 화소가 되고, 블룸이 그것을 화면 가득 하얗게 번지게 했다 (결정 2-168 · Play 에서만 보였다)
                if (float.IsNaN(nn.x + nn.y + nn.z) || nn.sqrMagnitude < 0.25f) { nn = Vector3.up; badNormals++; }
                else nn.Normalize();
                verts[i] = new PropVertex { p = a.v[i], nx = (sbyte)Mathf.RoundToInt(Mathf.Clamp(nn.x, -1f, 1f) * 127f), ny = (sbyte)Mathf.RoundToInt(Mathf.Clamp(nn.y, -1f, 1f) * 127f), nz = (sbyte)Mathf.RoundToInt(Mathf.Clamp(nn.z, -1f, 1f) * 127f), nw = 0, u = Mathf.FloatToHalf(a.uv[i].x), v = Mathf.FloatToHalf(a.uv[i].y) };
            }
            mesh.SetVertexBufferData(verts, 0, 0, verts.Length);
            mesh.SetIndices(a.t, MeshTopology.Triangles, 0);
            mesh.RecalculateBounds();
            AssetDatabase.AddObjectToAsset(mesh, holder);
            var piece = new GameObject(mesh.name);
            piece.transform.SetParent(go.transform, false);
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = piece.AddComponent<MeshRenderer>();
            r.sharedMaterial = group == 2 ? waterMat : solidMat;
            r.shadowCastingMode = group == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = true;
            pieces++; tris += a.t.Count / 3; groupTris[group] += a.t.Count / 3;
        }
        var cardRoot = new GameObject("Sprites").transform;
        cardRoot.SetParent(go.transform, false);
        Mesh cardQuad = Object.Instantiate(BuildingSprite.Quad()); cardQuad.name = "PropCard";
        AssetDatabase.AddObjectToAsset(cardQuad, holder);
        var cardMats = new Dictionary<string, Material>();
        var shadowMeshes = new Dictionary<string, Mesh>();
        Material shadowMat = null;
        int cards = 0;
        Mesh cardQuadFlip = FlippedQuad(cardQuad); AssetDatabase.AddObjectToAsset(cardQuadFlip, holder);
        foreach (var (sprite, at, flip) in model.sprites)
        {
            if (!cardMats.TryGetValue(sprite, out Material cm))
            {
                Texture2D tex = Resources.Load<Texture2D>($"World/{sprite}");
                if (tex == null) { Debug.LogWarning($"[Props3D] 도트 그림 없음 World/{sprite}"); cardMats[sprite] = null; continue; }
                cm = new Material(BuildingSprite.Material()) { name = $"PropCard_{sprite}" };
                cm.SetTexture("_BaseMap", tex); cm.SetTexture("_MainTex", tex);
                AssetDatabase.AddObjectToAsset(cm, holder);
                cardMats[sprite] = cm;
            }
            if (cm == null) continue;
            Texture2D ct = (Texture2D)cm.GetTexture("_BaseMap");
            if (shadowMat == null) shadowMat = ShadowMaterialAsset();
            if (!shadowMeshes.TryGetValue(sprite, out Mesh sm))
            {
                sm = ContactShadow(ct.width, sprite);
                AssetDatabase.AddObjectToAsset(sm, holder);
                shadowMeshes[sprite] = sm;
            }
            Card(cardRoot, sprite, at, cm, flip ? cardQuadFlip : cardQuad, ct, sm, shadowMat);
            cards++;
        }
        EditorUtility.SetDirty(holder);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Props3D] {map.Chapter}장 도트 그림 소품 {cards}장");
        Debug.Log($"[Props3D] {map.Chapter}장 게임 소품 — 조각 {pieces}개 · 세모 {tris} (단단 {groupTris[0]} · 잔 카드 {groupTris[1]} · 물 {groupTris[2]}; 다시 지은 소품 {kitTris[0] + kitTris[1] + kitTris[2]}) · 재질 2 · 팔레트 빛깔 {slots.Count} · 고친 법선 {badNormals} → {assetPath}");
        return pieces;
    }

    // ── 도트 그림 소품 (결정 2-177 · 사용자 「도트 그림으로 바꿔」) ──
    //   수레 · 장승 · 장독대 · 장작 · 광주리 · 독 · 배 · 우물 · 볏가리는 3D 대신 나무 · 주인공과 같은 도트 그림(Resources/World) 한 장을
    //   카메라 쪽으로 세운다(LockedSite.WorldCard 와 같은 판 · 재질 · 1m = 23.5칸). 자리는 3D 때 그대로.
    private readonly List<(string sprite, Vector2 at, bool flip)> sprites = new();

    /// <summary>좌우를 뒤집은 판 (UV 만 뒤집는다 — 배를 잔교 방향에 맞출 때, 결정 2-179).</summary>
    private static Mesh FlippedQuad(Mesh q)
    {
        Mesh m = Object.Instantiate(q); m.name = q.name + "Flip";
        var uv = new List<Vector2>(); m.GetUVs(0, uv);
        for (int i = 0; i < uv.Count; i++) uv[i] = new Vector2(1f - uv[i].x, uv[i].y);
        m.SetUVs(0, uv);
        return m;
    }
    private void Sprite(string name, Vector2 at, bool flip = false)
    {
        // 결정 2-178 — 밭 이랑 위에는 세우지 않는다 (길가 장작이 밭 안에 놓였다). 난수를 쓰지 않는 거르기
        if (fieldId != null)
            foreach (Vector2 o in new[] { Vector2.zero, new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0f, 1f), new Vector2(0f, -1f) })
                if (fieldId[Idx(at + o)] >= 0) return;
        sprites.Add((name, at, flip));
    }

    /// <summary>
    /// 결정 2-178 — 바닥에 붙은 느낌(사용자 11-30 「떠 있거나 비스듬히 놓인 듯」): 그림 밑동에 납작한 타원 그늘.
    /// 그림 폭의 0.8배, 1m = 23.5칸 계단으로 딱 떨어진 가장자리(흐림 · 외곽선 없음) — 칸 줄마다 네모 하나.
    /// 그림(텍스처)을 굽지 않고 메시 + 빛깔 재질로만 (코드로 만든 그늘 그림은 화면에 그려지지 않았다).
    /// 화면과 나란하게 카메라 방향(CardTilt 의 y)으로 돌려 둔다.
    /// </summary>
    private static Mesh ContactShadow(int spriteW, string name)
    {
        float ppm = BuildingSprite.PixelsPerMeter;
        int w = Mathf.Max(8, Mathf.RoundToInt(spriteW * 0.8f)), h = Mathf.Max(4, Mathf.RoundToInt(w * 0.34f));
        var v = new List<Vector3>(); var t = new List<int>();
        void Ellipse(int ew, int eh)
        {
            for (int y = 0; y < eh; y++)
            {
                float dy = (y + 0.5f) / eh * 2f - 1f;
                int half = Mathf.RoundToInt(ew * 0.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - dy * dy)));
                if (half <= 0) continue;
                float z0 = (y - eh * 0.5f) / ppm, z1 = (y + 1 - eh * 0.5f) / ppm, x = half / ppm;
                int i = v.Count;
                v.Add(new Vector3(-x, 0f, z0)); v.Add(new Vector3(x, 0f, z0)); v.Add(new Vector3(-x, 0f, z1)); v.Add(new Vector3(x, 0f, z1));
                t.AddRange(new[] { i, i + 2, i + 1, i + 2, i + 3, i + 1 });
            }
        }
        Ellipse(w, h);   // 한 겹 · 불투명 (겹치면 같은 높이끼리 깜박인다)
        var m = new Mesh { name = $"PropShadow_{name}" };
        m.SetVertices(v); m.SetTriangles(t, 0);
        var nrm = new Vector3[v.Count]; for (int i = 0; i < nrm.Length; i++) nrm[i] = Vector3.up;
        m.normals = nrm; m.RecalculateBounds();
        return m;
    }

    /// <summary>
    /// 그늘 재질 — 바닥과 같은 빛 받는 불투명 재질(SeeThroughLit)에 짙은 흙빛 한 색. 따로 .mat 파일로 둔다.
    /// 반투명(Sprites/Default · URP Unlit)은 구워 둔 장면에서 끝내 그려지지 않았다(2026-11-30 점검 — 판 · 자리는 맞았고 불투명 재질은 그려졌다).
    /// </summary>
    private static Material ShadowMaterialAsset()
    {
        const string path = "Assets/Art/Props3D/PropShadow.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = ShadowMaterial();
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    private static Material ShadowMaterial()
    {
        var m = new Material(SeeThrough.LitShader()) { name = "PropShadow" };
        m.SetColor("_BaseColor", new Color(0.12f, 0.12f, 0.08f));
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0f);
        return m;
    }

    private static GameObject Card(Transform parent, string sprite, Vector2 at, Material mat, Mesh quad, Texture2D tex, Mesh shadow = null, Material shadowMat = null)
    {
        if (shadow != null && shadowMat != null)
        {
            var sh = new GameObject($"Shadow_{sprite}");
            sh.transform.SetParent(parent, false);
            float yaw = ArtCatalog.CardTilt.eulerAngles.y;
            Vector3 view = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;   // 카메라가 보는 땅 방향
            sh.transform.SetPositionAndRotation(new Vector3(at.x, 0.03f, at.y) + view * (shadow.bounds.size.z * 0.4f), Quaternion.Euler(0f, yaw, 0f));   // 타원 앞 가장자리가 밑동 조금 앞 — 나머지는 그림 뒤로 숨는다 (가운데를 밑동에 두니 그늘이 앞으로 떨어져 오히려 떠 보였다)
            sh.AddComponent<MeshFilter>().sharedMesh = shadow;
            var sr = sh.AddComponent<MeshRenderer>();
            sr.sharedMaterial = shadowMat;
            sr.shadowCastingMode = ShadowCastingMode.Off;
            sr.receiveShadows = false;
        }
        var card = new GameObject($"Prop_{sprite}");
        card.transform.SetParent(parent, false);
        card.transform.position = new Vector3(at.x, 0f, at.y) + ArtCatalog.CardFootOffset(sprite, BuildingSprite.PixelsPerMeter);   // 결정 2-181
        card.transform.rotation = ArtCatalog.CardTilt;
        float w = tex.width / BuildingSprite.PixelsPerMeter;
        card.transform.localScale = new Vector3(w, w * tex.height / tex.width, 1f);
        card.AddComponent<MeshFilter>().sharedMesh = quad;
        var r = card.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.On;
        return card;
    }

    /// <summary>매끈한 3D 시안용 — 둑 줄(시작 · 끝 · 물 바깥 쪽)을 모아 둔다 (지형이 둑을 쌓는다).</summary>
    internal static readonly List<(Vector2 a, Vector2 b, Vector2 nrm)> TrialDamRuns = new();

    /// <summary>
    /// 매끈한 3D 시안용 — 게임 소품을 굽지 않고 메시로만 (다시 지은 소품 단단 · 잔 카드 · 물 + 옛 짓기의 물 낯).
    /// 둑은 빼고 민물 낯은 lakeY 로. 돌려준 메시는 부른 쪽이 지운다.
    /// </summary>
    internal static (Mesh solid, Mesh fine, Mesh water) TrialKit(ChapterMap map, float lakeY)
    {
        TrialNoDams = true; TrialLakeY = lakeY; TrialDamRuns.Clear();
        try
        {
            using var model = new MapRender3D(map, true);
            Mesh solid = model.kit.ToMesh(PropKit.G.Solid, "TrialSolid"), fine = model.kit.ToMesh(PropKit.G.Fine, "TrialFine");
            var combine = new List<CombineInstance>();
            Mesh kitWater = model.kit.ToMesh(PropKit.G.Water, "TrialKitWater");
            if (kitWater != null) combine.Add(new CombineInstance { mesh = kitWater, transform = Matrix4x4.identity });
            foreach (Builder b in model.AllBuilders())
            {
                Material sm = b.Material;
                if (!(sm.HasProperty("_Smoothness") && sm.GetFloat("_Smoothness") > 0.6f)) continue;
                Color bc = sm.HasProperty("_BaseColor") ? sm.GetColor("_BaseColor") : sm.color;
                if (!IsFreshWaterColor(bc)) continue;   // 민물만 (바다 띠는 뺀다)
                foreach (Mesh m in b.Meshes()) combine.Add(new CombineInstance { mesh = Object.Instantiate(m), transform = Matrix4x4.identity });
            }
            var water = new Mesh { name = "TrialWater", indexFormat = IndexFormat.UInt32 };
            water.CombineMeshes(combine.ToArray(), true, false);
            foreach (var ci in combine) Object.DestroyImmediate(ci.mesh);
            return (solid, fine, water);
        }
        finally { TrialNoDams = false; TrialLakeY = float.NaN; }
    }

    /// <summary>배치 난수를 몇 번 뽑았는지 센다 — 소품 모양을 바꿔도 배치(난수 차례)가 그대로인지 확인 (결정 2-168).</summary>
    public sealed class CountingRandom : System.Random
    {
        public long Count;
        public CountingRandom(int seed) : base(seed) { }
        public override int Next() { Count++; return base.Next(); }
        public override int Next(int maxValue) { Count++; return base.Next(maxValue); }
        public override int Next(int minValue, int maxValue) { Count++; return base.Next(minValue, maxValue); }
        public override double NextDouble() { Count++; return base.NextDouble(); }
    }

    /// <summary>【개발용】 게임 소품 배치만 돌려 난수 차례 · 자리 기록을 남긴다 (Temp/props_trace.txt) — 굽지 않는다.</summary>
    [MenuItem("Dokkaebi/Debug/0장 소품 배치 점검 (난수 차례)")]
    public static void ProbePlacement()
    {
        ChapterMap map = ZoneMapTable.Of(0);
        Trace.Clear(); TrisLog.Clear();
        using (var m = new MapRender3D(map, true)) { m.kit.CloseStats(); foreach (var kv in m.kit.Stats) TrisLog.Add($"salt {kv.Key} n {kv.Value.n} tris {kv.Value.tris}"); }
        System.IO.File.WriteAllLines("Temp/props_trace.txt", Trace);
        System.IO.File.WriteAllLines("Temp/props_tris.txt", TrisLog);
        Debug.Log($"[Props3D 점검] 기록 {Trace.Count}줄 → Temp/props_trace.txt");
    }

    public static readonly List<string> Trace = new();
    public static readonly List<string> TrisLog = new();

    private IEnumerable<Builder> AllBuilders() => builders.Values;

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct PropVertex { public Vector3 p; public sbyte nx, ny, nz, nw; public ushort u, v; }

    /// <summary>지도 사진용 — 다시 지은 소품을 찍는 장면에 세운다 (게임과 같은 메시 · 재질 그림).</summary>
    private void FlushKit()
    {
        Mesh flipQuad = null;
        foreach (var (sprite, at, flip) in sprites)
        {
            Texture2D tex = Resources.Load<Texture2D>($"World/{sprite}");
            if (tex == null) continue;
            var cm = new Material(BuildingSprite.Material()) { name = $"PropCard_{sprite}", hideFlags = HideFlags.HideAndDontSave };
            cm.SetTexture("_BaseMap", tex); cm.SetTexture("_MainTex", tex); owned.Add(cm);
            Mesh sm = ContactShadow(tex.width, sprite); sm.hideFlags = HideFlags.HideAndDontSave; owned.Add(sm);
            Material smat = ShadowMaterial(); smat.hideFlags = HideFlags.HideAndDontSave; owned.Add(smat);
            if (flip && flipQuad == null) { flipQuad = FlippedQuad(BuildingSprite.Quad()); flipQuad.hideFlags = HideFlags.HideAndDontSave; owned.Add(flipQuad); }
            GameObject c = Card(root.transform, sprite, at, cm, flip ? flipQuad : BuildingSprite.Quad(), tex, sm, smat);
            c.hideFlags = HideFlags.HideAndDontSave; c.layer = Layer;
        }
        Texture2D atlas = PropKit.LoadAtlas(); atlas.hideFlags = HideFlags.HideAndDontSave; owned.Add(atlas);
        Material solid = PropKit.SolidMaterial(atlas); solid.hideFlags = HideFlags.HideAndDontSave; owned.Add(solid);
        Material water = PropShowcase.WaterMaterial(atlas); water.hideFlags = HideFlags.HideAndDontSave; owned.Add(water);
        foreach (PropKit.G g in new[] { PropKit.G.Solid, PropKit.G.Fine, PropKit.G.Water })
        {
            Mesh m = kit.ToMesh(g, "Kit" + g);
            if (m == null) continue;
            m.hideFlags = HideFlags.HideAndDontSave; owned.Add(m);
            var go = new GameObject("Kit" + g) { hideFlags = HideFlags.HideAndDontSave, layer = Layer };
            go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = g == PropKit.G.Water ? water : solid;
            r.shadowCastingMode = g == PropKit.G.Solid ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }
    }

    public void Dispose()
    {
        Object.DestroyImmediate(root);
        foreach (Object o in owned)
            if (o != null)
                Object.DestroyImmediate(o);
    }

    // ── 가장자리 어둠 ──────────────────────────────────────────────

    private float[] dark;   // 1m 칸 · 0 = 밝음 · 1 = 검정
    private int dw, dh;

    /// <summary>
    /// 판 끝에 닿은 막힌 땅(바깥)에서, 걷는 땅으로부터의 거리로 어둡기를 정한다. 판 안쪽에 갇힌 숲은 어둡히지 않는다.
    /// </summary>
    private void BuildDarkness()
    {
        dw = Mathf.CeilToInt(map.HalfSize.x * 2f); dh = Mathf.CeilToInt(map.HalfSize.y * 2f);
        var blocked = new bool[dw * dh];
        Rect zoneBox = map.Areas[0].Bounds;
        foreach (ZoneArea za in map.Areas)
            zoneBox = Rect.MinMaxRect(Mathf.Min(zoneBox.xMin, za.Bounds.xMin), Mathf.Min(zoneBox.yMin, za.Bounds.yMin), Mathf.Max(zoneBox.xMax, za.Bounds.xMax), Mathf.Max(zoneBox.yMax, za.Bounds.yMax));
        for (int y = 0; y < dh; y++)
            for (int x = 0; x < dw; x++)
            {
                var p = new Vector2(x + 0.5f - map.HalfSize.x, y + 0.5f - map.HalfSize.y);
                blocked[y * dw + x] = map.IsBlocked(new Vector3(p.x, 0f, p.y)) || !zoneBox.Contains(p);   // 구역 네모 밖(넓힌 숲 띠)은 냇물이 흘러도 바깥   // 결정 2-161 — 노이즈 섞인 그림 마당(F.Block)은 작은 덩어리 이음매에 가짜 빈틈이 생겨 어둠이 얼룩졌다. 맵 표 그대로 본다
            }
        // 판 끝에서 막힌 칸만 따라 번진다 = 바깥
        var outside = new bool[dw * dh];
        var q = new Queue<int>();
        for (int x = 0; x < dw; x++) { Seed(x, 0); Seed(x, dh - 1); }
        for (int y = 0; y < dh; y++) { Seed(0, y); Seed(dw - 1, y); }
        void Seed(int x, int y) { int i = y * dw + x; if (blocked[i] && !outside[i]) { outside[i] = true; q.Enqueue(i); } }
        while (q.Count > 0)
        {
            int i = q.Dequeue(), x = i % dw, y = i / dw;
            if (x > 0) Seed(x - 1, y);
            if (x < dw - 1) Seed(x + 1, y);
            if (y > 0) Seed(x, y - 1);
            if (y < dh - 1) Seed(x, y + 1);
        }
        // 바깥이 아닌 칸에서의 거리 (모따기 거리 두 번 훑기)
        var d = new float[dw * dh];
        for (int i = 0; i < d.Length; i++) d[i] = outside[i] ? 1e6f : 0f;
        const float D1 = 1f, D2 = 1.4142f;
        for (int y = 0; y < dh; y++)
            for (int x = 0; x < dw; x++)
            {
                int i = y * dw + x; float v = d[i];
                if (x > 0) v = Mathf.Min(v, d[i - 1] + D1);
                if (y > 0) v = Mathf.Min(v, d[i - dw] + D1);
                if (x > 0 && y > 0) v = Mathf.Min(v, d[i - dw - 1] + D2);
                if (x < dw - 1 && y > 0) v = Mathf.Min(v, d[i - dw + 1] + D2);
                d[i] = v;
            }
        for (int y = dh - 1; y >= 0; y--)
            for (int x = dw - 1; x >= 0; x--)
            {
                int i = y * dw + x; float v = d[i];
                if (x < dw - 1) v = Mathf.Min(v, d[i + 1] + D1);
                if (y < dh - 1) v = Mathf.Min(v, d[i + dw] + D1);
                if (x < dw - 1 && y < dh - 1) v = Mathf.Min(v, d[i + dw + 1] + D2);
                if (x > 0 && y < dh - 1) v = Mathf.Min(v, d[i + dw - 1] + D2);
                d[i] = v;
            }
        dark = new float[dw * dh];
        for (int y = 0; y < dh; y++)
            for (int x = 0; x < dw; x++)
            {
                int i = y * dw + x;
                float n = (Mathf.PerlinNoise(x * 0.03f + 13f, y * 0.03f + 77f) - 0.5f) * 6f;
                float a = seaDist != null
                    ? Ss(9f, 30f, seaDist[i] + n)   // 2026-11-24 — 해안선이 있으면 바닷가 얕은 물빛 띠를 보이고 멀리서 검게
                    : Ss(1f, 11f, d[i] + n * 0.4f);   // 2026-11-24 「모양을 너무 뭉겠잖아」 — 바닷가에서 짧게 잠겨 만 · 곶이 또렷하게   // 결정 2-161 — 판 끝에 닿은 숲은 걷는 땅에서 멀수록 끊김 없이 검게 (판 끝 거리로 자르던 것이 검은 얼룩을 남겼다)
                // 판 네모 끝(길목이 판 밖으로 나가는 곳)도 살짝 어둡게
                float edge = Mathf.Min(Mathf.Min(x, dw - 1 - x), Mathf.Min(y, dh - 1 - y));
                // 판 네모 끝 — 큰 노이즈로 흔들어 네모가 아니게 (걷는 땅이 판 끝까지 닿은 곳도 어둠에 잠기며 섬처럼)
                a = Mathf.Max(a, 1f - Ss(0f, 8f, edge));   // 판 네모 끝은 짧게만 (섬이 판을 채우니 넓게 깎으면 바닷가가 잠긴다)
                a = Mathf.Max(a, 1f - Ss(0f, 3f, edge));
                dark[i] = Mathf.Clamp01(a);
            }

        // 점검용 — 빨강 = 바깥 · 초록 = 어둡기
        var dbg = new Texture2D(dw, dh, TextureFormat.RGB24, false);
        var dp = new Color32[dw * dh];
        for (int i = 0; i < dp.Length; i++) dp[i] = new Color32((byte)(outside[i] ? 200 : 0), (byte)(dark[i] * 255f), (byte)(blocked[i] ? 120 : 0), 255);
        dbg.SetPixels32(dp); dbg.Apply(false);
        System.IO.File.WriteAllBytes("Temp/map_dark.png", dbg.EncodeToPNG());
        Object.DestroyImmediate(dbg);
    }

    /// <summary>월드 점의 어둡기 (0 ~ 1, 쌍선형).</summary>
    public float Darkness(Vector2 p)
    {
        if (dark == null) BuildDarkness();
        float fx = p.x + map.HalfSize.x - 0.5f, fy = p.y + map.HalfSize.y - 0.5f;
        int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, dw - 1), y0 = Mathf.Clamp(Mathf.FloorToInt(fy), 0, dh - 1);
        int x1 = Mathf.Min(x0 + 1, dw - 1), y1 = Mathf.Min(y0 + 1, dh - 1);
        float tx = Mathf.Clamp01(fx - x0), ty = Mathf.Clamp01(fy - y0);
        return Mathf.Lerp(Mathf.Lerp(dark[y0 * dw + x0], dark[y0 * dw + x1], tx), Mathf.Lerp(dark[y1 * dw + x0], dark[y1 * dw + x1], tx), ty);
    }

    /// <summary>찍은 그림에 가장자리 어둠을 입힌다 (검은 숲 바탕으로 잠긴다).</summary>
    public void ApplyDarkness(Color32[] px, int w, int h)
    {
        var deep = new Color(0.035f, 0.045f, 0.035f);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2((x + 0.5f) / w * map.HalfSize.x * 2f - map.HalfSize.x, (y + 0.5f) / h * map.HalfSize.y * 2f - map.HalfSize.y);
                float a = Darkness(p);
                if (a <= 0.001f) continue;
                int i = y * w + x;
                Color c = px[i];
                c = Color.Lerp(c, deep, a * a * (3f - 2f * a));
                px[i] = c;
            }
    }

    // ── 집터 마당 접지 그늘 ─────────────────────────────────────

    /// <summary>
    /// 【담 안쪽 그늘】 (결정 2-157 ⑧) — 집터 담 안쪽을 따라 마당에 1.6m 짜리 어두운 띠(접지 그늘)를 깐다. 마당 바로 위에 깔려
    /// 채 · 기단이 그 위를 덮으면 저절로 가려진다. 반투명 띠라 찍는 동안만 있다.
    /// </summary>
    public void YardShade(Rect site, float inset = 0.35f, float band = 1.6f, float strength = 0.5f)
    {
        var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
        const float Y = 0.05f;
        Rect a = Rect.MinMaxRect(site.xMin + inset, site.yMin + inset, site.xMax - inset, site.yMax - inset);
        Rect b = Rect.MinMaxRect(a.xMin + band, a.yMin + band, a.xMax - band, a.yMax - band);
        if (b.width <= 0f || b.height <= 0f) return;
        Vector3 P(float x, float z) => new(x, Y, z);
        var outer = new[] { P(a.xMin, a.yMin), P(a.xMax, a.yMin), P(a.xMax, a.yMax), P(a.xMin, a.yMax) };
        var inner = new[] { P(b.xMin, b.yMin), P(b.xMax, b.yMin), P(b.xMax, b.yMax), P(b.xMin, b.yMax) };
        var dark = new Color(0.05f, 0.04f, 0.03f, strength);
        var clear = new Color(0.05f, 0.04f, 0.03f, 0f);
        for (int k = 0; k < 4; k++)
        {
            int o = v.Count, n = (k + 1) % 4;
            v.Add(outer[k]); v.Add(outer[n]); v.Add(inner[n]); v.Add(inner[k]);
            c.Add(dark); c.Add(dark); c.Add(clear); c.Add(clear);
            t.AddRange(new[] { o, o + 2, o + 1, o, o + 3, o + 2 });   // 위에서 보이는 감김
        }
        var mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
        mesh.SetVertices(v); mesh.SetColors(c); mesh.SetTriangles(t, 0);
        mesh.RecalculateBounds();
        owned.Add(mesh);
        if (shadeMat == null)
        {
            shadeMat = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
            shadeMat.SetInt("_Cull", 0);
            owned.Add(shadeMat);
        }
        var go = new GameObject("YardShade") { hideFlags = HideFlags.HideAndDontSave, layer = Layer };
        go.transform.SetParent(root.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = shadeMat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    private Material shadeMat;

    // ── 땅 ────────────────────────────────────────────────────────

    private void BuildGround(List<(Vector2 c, float r)> contact)
    {
        int w = F.W, h = F.H;
        float ppm = F.Ppm;

        // 나무 밑 접지 그늘 (0 = 그늘 없음)
        var ao = new float[w * h];
        foreach (var (c, r) in contact)
        {
            float rr = r * 1.35f + 0.6f;
            int x0 = Mathf.Max(0, F.Px(c.x - rr)), x1 = Mathf.Min(w - 1, F.Px(c.x + rr));
            int y0 = Mathf.Max(0, F.Py(c.y - rr)), y1 = Mathf.Min(h - 1, F.Py(c.y + rr));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = (F.World(x, y) - c).magnitude / rr;
                    if (d >= 1f) continue;
                    float a = (1f - d * d) * 0.42f;
                    int i = y * w + x;
                    ao[i] = 1f - (1f - ao[i]) * (1f - a);
                }
        }
        // 집터 둘레 접지 그늘
        foreach (var (r, grow) in F.Patches)
        {
            Rect g = Rect.MinMaxRect(r.xMin - grow * 0.3f, r.yMin - grow * 0.3f, r.xMax + grow * 0.3f, r.yMax + grow * 0.3f);
            const float Band = 1.6f;
            for (int y = Mathf.Max(0, F.Py(g.yMin - Band)); y <= Mathf.Min(h - 1, F.Py(g.yMax + Band)); y++)
                for (int x = Mathf.Max(0, F.Px(g.xMin - Band)); x <= Mathf.Min(w - 1, F.Px(g.xMax + Band)); x++)
                {
                    Vector2 q = F.World(x, y);
                    float dx = Mathf.Max(g.xMin - q.x, q.x - g.xMax), dz = Mathf.Max(g.yMin - q.y, q.y - g.yMax);
                    float out_ = Mathf.Max(dx, dz);
                    if (out_ < 0f || out_ > Band) continue;
                    int i = y * w + x;
                    ao[i] = Mathf.Max(ao[i], (1f - out_ / Band) * 0.35f);
                }
        }

        var paddies = new List<MapBlock>();
        foreach (MapBlock mb in map.Blocks)
            if (mb.Kind == MapBlockKind.Paddy) paddies.Add(mb);

        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                Vector2 q = F.World(x, y);

                // 풀 — 큰 얼룩 · 중간 얼룩(마른 풀 · 짙은 풀) · 잔무늬
                float big = Fbm(q * 0.012f + new Vector2(7f, 19f), 3);
                float mid = Fbm(q * 0.035f + new Vector2(41f, 3f), 3);
                float fine = Mathf.PerlinNoise(q.x * 0.55f + 17f, q.y * 0.55f + 5f);
                float grain = Hash(x, y) - 0.5f;
                Color c = Color.Lerp(GrassA, GrassB, Ss(0.25f, 0.75f, big));
                c = Color.Lerp(c, GrassDry, Ss(0.55f, 0.75f, mid) * 0.7f);
                c = Color.Lerp(c, GrassDeep, Ss(0.45f, 0.25f, mid) * 0.6f);
                c *= 1f + (fine - 0.5f) * 0.10f + grain * 0.05f;

                // 흙길 · 공터 — 가장자리를 잔 노이즈로 해지게, 폭도 크게 들쭉날쭉
                float fray = (Mathf.PerlinNoise(q.x * 0.45f + 60f, q.y * 0.45f + 13f) - 0.5f) * 1.1f
                           + (Mathf.PerlinNoise(q.x * 1.6f + 9f, q.y * 1.6f + 31f) - 0.5f) * 0.45f
                           + (Mathf.PerlinNoise(q.x * 0.05f + 3f, q.y * 0.05f + 88f) - 0.5f) * 1.25f;   // 오솔길이 군데군데 끊기지 않게 조금 줄임
                float e = F.PathE[i] + fray;
                if (extraE != null) e = Mathf.Min(e, extraE[i] + fray * 0.55f);   // 마을 · 갈림길 흙마당 · 집 앞 오솔길 (해진 테)
                // 길가 흙 자국 (길에서 6m 안 · 얼룩이 높은 곳)
                if (F.PathE[i] < 6f)
                {
                    float patch = Mathf.PerlinNoise(q.x * 0.16f + 120f, q.y * 0.16f + 7f) + (Mathf.PerlinNoise(q.x * 0.8f, q.y * 0.8f) - 0.5f) * 0.25f;
                    float pe = (0.62f - patch) * 9f + Mathf.Max(0f, F.PathE[i]) * 1.3f;   // v5: 길가 둥근 흙 얼룩을 줄인다 (사용자 「길 중간에 동그랗게 … 이상해」)
                    e = Mathf.Min(e, pe);
                }
                // 길 바깥 1m 는 밟혀 누렇게
                if (e > 0f && e < 1.2f)
                    c = Color.Lerp(c, Trampled, (1f - e / 1.2f) * 0.62f);
                float pc = Mathf.Clamp01(0.5f - e * ppm * 0.5f);
                if (pc > 0f)
                {
                    float ruts = Mathf.PerlinNoise(q.x * 0.3f + 200f, q.y * 0.3f + 50f);
                    Color d = Color.Lerp(DirtDark, Dirt, Ss(0f, 1.4f, -e));
                    d = Color.Lerp(d, DirtLight, Ss(0.55f, 0.8f, ruts) * Ss(0.5f, 2f, -e));
                    d *= 1f + grain * 0.10f + (fine - 0.5f) * 0.08f;
                    // 흙 위 풀 몇 포기
                    if (Mathf.PerlinNoise(q.x * 1.3f + 7f, q.y * 1.3f + 99f) > 0.78f) d = Color.Lerp(d, GrassA, 0.45f);
                    c = Color.Lerp(c, d, pc);
                }

                // 물 — 깊은 곳 진하게 · 물가 얕게 · 그 밖에 모래빛 띠
                float we = F.Water[i] + (Mathf.PerlinNoise(q.x * 0.5f + 3f, q.y * 0.5f + 8f) - 0.5f) * 0.5f;
                if (we < 0.9f && we > 0f)
                    c = Color.Lerp(c, Shore, (1f - we / 0.9f) * 0.75f);
                float wc = Mathf.Clamp01(0.5f - we * ppm);
                if (wc > 0f)
                {
                    Color wcol = Color.Lerp(WaterShallow, WaterDeep, Ss(0f, 1.8f, -we));
                    wcol *= 1f + (Mathf.PerlinNoise(q.x * 0.2f + 30f, q.y * 0.9f) - 0.5f) * 0.12f;
                    if (pc > 0f) wcol = Color.Lerp(wcol, Color.Lerp(Dirt, WaterShallow, 0.55f), pc * 0.6f);   // 길이 건너는 여울
                    c = Color.Lerp(c, wcol, wc);
                }

                // 숲 바닥 · 바위 언덕
                float f = F.Block[i];
                if (f > -1.5f)
                {
                    bool rock = (MapPainter.Kind)F.Kind[i] == MapPainter.Kind.Rock;
                    Color floor = rock ? RockGround * (1f + (mid - 0.5f) * 0.2f) : Color.Lerp(FloorA, FloorB, mid);
                    c = Color.Lerp(c, floor, Ss(-0.3f, 1.6f, f) * (rock ? 0.9f : 0.85f));
                }

                // 논 (결정 2-162) — 물 댄 논에 모 줄, 둘레는 밝은 흙 논두렁
                foreach (MapBlock pb in paddies)
                {
                    // v5: 네모 칸이 아니라 모서리가 둥글고 논두렁이 살짝 굽은 배미 (계단 논)
                    float phx = pb.Size.x * 0.5f, phz = pb.Size.z * 0.5f, prad = Mathf.Min(phx, phz) * 0.3f;
                    float pdx = Mathf.Abs(q.x - pb.Center.x) - (phx - prad), pdz = Mathf.Abs(q.y - pb.Center.y) - (phz - prad);
                    float edge = Mathf.Min(Mathf.Max(pdx, pdz), 0f) + new Vector2(Mathf.Max(pdx, 0f), Mathf.Max(pdz, 0f)).magnitude - prad
                               + (Mathf.PerlinNoise(q.x * 0.16f + pb.Center.x, q.y * 0.16f + pb.Center.y) - 0.5f) * 1.0f;
                    if (edge > 0.9f) continue;
                    if (edge > -0.8f)
                        c = Color.Lerp(c, Bund * (1f + grain * 0.12f), Ss(0.9f, 0.5f, edge));   // 논두렁
                    else
                    {
                        float rows = Mathf.Abs(Mathf.Sin((q.x - pb.Center.x) * Mathf.PI / 0.55f));
                        Color rice = Color.Lerp(PaddyWater * (1f + (fine - 0.5f) * 0.12f), PaddyRice, 0.42f + 0.4f * Mathf.Pow(1f - rows, 6f));   // 물이 주인 — 가는 모 줄만
                        c = rice * (1f + grain * 0.05f);
                    }
                    break;
                }

                // 축축한 땅 — 물가 · 숲 기슭은 짙고 푸르게
                float damp = Mathf.Max(Ss(6f, 0.5f, F.Water[i]), Ss(-5f, -0.5f, F.Block[i]) * 0.7f);
                c = Color.Lerp(c, c * new Color(0.78f, 0.86f, 0.78f), damp * 0.6f);
                // 중간 크기 얼룩 (3 ~ 8m) — 판이 평평해 보이지 않게
                c *= 1f + (Mathf.PerlinNoise(q.x * 0.17f + 211f, q.y * 0.17f + 77f) - 0.5f) * 0.12f;
                // 흙 위 잔돌
                if (pc > 0.5f && Hash(x * 5 + 2, y * 3 + 9) > 0.993f) c = Color.Lerp(c, Stone[(x + y) % Stone.Length], 0.8f);
                // 모닥불 자국
                foreach (Vector2 cf in campfires)
                {
                    float dd = (q - cf).magnitude;
                    if (dd < 3.2f) c = Color.Lerp(c, dd < 0.8f ? Hex(0x2A2420) : Color.Lerp(DirtDark, Hex(0x4A3E34), 0.5f), dd < 0.8f ? 0.9f : Ss(3.2f, 1.2f, dd) * 0.7f);
                }
                c = GroundDetail(c, q, x, y, i, pc < 0.3f && F.Water[i] > 0.6f && f < -0.5f);
                c *= 1f - ao[i] * 0.6f;
                px[i] = new Color32((byte)(Mathf.Clamp01(c.r) * 255f), (byte)(Mathf.Clamp01(c.g) * 255f), (byte)(Mathf.Clamp01(c.b) * 255f), 255);
            }

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4, hideFlags = HideFlags.HideAndDontSave };
        tex.SetPixels32(px);
        tex.Apply(true);
        owned.Add(tex);

        Material m = Mat(Color.white, 0.0f);
        m.SetTexture("_BaseMap", tex);
        m.mainTexture = tex;

        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "Ground";
        go.hideFlags = HideFlags.HideAndDontSave;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.layer = Layer;
        go.transform.SetParent(root.transform, false);
        go.transform.SetPositionAndRotation(new Vector3(0f, -0.02f, 0f), Quaternion.Euler(90f, 0f, 0f));
        go.transform.localScale = new Vector3(map.HalfSize.x * 2f, map.HalfSize.y * 2f, 1f);
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = m;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = true;
    }

    // ── 나무 · 바위 ──────────────────────────────────────────────

    private float Rf(float a, float b) => a + (b - a) * (float)rnd.NextDouble();

    private void Tree(MapPainter.Crown cr)
    {
        Vector3 c = new(cr.C.x, 0f, cr.C.y);
        switch (cr.K)
        {
            case MapPainter.Kind.Rock:
                Boulder(c, cr.R * Rf(0.6f, 0.9f));
                break;
            case MapPainter.Kind.Bamboo:
            {
                Color col = BambooLeaf[rnd.Next(BambooLeaf.Length)];
                int n = rnd.Next(3, 6);
                for (int k = 0; k < n; k++)
                {
                    float r = cr.R * Rf(0.45f, 0.65f);
                    Vector3 o = new(Rf(-0.6f, 0.6f) * cr.R, Rf(3.0f, 5.0f), Rf(-0.6f, 0.6f) * cr.R);
                    Lump(col, 0.03f, c + o, new Vector3(r, r * 1.5f, r), 0.18f);
                }
                break;
            }
            case MapPainter.Kind.Hedge:
                Lump(HedgeLeaf, 0.04f, c + Vector3.up * 0.7f, new Vector3(cr.R, cr.R * 0.75f, cr.R), 0.15f);
                break;
            default:
            {
                // 솔 — 노이즈 높은 곳에 무리로 (산자락 · 바닷가)
                if (Mathf.PerlinNoise(cr.C.x * 0.035f + 17f, cr.C.y * 0.035f + 3f) > 0.56f)
                {
                    Pine(cr.C, cr.R * Rf(0.55f, 0.85f));
                    break;
                }
                Color col = Leaf[rnd.Next(Leaf.Length)] * Rf(0.9f, 1.1f);
                float r = cr.R * Rf(0.58f, 0.95f);
                float top = r * 1.1f + Rf(1.5f, 3.5f);
                Lump(col, 0.05f, c + Vector3.up * top, new Vector3(r, r * 0.85f, r), 0.12f);
                int n = r > 1.7f ? rnd.Next(1, 3) : rnd.Next(0, 2);
                for (int k = 0; k < n; k++)
                {
                    float a = Rf(0f, Mathf.PI * 2f), rr = r * Rf(0.5f, 0.7f);
                    Vector3 o = new(Mathf.Cos(a) * r * 0.55f, top + Rf(-0.4f, 0.3f) * r, Mathf.Sin(a) * r * 0.55f);
                    Lump(col, 0.05f, c + o, new Vector3(rr, rr * 0.85f, rr), 0.12f);
                }
                break;
            }
        }
    }

    private void OldTree(Vector2 center, float radius)
    {
        Vector3 c = new(center.x, 0f, center.y);
        float r = radius * 0.62f;
        Lump(OldLeaf, 0.05f, c + Vector3.up * 9f, new Vector3(r, r * 0.7f, r), 0.10f);
        for (int k = 0; k < 9; k++)
        {
            float a = k / 9f * Mathf.PI * 2f + Rf(-0.2f, 0.2f), rr = radius * Rf(0.32f, 0.42f);
            Vector3 o = new(Mathf.Cos(a) * radius * 0.6f, 7f + Rf(-1f, 1.5f), Mathf.Sin(a) * radius * 0.6f);
            Lump(Color.Lerp(OldLeaf, Leaf[k % Leaf.Length], 0.35f), 0.05f, c + o, new Vector3(rr, rr * 0.8f, rr), 0.12f);
        }
    }

    private void Boulder(Vector3 c, float r)
    {
        Color col = Stone[rnd.Next(Stone.Length)];
        Lump(col, 0.15f, c + Vector3.up * r * 0.15f, new Vector3(r, r * Rf(0.5f, 0.75f), r * Rf(0.8f, 1.1f)), 0.28f, flat: true, subdiv: 1);
    }

    /// <summary>꾸밈 그림 하나 → 작은 입체. 막는 나무 · 대 · 큰 바위는 갓 목록(Crowns)에 이미 들어 있어 건너뛴다.</summary>
    private bool Prop(string s, Vector2 p)
    {
        if (F.InPatch(p, 0f) || Darkness(p) > 0.9f || IsSea(p)) return false;   // 바다 위 꾸밈은 세우지 않는다
        Vector3 c = new(p.x, 0f, p.y);
        if (s == "jangseung")
        {
            Box(Hex(0x6B4A2E), c + Vector3.up * 1.1f, new Vector3(0.45f, 2.2f, 0.45f));
            return true;
        }
        if (PixelDress.Blocks(s) || s.StartsWith("story_") || s.StartsWith("tree_")) return false;
        switch (s)
        {
            case "bush":
                Lump(Leaf[rnd.Next(Leaf.Length)] * 0.9f, 0.05f, c + Vector3.up * 0.45f, new Vector3(0.75f, 0.55f, 0.75f) * Rf(0.8f, 1.2f), 0.15f, subdiv: 1);
                return true;
            case "fern":
                Lump(Hex(0x4A6630), 0.03f, c + Vector3.up * 0.25f, new Vector3(0.7f, 0.35f, 0.7f) * Rf(0.8f, 1.2f), 0.25f, subdiv: 1);
                return true;
            case "grass":
                return false;   // 너무 잘아 색 가루처럼 보인다
            case "silvergrass":
            case "reeds":
                Lump(s == "reeds" ? Hex(0x8C9450) : Hex(0xB8AE7E), 0.03f, c + Vector3.up * 0.35f, new Vector3(0.45f, 0.5f, 0.45f), 0.3f, subdiv: 1);
                return true;
            case "flowers":
            case "lily":
            {
                Color[] fl = { Hex(0xC86A86), Hex(0xD8BC58), Hex(0xB884C8) };
                Lump(Hex(0x5E8A2E), 0.03f, c + Vector3.up * 0.12f, new Vector3(0.45f, 0.2f, 0.45f), 0.2f, subdiv: 1);
                for (int k = 0; k < 2; k++)
                    Lump(fl[rnd.Next(fl.Length)], 0.1f, c + new Vector3(Rf(-0.35f, 0.35f), 0.3f, Rf(-0.35f, 0.35f)), Vector3.one * 0.13f, 0.1f, subdiv: 0);
                return true;
            }
            case "rock_pile":
            case "rock_moss":
                for (int k = 0; k < 3; k++)
                    Lump(s == "rock_moss" ? Color.Lerp(Stone[k], Hex(0x6E8040), 0.4f) : Stone[k], 0.15f, c + new Vector3(Rf(-0.5f, 0.5f), 0.1f, Rf(-0.5f, 0.5f)), new Vector3(0.35f, 0.25f, 0.3f) * Rf(0.8f, 1.4f), 0.25f, flat: true, subdiv: 0);
                return true;
            case "log":
            {
                float a = Rf(0f, 180f);
                Lump(Hex(0x6B4B2E), 0.05f, c + Vector3.up * 0.3f, new Vector3(1.3f, 0.3f, 0.3f), 0.05f, subdiv: 1, yaw: a);
                return true;
            }
            case "mushrooms":
                Lump(Hex(0xC4583E), 0.1f, c + Vector3.up * 0.1f, Vector3.one * 0.18f, 0.1f, subdiv: 0);
                return true;
            case "jars":
                for (int k = 0; k < 3; k++)
                    Lump(Hex(0x4A3424), 0.3f, c + new Vector3(Rf(-0.6f, 0.6f), 0.35f, Rf(-0.4f, 0.4f)), new Vector3(0.35f, 0.4f, 0.35f), 0.03f, subdiv: 1);
                return true;
            case "woodpile":
                Box(Hex(0x7A5634), c + Vector3.up * 0.4f, new Vector3(1.6f, 0.8f, 0.8f), Rf(0f, 90f));
                return true;
            case "cart":
                Box(Hex(0x8A6440), c + Vector3.up * 0.5f, new Vector3(1.2f, 0.6f, 2.0f), Rf(0f, 90f));
                return true;
            case "basket":
                Lump(Hex(0xA8844E), 0.1f, c + Vector3.up * 0.25f, new Vector3(0.35f, 0.25f, 0.35f), 0.05f, subdiv: 1);
                return true;
            case "lantern":
                Box(Hex(0x5A3E26), c + Vector3.up * 0.8f, new Vector3(0.25f, 1.6f, 0.25f));
                return true;
        }
        return false;
    }

    // ── 모양 짓기 ────────────────────────────────────────────────

    private void Lump(Color col, float jitter, Vector3 center, Vector3 scale, float bump, bool flat = false, int subdiv = 2, float yaw = -1f)
    {
        // 한 덩이 안에서도 빛깔을 살짝 흔든다 (재질은 빛깔별로 묶이므로 몇 단계로 둔다)
        float t = Rf(-1f, 1f);
        Color c = new(col.r * (1f + t * jitter), col.g * (1f + t * jitter * 0.8f), col.b * (1f - t * jitter * 0.5f));
        c = Quantize(c);
        Builder b = BuilderOf(c);
        Mesh ico = Ico(subdiv);
        Vector3[] v = ico.vertices;
        int[] tri = ico.triangles;
        float seed = Rf(0f, 100f);
        Quaternion rot = Quaternion.Euler(0f, yaw < 0f ? Rf(0f, 360f) : yaw, 0f);
        var pos = new Vector3[v.Length];
        for (int k = 0; k < v.Length; k++)
        {
            Vector3 n = v[k];
            float d = 1f + (Mathf.PerlinNoise(n.x * 1.7f + seed, n.z * 1.7f + n.y * 0.9f + seed) - 0.5f) * 2f * bump;
            Vector3 s = Vector3.Scale(n * d, scale);
            if (s.y < -scale.y * 0.4f) s.y = -scale.y * 0.4f + (s.y + scale.y * 0.4f) * 0.3f;   // 밑은 납작하게
            pos[k] = center + rot * s;
        }
        b.Add(pos, tri, flat);
    }

    private void Box(Color col, Vector3 center, Vector3 size, float yaw = 0f)
    {
        Builder b = BuilderOf(Quantize(col));
        Mesh cube = Ico(-1);
        Vector3[] v = cube.vertices;
        var pos = new Vector3[v.Length];
        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
        for (int k = 0; k < v.Length; k++) pos[k] = center + rot * Vector3.Scale(v[k], size);
        b.Add(pos, cube.triangles, true);
    }

    private static Color Quantize(Color c) => new(Mathf.Round(c.r * 64f) / 64f, Mathf.Round(c.g * 64f) / 64f, Mathf.Round(c.b * 64f) / 64f, 1f);

    private Builder BuilderOf(Color c)
    {
        if (!builders.TryGetValue(c, out Builder b))
        {
            b = new Builder(Mat(c, 0.28f, true));
            builders[c] = b;
        }
        return b;
    }

    private Material Mat(Color color, float smooth, bool sheen = false)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var m = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, color = color };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_SpecularHighlights")) m.SetFloat("_SpecularHighlights", sheen ? 1f : 0f);
        if (!sheen) m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        if (m.HasProperty("_EnvironmentReflections")) m.SetFloat("_EnvironmentReflections", 0f);
        owned.Add(m);
        return m;
    }

    private readonly Dictionary<int, Mesh> icos = new();

    /// <summary>단위 공(반지름 1) — subdiv 0 ~ 2. -1 이면 단위 상자(변 1).</summary>
    private Mesh Ico(int subdiv)
    {
        if (icos.TryGetValue(subdiv, out Mesh m)) return m;
        m = new Mesh { hideFlags = HideFlags.HideAndDontSave };
        if (subdiv < 0)
        {
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh src = temp.GetComponent<MeshFilter>().sharedMesh;
            m.vertices = src.vertices; m.triangles = src.triangles;
            Object.DestroyImmediate(temp);
        }
        else
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var verts = new List<Vector3>
            {
                new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0),
                new(0, -1, t), new(0, 1, t), new(0, -1, -t), new(0, 1, -t),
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
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
        }
        owned.Add(m);
        icos[subdiv] = m;
        return m;
    }

    /// <summary>같은 재질의 덩이를 큰 메시 몇 개로 묶는다 (그리기 호출 줄이기).</summary>
    private sealed class Builder
    {
        private readonly Material mat;
        private readonly List<Vector3> v = new();
        private readonly List<Vector3> n = new();
        private readonly List<int> t = new();
        private readonly List<Mesh> done = new();

        public Builder(Material m) { mat = m; }
        public Material Material => mat;
        /// <summary>합친 메시들 (게임 소품 내보내기용 — 장면에 세우지 않고 꺼낸다).</summary>
        public List<Mesh> Meshes() { Cut(); return new List<Mesh>(done); }

        public void Add(Vector3[] pos, int[] tri, bool flat)
        {
            if (flat)
            {
                for (int i = 0; i < tri.Length; i += 3)
                {
                    Vector3 a = pos[tri[i]], b = pos[tri[i + 1]], c = pos[tri[i + 2]];
                    Vector3 nn = Vector3.Cross(b - a, c - a).normalized;
                    int o = v.Count;
                    v.Add(a); v.Add(b); v.Add(c); n.Add(nn); n.Add(nn); n.Add(nn);
                    t.Add(o); t.Add(o + 1); t.Add(o + 2);
                }
            }
            else
            {
                int o = v.Count;
                var acc = new Vector3[pos.Length];
                for (int i = 0; i < tri.Length; i += 3)
                {
                    Vector3 a = pos[tri[i]], b = pos[tri[i + 1]], c = pos[tri[i + 2]];
                    Vector3 nn = Vector3.Cross(b - a, c - a);
                    acc[tri[i]] += nn; acc[tri[i + 1]] += nn; acc[tri[i + 2]] += nn;
                }
                for (int i = 0; i < pos.Length; i++) { v.Add(pos[i]); n.Add(acc[i].normalized); }
                foreach (int i in tri) t.Add(o + i);
            }
            if (v.Count > 500000) Cut();
        }

        private void Cut()
        {
            if (v.Count == 0) return;
            var m = new Mesh { hideFlags = HideFlags.HideAndDontSave, indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            done.Add(m);
            v.Clear(); n.Clear(); t.Clear();
        }

        public void Flush(Transform parent, List<Object> owned)
        {
            Cut();
            foreach (Mesh m in done)
            {
                var go = new GameObject("Lumps") { hideFlags = HideFlags.HideAndDontSave, layer = Layer };
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
                owned.Add(m);
            }
            done.Clear();
        }
    }

    // ── 잔 도구 ──────────────────────────────────────────────────

    private static float Fbm(Vector2 p, int oct)
    {
        float s = 0f, a = 0.5f, norm = 0f;
        for (int i = 0; i < oct; i++)
        {
            s += Mathf.PerlinNoise(p.x, p.y) * a; norm += a;
            p = p * 2.03f + new Vector2(17.1f, 9.7f); a *= 0.5f;
        }
        return s / norm;
    }

    private static float Hash(int x, int y)
    {
        uint h = (uint)(x * 374761393 + y * 668265263);
        h = (h ^ (h >> 13)) * 1274126177u;
        return ((h ^ (h >> 16)) & 0xffff) / 65535f;
    }

    private static float Ss(float e0, float e1, float x) { float t = Mathf.Clamp01((x - e0) / (e1 - e0)); return t * t * (3f - 2f * t); }

    private static Color Hex(int rgb) => new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
}
