using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 【고목 뿌리 굴 — 씬 맞추기】 (2026-11-24 · 시안 A-a + A-d) — 벙커 씬은 네모 방(벽 넷 · 고정 자리 셋)으로 구워져 있다.
/// 씬을 다시 만들지 않고, 들어올 때 굴 모양에 맞춘다.
///   · 바닥 상자를 판(BunkerLayout 44 × 32) 크기로, 네모 벽 넷은 끈다
///   · 굴 벽 · 고목 밑동은 0.5m 칸마다 부딪힘 상자(BunkerHollow.WallCells · TrunkCells), 뿌리 기둥 넷은 원기둥
///   · 창고 · 파밍 출발 · 설계도 자리를 BunkerLayout 의 새 자리로 옮긴다
///   · 예전 세이브의 건물이 굴 밖 · 막이 · 다른 자리에 걸리면 기본 자리로 옮긴다 (약탕간은 늘 샘 곁)
///   · 플레이어를 스폰 자리로 (Start 에서 — 카메라가 Awake 에서 잰 간격을 지킨다)
/// </summary>
public static class BunkerHollowRoom
{
    private const string RootName = "Bunker Hollow Walls";
    private const float WallHeight = 2.4f;

    public static void Ensure()
    {
        if (GameObject.Find(RootName) != null)
            return;

        GameObject room = GameObject.Find("Bunker Room");
        if (room != null)
        {
            foreach (Transform child in room.transform)
            {
                if (child.name == "Floor")
                {
                    child.localPosition = new Vector3(0f, -0.25f, 0f);
                    child.localScale = new Vector3(BunkerLayout.RoomWidth, 0.5f, BunkerLayout.RoomDepth);
                }
                else if (child.name.StartsWith("Wall_"))
                    child.gameObject.SetActive(false);
            }
        }

        var root = new GameObject(RootName) { isStatic = true };
        foreach (Vector2 c in BunkerHollow.WallCells())
            AddBox(root, c);
        foreach (Vector2 c in BunkerHollow.TrunkCells())
            AddBox(root, c);
        foreach (Vector3 p in BunkerHollow.Pillars)
        {
            var cap = root.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(p.x, WallHeight * 0.5f, p.y);
            cap.radius = p.z * 0.9f;
            cap.height = WallHeight + p.z * 2f;
            cap.direction = 1;
        }

        MoveStations();
    }

    private static void AddBox(GameObject root, Vector2 c)
    {
        var box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(c.x, WallHeight * 0.5f, c.y);
        box.size = new Vector3(0.5f, WallHeight, 0.5f);
    }

    /// <summary>씬에 구운 고정 자리 셋을 굴의 새 자리로.</summary>
    private static void MoveStations()
    {
        foreach (BunkerStation s in Object.FindObjectsByType<BunkerStation>(FindObjectsInactive.Include))
        {
            if (s.transform.parent != null)
                continue;   // 건물 · 샘 아래 자리는 제 뿌리가 옮긴다
            switch (s.StationKind)
            {
                case BunkerStation.Kind.Stash: s.transform.position = BunkerLayout.StashPosition; break;
                case BunkerStation.Kind.Departure: s.transform.position = BunkerLayout.DeparturePosition; break;
                case BunkerStation.Kind.Blueprint: s.transform.position = BunkerLayout.BlueprintPosition; break;
            }
        }
    }

    /// <summary>
    /// 예전 자리 그대로인 건물 중 굴 모양에 맞지 않는 것을 기본 자리로 옮긴다 — 세우기(BunkerBuildings.Rebuild) 직전마다.
    /// 세이브는 여기서 쓰지 않는다(세이브를 읽는 도중에도 불린다) — 다음 저장 때 함께 적힌다.
    /// </summary>
    public static void FixPlacedBuildings()
    {
        var placed = new List<KeyValuePair<string, BuildingPose>>(BuildingManager.State.Placed);
        bool changed = false;
        foreach (var pair in placed)
        {
            BuildingDefinition d = BuildingTable.Find(pair.Key);
            if (d == null)
                continue;
            if (BunkerLayout.TryFixedPose(pair.Key, out BuildingPose fixedPose))
            {
                if (!Same(pair.Value, fixedPose)) { BuildingManager.State.Place(pair.Key, fixedPose); changed = true; }
                continue;
            }
            if (BunkerLayout.CanPlace(BunkerLayout.Footprint(d, pair.Value), Occupied(pair.Key)))
                continue;
            if (BunkerLayout.TryDefaultPose(pair.Key, out BuildingPose home) && BunkerLayout.CanPlace(BunkerLayout.Footprint(d, home), Occupied(pair.Key)))
            {
                BuildingManager.State.Place(pair.Key, home);
                changed = true;
            }
        }
        if (changed)
            UnityEngine.Debug.Log("[BunkerHollow] 굴 모양에 맞지 않던 건물을 기본 자리로 옮겼다");
    }

    private static bool Same(BuildingPose a, BuildingPose b) => Mathf.Approximately(a.X, b.X) && Mathf.Approximately(a.Z, b.Z) && a.Turns == b.Turns;

    /// <summary>다른 건물 · 고정 자리 · 화로 · 멍석 — 놓을 수 없는 바닥 (플레이어 자리는 빼고).</summary>
    public static IEnumerable<Rect> Occupied(string exceptId)
    {
        yield return BunkerLayout.FixedRect(BunkerLayout.StashPosition);
        yield return BunkerLayout.FixedRect(BunkerLayout.DeparturePosition);
        yield return BunkerLayout.FixedRect(BunkerLayout.BlueprintPosition);
        yield return BunkerLayout.FixedRect(BunkerLayout.SpringPosition);
        yield return BunkerLayout.FixedRect(BunkerLayout.HearthPosition);
        yield return BunkerLayout.MatRect;

        BuildingDefinition apothecary = BuildingTable.Find(BuildingTable.Apothecary);
        if (apothecary != null && exceptId != BuildingTable.Apothecary)
            yield return BunkerLayout.Footprint(apothecary, BunkerLayout.ApothecaryPose);

        foreach (KeyValuePair<string, BuildingPose> pair in BuildingManager.State.Placed)
        {
            if (pair.Key == exceptId)
                continue;
            BuildingDefinition other = BuildingTable.Find(pair.Key);
            if (other != null)
                yield return BunkerLayout.Footprint(other, pair.Value);
        }
    }

    /// <summary>플레이어를 굴 스폰 자리로 — 씬에 구운 자리(옛 방 가운데)에서 옮긴다.</summary>
    public static void PlacePlayer()
    {
        var player = Object.FindAnyObjectByType<PlayerMovement>(FindObjectsInactive.Exclude);
        if (player == null)
            return;
        Vector3 to = new(BunkerLayout.Spawn.x, player.transform.position.y, BunkerLayout.Spawn.z);
        if (player.TryGetComponent(out Rigidbody rb))
        {
            rb.position = to;
            rb.linearVelocity = Vector3.zero;
        }
        player.transform.position = to;
    }
}
