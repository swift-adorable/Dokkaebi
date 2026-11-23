using NUnit.Framework;
using UnityEngine;

namespace Dokkaebi.Tests
{
    /// <summary>결정 2-147 — 장 맵 배치 틀(가운데 비우기 · 가장자리 채우기).</summary>
    public class DressPlanTests
    {
        private static ChapterMap Ch0 => ZoneMapTable.Of(0);

        [SetUp]
        public void Fresh() => DressPlan.ClearCache();

        [Test]
        public void 출발_자리는_공터_한가운데다()
        {
            foreach (MapAnchor a in Ch0.Anchors)
                if (a.Kind == MapAnchorKind.Start)
                    Assert.AreEqual(DressPlan.Spot.Clearing, DressPlan.Classify(Ch0, new Vector2(a.Position.x, a.Position.z)), a.ZoneId);
        }

        [Test]
        public void 길이_만나는_곳은_갈림_공터가_된다()
        {
            var junctions = DressPlan.Junctions(PixelDress.Paths(0));
            Assert.GreaterOrEqual(junctions.Count, 3, "고목 앞 · 0-2 갈래 · 방앗간 갈림");
            Assert.IsTrue(junctions.Exists(j => (j - new Vector2(20f, 0f)).sqrMagnitude < 4f), "고목 앞 두 갈래");
            Assert.IsTrue(junctions.Exists(j => (j - new Vector2(64f, 0f)).sqrMagnitude < 4f), "0-2 갈래");
        }

        [Test]
        public void 디딤돌은_공터_안이나_멀리에는_깔지_않는다()
        {
            foreach (Vector2 s in DressPlan.SteppingStones(Ch0))
            {
                float d = DressPlan.ClearingDistance(Ch0, s, out _);
                Assert.LessOrEqual(d, DressPlan.StoneApproach + 1f);
            }
            Assert.Greater(DressPlan.SteppingStones(Ch0).Count, 0);
        }

        [Test]
        public void 물_안과_물가를_가린다()
        {
            // 못 (물 네모)
            MapBlock pond = System.Array.Find(Ch0.Blocks, b => b.Kind == MapBlockKind.Water);
            Assert.AreEqual(DressPlan.Spot.Water, DressPlan.Classify(Ch0, pond.Center));
            // 굽이치는 냇물 (결정 2-159) — 가운데는 물, 둑에서 0.8m 밖은 물가
            MapStream st = Ch0.Streams[0];
            float cx = st.CenterXAt(10f);
            Assert.AreEqual(DressPlan.Spot.Water, DressPlan.Classify(Ch0, new Vector2(cx, 10f)));
            float x = cx;
            while (st.SignedDistance(new Vector2(x, 10f)) < 0f) x += 0.05f;
            Assert.AreEqual(DressPlan.Spot.WaterRim, DressPlan.Classify(Ch0, new Vector2(x + 0.8f, 10f)));
        }

        [Test]
        public void 냇물은_곧지_않고_굽이친다()
        {
            Assert.AreEqual(1, Ch0.Streams.Length, "0장 냇물 하나");
            MapStream st = Ch0.Streams[0];
            float lo = float.MaxValue, hi = float.MinValue;
            for (float z = -110f; z <= 110f; z += 2f)
            {
                float x = st.CenterXAt(z);
                Assert.IsFalse(float.IsNaN(x), $"z {z} 에서 냇물이 끊겼다");
                lo = Mathf.Min(lo, x); hi = Mathf.Max(hi, x);
            }
            Assert.GreaterOrEqual(hi - lo, 12f, "굽이 폭");
            Assert.LessOrEqual(hi - lo, 26f, "너무 크게 굽이치면 집터 · 길을 덮는다");
            Assert.LessOrEqual(st.Bounds.yMin, -Ch0.HalfSize.y, "남쪽 끝까지");
            Assert.GreaterOrEqual(st.Bounds.yMax, Ch0.HalfSize.y, "북쪽 끝까지");
        }

        [Test]
        public void 냇물_거리는_가운데_선을_따라_잰다()
        {
            MapStream st = Ch0.Streams[0];
            foreach (float z in new[] { -60f, -22f, 14f, 60f })
            {
                float cx = st.CenterXAt(z);
                Assert.Less(st.SignedDistance(new Vector2(cx, z)), -3f, $"z {z} 가운데는 깊이 물 안");
                Assert.Greater(DressPlan.WaterDistance(Ch0, new Vector2(cx + 12f, z), out bool inside), 5f, $"z {z} 12m 옆은 물 밖");
                Assert.IsFalse(inside);
            }
            // 곧은 냇물이었다면 물이었을 자리가 이제는 뭍 (z 22 에서 냇물은 동쪽으로 굽었다)
            Assert.Greater(DressPlan.WaterDistance(Ch0, new Vector2(-44f, 22f), out bool was), 0.5f);
            Assert.IsFalse(was);
        }

        [Test]
        public void 냇물은_막지_않고_비밀_통로는_물_안이다()
        {
            foreach (MapBlock b in Ch0.Blocks)
                if (b.Kind == MapBlockKind.Water) Assert.IsFalse(b.Solid);
            Assert.AreEqual(0, ObstacleRules.LayerFor(new MapBlock(MapBlockKind.Water, -40f, 0f, 9f, 0.08f, 230f)), "물은 막지 않는다");
            foreach (MapAnchor a in Ch0.Anchors)
                if (a.Kind == MapAnchorKind.SecretExit)
                {
                    DressPlan.WaterDistance(Ch0, new Vector2(a.Position.x, a.Position.z), out bool inside);
                    Assert.IsTrue(inside, "1장 우물에서 오면 무릎 냇물 안에 선다");
                }
        }

        [Test]
        public void 길은_예전처럼_냇물을_건넌다()
        {
            MapStream st = Ch0.Streams[0];
            // 큰길 · 언덕 북쪽 길 · 냇가 쉼터 남쪽 길 — 냇물 양쪽에 점이 있다
            foreach (int k in new[] { 0, 8, 9 })
            {
                bool west = false, east = false;
                foreach (Vector2 p in PixelDress.Chapter0Paths[k])
                {
                    float cx = st.CenterXAt(p.y);
                    if (p.x < cx) west = true; else east = true;
                }
                Assert.IsTrue(west && east, $"길 {k}");
            }
        }

        [Test]
        public void 집터는_냇물에_잠기지_않는다()
        {
            foreach (var (_, c, size) in LockSiteTable.Chapter0Plots)
                for (float x = -0.5f; x <= 0.5f; x += 0.1f)
                for (float z = -0.5f; z <= 0.5f; z += 0.1f)
                {
                    Vector2 p = c + new Vector2(x * size.x, z * size.y);
                    DressPlan.WaterDistance(Ch0, p, out bool inside);
                    Assert.IsFalse(inside, $"집터 {c} 의 {p}");
                }
            // 실제로 세워지는 열린 집 — 냇물 위에 서지 않는다 (물 네모만 피하던 때 굽은 냇물 위에 한 채가 섰다)
            foreach (ZoneArea area in Ch0.Areas)
                foreach (LockSite site in LockSiteTable.OpenHouses(Ch0, area.ZoneId))
                {
                    Rect r = site.Footprint;
                    for (float x = r.xMin; x <= r.xMax; x += 1f)
                    for (float z = r.yMin; z <= r.yMax; z += 1f)
                    {
                        DressPlan.WaterDistance(Ch0, new Vector2(x, z), out bool inside);
                        Assert.IsFalse(inside, $"{site.ZoneId} 집 {r}");
                    }
                    UnityEngine.Debug.Log($"[집터] {site.ZoneId} {r}");
                }
        }

        [Test]
        public void 같은_장은_늘_같은_틀이다()
        {
            int n = DressPlan.Clearings(Ch0).Count;
            int stones = DressPlan.SteppingStones(Ch0).Count;
            DressPlan.ClearCache();
            Assert.AreEqual(n, DressPlan.Clearings(Ch0).Count);
            Assert.AreEqual(stones, DressPlan.SteppingStones(Ch0).Count);
        }
    }
}
