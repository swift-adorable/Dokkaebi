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
            // 0장 남해도판 (결정 2-164) — 고목 둘레길 양쪽 갈림(큰길 · 북쪽 바닷길이 둘레길과 만나는 곳)과 그 밖의 갈림들
            var junctions = DressPlan.Junctions(PixelDress.Paths(0));
            Assert.GreaterOrEqual(junctions.Count, 10, "오솔길 그물 — 갈림이 많다");
            MapBlock tree = System.Array.Find(Ch0.Blocks, b => b.Kind == MapBlockKind.Tree);
            Vector2 west = tree.Center + new Vector2(-22f, 0f), east = tree.Center + new Vector2(22f, 0f);
            Assert.IsTrue(junctions.Exists(j => (j - west).sqrMagnitude < 9f), "고목 서쪽 갈림 (큰길)");
            Assert.IsTrue(junctions.Exists(j => (j - east).sqrMagnitude < 9f), "고목 동쪽 갈림 (0-2)");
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

        /// <summary>남쪽 냇물(무릎 냇물) — 저수지 남쪽 둑 수문에서 남쪽 만으로 흐른다 (z 를 따라 한 번씩만 지난다).</summary>
        private static MapStream South => Ch0.Streams[1];

        [Test]
        public void 물_안과_물가를_가린다()
        {
            // 저수지 (물 덩어리)
            MapBlock pond = System.Array.Find(Ch0.Blocks, b => b.Kind == MapBlockKind.Water);
            Assert.AreEqual(DressPlan.Spot.Water, DressPlan.Classify(Ch0, pond.Center));
            // 굽이치는 냇물 — 가운데는 물, 둑에서 0.8m 밖은 물가
            MapStream st = South;
            float cx = st.CenterXAt(-60f);
            Assert.AreEqual(DressPlan.Spot.Water, DressPlan.Classify(Ch0, new Vector2(cx, -60f)));
            float x = cx;
            while (st.SignedDistance(new Vector2(x, -60f)) < 0f) x += 0.05f;
            Assert.AreEqual(DressPlan.Spot.WaterRim, DressPlan.Classify(Ch0, new Vector2(x + 0.8f, -60f)));
        }

        [Test]
        public void 냇물은_곧지_않고_굽이친다()
        {
            Assert.AreEqual(2, Ch0.Streams.Length, "0장 냇물 둘 — 저수지 남쪽 · 동쪽 둑 수문에서");
            MapStream st = South;
            float lo = float.MaxValue, hi = float.MinValue;
            for (float z = -130f; z <= 10f; z += 2f)
            {
                float x = st.CenterXAt(z);
                Assert.IsFalse(float.IsNaN(x), $"z {z} 에서 냇물이 끊겼다");
                lo = Mathf.Min(lo, x); hi = Mathf.Max(hi, x);
            }
            Assert.GreaterOrEqual(hi - lo, 12f, "굽이 폭");
            // 냇물은 저수지 물 안에서 시작해 바다(만)로 나간다
            foreach (MapStream s in Ch0.Streams)
            {
                Vector2 head = s.Line[0], mouth = s.Line[s.Line.Length - 1];
                Ch0.WaterDistance(head, out bool headWet);
                Assert.IsTrue(System.Array.Exists(Ch0.Blocks, b => b.Kind == MapBlockKind.Water && b.Contains(new Vector3(head.x, 0f, head.y), 1f)), "냇물 머리는 저수지 물 안");
                Assert.IsTrue(headWet);
                Assert.IsTrue(Ch0.IsBlocked(new Vector3(mouth.x, 0f, mouth.y), 0f) || NearSea(mouth, 10f), $"냇물 어귀 {mouth} 가 바다에 닿는다");
            }
        }

        private static bool NearSea(Vector2 p, float r)
        {
            Vector2[] coast = ZoneMapTable.CoastOf(0);
            for (int a = 0; a < 16; a++)
            {
                Vector2 q = p + new Vector2(Mathf.Cos(a * Mathf.PI / 8f), Mathf.Sin(a * Mathf.PI / 8f)) * r;
                bool inside = false;
                for (int i = 0, j = coast.Length - 1; i < coast.Length; j = i++)
                    if ((coast[i].y > q.y) != (coast[j].y > q.y) && q.x < (coast[j].x - coast[i].x) * (q.y - coast[i].y) / (coast[j].y - coast[i].y) + coast[i].x)
                        inside = !inside;
                if (!inside) return true;
            }
            return false;
        }

        [Test]
        public void 냇물_거리는_가운데_선을_따라_잰다()
        {
            MapStream st = South;
            foreach (float z in new[] { -100f, -60f, -20f })
            {
                float cx = st.CenterXAt(z);
                Assert.Less(st.SignedDistance(new Vector2(cx, z)), -1.5f, $"z {z} 가운데는 깊이 물 안");
                Assert.Greater(DressPlan.WaterDistance(Ch0, new Vector2(cx + 12f, z), out bool inside), 5f, $"z {z} 12m 옆은 물 밖");
                Assert.IsFalse(inside);
            }
            // 곧은 냇물이었다면 물이었을 자리(머리 · 어귀를 잇는 곧은 선의 가운데)가 이제는 뭍
            Vector2 mid = (st.Line[0] + st.Line[st.Line.Length - 1]) * 0.5f;
            Assert.Greater(DressPlan.WaterDistance(Ch0, mid, out bool was), 0.5f);
            Assert.IsFalse(was);
        }

        [Test]
        public void 물은_덩어리로_막지_않고_비밀_통로는_냇가에_선다()
        {
            // 물은 덩어리(충돌체 · 화살)로는 막지 않고 걸음만 WaterWalk 가 막는다 (결정 2-179 — 2-149 「무릎 냇물」을 접음)
            foreach (MapBlock b in Ch0.Blocks)
                if (b.Kind == MapBlockKind.Water) Assert.IsFalse(b.Solid);
            Assert.AreEqual(0, ObstacleRules.LayerFor(new MapBlock(MapBlockKind.Water, -40f, 0f, 9f, 0.08f, 230f)), "물은 화살 · 시야를 막지 않는다");
            foreach (MapAnchor a in Ch0.Anchors)
                if (a.Kind == MapAnchorKind.SecretExit)
                {
                    float d = DressPlan.WaterDistance(Ch0, new Vector2(a.Position.x, a.Position.z), out bool inside);
                    Assert.IsFalse(inside, "1장 우물에서 오면 냇물 안이 아니라 냇가에 선다");
                    Assert.Less(d, 3f, "냇가 — 물에서 3m 안");
                }
        }

        [Test]
        public void 길은_예전처럼_냇물을_건넌다()
        {
            // 큰길(0)은 남쪽 냇물을, 방앗간 길(3)은 북쪽 냇물을 건넌다 — 길 선분이 냇물 가운데 선과 엇갈린다
            Assert.IsTrue(Crosses(PixelDress.Chapter0Paths[0], Ch0.Streams[1].Line), "큰길 × 무릎 냇물");
            Assert.IsTrue(Crosses(PixelDress.Chapter0Paths[3], Ch0.Streams[0].Line), "방앗간 길 × 북쪽 냇물");
        }

        private static bool Crosses(Vector2[] a, Vector2[] b)
        {
            static float Cross(Vector2 o, Vector2 p, Vector2 q) => (p.x - o.x) * (q.y - o.y) - (p.y - o.y) * (q.x - o.x);
            for (int i = 1; i < a.Length; i++)
                for (int j = 1; j < b.Length; j++)
                {
                    float d1 = Cross(b[j - 1], b[j], a[i - 1]), d2 = Cross(b[j - 1], b[j], a[i]);
                    float d3 = Cross(a[i - 1], a[i], b[j - 1]), d4 = Cross(a[i - 1], a[i], b[j]);
                    if (d1 * d2 < 0f && d3 * d4 < 0f) return true;
                }
            return false;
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
