using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 【소굴 소품 · 뿌리】 — 고목 뿌리 굴(2026-11-24 · 시안 A-a + A-d)에 서 있는 것들을 세운다.
///   · 소품: Resources/Props/&lt;이름&gt;.png — nanasha 「Dark Dungeons Free Critters &amp; Clutter」(상업용 가능 · AI 학습 금지라 학습에는 안 씀).
///     자리는 BunkerDressPlan.Props (쓰임 곁에 자연스럽게 · 길 · 시설 앞은 비운다 · 씨앗 고정)
///   · 고목 밑동 · 뿌리 기둥 넷: 아직 그림이 없어 소굴 뿌리 텍스처(tex_px_roots10)로 기둥 판을 만들어 세운다 [임시 — 그릴 그림 목록은 결정 줄]
///   · 매단 등잔 여덟: 뿌리에서 줄로 늘어뜨린 흙 등잔 + 노란 불꽃(devkidd 불꽃 팩). 점 빛은 없다 — 불빛은 바닥 그림에 구웠다
///   · 스폰 서쪽 작은 화로(A-d): 돌 테 · 숯불은 바닥 그림, 불꽃만 세운다
///   · 판: 건물 그림판과 같은 재질(빛 받음 · 그림자) · 카메라 쪽으로 눕힌다 · 부딪힘 없음(장식 — 막이는 BunkerHollowRoom)
///   · 건물을 그 자리에 지으면 그 둘레 소품은 숨긴다 (BunkerBuildings.Rebuild 가 Refresh 를 부른다)
/// </summary>
public static class BunkerProps
{
    /// <summary>1m 에 몇 칸 — 캐릭터 · 바닥 · 건물과 같은 칸 크기.</summary>
    public static float PixelsPerMeter => BuildingSprite.PixelsPerMeter;
    private const string RootName = "Bunker Props";
    private const string LampSprite = "clay_oil_lamp";

    /// <summary>매단 등잔 높이(m) — 등잔 밑이 땅에서 이만큼 뜬다.</summary>
    public static float LampHang = 1.4f;

    private static readonly Dictionary<string, Texture2D> cache = new();
    private static readonly List<(GameObject go, Vector2 at)> spawned = new();
    private static Texture2D rope;

    public static void Ensure()
    {
        if (GameObject.Find(RootName) != null)
            return;
        spawned.Clear();
        var root = new GameObject(RootName).transform;

        foreach (BunkerDressPlan.Placement p in BunkerDressPlan.Props)
            Spawn(root, p.Sprite, p.At, p.Flip);

        // 매단 등잔 — 줄 · 흙 사발은 3D(BunkerHollowMesh), 여기는 사발 위 불꽃만.
        foreach (Vector2 l in BunkerDressPlan.Lamps)
            Flame(root, new Vector3(l.x, LampHang - 0.2f, l.y), 0.8f);

        // 화로 불꽃 (A-d)
        Vector3 h = BunkerLayout.HearthPosition;
        Flame(root, h + new Vector3(0f, -0.32f, -0.15f), 1.6f);
        Refresh();
    }

    /// <summary>건물 자리와 겹치는 소품은 숨긴다 — 건물을 짓거나 옮길 때마다.</summary>
    public static void Refresh()
    {
        var footprints = new List<Rect>();
        foreach (KeyValuePair<string, BuildingPose> pair in BuildingManager.State.Placed)
        {
            BuildingDefinition d = BuildingTable.Find(pair.Key);
            if (d != null)
                footprints.Add(BunkerLayout.Footprint(d, pair.Value));
        }

        foreach (var (go, at) in spawned)
        {
            if (go == null)
                continue;
            bool covered = false;
            foreach (Rect r in footprints)
                if (r.Contains(at))
                {
                    covered = true;
                    break;
                }
            go.SetActive(!covered);
        }
    }

    private static void Spawn(Transform root, string sprite, Vector2 at, bool flip)
    {
        // 살림 소품(항아리 · 자루 · 상자 · 바구니 · 짚 · 물통 · 걸상 · 책 · 통나무 · 돌)은 3D, 버섯 · 고사리 · 이끼 · 뿌리 엉킴은 그림판 (2026-11-24)
        GameObject solid = BunkerHollowMesh.SpawnProp(root, sprite, new Vector3(at.x, 0f, at.y), Mathf.RoundToInt(at.x * 13f + at.y * 7f) + (flip ? 3 : 0));
        if (solid != null)
        {
            spawned.Add((solid, at));
            return;
        }
        GameObject card = Card(root, sprite, new Vector3(at.x, 0f, at.y));
        if (card == null)
            return;
        if (flip)   // 좌우만 뒤집어 같은 그림이 덜 겹쳐 보이게
        {
            Vector3 s = card.transform.localScale;
            card.transform.localScale = new Vector3(-s.x, s.y, s.z);
        }
        spawned.Add((card, at));
    }

    private static GameObject Card(Transform root, string sprite, Vector3 at)
    {
        if (!cache.TryGetValue(sprite, out Texture2D tex) || tex == null)
        {
            tex = Resources.Load<Texture2D>($"Props/{sprite}");
            if (tex == null)
                return null;
            cache[sprite] = tex;   // 정적으로 붙잡아 장면을 바꿔도 내려가지 않게 (BuildingSprite 와 같은 이유)
        }
        return Board(root, $"Prop_{sprite}", tex, at, tex.width / PixelsPerMeter, tex.height / PixelsPerMeter);
    }

    private static GameObject Board(Transform root, string name, Texture2D tex, Vector3 at, float widthM, float heightM)
    {
        var card = new GameObject(name);
        card.transform.SetParent(root, false);
        card.transform.SetPositionAndRotation(at, ArtCatalog.CardTilt);
        card.transform.localScale = new Vector3(widthM, heightM, 1f);
        card.AddComponent<MeshFilter>().sharedMesh = BuildingSprite.Quad();
        var renderer = card.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = BuildingSprite.Material();
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;
        var block = new MaterialPropertyBlock();
        block.SetTexture("_BaseMap", tex);
        block.SetTexture("_MainTex", tex);
        renderer.SetPropertyBlock(block);
        return card;
    }

    /// <summary>등잔을 매단 줄 — 위로 2m.</summary>
    private static void Rope(Transform root, Vector3 lampAt)
    {
        if (rope == null)
        {
            rope = new Texture2D(1, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "LampRope" };
            var c = new Color32(70, 52, 40, 255);
            rope.SetPixels32(new[] { c, c, c, c });
            rope.Apply(false, true);
        }
        float top = 2.2f;
        Vector3 up = ArtCatalog.CardTilt * Vector3.up;
        Board(root, "LampRope", rope, lampAt + up * 0.5f, 1f / PixelsPerMeter, top).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    /// <summary>
    /// 뿌리 기둥 판 [임시] — 소굴 뿌리 텍스처를 세워 밑동이 넓게 퍼지고 위로 좁아지는 기둥 모양으로 오려 낸다.
    /// 가장자리는 뿌리 가닥 밝기로 들쭉날쭉. 그릴 그림이 오면 그 그림으로 바꾼다.
    /// </summary>
    private static void RootColumn(Transform root, string name, Vector3 at, float widthM, float heightM, int seed, float flare)
    {
        string key = $"col_{name}";
        if (!cache.TryGetValue(key, out Texture2D tex) || tex == null)
        {
            var src = Resources.Load<Texture2D>($"Floor/{BunkerFloor.BlendCover}");
            if (src == null || !src.isReadable)
                return;
            int w = Mathf.Max(4, Mathf.RoundToInt(widthM * PixelsPerMeter)), h = Mathf.Max(4, Mathf.RoundToInt(heightM * PixelsPerMeter));
            Color[] s = src.GetPixels();
            int sw = src.width, sh = src.height;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)        // y 0 = 아래(밑동)
            for (int x = 0; x < w; x++)
            {
                Color c = s[((x + seed * 7) % sh) * sw + (y + seed * 13) % sw];   // 90° 돌려 가닥이 세로로 서게
                float xx = x / (float)(w - 1) * 2f - 1f, yy = 1f - y / (float)(h - 1);   // yy 1 = 밑동
                float hw = 0.38f + 0.62f * Mathf.Pow(yy, 3f / flare);
                float lum = (c.r + c.g + c.b) / 3f;
                bool solid = Mathf.Abs(xx) < hw * 0.62f || (Mathf.Abs(xx) < hw && lum > 0.37f);
                float a = solid ? 1f : 0f;
                float top = 1f - yy;
                if (top > 0.875f) a *= (1f - top) / 0.125f;                       // 위는 어둠 속으로
                float q = Mathf.Clamp01(1f - Mathf.Pow(xx / Mathf.Max(hw, 0.01f), 2f));
                float shade = (0.62f + 0.5f * Mathf.Sqrt(q) - 0.12f * xx) * (0.55f + 0.45f * yy) * 0.9f;
                px[y * w + x] = new Color(c.r * shade, c.g * shade, c.b * shade, a);
            }
            tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = key };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            cache[key] = tex;
        }
        Board(root, name, tex, at, widthM, heightM);
    }

    /// <summary>불꽃 하나를 parent 아래 world 자리에 (가게 화덕 · 아궁이 · 약탕 화로, 2026-11-25).</summary>
    public static GameObject FlameAt(Transform parent, Vector3 world, float scale)
    {
        var go = new GameObject("Flame");
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(world, ArtCatalog.CardTilt);
        go.transform.localScale = Vector3.one * scale;
        go.AddComponent<SpriteRenderer>();
        go.AddComponent<FlameLoop>();
        return go;
    }

    /// <summary>등잔 · 화로 위 노란 불꽃 — 불꽃 팩 띠 그림(Wisp/yellow_g4-5)을 돌린다. 빛을 받지 않는 그림이라 어둠 속에서도 밝다.</summary>
    private static void Flame(Transform parent, Vector3 at, float scale)
    {
        var go = new GameObject("Flame");
        go.transform.SetParent(parent.parent != null ? parent.parent : parent, false);
        go.transform.SetPositionAndRotation(at + new Vector3(0f, 0.32f, -0.05f), ArtCatalog.CardTilt);
        go.transform.localScale = Vector3.one * scale;
        go.AddComponent<SpriteRenderer>();
        go.AddComponent<FlameLoop>();
    }

    /// <summary>불꽃 띠 그림을 8장으로 잘라 돌린다.</summary>
    private sealed class FlameLoop : MonoBehaviour
    {
        private static Sprite[] frames;
        private SpriteRenderer sr;
        private float t;

        private void Start()
        {
            sr = GetComponent<SpriteRenderer>();
            if (frames == null || frames.Length == 0 || frames[0] == null)
            {
                var sheet = Resources.Load<Texture2D>("Wisp/yellow_g4-5");
                if (sheet == null)
                {
                    enabled = false;
                    return;
                }
                int n = Mathf.Max(1, sheet.width / 32);
                frames = new Sprite[n];
                for (int i = 0; i < n; i++)
                    frames[i] = Sprite.Create(sheet, new Rect(i * 32, 0, 32, sheet.height), new Vector2(0.5f, 0.1f), 64f, 0, SpriteMeshType.FullRect);
            }
            t = Random.value;
        }

        private void Update()
        {
            t += Time.deltaTime;
            sr.sprite = frames[(int)(t * 10f) % frames.Length];
        }
    }
}
