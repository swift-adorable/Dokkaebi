using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 【소굴의 본문 연출 — 임시】 (결정 2-111). 소굴(고목 아래)에 이야기 진행에 맞춰 소품을 놓는다. StoryDirector가 붙인다.
///   · 빗자루 — 고목 뿌리 사이에 둔 몽당 빗자루와 오색 매듭(본문 116 ~ 124 · 부록 1205). 매듭 두 곳은 새김패를 묶는 자리
///   · 돌문 — 고목 뿌리 아래 네 홈(본문 164) · 받은 사신패가 홈에 서 있다(본문 713 · 855) · 5장에 들어가면 열린 채
///   · 상인 넷 — 영감 · 참봉 · 빚쟁이 · 길달이 온 밤부터 제 가게 앞(없으면 고목 둘레)에 선다
/// 모양은 단색 도형 [임시] — 아트 작업 때 바꾼다.
/// </summary>
public class BunkerScenery : MonoBehaviour
{
    private static readonly Vector3 BroomAt = BunkerLayout.BroomPosition;   // 고목 뿌리 사이 (고목 뿌리 굴, 2026-11-24)

    private static readonly (string tablet, Color color)[] Tablets =
    {
        ("현무패", new Color(0.15f, 0.15f, 0.2f)), ("청룡패", new Color(0.25f, 0.5f, 0.85f)),
        ("주작패", new Color(0.85f, 0.25f, 0.2f)), ("백호패", new Color(0.92f, 0.92f, 0.9f))
    };

    private static readonly (string id, Color color, float height, float girth, Vector3 fallback)[] Merchants =
    {
        (StoryTable.Elder,    new Color(0.55f, 0.5f, 0.4f),  1.2f, 0.7f, BunkerLayout.ElderPosition),   // 고목에 기댄다
        (StoryTable.Chambong, new Color(0.4f, 0.55f, 0.6f),  1.1f, 0.65f, new Vector3(5f, 0f, 3.6f)),
        (StoryTable.Debtor,   new Color(0.45f, 0.35f, 0.3f), 1.6f, 1.1f, new Vector3(1.8f, 0f, 3.2f)),
        (StoryTable.Gildal,   new Color(0.75f, 0.5f, 0.25f), 1.3f, 0.6f, new Vector3(-4.5f, 0f, 3.6f))
    };

    private readonly List<GameObject> tabletObjects = new();
    private readonly Dictionary<string, GameObject> merchantObjects = new();
    private GameObject gateSlab;
    private float timer;

    private void Start()
    {
        BuildBroom();
        BuildGate();
    }

    private void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f)
            return;
        timer = 1f;

        StoryProgress p = StoryManager.Progress;
        RefreshTablets(p);
        RefreshMerchants(p);
    }

    private void BuildBroom()
    {
        var root = new GameObject("Scenery_Broom").transform;
        root.position = BroomAt;
        root.rotation = Quaternion.Euler(0f, 0f, 12f);

        SceneryKit.Shape(PrimitiveType.Cylinder, root, new Vector3(0f, 0.7f, 0f), new Vector3(0.07f, 0.7f, 0.07f),
            new Color(0.55f, 0.42f, 0.25f), 1f, "Handle");
        SceneryKit.Shape(PrimitiveType.Cube, root, new Vector3(0f, 0.12f, 0f), new Vector3(0.45f, 0.25f, 0.16f),
            new Color(0.75f, 0.65f, 0.35f), 1f, "Bristles");

        // 오색 매듭 — 가장 굵은 두 곳(새김패 칸 둘)은 크다.
        Color[] five = { Color.red, new(0.2f, 0.4f, 0.9f), Color.yellow, Color.white, new(0.1f, 0.1f, 0.1f) };
        for (int i = 0; i < five.Length; i++)
        {
            float size = i < 2 ? 0.16f : 0.1f;
            SceneryKit.Shape(PrimitiveType.Sphere, root, new Vector3(0f, 0.55f + i * 0.17f, 0f), Vector3.one * size,
                five[i], 1f, $"Knot{i}");
        }
    }

    private Transform gateRoot;

    private void BuildGate()
    {
        // 돌문 (2026-11-25 · 3D, 결정 2-167 ⑨) — 고목 밑동을 파고 앉은 새긴 돌문. 1.3배 · 밝은 문틀 · 새긴 판 · 사신패 홈 넷 + 석등 둘(등 창은 빛 받지 않는 재질 · 바닥에 불빛을 구웠다).
        gateRoot = new GameObject("Scenery_StoneGate").transform;
        gateRoot.position = BunkerDressPlan.GateVisual;
        gateSlab = BunkerHollowMesh.StoneGate(gateRoot);
        foreach (Vector2 l in BunkerDressPlan.GateLanterns)
        {
            var lantern = new GameObject("Scenery_StoneLantern").transform;
            lantern.SetParent(gateRoot, true);
            lantern.position = new Vector3(l.x, 0f, l.y);
            BunkerHollowMesh.StoneLantern(lantern);
        }
    }

    private void RefreshTablets(StoryProgress p)
    {
        List<string> owned = p.Tablets;

        for (int i = 0; i < Tablets.Length; i++)
        {
            bool has = owned.Contains(Tablets[i].tablet);
            bool shown = i < tabletObjects.Count && tabletObjects[i] != null;

            if (has && !shown)
            {
                while (tabletObjects.Count <= i) tabletObjects.Add(null);
                // 홈에 들어앉은 새긴 돌패 — 차분한 빛깔 + 작은 무늬 (2026-11-25 · 원색 네모 대신)
                tabletObjects[i] = gateSlab != null ? BunkerHollowMesh.TabletPlaque(gateSlab.transform, i) : null;
                if (tabletObjects[i] != null) tabletObjects[i].name = $"Tablet_{Tablets[i].tablet}";
            }
        }

        // 돌문이 열렸다(본문 864) — 5장에 들어간 뒤로는 판이 내려앉아 길이 보인다.
        if (gateSlab != null && p.HasSeen(StoryTable.EnterEvent("5-1")))
        {
            gateSlab.transform.localPosition = new Vector3(0f, -3.4f, 0.05f);   // 문판이 땅으로 내려앉아 길이 보인다
        }
    }

    private static readonly Dictionary<string, Texture2D> merchantTex = new();

    /// <summary>상인 그림판 — 캐릭터와 같은 도트 밀도(1m = 23.5칸), 카메라 쪽으로 눕힌다.</summary>
    private static GameObject MerchantCard(string id, Vector3 at)
    {
        string file = id == StoryTable.Elder ? "merchant_elder" : id == StoryTable.Chambong ? "merchant_chambong"
            : id == StoryTable.Debtor ? "merchant_debtor" : id == StoryTable.Gildal ? "merchant_gildal" : null;
        if (file == null) return null;
        if (!merchantTex.TryGetValue(file, out Texture2D tex) || tex == null)
        {
            tex = Resources.Load<Texture2D>($"Bunker/{file}");
            if (tex == null) return null;
            tex.filterMode = FilterMode.Point;
            merchantTex[file] = tex;
        }
        var card = new GameObject($"MerchantCard_{id}");
        card.transform.SetPositionAndRotation(at, ArtCatalog.CardTilt);
        card.transform.localScale = new Vector3(tex.width / BuildingSprite.PixelsPerMeter, tex.height / BuildingSprite.PixelsPerMeter, 1f);
        card.AddComponent<MeshFilter>().sharedMesh = BuildingSprite.Quad();
        var r = card.AddComponent<MeshRenderer>();
        r.sharedMaterial = BuildingSprite.Material();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        var block = new MaterialPropertyBlock();
        block.SetTexture("_BaseMap", tex);
        block.SetTexture("_MainTex", tex);
        r.SetPropertyBlock(block);
        return card;
    }

    private void RefreshMerchants(StoryProgress p)
    {
        foreach (var m in Merchants)
        {
            bool here = p.HasMerchant(m.id);
            merchantObjects.TryGetValue(m.id, out GameObject existing);

            if (!here)
            {
                if (existing != null) Destroy(existing);
                merchantObjects.Remove(m.id);
                continue;
            }

            Vector3 at = m.fallback;
            MerchantDefinition def = StoryTable.Merchant(m.id);
            if (def != null && !string.IsNullOrEmpty(def.BuildingId)
                && BuildingManager.State.TryGetPose(def.BuildingId, out BuildingPose pose))
            {
                // 가게 앞마당 — 살림 옆 앞기둥 앞에 선다(가운데 살림을 가리지 않게, 2026-11-25).
                BuildingDefinition building = BuildingTable.Find(def.BuildingId);
                Vector3 local = building != null ? BunkerHanok.MerchantSpot(building) : new Vector3(0f, 0f, -1.4f);
                at = new Vector3(pose.X, 0f, pose.Z) + Quaternion.Euler(0f, pose.Turns * 90f, 0f) * local;
            }

            if (existing == null)
            {
                // 상인 그림 (2026-11-24 · PixelLab, Resources/Bunker/merchant_*) — 없으면 예전 단색 도형
                existing = MerchantCard(m.id, at);
                if (existing == null)
                    existing = SceneryKit.Shape(PrimitiveType.Capsule, null, at + new Vector3(0f, m.height, 0f),
                        new Vector3(m.girth, m.height, m.girth), m.color, 1f, $"Merchant_{m.id}");
                merchantObjects[m.id] = existing;
            }
            else
            {
                existing.transform.position = existing.name.StartsWith("MerchantCard_") ? at : at + new Vector3(0f, m.height, 0f);
            }
        }
    }
}
