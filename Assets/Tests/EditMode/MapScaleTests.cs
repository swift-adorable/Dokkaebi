using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Dokkaebi.Tests
{
    /// <summary>결정 2-149 — 0장 맵 2배 · 열린 집(잠기지 않은 파밍 건물).</summary>
    public class MapScaleTests
    {
        private static ChapterMap Ch0 => ZoneMapTable.Of(0);

        [SetUp]
        public void Fresh() => LockSiteTable.ClearCache();

        [Test]
        public void 영장은_제로존만큼_크다()
        {
            // 0장 남해도판 (2026-11-24 · 결정 2-164) — 판 544 × 620m 에 남해도 윤곽 섬. 걷는 땅은 덕코프 제로존 둘레(약 10만 ㎡).
            Assert.AreEqual(272f, Ch0.HalfSize.x, 0.01f);
            Assert.AreEqual(310f, Ch0.HalfSize.y, 0.01f);
            float walk = ZoneWalkArea.Of(Ch0, "0-1") + ZoneWalkArea.Of(Ch0, "0-2");
            Assert.Greater(walk, 80000f, "걷는 땅이 제로존만큼 넓다");
            Assert.Less(walk, 130000f, "너무 넓지 않다 (한 판 15 ~ 20분)");

            // 섬 밖(바다)은 다 막혀 있다 — 4m 마다 찍어 윤곽 밖이면 막혀야 한다
            Vector2[] coast = ZoneMapTable.CoastOf(0);
            Assert.IsNotNull(coast);
            Assert.GreaterOrEqual(coast.Length, 500, "윤곽 점은 수백 개 (모양을 뭉개지 않는다)");
            for (float x = -Ch0.HalfSize.x + 2f; x < Ch0.HalfSize.x; x += 4f)
            for (float z = -Ch0.HalfSize.y + 2f; z < Ch0.HalfSize.y; z += 4f)
            {
                var q = new Vector2(x, z);
                if (Inside(coast, q)) continue;
                // 결정 2-180 — 바다는 덩어리(바닷가 숲 띠)나 물 걸음(WaterWalk 물 칸 지도) 중 하나가 막는다. 잔교 길목의 띠는 뺐다
                Assert.IsTrue(Ch0.IsBlocked(new Vector3(x, 0f, z)) || WaterWalk.Blocks(Ch0, new Vector3(x, 0f, z)) || WaterWalk.OnCrossing(Ch0, q), $"바다 {q} 가 뚫려 있다");
            }
        }

        private static bool Inside(Vector2[] poly, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            return inside;
        }

        [Test]
        public void 영장은_섬_모양_숲으로_둘러싸였다()
        {
            int edgeForests = 0;
            foreach (MapBlock b in Ch0.Blocks)
                if (b.Kind == MapBlockKind.Forest && (Mathf.Abs(b.Center.x) + b.Size.x * 0.5f > 165f || Mathf.Abs(b.Center.y) + b.Size.z * 0.5f > 110f))
                    edgeForests++;
            Assert.GreaterOrEqual(edgeForests, 12, "가장자리를 숲 덩어리가 감싼다");
        }

        [Test]
        public void 열린_집은_마을_둘레에_모인다()
        {
            foreach (ZoneArea a in Ch0.Areas)
                foreach (LockSite h in LockSiteTable.OpenHouses(Ch0, a.ZoneId))
                {
                    float best = float.MaxValue;
                    foreach (MapAnchor v in Ch0.AnchorsOf(MapAnchorKind.Landmark, a.ZoneId))
                        best = Mathf.Min(best, Vector2.Distance(h.Center, new Vector2(v.Position.x, v.Position.z)));
                    // v7 — 집터 1.4배: 마을 둘레(50m 안)에 모이고, 자리가 없으면 길가 외딴 집(문 앞 길이 16m 안)
                    float road = PixelDress.PathDistance(0, new Vector2(h.Center.x, h.Center.y - h.Size.y * 0.5f - 1f));
                    Assert.IsTrue(best < 50f || road < 16f, $"{h.Id} 마을 {best:0} · 길 {road:0}");
                }
        }

        [Test]
        public void 늘려도_자리는_구역_안_덩어리_밖이다()
        {
            foreach (MapAnchor a in Ch0.Anchors)
            {
                Assert.AreEqual(a.ZoneId, Ch0.ZoneAt(a.Position), $"{a.Kind} {a.Position}");
                if (a.Kind != MapAnchorKind.SecretExit)
                    Assert.IsFalse(Ch0.IsBlocked(a.Position, 0.5f), $"{a.Kind} {a.Position}");
            }
        }

        [Test]
        public void 집_한_채_크기는_그대로다()
        {
            foreach (MapBlock b in Ch0.Blocks)
                if (b.Kind == MapBlockKind.Building)
                    Assert.LessOrEqual(Mathf.Max(b.Size.x, b.Size.z), 12.01f, b.Kind.ToString());   // 집 한 채는 그대로
        }

        [Test]
        public void 영장_구역마다_열린_집이_있다()
        {
            foreach (ZoneArea a in Ch0.Areas)
            {
                IReadOnlyList<LockSite> houses = LockSiteTable.OpenHouses(Ch0, a.ZoneId);
                Assert.GreaterOrEqual(houses.Count, 2, a.ZoneId);
                foreach (LockSite h in houses)
                {
                    Assert.AreEqual(LockSiteKind.OpenHouse, h.Kind);
                    Assert.IsFalse(h.Locked);
                    Assert.GreaterOrEqual(h.Size.x, 10f, "덕코프처럼 크게 (작은 ㅡ자 3칸이 10m)");
                    Assert.IsTrue(LockSiteTable.Fits(Ch0, h, null), h.Id);
                    Assert.Greater(OtherPathDistance(h.Center), 3f, "길 위에 세우지 않는다 (제 대문 길은 빼고)");
                }
            }
        }

        [Test]
        public void 열린_집은_서로_겹치지_않고_판마다_같다()
        {
            var first = new List<Vector2>();
            foreach (ZoneArea a in Ch0.Areas)
                foreach (LockSite h in LockSiteTable.OpenHouses(Ch0, a.ZoneId))
                    first.Add(h.Center);
            for (int i = 0; i < first.Count; i++)
                for (int j = i + 1; j < first.Count; j++)
                    Assert.Greater((first[i] - first[j]).magnitude, 10f);

            LockSiteTable.ClearCache();
            int k = 0;
            foreach (ZoneArea a in Ch0.Areas)
                foreach (LockSite h in LockSiteTable.OpenHouses(Ch0, a.ZoneId))
                    Assert.AreEqual(first[k++], h.Center);
        }

        [Test]
        public void 다른_장은_열린_집이_하나씩이다()
        {
            ChapterMap m = ZoneMapTable.Of(1);
            foreach (ZoneArea a in m.Areas)
                Assert.LessOrEqual(LockSiteTable.OpenHouses(m, a.ZoneId).Count, 1);
        }
    
        [Test]
        public void 영장_집터_자리는_모두_비어_있다()   // v8 — 길은 집터 자리를 돌아가고, 자리는 숲 · 덩어리 · 앵커를 피한다
        {
            foreach (var (z, c, sz) in LockSiteTable.Chapter0Plots)
            {
                Assert.IsNull(LockSiteTable.WhyNot(Ch0, new LockSite(z, 0, LockSiteKind.OpenHouse, c, sz, "t"), null), $"{c}");
                // 결정 2-164 — 집 앞 길은 집 안(지붕 밑)에서 시작해 대문 통로(가운데 ±2.6m · 남쪽)로만 나간다. 다른 길은 집터 둘레 1m 밖으로 돈다.
                var plot = new Rect(c - sz * 0.5f, sz);
                foreach (Vector2[] line in PixelDress.Paths(0))
                {
                    bool own = plot.Contains(line[0]);
                    foreach (Vector2 q in line)
                    {
                        if (!plot.Contains(q)) continue;
                        Assert.IsTrue(own, $"남의 길이 집터 자리 {c} 를 지난다 {q}");
                        Assert.IsTrue(Mathf.Abs(q.x - c.x) <= 2.7f && q.y < c.y, $"집 앞 길이 대문 통로 밖으로 집터 {c} 를 지난다 {q}");
                    }
                }
                for (int e = 0; e < 4; e++)
                {
                    Vector2 a = e == 0 ? plot.min : e == 1 ? new Vector2(plot.xMax, plot.yMin) : e == 2 ? plot.max : new Vector2(plot.xMin, plot.yMax);
                    Vector2 b = e == 0 ? new Vector2(plot.xMax, plot.yMin) : e == 1 ? plot.max : e == 2 ? new Vector2(plot.xMin, plot.yMax) : plot.min;
                    for (float t = 0f; t < 1f; t += 0.05f)
                    {
                        Vector2 q = Vector2.Lerp(a, b, t);
                        Assert.GreaterOrEqual(OtherPathDistance(q, plot), 1f, $"길이 집터 자리 {c} 둘레에 붙는다 {q}");
                    }
                }
            }
        }

        /// <summary>집 대문 길(그 집터 안에서 시작하는 길)을 뺀 길까지의 거리 — PixelDress.PathDistance 와 같은 잣대(넓은 길은 그만큼 가깝게).</summary>
        private static float OtherPathDistance(Vector2 q, Rect? ownPlot = null)
        {
            Vector2[][] paths = PixelDress.Paths(0);
            float best = float.MaxValue;
            for (int k = 0; k < paths.Length; k++)
            {
                Vector2[] line = paths[k];
                bool gateLane = false;
                foreach (var (_, pc, psz) in LockSiteTable.Chapter0Plots)
                    if (new Rect(pc - psz * 0.5f, psz).Contains(line[0]) && (ownPlot == null || ownPlot.Value.Contains(line[0]) || new Rect(pc - psz * 0.5f, psz).Contains(q)))
                        gateLane = true;
                if (gateLane) continue;
                float extra = k < PixelDress.Chapter0PathHalfWidths.Length ? PixelDress.Chapter0PathHalfWidths[k] - DressPlan.PathHalfWidth : 0f;
                for (int i = 1; i < line.Length; i++)
                {
                    Vector2 a = line[i - 1], ab = line[i] - a;
                    float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(0.001f, ab.sqrMagnitude));
                    best = Mathf.Min(best, Vector2.Distance(q, a + ab * t) - extra);
                }
            }
            return best;
        }

        [Test]
        public void 넓어진_0장은_적이_넓이만큼_늘어난다()
        {
            // 결정 2-163 — 네모가 아니라 걷는 땅 넓이로 센다
            Rect r = Ch0.AreaOf("0-1").Value.Bounds;
            float walk = ZoneWalkArea.Of(Ch0, "0-1");
            Assert.Less(walk, r.width * r.height, "섬 가장자리 숲 · 덩어리만큼 네모보다 좁다");
            int now = PopulationTable.Count(0, walk);
            Assert.GreaterOrEqual(now, 45, "넓이 4배 — 제곱근(36)보다 많게");
            Assert.LessOrEqual(now, PopulationTable.Max);
            Assert.AreEqual(PopulationTable.BaseCount, PopulationTable.Count(0, PopulationTable.ReferenceWalkArea), "기준 넓이는 그대로 18");
        }
    
        [Test]
        public void 영장_집은_짜임이_서로_다르고_ㅁ자_ㄷ자가_있다()
        {
            var seen = new HashSet<string>();
            var all = new List<string>();
            foreach (ZoneArea a in Ch0.Areas)
                foreach (LockSite h in LockSiteTable.OpenHouses(Ch0, a.ZoneId))
                    all.Add($"{a.ZoneId}:{h.Variant}@{h.Center}");
            foreach (ZoneArea a in Ch0.Areas)
                foreach (LockSite h in LockSiteTable.OpenHouses(Ch0, a.ZoneId))
                    Assert.IsTrue(seen.Add(h.Variant), $"짜임이 겹친다: {h.Variant} — {string.Join(", ", all)}");
            Assert.Contains("ㅁ자-통", new List<string>(seen));
            Assert.IsTrue(seen.Contains("ㄷ자+행랑") || seen.Contains("ㄷ자-안채"), $"ㄷ자 집터 — {string.Join(", ", all)}");   // v7 — 양반가(36×34m)는 0장 마을엔 자리가 없을 수 있다
            Assert.GreaterOrEqual(seen.Count, 8);
        }
    }
}
