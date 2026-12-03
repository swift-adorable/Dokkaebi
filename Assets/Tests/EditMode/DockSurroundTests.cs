using NUnit.Framework;
using UnityEngine;

/// <summary>
/// 결정 2-184 — 잔교 둘레 비우기(PixelDress.DockClear)는 가장자리가 들쭉날쭉하고, 밖으로 갈수록 큰 나무가 차츰 늘어난다.
/// 12m 원으로 칼같이 비우면 원 테두리에서 소나무 밑동이 한 줄로 늘어섰다.
/// </summary>
public class DockSurroundTests
{
    private static Vector2 Center(int k)
    {
        Vector4 d = PixelDress.Chapter0Docks[k];
        return new Vector2(d.x + d.z * 4f, d.y + d.w * 4f);
    }

    [Test]
    public void Clear_NearDock_FarIsFree()
    {
        for (int k = 0; k < PixelDress.Chapter0Docks.Length; k++)
        {
            Vector2 c = Center(k);
            Assert.IsTrue(PixelDress.DockClear(0, "tree_pine", c + new Vector2(5f, 3f)), "잔교 6m 안은 비운다");
            Assert.IsTrue(PixelDress.DockClear(0, "bush", c + new Vector2(0f, 9f)), "9m 안은 덤불도 비운다");
            Assert.IsFalse(PixelDress.DockClear(0, "tree_pine", c + new Vector2(0f, 21f)), "21m 밖은 그대로");
            Assert.IsFalse(PixelDress.DockClear(1, "tree_pine", c), "다른 장은 상관없다");
        }
    }

    [Test]
    public void Edge_IsRaggedAndThinsOut()
    {
        Vector2 c = Center(1);
        // 둘레를 돌며 덤불이 처음 허락되는 반지름 — 한 값(원)이 아니라 여러 값이어야 한다
        float lo = 99f, hi = 0f;
        for (int a = 0; a < 72; a++)
        {
            var dir = new Vector2(Mathf.Cos(a * 5f * Mathf.Deg2Rad), Mathf.Sin(a * 5f * Mathf.Deg2Rad));
            for (float r = 8f; r < 16f; r += 0.1f)
                if (!PixelDress.DockClear(0, "bush", c + dir * r)) { lo = Mathf.Min(lo, r); hi = Mathf.Max(hi, r); break; }
        }
        Assert.Greater(hi - lo, 1.5f, $"비우는 테두리가 원이다 ({lo:0.0} ~ {hi:0.0})");

        // 큰 나무 — 테두리 바로 밖보다 더 밖에서 더 많이 선다
        int near = 0, far = 0;
        for (int a = 0; a < 360; a++)
        {
            var dir = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
            if (!PixelDress.DockClear(0, "tree_pine", c + dir * 14.5f)) near++;
            if (!PixelDress.DockClear(0, "tree_pine", c + dir * 18.5f)) far++;
        }
        Assert.Less(near, far, $"14.5m {near} · 18.5m {far}");
    }
}
