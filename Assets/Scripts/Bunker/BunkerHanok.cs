using UnityEngine;

/// <summary>
/// 【소굴 건물 — 3D 작은 한옥】 (2026-11-24 · 사용자 「기존에 만들었던것도 3D로 가능하면 3D 바꾸자」)
/// 건물 그림판(BuildingSprite) 대신 닫힌 한옥(ClosedHanok)과 같은 부품 — 기단 · 기둥 · 회벽 + 나무 띠 · 우진각 지붕(HouseMesh) — 으로 세운다.
/// 몸채(기둥 · 벽 · 지붕)는 앞마당(YardDepth)만큼 뒤로 물리고, 쓰임새 살림은 처마 밖 앞마당에 내놓는다 (2026-11-25 · 결정 2-167 ⑧) —
/// 폰 카메라(55°)에서 지붕 · 기둥 · 상인에 가리지 않게. 살림은 BunkerHollowMesh.ShopFront, 상인 자리는 MerchantSpot(살림 옆).
/// 장부방만 앞이 닫힌 띠살문 · 창.
/// 부딪힘 · 자리 · 상호작용(BunkerStation) · 이름표는 BunkerBuildings 가 만든 그대로 — 여기는 보이는 것만, 상자 겉모습은 끈다.
/// 메시는 재질마다 하나로 합친다(HouseMesh.Combine).
/// </summary>
public static class BunkerHanok
{
    private static readonly Color Frame = new(0.24f, 0.15f, 0.09f);
    private const float WallT = 0.3f;

    /// <summary>앞마당 깊이(m) — 몸채(기둥 · 벽 · 지붕)는 뒤로 물리고, 처마 밖 앞마당에 쓰임새 살림을 내놓는다 (2026-11-25).</summary>
    public const float YardDepth = 1.4f;

    /// <summary>
    /// 상인이 서는 자리 (건물 뿌리 기준, 돌기 전) — 살림 「옆」 앞기둥 앞. 가운데를 막지 않게 (2026-11-25).
    /// </summary>
    public static Vector3 MerchantSpot(BuildingDefinition d)
    {
        float hz = d.Depth * 0.5f - 0.25f;
        float x = d.Id switch
        {
            BuildingTable.Smithy => 1.78f,
            BuildingTable.GeneralStore => 0.95f,
            BuildingTable.Apothecary => 0.5f,
            BuildingTable.LedgerRoom => 0.52f,
            _ => 0f,
        };
        return new Vector3(x, 0f, -hz + YardDepth - 0.22f);
    }

    /// <summary>건물 뿌리(root, 자리 가운데 · 돌아간 채) 아래에 3D 한옥을 세운다. 지붕 꼭대기 높이(m)를 돌려준다.</summary>
    public static float Build(Transform root, BuildingDefinition d)
    {
        // 상자 겉모습은 끈다 — 이름표만 남긴다
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
            if (r.GetComponent<TextMesh>() == null)
                r.enabled = false;

        var house = new GameObject("Hanok3D").transform;
        house.SetParent(root, false);
        float hx = d.Width * 0.5f - 0.25f, hz = d.Depth * 0.5f - 0.25f;
        bool thatch = d.Id == BuildingTable.Workbench;
        float wallH = thatch ? 2.2f : 2.6f, floorY = 0.3f;

        // 몸채 — 앞마당만큼 뒤로 물린다. 앞 기둥 줄(zf) 앞은 처마 밖이라 카메라(55°)에 살림이 다 보인다.
        float zf = -hz + YardDepth;
        var body = new GameObject("Body").transform;
        body.SetParent(house, false);
        body.localPosition = new Vector3(0f, 0f, YardDepth * 0.5f);
        float bz = hz - YardDepth * 0.5f;

        HouseMesh.Box(body, "Gidan", Vector3.zero, new Vector3(hx * 2f + 0.5f, floorY, bz * 2f + 0.4f), "wall_base");
        HouseMesh.Box(body, "Floor", Vector3.zero, new Vector3(hx * 2f - 0.1f, floorY + 0.02f, bz * 2f - 0.1f), "floor_wood", false);
        // 앞마당 — 얇은 박석 (가게 앞이 어디까지인지)
        HouseMesh.Box(house, "Yard", new Vector3(0f, 0f, -hz + YardDepth * 0.5f - 0.1f), new Vector3(hx * 2f + 0.3f, 0.05f, YardDepth + 0.2f), "floor_flagstone", false);

        // 기둥 — 네 귀 + 앞 가운데 둘
        void Post(float x, float z)
        {
            HouseMesh.Box(body, "Chucho", new Vector3(x, 0f, z), new Vector3(0.48f, floorY + 0.04f, 0.48f), "wall_base");
            HouseMesh.Box(body, "Post", new Vector3(x, floorY, z), new Vector3(0.32f, wallH, 0.32f), "wood_post");
        }
        Post(-hx, -bz); Post(hx, -bz); Post(-hx, bz); Post(hx, bz);
        Post(-hx / 3f, -bz); Post(hx / 3f, -bz);

        // 뒷벽 · 옆벽 (회벽 + 나무 띠) · 앞 도리
        Wall(body, new Vector3(-hx, floorY, bz), new Vector3(hx, floorY, bz), wallH);
        Wall(body, new Vector3(-hx, floorY, -bz), new Vector3(-hx, floorY, bz), wallH);
        Wall(body, new Vector3(hx, floorY, -bz), new Vector3(hx, floorY, bz), wallH);
        HouseMesh.Box(body, "FrontBeam", new Vector3(0f, floorY + wallH - 0.25f, -bz), new Vector3(hx * 2f, 0.25f, WallT + 0.08f), "wood_post");
        // 안쪽 — 어두운 뒷방(처마 밑이 비어 보이지 않게 뒷벽 앞 선반 한 줄)
        HouseMesh.Box(body, "BackShelf", new Vector3(0f, floorY + 1.1f, bz - 0.35f), new Vector3(hx * 1.6f, 0.06f, 0.4f), "wood_post");

        if (d.Id == BuildingTable.LedgerRoom)
        {
            // 앞이 닫힌 방 — 띠살문 두 짝 + 양옆 회벽 · 창
            float doorW = 1.4f;
            HouseMesh.Box(body, "FrontL", new Vector3(-(hx + doorW * 0.5f) * 0.5f, floorY, -bz), new Vector3(hx - doorW * 0.5f, wallH - 0.25f, WallT), "wall_plaster");
            HouseMesh.Box(body, "FrontR", new Vector3((hx + doorW * 0.5f) * 0.5f, floorY, -bz), new Vector3(hx - doorW * 0.5f, wallH - 0.25f, WallT), "wall_plaster");
            HouseMesh.Box(body, "Door", new Vector3(0f, floorY, -bz), new Vector3(doorW, 2.0f, 0.12f), "lattice_door");
            HouseMesh.Box(body, "OverDoor", new Vector3(0f, floorY + 2.0f, -bz), new Vector3(doorW, wallH - 2.25f, WallT), "wall_plaster");
            HouseMesh.Box(body, "WinL", new Vector3(-hx * 0.62f, floorY + 0.9f, -bz - 0.02f), new Vector3(0.8f, 0.8f, 0.08f), "lattice");
            HouseMesh.Box(body, "WinR", new Vector3(hx * 0.62f, floorY + 0.9f, -bz - 0.02f), new Vector3(0.8f, 0.8f, 0.08f), "lattice");
            HouseMesh.Box(body, "Haban", new Vector3(0f, floorY, -bz), new Vector3(hx * 2f, 0.25f, WallT + 0.08f), "wood_post");
            HouseMesh.Box(body, "Didimdol", new Vector3(0f, 0f, -bz - 0.45f), new Vector3(doorW, 0.16f, 0.5f), "floor_stone");
        }

        // 앞마당 살림 — 쓰임새 (BunkerHollowMesh.ShopFront)
        float beamY = floorY + wallH - 0.25f;
        BunkerHollowMesh.ShopFront(house, d.Id, hx, hz, zf, beamY);

        // 지붕 — 기와는 우진각(처마 끝 들림 · 흰 회 용마루 · 내림마루 · 서까래 끝), 작업대는 초가 맞배.
        // 덮는 네모를 옆으로 길게(좌우 처마 0.5m 더) · 앞은 짧게 — 앞 처마 끝이 앞 기둥 줄을 넘지 않아 앞마당이 열린다.
        float rise;
        if (thatch)
        {
            // 둥근 초가 (2026-11-25) — 부푼 이엉 · 처진 처마 말림 · 새끼줄 그물 · 용마름 (위에서 납작한 상자로 보이지 않게)
            rise = 0.85f;
            BunkerHollowMesh.ThatchRoof(body, hx + 0.42f, bz + 0.36f, floorY + wallH - 0.05f, rise);
        }
        else
        {
            var cover = Rect.MinMaxRect(-hx - 0.5f, -bz + 0.42f, hx + 0.5f, bz);
            rise = cover.height * 0.42f;
            HouseMesh.HipRoof(body, cover, floorY + wallH + 0.3f, rise, 0.45f, "roof_giwa", true);
            rise += 0.3f;
        }

        if (!thatch)
            SoftenRidges(house);
        HouseMesh.Combine(house);
        if (!thatch)
            foreach (MeshRenderer mr in house.GetComponentsInChildren<MeshRenderer>())
                if (mr.sharedMaterial != null && mr.sharedMaterial.name == "House_roof_giwa")
                    mr.sharedMaterial = LightTile(mr.sharedMaterial);
        foreach (var (at, scale) in BunkerHollowMesh.ShopFlames(d.Id, hx, hz, zf))
            BunkerProps.FlameAt(house, house.TransformPoint(at), scale);
        return floorY + wallH + rise;
    }

    private static Material lightTile;

    /// <summary>소굴 기와 — 어두운 굴에서 기왓골이 읽히게 0장 기와보다 밝게 (사본, 0장 재질은 그대로).</summary>
    private static Material LightTile(Material src)
    {
        if (lightTile == null)
        {
            lightTile = new Material(src) { name = "House_roof_giwa_bunker" };
            lightTile.SetColor("_BaseColor", RoofTint);
        }
        return lightTile;
    }

    public static Color RoofTint = new(1.7f, 1.65f, 1.6f);

    /// <summary>
    /// 소굴 지붕 마루 — 흰 회 띠(용마루 · 끝 · 내림마루)가 지붕 위 굵은 흰 X 로 튀지 않게 (2026-11-25 · 결정 2-157 ⑨ 과 같은 방식, 소굴 지붕만).
    /// 지붕 값에 가까운 따뜻한 밝은 회색으로, 내림마루는 가늘게, 남동으로 내려가는 내림마루는 그늘 색.
    /// 0장 한옥 재질은 건드리지 않는다 — 소굴 전용 색(HouseMesh.BoxColor 로 등록한 새 색)을 이 건물 조각에만 입힌다.
    /// </summary>
    public static Color RidgeLit = new(0.58f, 0.555f, 0.51f), RidgeShade = new(0.4f, 0.385f, 0.355f), RidgeEnd = new(0.47f, 0.45f, 0.42f);

    private static void SoftenRidges(Transform house)
    {
        Material Reg(Color c)
        {
            GameObject probe = HouseMesh.BoxColor(house, "RidgeTintProbe", Vector3.zero, Vector3.one * 0.01f, c);
            Material m = probe.GetComponent<MeshRenderer>().sharedMaterial;
            Object.DestroyImmediate(probe.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(probe);
            return m;
        }
        Material lit = Reg(RidgeLit), shade = Reg(RidgeShade), end = Reg(RidgeEnd);
        foreach (Transform t in house.GetComponentsInChildren<Transform>(true))
        {
            var mr = t.GetComponent<MeshRenderer>();
            if (mr == null) continue;
            if (t.name == "RidgeLime")
            {
                mr.sharedMaterial = lit;
                t.localScale = new Vector3(1f, 0.8f, 1f);
            }
            else if (t.name == "RidgeEndLime")
            {
                // 용마루 끝 — 밝은 네모 뚜껑이 튀지 않게 작게 · 한 톤 낮게
                mr.sharedMaterial = end;
                t.localScale = new Vector3(0.75f, 0.6f, 0.75f);
            }
            else if (t.name == "HipLime")
            {
                t.localScale = new Vector3(0.55f, 0.6f, 1f);   // 0.18 → 0.1m 폭 · 낮게
                Vector3 f = t.forward;                          // 용마루 끝 → 귀 (월드, 건물 돌림 포함)
                mr.sharedMaterial = f.x > 0.1f && f.z < -0.1f ? shade : lit;
            }
        }
    }

    /// <summary>a → b 회벽 한 줄 + 하방 · 중방 · 상방 띠 (닫힌 한옥과 같은 규칙).</summary>
    private static void Wall(Transform parent, Vector3 a, Vector3 b, float height)
    {
        bool alongX = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.z - a.z);
        float len = alongX ? b.x - a.x : b.z - a.z;
        Vector3 dir = alongX ? Vector3.right : Vector3.forward;
        Vector3 Size(float l, float h, float t) => alongX ? new Vector3(l, h, t) : new Vector3(t, h, l);
        Vector3 mid = a + dir * (len * 0.5f);
        HouseMesh.Box(parent, "Wall", mid, Size(len, height, WallT), "wall_plaster");
        float bt = WallT + 0.08f;
        HouseMesh.Box(parent, "Haban", mid, Size(len, 0.28f, bt), "wood_post");
        HouseMesh.Box(parent, "Jungban", mid + Vector3.up * 0.9f, Size(len, 0.12f, bt), "wood_post");
        HouseMesh.Box(parent, "Sangban", mid + Vector3.up * (height - 0.22f), Size(len, 0.25f, bt), "wood_post");
    }
}
