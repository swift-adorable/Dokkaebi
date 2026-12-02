using NUnit.Framework;
using UnityEngine;

/// <summary>시체 모양 (2026-11-26 — 자홍 상자 → 그 적의 쓰러짐 그림): 종 · 방향 고르기, 재생이 마지막 칸에 머무는가.</summary>
public class CorpseLookTests
{
    private static readonly string[] Species = { "Dokkaebi", "Bulgasari", "DokkaebiFire", "Gumiho", "JoseonSoldier" };

    [Test]
    public void EveryDrawnSpecies_HasDeathStrip_InAllFourDirections()
    {
        foreach (string sp in Species)
            for (int d = 0; d < 4; d++)
            {
                Texture2D t = CorpseLook.Strip(sp, d);
                Assert.IsNotNull(t, $"{sp} Death 방향 {d}");
                Assert.AreEqual(EnemySprite.Frame, t.height, "한 칸 92 × 92 띠");
                Assert.GreaterOrEqual(CorpseLook.Frames(t), 2);
            }
    }

    [Test]
    public void MappedArchetypes_AllHaveDeathStrips()
    {
        foreach (EnemyArchetype a in System.Enum.GetValues(typeof(EnemyArchetype)))
        {
            string sp = EnemySprite.SpeciesOf(a);
            if (sp == null) continue;
            Assert.AreEqual(sp, CorpseLook.ResolveSpecies(sp, 2), $"{a} → {sp} 의 쓰러짐 그림");
        }
    }

    [Test]
    public void UnknownOrMissingSpecies_FallBackToSpirit()
    {
        Assert.AreEqual(CorpseLook.SpiritSpecies, CorpseLook.ResolveSpecies(null, 2));
        Assert.AreEqual(CorpseLook.SpiritSpecies, CorpseLook.ResolveSpecies("", 1));
        Assert.AreEqual(CorpseLook.SpiritSpecies, CorpseLook.ResolveSpecies("NoSuchEnemy", 0));
        Assert.AreEqual("Gumiho", CorpseLook.ResolveSpecies("Gumiho", 3));
    }

    [Test]
    public void Playback_StartsAtFirstFrame_AndHoldsLast()
    {
        Assert.AreEqual(0, CorpseLook.FrameAt(0f, 7));
        Assert.AreEqual(0, CorpseLook.FrameAt(-1f, 7));
        Assert.AreEqual(3, CorpseLook.FrameAt(0.35f, 7));
        Assert.AreEqual(6, CorpseLook.FrameAt(0.7f, 7));
        Assert.AreEqual(6, CorpseLook.FrameAt(60f, 7), "끝나면 누운 마지막 칸에 머문다");
        Assert.AreEqual(0, CorpseLook.FrameAt(5f, 1));
    }

    [Test]
    public void Bulgasari_TopplesAfterDeathStrip_OthersDoNot()
    {
        Assert.IsTrue(CorpseLook.Topples("Bulgasari"), "쓰러짐 끝이 앉은 모습 → 옆으로 넘어진다");
        Assert.IsFalse(CorpseLook.Topples("Dokkaebi"));
        Assert.IsFalse(CorpseLook.Topples(CorpseLook.SpiritSpecies));
        Assert.AreEqual(0f, CorpseLook.ToppleAt(0.3f, 7), "재생 중에는 아직 서 있다");
        Assert.AreEqual(1f, CorpseLook.ToppleAt(5f, 7), "끝나면 다 넘어져 있다");
        float mid = CorpseLook.ToppleAt(0.7f + 0.17f, 7);
        Assert.That(mid, Is.GreaterThan(0f).And.LessThan(1f));
    }
}
