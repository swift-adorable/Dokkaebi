using System.Collections.Generic;
using NUnit.Framework;

/// <summary>
/// 2026-12-07 — 디버그 창을 탭으로 나눴다 (사용자 「너무 난잡해」) · 이동 속도 배수 버튼 (사용자 「이동속도 빨라지게」).
/// </summary>
public class PlaytestPanelTabsTests
{
    [TearDown]
    public void Reset() => PlayerMovement.DebugSpeedScale = 1f;

    [Test]
    public void Tabs_FitGridAndKeepEveryTool()
    {
        var labels = new HashSet<string>();
        int total = 0;
        foreach (var (name, entries) in PlaytestPanelUI.Tabs)
        {
            Assert.LessOrEqual(entries.Length, 12, $"{name} 탭은 4줄 × 3칸 안");
            Assert.Greater(entries.Length, 0, $"{name} 탭이 비었다");
            foreach (PlaytestPanelUI.Entry e in entries)
            {
                Assert.IsNotNull(e.Action);
                Assert.IsTrue(labels.Add(e.Label()), $"이름이 겹친다: {e.Label()}");
                total++;
            }
        }
        Assert.AreEqual(39, total, "예전 38개 + 이동 속도 — 빠진 도구가 없어야 한다");
        Assert.AreEqual("플레이어", PlaytestPanelUI.Tabs[0].name);
    }

    [Test]
    public void MoveSpeed_CyclesAndScalesEffectiveSpeed()
    {
        PlayerMovement.DebugSpeedScale = 1f;
        var seen = new List<float>();
        for (int i = 0; i < PlaytestActions.SpeedSteps.Length; i++)
        {
            PlaytestActions.CycleMoveSpeed();
            seen.Add(PlayerMovement.DebugSpeedScale);
        }
        CollectionAssert.AreEqual(new[] { 1.5f, 2f, 3f, 1f }, seen, "×1.5 → ×2 → ×3 → ×1");
        PlaytestActions.CycleMoveSpeed();
        Assert.AreEqual("이동 속도 ×1.5", PlaytestActions.SpeedLabel);

        var go = new UnityEngine.GameObject("mover");
        try
        {
            go.AddComponent<UnityEngine.Rigidbody>();
            PlayerMovement m = go.AddComponent<PlayerMovement>();
            PlayerMovement.DebugSpeedScale = 2f;
            Assert.AreEqual(m.MoveSpeed * 2f, m.EffectiveSpeed, 0.001f);
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }
}
