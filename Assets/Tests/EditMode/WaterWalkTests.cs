using NUnit.Framework;
using UnityEngine;

/// <summary>결정 2-179 — 물가 걸음: 물은 막고, 다리(물 지나는 길) · 잔교는 연다.</summary>
public class WaterWalkTests
{
    private static ChapterMap Map => ZoneMapTable.Of(0);

    [Test]
    public void 냇물_한가운데는_막힌다()
    {
        int blocked = 0;
        foreach (MapStream s in Map.Streams)
            foreach (Vector2 p in s.Line)
                if (WaterWalk.Blocks(Map, new Vector3(p.x, 0f, p.y))) blocked++;
        Assert.Greater(blocked, 10, "냇물 가운데 선이 거의 다 열려 있다");
    }

    [Test]
    public void 물을_지나는_길은_다리라_걸을_수_있다()
    {
        int wetRoad = 0;
        foreach (Vector2[] line in PixelDress.Paths(0))
            foreach (Vector2 p in line)
            {
                if (!WaterWalk.IsWet(Map, p)) continue;
                wetRoad++;
                Assert.IsFalse(WaterWalk.Blocks(Map, new Vector3(p.x, 0f, p.y)), $"길 위 물 {p} 가 막혔다");
            }
        Assert.Greater(wetRoad, 0, "물을 지나는 길이 하나도 없다 — 시험이 아무것도 보지 않았다");
    }

    [Test]
    public void 잔교_위는_걷고_곁_물은_막힌다()
    {
        foreach (Vector4 d in PixelDress.Chapter0Docks)
        {
            var shore = new Vector2(d.x, d.y); var dir = new Vector2(d.z, d.w); var side = new Vector2(-dir.y, dir.x);
            Vector2 on = shore + dir * 6f, off = shore + dir * 6f + side * 3f;
            Assert.IsFalse(WaterWalk.Blocks(Map, new Vector3(on.x, 0f, on.y)), $"잔교 {shore} 위가 막혔다");
            Assert.IsTrue(WaterWalk.Blocks(Map, new Vector3(off.x, 0f, off.y)), $"잔교 {shore} 옆 물이 열렸다");
        }
    }

    [Test]
    public void 저수지_물_위는_어디든_막힌다()
    {
        // 결정 2-180 — 사용자 11-30 「저수지는 물 위로 걸어지고」: 걸음이 물 낯과 같은 물 칸 지도를 읽는다
        Assert.IsNotNull(Resources.Load<TextAsset>("MapPhotos/Chapter0_Water"), "0장 물 칸 지도가 구워져 있지 않다");
        WaterWalk.ClearCache();
        int open = 0, wet = 0, tableMiss = 0, crossing = 0;
        foreach (MapBlock b in Map.Blocks)
        {
            if (b.Kind != MapBlockKind.Water) continue;
            for (float x = -0.3f; x <= 0.3f; x += 0.1f)
                for (float z = -0.3f; z <= 0.3f; z += 0.1f)
                {
                    var p = new Vector2(b.Center.x + x * b.Size.x, b.Center.y + z * b.Size.z);
                    if (WaterWalk.OnCrossing(Map, p)) { crossing++; Debug.Log($"[WaterWalk] 저수지 안 건너는 곳 {p}"); continue; }
                    wet++;
                    if (!WaterWalk.Blocks(Map, new Vector3(p.x, 0f, p.y))) open++;
                }
        }
        // 물 낯은 덩어리를 녹여 합쳐 그린다 — 맵 표로는 뭍인데 화면에는 물인 칸(예전에 걸어 들어가던 곳)이 지도로는 막힌다
        for (float x = -175f; x <= -110f; x += 1f)
            for (float z = 20f; z <= 60f; z += 1f)
            {
                var p = new Vector2(x, z);
                if (WaterWalk.IsWet(Map, p) && !WaterWalk.IsWetByTable(Map, p)) tableMiss++;
            }
        Debug.Log($"[WaterWalk] 저수지 안 {wet}점 중 열린 곳 {open} · 길(다리)로 열린 곳 {crossing} · 맵 표로는 뭍이던 물 칸 {tableMiss}");
        Assert.AreEqual(0, open, "저수지 물 위에 걸을 수 있는 곳이 있다");
        Assert.AreEqual(0, crossing, "저수지 한가운데를 길이 지나 열려 있다");
    }

    [Test]
    public void 물_안에_밀려_들어가면_뭍_쪽으로만_걷는다()
    {
        // 결정 2-180 — 예전엔 물 안이면 걸음을 그대로 둬 저수지 위를 마음대로 걸었다
        MapBlock pond = System.Array.Find(Map.Blocks, b => b.Kind == MapBlockKind.Water);
        var inside = new Vector3(pond.Center.x, 0f, pond.Center.y);
        Assert.IsTrue(WaterWalk.Blocks(Map, inside));
        Vector3 shore = WaterWalk.ShoreDirection(Map, inside);
        Assert.AreNotEqual(Vector3.zero, shore);
        Vector3 away = WaterWalk.Filter(Map, inside, -shore * 5f);
        Assert.AreEqual(0f, away.magnitude, 1e-4f, "물 한가운데로 더 걸어 들어간다");
        Vector3 back = WaterWalk.Filter(Map, inside, shore * 5f);
        Assert.Greater(Vector3.Dot(back, shore), 4f, "뭍으로 나오는 걸음이 막혔다");
    }

    [Test]
    public void 잔교_길목은_덩어리로_막히지_않는다()
    {
        // 결정 2-180 — 바다를 메운 숲 띠 충돌체가 잔교 위를 막았다
        foreach (Vector4 d in PixelDress.Chapter0Docks)
        {
            var shore = new Vector2(d.x, d.y); var dir = new Vector2(d.z, d.w);
            for (float t = -4f; t <= 8.5f; t += 0.5f)
            {
                Vector2 p = shore + dir * t;
                Assert.IsFalse(Map.IsBlocked(new Vector3(p.x, 0f, p.y), 0.4f), $"잔교 {shore} 길목 {t}m 가 덩어리로 막혔다");
                Assert.IsFalse(WaterWalk.Blocks(Map, new Vector3(p.x, 0f, p.y)), $"잔교 {shore} 길목 {t}m 가 물로 막혔다");
            }
        }
    }

    [Test]
    public void 물로_가는_걸음은_물가를_따라_미끄러지거나_멈춘다()
    {
        MapStream s = Map.Streams[0];
        Vector2 c = Vector2.zero; bool found = false;
        foreach (Vector2 p in s.Line)
            if (WaterWalk.Blocks(Map, new Vector3(p.x, 0f, p.y))) { c = p; found = true; break; }
        Assert.IsTrue(found);
        // 물가 바깥 땅에서 물 가운데로 걷는다
        for (float r = 1f; r < 30f; r += 0.5f)
        {
            var from = new Vector3(c.x + r, 0f, c.y);
            if (WaterWalk.Blocks(Map, from) || WaterWalk.Blocks(Map, from + Vector3.left * 0.2f)) continue;
            if (!WaterWalk.Blocks(Map, from + Vector3.left * WaterWalk.Look)) continue;
            Vector3 v = WaterWalk.Filter(Map, from, Vector3.left * 5f);
            Assert.AreEqual(0f, v.x, 1e-4f, "물 쪽 속도가 남았다");
            return;
        }
        Assert.Inconclusive("물가 자리를 못 찾았다");
    }
}
