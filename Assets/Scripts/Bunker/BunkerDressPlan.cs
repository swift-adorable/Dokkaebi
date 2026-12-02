using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 【소굴 소품 자리】 (2026-11-24 · 시안 A-a + A-d · .claude/rules/map-dressing.md) — 고목 뿌리 굴에 소굴 제 소품(Resources/Props)을 둔다.
///   · 쓰임 곁에 자연스럽게: 곳간 굴의 항아리 · 자루 · 상자, 샘가 물동이 · 고사리 · 이끼, 출발 굴길의 짚 · 짐, 설계도 곁 장부 · 걸상,
///     뿌리 기둥 밑 버섯, 벽가 뿌리 · 버섯, 가운데 빈 땅의 작은 덩이(A-a) — 무리 공식은 쓰지 않는다
///   · 길 · 시설 몸과 앞 · 건물 기본 자리 · 샘물 · 물줄기 · 화로 · 멍석 · 스폰 · 돌문 · 영감 자리는 비운다
///   · 매단 등잔 여덟 — 뿌리 기둥 · 벽 뿌리에서 늘어뜨린다(점 빛 없음 — 불빛은 바닥 그림에 구웠다)
/// MonoBehaviour · Resources 를 쓰지 않는다 — EditMode 테스트가 그대로 부른다. 같은 씨앗이라 늘 같은 모습.
/// 시안: scratchpad bunker_A/spec.py (System.Random 과 같은 수열로 옮긴 것).
/// </summary>
public static class BunkerDressPlan
{
    public readonly struct Placement
    {
        public readonly string Sprite;
        public readonly Vector2 At;
        public readonly bool Flip;
        public Placement(string sprite, Vector2 at, bool flip) { Sprite = sprite; At = at; Flip = flip; }
    }

    /// <summary>소품이 길 가운데 선에서 떨어질 거리 (m).</summary>
    public const float PathClear = 1.5f;
    private const float MinGap = 0.55f;
    public const int Seed = 7;

    /// <summary>놓을 곳 — (가운데 x, z, 퍼짐 반지름, 그림들). 같은 그림을 여럿 넣어 작은 것은 무더기로 보이게.</summary>
    private static readonly (float x, float z, float r, string[] sprites)[] Spots =
    {
        (-15.0f, 9.6f, 1.6f, new[] { "clay_jar_with_a_lid", "clay_jar_with_a_lid", "clay_jar_with_a_lid", "cracked_clay_pot", "cracked_clay_pot",
                                      "patched_sack", "small_sack_of_grain", "small_wooden_crate", "woven_basket" }),            // 곳간 굴
        (9.8f, 8.4f, 1.3f, new[] { "bucket_of_water", "clay_water_jug", "rusty_bucket" }),                                       // 샘가 물동이
        (13.0f, 11.3f, 1.4f, new[] { "cave_fern", "cave_fern", "glowing_moss_patch", "lichen_covered_stone" }),                  // 샘 뒤 이끼
        (-3.4f, -13.4f, 1.0f, new[] { "small_hay_bale", "pile_of_straw", "pile_of_straw" }),                                     // 출발 굴길 짚
        (3.2f, -13.2f, 0.9f, new[] { "small_wooden_crate", "patched_sack" }),                                                    // 출발 짐
        (3.4f, -1.8f, 0.7f, new[] { "small_pile_of_dusty_books", "broken_wooden_stool" }),                                       // 설계도 곁
        (-8.2f, 1.9f, 1.2f, new[] { "small_ring_of_mushrooms", "white_puffball_mushroom", "tall_ink_cap_mushroom" }),            // 기둥 밑 버섯
        (8.8f, -0.1f, 1.1f, new[] { "orange_shelf_fungus", "glowing_moss_patch", "white_puffball_mushroom" }),
        (-4.2f, -10.2f, 1.0f, new[] { "mossy_log_piece", "small_ring_of_mushrooms" }),
        (13.2f, -7.9f, 1.0f, new[] { "tangle_of_roots", "orange_shelf_fungus" }),
        (-6.5f, 9.4f, 1.4f, new[] { "tangle_of_roots", "tangle_of_roots", "tall_ink_cap_mushroom" }),                            // 고목 밑동 곁
        (6.0f, -4.5f, 1.4f, new[] { "pile_of_pebbles", "pile_of_pebbles", "lichen_covered_stone" }),
        (-11.5f, -2.0f, 1.4f, new[] { "pile_of_pebbles", "lichen_covered_stone", "cave_fern" }),
        (18.5f, 1.0f, 1.0f, new[] { "tangle_of_roots", "white_puffball_mushroom" }),                                             // 벽가
        (-18.8f, 3.0f, 1.0f, new[] { "tangle_of_roots", "cave_fern" }),
        // A-a — 가운데 빈 땅의 작은 덩이
        (-3.4f, 2.4f, 0.9f, new[] { "small_ring_of_mushrooms", "pile_of_pebbles" }),
        (4.6f, 2.8f, 0.9f, new[] { "lichen_covered_stone", "cave_fern" }),
        (-5.6f, -3.4f, 0.9f, new[] { "mossy_log_piece", "white_puffball_mushroom" }),
        (5.4f, -7.2f, 0.9f, new[] { "pile_of_pebbles", "pile_of_pebbles", "glowing_moss_patch" }),
        // 2026-11-25 · 가운데 너른 바닥에 살림 · 숨결 — 땅을 뚫은 뿌리 혹 · 얕은 뿌리 가닥 · 자갈, 기둥 둘레 이끼, 화로 곁 장작더미 · 앉는 통나무
        // (뒤에 붙여 앞 소품 자리 수열은 그대로)
        (-5.2f, -0.8f, 0.6f, new[] { "firewood_stack" }),                                                                         // 화로 곁
        (-3.0f, 0.5f, 0.7f, new[] { "sitting_log" }),
        (-1.8f, 2.8f, 1.2f, new[] { "root_hump", "pile_of_pebbles" }),
        (6.8f, 0.2f, 1.2f, new[] { "root_hump", "surface_roots" }),
        (2.2f, -6.2f, 1.1f, new[] { "surface_roots", "lichen_covered_stone" }),
        (-7.2f, -5.4f, 1.2f, new[] { "root_hump", "pile_of_pebbles" }),
        (10.6f, 2.8f, 1.1f, new[] { "surface_roots" }),
        (-6.2f, 4.8f, 1.1f, new[] { "surface_roots", "lichen_covered_stone" }),
        (3.8f, 4.4f, 1.0f, new[] { "root_hump" }),
        (-9.6f, 2.6f, 0.9f, new[] { "glowing_moss_patch", "cave_fern" }),                                                         // 기둥 둘레 이끼
        (10.1f, 0.8f, 0.9f, new[] { "glowing_moss_patch", "lichen_covered_stone" }),
        (-3.0f, -9.6f, 0.9f, new[] { "glowing_moss_patch", "pile_of_pebbles" }),
        (12.0f, -7.4f, 0.9f, new[] { "glowing_moss_patch", "cave_fern" }),
        // 2026-11-25 (2) · 가운데가 빈 벌판으로 보이지 않게 — 돌무더기 셋 · 화로 곁 말림 걸대 · 뿌리 바구니 · 기둥 둘레 이끼 더
        (-0.8f, 4.6f, 1.0f, new[] { "stone_cluster", "pile_of_pebbles" }),
        (6.4f, -3.4f, 1.0f, new[] { "stone_cluster", "cave_fern" }),
        (-7.6f, -2.4f, 1.0f, new[] { "stone_cluster", "lichen_covered_stone" }),
        (-5.9f, -2.5f, 1.1f, new[] { "drying_rack" }),
        (-5.6f, -1.5f, 0.6f, new[] { "root_basket" }),
        (-7.0f, 4.4f, 1.0f, new[] { "glowing_moss_patch", "glowing_moss_patch", "cave_fern" }),
        (7.4f, 2.6f, 1.0f, new[] { "glowing_moss_patch", "glowing_moss_patch", "cave_fern" }),
        (-2.8f, -8.0f, 1.0f, new[] { "glowing_moss_patch", "cave_fern" }),
    };

    /// <summary>매단 등잔 — 뿌리 기둥 · 벽 뿌리 곁 (x, z).</summary>
    public static readonly Vector2[] Lamps =
    {
        new(-8.2f, 2.3f), new(8.8f, 0.5f), new(-4.2f, -7.8f), new(13.2f, -5.5f), new(-12.0f, 7.6f), new(1.2f, 7.7f), new(10.4f, 6.9f), new(1.6f, -12.4f),
    };

    /// <summary>
    /// 돌문을 세우는 자리 — 홈(GatePosition)에서 조금 앞 · 왼쪽, 고목 밑동을 파고 앉는다 (2026-11-25 · 1.3배로 키워 고목 쪽으로).
    /// 상호작용 · 길 · 걸어 닿기는 GatePosition 그대로.
    /// </summary>
    public static readonly Vector3 GateVisual = BunkerLayout.GatePosition + new Vector3(-0.3f, 0f, -0.4f);

    /// <summary>돌문 양옆 석등 (x, z) — 바닥에 불빛을 굽는다(점 빛을 늘리지 않는다).</summary>
    public static readonly Vector2[] GateLanterns =
    {
        new(GateVisual.x - 2.5f, GateVisual.z - 1.95f), new(GateVisual.x + 2.5f, GateVisual.z - 1.95f),
    };

    // ── 비울 자리 ──────────────────────────────────────────
    private static Vector2 Flat(Vector3 v) => new(v.x, v.z);
    private static Rect Centered(Vector2 c, float w, float d) => new(c.x - w * 0.5f, c.y - d * 0.5f, w, d);
    private static Rect Grow(Rect r, float m) => new(r.x - m, r.y - m, r.width + m * 2f, r.height + m * 2f);

    private static List<Rect> keepRects;

    /// <summary>시설 몸 · 앞자리 · 건물 기본 자리(몸 + 앞 1.2m, 그림 폭) · 멍석.</summary>
    public static List<Rect> KeepOutRects
    {
        get
        {
            if (keepRects != null) return keepRects;
            Vector2 stash = Flat(BunkerLayout.StashPosition), depart = Flat(BunkerLayout.DeparturePosition);
            keepRects = new List<Rect>
            {
                Grow(Centered(stash, 2f, 2f), 0.6f), Centered(stash + new Vector2(0f, -2.0f), 3f, 2f),
                Grow(Centered(depart, 2f, 2f), 0.6f), Centered(depart + new Vector2(0f, 2.0f), 3f, 2f),
                Grow(Centered(Flat(BunkerLayout.BlueprintPosition), 2f, 2f), 0.6f),
                Grow(BunkerLayout.MatRect, 0.3f),
            };
            foreach (string id in new[] { BuildingTable.Workbench, BuildingTable.Smithy, BuildingTable.GeneralStore, BuildingTable.LedgerRoom, BuildingTable.Apothecary })
            {
                BuildingDefinition d = BuildingTable.Find(id);
                if (d != null && BunkerLayout.TryDefaultPose(id, out BuildingPose pose))
                    keepRects.Add(Centered(new Vector2(pose.X, pose.Z - 0.6f), 6f, d.Depth + 2.4f));
            }
            return keepRects;
        }
    }

    /// <summary>소품을 두지 않을 곳인가 (길은 따로 — Allowed).</summary>
    public static bool InKeepOut(Vector2 p)
    {
        foreach (Rect r in KeepOutRects)
            if (r.Contains(p)) return true;
        if (Near(p, BunkerLayout.Spawn, 1.6f) || Near(p, GateVisual + new Vector3(0f, 0f, -0.8f), 3.2f) || Near(p, BunkerLayout.ElderPosition, 1.2f)
            || Near(p, BunkerLayout.HearthPosition, 1.4f))
            return true;
        if (BunkerHollow.SpringQ(p) < 1.25f) return true;
        return BunkerHollow.TrickleDistance(p) < 0.6f;
    }

    private static bool Near(Vector2 p, Vector3 c, float r) => (p - Flat(c)).sqrMagnitude < r * r;

    /// <summary>소품을 둘 수 있는 땅 — 굴 안(벽 · 막이에서 0.6m) · 길 밖 · 비울 곳 밖.</summary>
    public static bool Allowed(Vector2 p)
        => BunkerHollow.WalkSd(p) < -0.6f && BunkerHollow.PathDistance(p) >= PathClear && !InKeepOut(p);

    // ── 소품 자리 ──────────────────────────────────────────
    private static List<Placement> props;

    /// <summary>소품 자리 (늘 같은 모습). 놓을 곳을 못 찾은 그림은 억지로 두지 않고 뺀다.</summary>
    public static IReadOnlyList<Placement> Props
    {
        get
        {
            if (props != null) return props;
            props = new List<Placement>();
            var rnd = new System.Random(Seed);
            var taken = new List<Vector2>();
            foreach (var (x, z, r, sprites) in Spots)
                foreach (string sprite in sprites)
                    for (int tries = 0; tries < 50; tries++)
                    {
                        float g = 1f + tries * 0.03f;   // 못 찾으면 조금씩 넓혀 본다
                        double a = rnd.NextDouble() * System.Math.PI * 2.0, d = System.Math.Sqrt(rnd.NextDouble()) * r * g;
                        var p = new Vector2(x + (float)(System.Math.Cos(a) * d), z + (float)(System.Math.Sin(a) * d * 0.7));   // 앞뒤로 덜 퍼지게
                        if (!Allowed(p) || TooClose(p, taken)) continue;
                        taken.Add(p);
                        props.Add(new Placement(sprite, p, rnd.NextDouble() < 0.5));
                        break;
                    }
            return props;
        }
    }

    private static bool TooClose(Vector2 p, List<Vector2> taken)
    {
        foreach (Vector2 q in taken)
            if ((q - p).sqrMagnitude < MinGap * MinGap) return true;
        return false;
    }

    /// <summary>테스트 · 다시 굽기용.</summary>
    public static void ClearCache()
    {
        props = null;
        keepRects = null;
    }
}
