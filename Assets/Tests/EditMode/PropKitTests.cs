using NUnit.Framework;
using UnityEngine;
using static PropKit;

/// <summary>결정 2-168 — 0장 소품 짓는 도구: UV 가 재질 칸 밖으로 새지 않고, 모따기 · 카드 크기 규칙이 지켜지는가.</summary>
public class PropKitTests
{
    private static void AssertInsideTiles(PropKit k)
    {
        foreach (Buf b in k.Bufs)
        {
            Assert.AreEqual(b.V.Count, b.UV.Count);
            Assert.AreEqual(b.V.Count, b.N.Count);
            Assert.AreEqual(0, b.T.Count % 3);
            foreach (Vector3 v in b.V) Assert.IsFalse(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z), "정점 NaN");
            for (int i = 0; i < b.T.Count; i += 3)
            {
                // 세모 하나의 세 UV 는 한 칸 안 (칸 이음에 걸치면 이웃 그림이 샌다)
                Vector2 a = b.UV[b.T[i]] * Atlas, c1 = b.UV[b.T[i + 1]] * Atlas, c2 = b.UV[b.T[i + 2]] * Atlas;
                Vector2 mid = (a + c1 + c2) / 3f;
                Assert.GreaterOrEqual(mid.y, Strip, "팔레트 줄(아래 32줄)을 쓰면 안 된다");
                if (mid.y >= Strip + 5 * Tile)   // 장승 고해상 칸 (96 × 150 두 장)
                {
                    float x0 = mid.x < JangW ? 0f : JangW;
                    foreach (Vector2 q in new[] { a, c1, c2 })
                    {
                        Assert.GreaterOrEqual(q.x, x0 - 0.01f); Assert.LessOrEqual(q.x, x0 + JangW + 0.01f);
                        Assert.LessOrEqual(q.y, Strip + 5 * Tile + JangH + 0.01f);
                    }
                    continue;
                }
                int tx = Mathf.FloorToInt(mid.x / Tile), ty = Mathf.FloorToInt((mid.y - Strip) / Tile);
                var lo = new Vector2(tx * Tile, Strip + ty * Tile);
                foreach (Vector2 q in new[] { a, c1, c2 })
                {
                    Assert.GreaterOrEqual(q.x, lo.x - 0.01f); Assert.LessOrEqual(q.x, lo.x + Tile + 0.01f);
                    Assert.GreaterOrEqual(q.y, lo.y - 0.01f); Assert.LessOrEqual(q.y, lo.y + Tile + 0.01f);
                }
            }
        }
    }

    [Test]
    public void Box_SmallBevelIsDropped_LargeBevelAddsChamfers()
    {
        var plain = new PropKit();
        plain.Box(G.Solid, M.Plank, Vector3.zero, Vector3.one, Quaternion.identity, 0.01f, null, 0f, false);
        Assert.AreEqual(12, plain.Tris, "2cm 아래 모따기는 버린다 (폰 세모)");
        var bev = new PropKit();
        bev.Box(G.Solid, M.Plank, Vector3.zero, Vector3.one, Quaternion.identity, 0.05f, null, 0f, false);
        Assert.AreEqual(12 + 24 + 8, bev.Tris, "면 6 · 모서리 12 · 귀 8");
    }

    [Test]
    public void Poly_UvFitsInsideTile_EvenForLongFace()
    {
        var k = new PropKit();
        k.Poly(G.Solid, M.Stone, new[] { new Vector3(0, 0, 0), new Vector3(9f, 0, 0), new Vector3(9f, 3f, 0), new Vector3(0, 3f, 0) }, Vector3.right);
        AssertInsideTiles(k);
    }

    [Test]
    public void Card_HeightFollowsPixelDensity()
    {
        var k = new PropKit();
        RectInt cell = Cell(M.CardGrass, 3);
        k.Card(G.Fine, M.CardGrass, cell, Vector3.zero, 0f, 1f, 1);
        float top = float.MinValue;
        foreach (Vector3 v in k.Bufs[(int)G.Fine].V) top = Mathf.Max(top, v.y);
        Assert.AreEqual(cell.height / Ppm, top, 1e-4f, "1m = 23.5칸 (캐릭터 · 한옥과 같은 도트 밀도)");
    }

    [Test]
    public void EveryChapter0Prop_BuildsInsideAtlasTiles()
    {
        var k = new PropKit();
        PropCraft.Bridge(k, Vector2.zero, Vector2.up, 7f, 4f);
        PropCraft.SteppingStone(k, new Vector2(1f, 0f), 0, Vector2.up);
        PropCraft.Sluice(k, new Vector2(10f, 0f), Vector2.up, 1.2f);
        PropCraft.DamRun(k, new Vector2(20f, 0f), new Vector2(26f, 0f), Vector2.down);
        PropCraft.Paddy(k, new Vector2(40f, 0f), new Vector2(11f, 7f));
        PropCraft.Field(k, new Vector2(60f, 0f), new Vector2(5f, 9f), false, 0);
        PropCraft.WattleFence(k, new Vector2(70f, 0f), new Vector2(76f, 0f));
        PropCraft.Dock(k, new Vector2(90f, 0f), Vector2.up, out _);
        PropCraft.Boat(k, new Vector3(100f, 0f, 0f), 30f, 5f);
        PropCraft.OxCart(k, new Vector2(110f, 0f), 20f);
        PropCraft.HandCart(k, new Vector2(115f, 0f), -40f);
        PropCraft.Jangseung(k, new Vector2(120f, 0f), Vector2.down, true);
        PropCraft.Jangseung(k, new Vector2(121f, 0f), Vector2.down, false);
        PropCraft.Haystack(k, new Vector2(125f, 0f));
        PropCraft.Jangdokdae(k, new Vector2(130f, 0f));
        PropCraft.Well(k, new Vector2(135f, 0f));
        PropCraft.Shed(k, new Vector2(140f, 0f), 30f);
        PropCraft.Outhouse(k, new Vector2(145f, 0f), 30f);
        PropCraft.StoneWall(k, new[] { new Vector2(150f, 0f), new Vector2(152f, 0.5f), new Vector2(154f, 0f) });
        PropCraft.Shrub(k, new Vector2(160f, 0f), 1.2f, false, 0);
        PropCraft.CoastRock(k, new Vector2(165f, 0f), new Vector3(1f, 0.5f, 0.8f), 0);
        PropCraft.Reed(k, new Vector3(170f, 0f, 0f), 1f, 0);
        PropCraft.PepperRack(k, new Vector2(175f, 0f), 0f);
        PropCraft.Firewood(k, new Vector2(180f, 0f), 0f);
        PropCraft.FireRing(k, new Vector2(185f, 0f));
        PropCraft.LogSeat(k, new Vector2(190f, 0f), 0f);
        PropCraft.LeanTo(k, new Vector2(195f, 0f), 0f);
        PropCraft.PersimmonTree(k, new Vector2(200f, 0f));
        PropCraft.NetRack(k, new Vector2(205f, 0f), 0f);
        PropCraft.Sheaf(k, new Vector3(210f, 0.3f, 0f), new Vector3(210f, 0.3f, 1f), 0.17f);
        PropCraft.Onggi(k, new Vector3(215f, 0f, 0f), 0.8f, 0.28f, 0, 2);
        PropCraft.Onggi(k, new Vector3(216f, 0f, 0f), 0.4f, 0.2f, 2, 0);
        Assert.Greater(k.Tris, 5000);
        AssertInsideTiles(k);
    }

    [Test]
    public void SameSpot_SameShape()
    {
        var a = new PropKit(); var b = new PropKit();
        PropCraft.OxCart(a, new Vector2(3f, 4f), 10f);
        PropCraft.OxCart(b, new Vector2(3f, 4f), 10f);
        Assert.AreEqual(a.Tris, b.Tris);
        Assert.AreEqual(a.Bufs[0].V[a.Bufs[0].V.Count - 1], b.Bufs[0].V[b.Bufs[0].V.Count - 1], "같은 장은 늘 같은 모습 (씨앗 고정)");
    }
}
