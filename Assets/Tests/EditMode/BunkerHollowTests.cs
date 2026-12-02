using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Dokkaebi.Tests
{
    /// <summary>고목 뿌리 굴 (2026-11-24 · 시안 A-a + A-d) — 모양 · 걸어서 닿기 · 소품 자리.</summary>
    public class BunkerHollowTests
    {
        [SetUp]
        public void Fresh() => BunkerDressPlan.ClearCache();

        private static Vector2 Flat(Vector3 v) => new(v.x, v.z);

        // ── 걸음 격자 (0.5m) — 굴 안 · 막이 밖 · 몸 반지름 0.35m · 건물 · 고정 자리 몸은 막는다 ──
        private const float Step = 0.5f;
        private static readonly int Nx = Mathf.RoundToInt(BunkerLayout.RoomWidth / Step) + 1, Nz = Mathf.RoundToInt(BunkerLayout.RoomDepth / Step) + 1;
        private static Vector2 At(int i, int j) => new(-BunkerLayout.RoomWidth * 0.5f + i * Step, -BunkerLayout.RoomDepth * 0.5f + j * Step);
        private static (int, int) Cell(Vector2 p) => (Mathf.RoundToInt((p.x + BunkerLayout.RoomWidth * 0.5f) / Step), Mathf.RoundToInt((p.y + BunkerLayout.RoomDepth * 0.5f) / Step));

        private static Dictionary<string, Rect> Bodies()
        {
            var bodies = new Dictionary<string, Rect>
            {
                ["stash"] = Centered(Flat(BunkerLayout.StashPosition), 1.6f, 1.2f),
                ["departure"] = Centered(Flat(BunkerLayout.DeparturePosition), 1.6f, 1.2f),
                ["blueprint"] = Centered(Flat(BunkerLayout.BlueprintPosition), 1.6f, 1.2f),
            };
            foreach (BuildingDefinition d in BuildingTable.All)
                if (BunkerLayout.TryDefaultPose(d.Id, out BuildingPose pose))
                    bodies[d.Id] = BunkerLayout.Footprint(d, pose);
            return bodies;
        }

        private static Rect Centered(Vector2 c, float w, float d) => new(c.x - w * 0.5f, c.y - d * 0.5f, w, d);

        private static bool[,] Reach(Vector2 from)
        {
            var bodies = Bodies().Values;
            var open = new bool[Nx, Nz];
            for (int i = 0; i < Nx; i++)
            for (int j = 0; j < Nz; j++)
            {
                Vector2 p = At(i, j);
                bool ok = BunkerHollow.Walkable(p, 0.35f) && BunkerHollow.SpringQ(p) >= 1f;
                foreach (Rect r in bodies)
                    if (ok && new Rect(r.x - 0.3f, r.y - 0.3f, r.width + 0.6f, r.height + 0.6f).Contains(p)) ok = false;
                open[i, j] = ok;
            }
            var seen = new bool[Nx, Nz];
            var q = new Queue<(int, int)>();
            (int si, int sj) = Cell(from);
            Assert.IsTrue(open[si, sj], $"시작 칸 {from} 이 막혀 있다");
            seen[si, sj] = true; q.Enqueue((si, sj));
            while (q.Count > 0)
            {
                var (i, j) = q.Dequeue();
                foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int a = i + di, b = j + dj;
                    if (a < 0 || b < 0 || a >= Nx || b >= Nz || !open[a, b] || seen[a, b]) continue;
                    seen[a, b] = true; q.Enqueue((a, b));
                }
            }
            return seen;
        }

        [Test]
        public void 출발에서_모든_시설_앞까지_걸어서_닿는다()
        {
            bool[,] seen = Reach(Flat(BunkerLayout.DeparturePosition) + new Vector2(0f, 1.0f));
            var targets = new Dictionary<string, Vector2>
            {
                ["스폰"] = Flat(BunkerLayout.Spawn),
                ["곳간 앞"] = Flat(BunkerLayout.StashPosition) + new Vector2(0f, -1.5f),
                ["설계도 앞"] = Flat(BunkerLayout.BlueprintPosition) + new Vector2(0f, -1.3f),
                ["샘가"] = Flat(BunkerLayout.SpringPosition) + new Vector2(0f, -2.3f),
                ["돌문 앞"] = Flat(BunkerLayout.GatePosition) + new Vector2(0f, -1.2f),
                ["영감"] = Flat(BunkerLayout.ElderPosition),
            };
            foreach (BuildingDefinition d in BuildingTable.All)
                if (BunkerLayout.TryDefaultPose(d.Id, out BuildingPose pose))
                    targets[d.Name + " 앞"] = new Vector2(pose.X, pose.Z - d.Depth * 0.5f - 0.6f);
            foreach (var pair in targets)
            {
                (int i, int j) = Cell(pair.Value);
                Assert.IsTrue(seen[i, j], $"{pair.Key} {pair.Value} 에 걸어서 닿지 못한다");
            }
        }

        [Test]
        public void 고정_자리와_건물_기본_자리는_굴_안이고_서로_겹치지_않는다()
        {
            var rects = new List<(string, Rect)>
            {
                ("곳간", BunkerLayout.FixedRect(BunkerLayout.StashPosition)), ("출발", BunkerLayout.FixedRect(BunkerLayout.DeparturePosition)),
                ("설계도", BunkerLayout.FixedRect(BunkerLayout.BlueprintPosition)), ("샘", BunkerLayout.FixedRect(BunkerLayout.SpringPosition)),
                ("화로", BunkerLayout.FixedRect(BunkerLayout.HearthPosition)),
            };
            foreach (BuildingDefinition d in BuildingTable.All)
                if (BunkerLayout.TryDefaultPose(d.Id, out BuildingPose pose))
                    rects.Add((d.Name, BunkerLayout.Footprint(d, pose)));
            for (int i = 0; i < rects.Count; i++)
            {
                Assert.IsTrue(BunkerHollow.RectInside(rects[i].Item2), $"{rects[i].Item1} 이 굴 밖");
                for (int k = i + 1; k < rects.Count; k++)
                    Assert.IsFalse(rects[i].Item2.Overlaps(rects[k].Item2), $"{rects[i].Item1} · {rects[k].Item1} 이 겹친다");
            }
        }

        [Test]
        public void 굴_모양은_막이와_벽을_가진다()
        {
            Assert.IsFalse(BunkerHollow.Walkable(BunkerHollow.TrunkCenter), "고목 밑동은 막힌다");
            foreach (Vector3 p in BunkerHollow.Pillars)
                Assert.IsFalse(BunkerHollow.Walkable(new Vector2(p.x, p.y)), "뿌리 기둥은 막힌다");
            Assert.IsFalse(BunkerHollow.Walkable(new Vector2(-20f, -14f)), "남서 모서리는 굴 밖");
            Assert.IsTrue(BunkerHollow.Walkable(Flat(BunkerLayout.Spawn), 1f), "스폰은 넉넉히 굴 안");
            Assert.Greater(BunkerHollow.WallCells().Count, 100, "벽 부딪힘 칸");
        }

        [Test]
        public void 뿌리벽_윤곽은_굴을_한_바퀴_돈다()
        {
            var loop = BunkerHollow.OutlineLoop(0.5f);
            Assert.Greater(loop.Count, 150, "굴 둘레 약 100m 를 0.5m 마다");
            for (int i = 0; i < loop.Count; i++)
            {
                Vector2 a = loop[i], b = loop[(i + 1) % loop.Count];
                Assert.Less(Vector2.Distance(a, b), 1.0f, $"윤곽이 {a} 에서 끊긴다");
                Assert.Less(Mathf.Abs(BunkerHollow.RoomSd(a)), 0.1f, $"{a} 가 벽 위가 아니다");
            }
        }

        [Test]
        public void 소품은_길_위와_시설_앞에_두지_않는다()
        {
            Assert.Greater(BunkerDressPlan.Props.Count, 35, "놓을 곳을 못 찾아 빠진 소품이 너무 많다");
            foreach (BunkerDressPlan.Placement p in BunkerDressPlan.Props)
            {
                Assert.GreaterOrEqual(BunkerHollow.PathDistance(p.At), BunkerDressPlan.PathClear - 1e-4f, $"{p.Sprite} {p.At} 이 길 위");
                Assert.IsFalse(BunkerDressPlan.InKeepOut(p.At), $"{p.Sprite} {p.At} 이 시설 앞");
                Assert.Less(BunkerHollow.WalkSd(p.At), -0.5f, $"{p.Sprite} {p.At} 이 벽 · 막이에 붙었다");
            }
        }

        [Test]
        public void 소품_자리는_늘_같다()
        {
            var first = new List<BunkerDressPlan.Placement>(BunkerDressPlan.Props);
            BunkerDressPlan.ClearCache();
            var again = new List<BunkerDressPlan.Placement>(BunkerDressPlan.Props);
            Assert.AreEqual(first.Count, again.Count);
            for (int i = 0; i < first.Count; i++)
            {
                Assert.AreEqual(first[i].Sprite, again[i].Sprite);
                Assert.AreEqual(first[i].At, again[i].At);
                Assert.AreEqual(first[i].Flip, again[i].Flip);
            }
        }

        [Test]
        public void 방_가운데도_비지_않는다()
        {
            int center = 0;
            foreach (BunkerDressPlan.Placement p in BunkerDressPlan.Props)
                if (Mathf.Abs(p.At.x) < 9f && Mathf.Abs(p.At.y + 1f) < 6f)
                    center++;
            Assert.GreaterOrEqual(center, 6, "가운데 빈 땅의 작은 덩이 (A-a)");
        }

        [Test]
        public void 상인은_가게_앞마당_옆에_서서_가운데_살림을_가리지_않는다()
        {
            // 2026-11-25 · 결정 2-167 ⑧ — 처마 밖 앞마당(YardDepth) 안, 가운데에서 비켜 선다
            foreach (BuildingDefinition d in BuildingTable.All)
            {
                if (d.Id == BuildingTable.Workbench) continue;
                Vector3 m = BunkerHanok.MerchantSpot(d);
                float hz = d.Depth * 0.5f - 0.25f;
                Assert.Greater(Mathf.Abs(m.x), 0.4f, $"{d.Name} 상인이 가운데에 선다");
                Assert.Less(Mathf.Abs(m.x), d.Width * 0.5f, $"{d.Name} 상인이 건물 폭 밖");
                Assert.That(m.z, Is.InRange(-hz, -hz + BunkerHanok.YardDepth), $"{d.Name} 상인이 앞마당 밖");
            }
        }

        [Test]
        public void 돌문_석등은_걸을_수_있는_굴_바닥에_선다()
        {
            // 석등 불빛은 바닥에 굽는다 — 굴 안 바닥이어야 보인다 (점 빛을 늘리지 않는다)
            foreach (Vector2 l in BunkerDressPlan.GateLanterns)
                Assert.Less(BunkerHollow.RoomSd(l), 0f, $"석등 {l} 이 굴 밖");
            Assert.IsTrue(BunkerDressPlan.InKeepOut(BunkerDressPlan.GateLanterns[0]), "돌문 앞에는 소품을 두지 않는다");
        }

        [Test]
        public void 가운데_바닥에_뿌리_혹과_화로_곁_살림이_놓인다()
        {
            // 2026-11-25 · 결정 2-167 ⑪ — 너른 가운데 바닥이 밋밋하지 않게 (길 · 시설 앞은 Allowed 가 비운다)
            int humps = 0, hearth = 0;
            foreach (BunkerDressPlan.Placement p in BunkerDressPlan.Props)
            {
                if (p.Sprite == "root_hump" || p.Sprite == "surface_roots") humps++;
                if ((p.Sprite == "firewood_stack" || p.Sprite == "sitting_log") && Vector2.Distance(p.At, Flat(BunkerLayout.HearthPosition)) < 3.5f) hearth++;
            }
            Assert.GreaterOrEqual(humps, 6, "뿌리 혹 · 얕은 뿌리가 너무 적다");
            Assert.AreEqual(2, hearth, "화로 곁 장작더미 · 앉는 통나무");
            int rack = 0, stones = 0;
            foreach (BunkerDressPlan.Placement p in BunkerDressPlan.Props)
            {
                if ((p.Sprite == "drying_rack" || p.Sprite == "root_basket") && Vector2.Distance(p.At, Flat(BunkerLayout.HearthPosition)) < 4f) rack++;
                if (p.Sprite == "stone_cluster") stones++;
            }
            Assert.AreEqual(2, rack, "화로 곁 말림 걸대 · 뿌리 바구니");
            Assert.AreEqual(3, stones, "가운데 돌무더기 셋");
        }

        [Test]
        public void 소품_그림은_소굴_것이다()
        {
            var seen = new HashSet<string>();
            foreach (BunkerDressPlan.Placement p in BunkerDressPlan.Props)
                if (seen.Add(p.Sprite) && !BunkerHollowMesh.Has3D(p.Sprite))   // 3D 로만 세우는 소품(뿌리 혹 · 장작더미 …)은 그림이 없다
                    Assert.IsNotNull(Resources.Load<Texture2D>($"Props/{p.Sprite}"), p.Sprite);
        }
    }
}
