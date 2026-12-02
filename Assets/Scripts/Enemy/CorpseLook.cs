using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

/// <summary>
/// 시체 모양 (2026-11-26 — 전엔 자홍 납작 상자였다).
/// 죽은 적의 쓰러짐 띠 그림(<c>Resources/Enemies/{종}/Death_{방향}.png</c>, 92칸 가로 띠)을 적과 같은 세운 판에 한 번 재생하고,
/// 마지막 칸(누운 모습)을 세운 판 그대로 남긴다 (땅에 눕힌 판은 납작하게 눌려 흐려져 사용자가 세운 판을 골랐다, 2026-11-26).
/// 마지막 칸이 앉은 모습인 불가사리는 재생이 끝나면 판을 옆으로 넘어뜨린다. 방향은 적이 마지막으로 바라본 쪽.
/// 그림이 없는 유형 · 넋불은 넋불이 남는다. 씬에 직접 놓인 시체(종을 받지 못함)는 도깨비.
/// 충돌체 · 파밍 판정(CorpseController)은 그대로 — 뿌리의 상자 몸은 그리지만 않는다.
/// </summary>
public class CorpseLook : MonoBehaviour, IPoolable
{
    public const string DefaultSpecies = "Dokkaebi";
    public const string SpiritSpecies = "DokkaebiFire";
    private const float Fps = 10f;
    private static readonly string[] Dirs = { "north", "east", "south", "west" };
    private static readonly Dictionary<string, Texture2D> Strips = new();
    private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
    private static readonly int BaseMapST = Shader.PropertyToID("_BaseMap_ST");
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    /// <summary>시체 빛 — 살아 있는 적과 한눈에 갈리게 살짝 어둡고 차게. 넋불은 더 흐리게.</summary>
    public static readonly Color BodyTint = new(0.78f, 0.76f, 0.78f, 1f);
    public static readonly Color SpiritTint = new(0.45f, 0.55f, 0.6f, 1f);
    /// <summary>쓰러짐 마지막 칸이 앉은 모습인 종 — 재생이 끝나면 판을 옆으로 넘어뜨린다 (불가사리).</summary>
    public static bool Topples(string species) => species == "Bulgasari";
    private const float ToppleSeconds = 0.35f;

    private Transform card;
    private MeshRenderer cardRenderer;
    private MaterialPropertyBlock block;
    private Texture2D strip;
    private float clock;
    private int lastFrame = -1;

    /// <summary>지금 보여 주는 종 · 방향 (확인 · 테스트용).</summary>
    public string Species { get; private set; } = DefaultSpecies;
    public int Dir { get; private set; } = 2;

    /// <summary>
    /// 적이 죽으며 부른다 — 시체 그림을 그 적의 쓰러짐으로. species 가 null 이거나 그림이 없으면 넋불.
    /// dir: 0 북 · 1 동 · 2 남 · 3 서 (EnemySprite 와 같다).
    /// </summary>
    public static void Dress(GameObject corpse, string species, int dir)
    {
        if (corpse == null) return;
        if (!corpse.TryGetComponent(out CorpseLook look)) look = corpse.AddComponent<CorpseLook>();
        look.Set(species, dir);
    }

    /// <summary>종 · 방향 → 실제로 쓸 종 (그림이 없으면 넋불).</summary>
    public static string ResolveSpecies(string species, int dir)
    {
        if (!string.IsNullOrEmpty(species) && Strip(species, dir) != null) return species;
        return SpiritSpecies;
    }

    public static Texture2D Strip(string species, int dir)
    {
        if (string.IsNullOrEmpty(species)) return null;
        string key = $"Enemies/{species}/Death_{Dirs[Mathf.Clamp(dir, 0, 3)]}";
        if (!Strips.TryGetValue(key, out Texture2D t))
        {
            t = Resources.Load<Texture2D>(key);
            Strips[key] = t;   // 없음(null)도 기억한다
        }
        return t;
    }

    public static int Frames(Texture2D t) => t == null ? 1 : Mathf.Max(1, t.width / EnemySprite.Frame);

    /// <summary>넘어지는 정도 0 ~ 1 — 쓰러짐 재생이 끝난 뒤 ToppleSeconds 동안.</summary>
    public static float ToppleAt(float seconds, int frames)
    {
        float t = (seconds - Mathf.Max(1, frames) / Fps) / ToppleSeconds;
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    /// <summary>재생 시각 → 칸 (끝나면 마지막 칸에 머문다).</summary>
    public static int FrameAt(float seconds, int frames) => Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(0f, seconds) * Fps), 0, Mathf.Max(1, frames) - 1);

    private void Awake()
    {
        // 뿌리의 상자 몸은 그리지 않는다 (충돌체 · 켜짐은 둔다)
        if (TryGetComponent(out MeshRenderer box)) box.forceRenderingOff = true;
        // 납작한 상자 크기(0.8 × 0.2 × 0.8)가 뿌리에 걸려 있으면 그 아래 세운 그림 판이 비틀린다 — 크기는 충돌체로 옮기고 뿌리는 1
        Vector3 sc = transform.localScale;
        if (sc != Vector3.one)
        {
            if (TryGetComponent(out BoxCollider col)) { col.size = Vector3.Scale(col.size, sc); col.center = Vector3.Scale(col.center, sc); }
            transform.localScale = Vector3.one;
        }
    }

    private void OnEnable()
    {
        if (strip == null) Set(Species, Dir);
    }

    public void OnSpawned() { }
    public void OnDespawned() { strip = null; }

    private void Set(string species, int dir)
    {
        Dir = Mathf.Clamp(dir, 0, 3);
        Species = ResolveSpecies(species, Dir);
        strip = Strip(Species, Dir);
        clock = 0f;
        lastFrame = -1;
        EnsureCard();
        card.gameObject.SetActive(strip != null);
        Place();
        Show(0);
    }

    private void EnsureCard()
    {
        if (card != null) return;
        var go = new GameObject("~CorpseSprite");
        card = go.transform;
        card.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = BuildingSprite.Quad();
        cardRenderer = go.AddComponent<MeshRenderer>();
        cardRenderer.sharedMaterial = BuildingSprite.FigureMaterial();   // 적 그림과 같은 재질
        cardRenderer.shadowCastingMode = ShadowCastingMode.On;
        cardRenderer.receiveShadows = true;
        block = new MaterialPropertyBlock();
    }

    private void LateUpdate()
    {
        if (strip == null || card == null) return;
        int n = Frames(strip);
        bool toppling = Topples(Species) && ToppleAt(clock, n) < 1f;
        if (lastFrame < n - 1 || toppling)
        {
            clock += Time.deltaTime;
            Show(FrameAt(clock, n));
        }
        Place();   // 풀에서 꺼낸 뒤 자리가 바뀌어도 땅에 붙게 (가볍다)
    }

    private void Show(int frame)
    {
        if (strip == null || cardRenderer == null || frame == lastFrame) return;
        lastFrame = frame;
        int n = Frames(strip);
        cardRenderer.GetPropertyBlock(block);
        block.SetTexture(BaseMap, strip);
        block.SetVector(BaseMapST, new Vector4(1f / n, 1f, (float)frame / n, 0f));
        block.SetColor(BaseColor, Species == SpiritSpecies ? SpiritTint : BodyTint);
        cardRenderer.SetPropertyBlock(block);
    }

    private void Place()
    {
        if (card == null) return;
        Vector3 p = transform.position;
        float ground = 0f;   // 장 맵 바닥은 y = 0 (EnemySprite 와 같다) — 비탈 · 다른 바닥이면 길찾기 면으로
        if (p.y > 2.5f && NavMesh.SamplePosition(p, out NavMeshHit hit, 3f, NavMesh.AllAreas)) ground = hit.position.y;
        Quaternion tilt = ArtCatalog.CardTilt;
        Vector3 up = tilt * Vector3.up;
        float size = EnemySprite.Frame / EnemySprite.PixelsPerMeter;
        Vector3 at = new Vector3(p.x, ground, p.z) - up * (EnemySprite.FeetPad / EnemySprite.PixelsPerMeter);
        Quaternion rot = tilt;
        if (Topples(Species) && strip != null)
        {
            // 바라보던 쪽으로 옆으로 넘어진다 (서쪽이면 왼쪽, 그 밖은 오른쪽) — 판 밑동을 축으로 돌리고, 누운 몸이 제자리 가운데 · 땅 위에 오게
            float k = ToppleAt(clock, Frames(strip)), side = Dir == 3 ? 1f : -1f;
            rot = tilt * Quaternion.Euler(0f, 0f, 90f * side * k);
            at += (tilt * Vector3.right) * (0.5f * size * side * k) + up * (0.3f * size * k);
        }
        card.SetPositionAndRotation(at, rot);
        Vector3 s = transform.lossyScale;
        card.localScale = new Vector3(size / Mathf.Max(0.001f, s.x), size / Mathf.Max(0.001f, s.y), 1f / Mathf.Max(0.001f, s.z));
    }
}
