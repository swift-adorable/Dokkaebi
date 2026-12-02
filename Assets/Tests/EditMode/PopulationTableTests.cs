using NUnit.Framework;
using UnityEngine;

namespace Dokkaebi.Tests
{
    /// <summary>결정 2-163 — 적 · 바깥 상자 수를 구역 네모가 아니라 걸어서 닿는 땅 넓이로.</summary>
    public class PopulationTableTests
    {
        [SetUp]
        public void Fresh() => ZoneWalkArea.ClearCache();

        /// <summary>100 × 100m 구역 하나 · 출발 자리는 서쪽. extra 덩어리를 얹는다.</summary>
        private static ChapterMap Box(params MapBlock[] blocks)
            => new(99, "Test", new Vector2(60f, 60f), blocks,
                new[] { new ZoneArea("t", -50f, -50f, 50f, 50f) },
                new[] { new MapAnchor(MapAnchorKind.Start, "t", -40f, 0f) },
                System.Array.Empty<MapGate>());

        [Test]
        public void 빈_구역은_네모_넓이와_같다()
        {
            Assert.AreEqual(10000f, ZoneWalkArea.Compute(Box(), "t"), 1f);
        }

        [Test]
        public void 걷는_땅이_네모보다_작으면_적과_상자가_옛_공식보다_적다()
        {
            // 동쪽 절반이 바다(막힌 숲 띠 + 물) — 걷는 땅은 네모의 절반쯤
            ChapterMap m = Box(new MapBlock(MapBlockKind.Forest, 25f, 0f, 50f, 4f, 100f));
            float walk = ZoneWalkArea.Compute(m, "t");
            Assert.Less(walk, 5000f);
            Assert.Greater(walk, 4800f);
            Assert.Less(PopulationTable.Count(0, walk), PopulationTable.LegacyCount(0, 10000f));
            Assert.Less(PopulationTable.BoxCount(walk), PopulationTable.LegacyBoxCount(10000f));
        }

        [Test]
        public void 막힌_벽_너머_닿지_않는_땅과_물은_세지_않는다()
        {
            // 남북으로 긴 벽(x = 0) — 동쪽 절반은 닿지 않는다. 서쪽에 10 × 10m 못.
            ChapterMap m = Box(new MapBlock(MapBlockKind.Rock, 0f, 0f, 2f, 4f, 100f),
                               new MapBlock(MapBlockKind.Water, -20f, 20f, 10f, 0.1f, 10f));
            float walk = ZoneWalkArea.Compute(m, "t");
            // 서쪽 = 50m − 벽 반폭 1m − 몸 0.5m → 48.5 × 100 = 4850, 못 100 을 뺀다
            Assert.AreEqual(4850f - 100f, walk, 120f);
        }

        [Test]
        public void 상한과_하한을_지킨다()
        {
            for (int ch = 0; ch <= 6; ch++)
            {
                Assert.AreEqual(PopulationTable.Max, PopulationTable.Count(ch, 1e7f), $"{ch}장 상한");
                Assert.AreEqual(PopulationTable.Min, PopulationTable.Count(ch, 1f), $"{ch}장 하한");
            }
            Assert.AreEqual(PopulationTable.BoxMax, PopulationTable.BoxCount(1e7f));
            Assert.AreEqual(PopulationTable.BoxMin, PopulationTable.BoxCount(1f));
            Assert.AreEqual(32, PopulationTable.BoxMax);
            Assert.That(PopulationTable.Max, Is.InRange(80, 96));
        }

        [Test]
        public void 남해도판_0_1_넓이에서_밀도가_옛_밀도_가까이다()
        {
            // 시뮬레이션: 남해도판 0-1 걷는 땅 약 6.7만 ㎡ — 1천㎡당 1.2 ~ 1.5마리 (옛 0-1 은 1.55)
            const float walk = 67000f;
            float perK = PopulationTable.Count(0, walk) * 1000f / walk;
            Assert.That(perK, Is.InRange(1.2f, 1.5f), $"{PopulationTable.Count(0, walk)}마리");
            Assert.That(PopulationTable.BoxCount(walk), Is.InRange(24, PopulationTable.BoxMax));
        }

        [Test]
        public void 모든_장_구역의_수가_상하한_안이고_걷는_땅은_네모보다_넓지_않다()
        {
            foreach (ChapterMap map in ZoneMapTable.All)
            foreach (ZoneArea a in map.Areas)
            {
                float walk = ZoneWalkArea.Of(map, a.ZoneId);
                Assert.Greater(walk, 0f, a.ZoneId);
                Assert.LessOrEqual(walk, a.Bounds.width * a.Bounds.height + 1f, a.ZoneId);
                Assert.That(PopulationTable.Count(map.Chapter, walk), Is.InRange(PopulationTable.Min, PopulationTable.Max), a.ZoneId);
                Assert.AreEqual(walk, ZoneWalkArea.Of(map, a.ZoneId), "기억한 값");
            }
        }
    }
}
