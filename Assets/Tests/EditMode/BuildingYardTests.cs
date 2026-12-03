using NUnit.Framework;
using UnityEngine;

/// <summary>
/// 결정 2-183 — 건물(0장 헛간 · 방앗간) 문 앞은 비운다: 숲이 번져 심는 나무(PixelDress.BuildingYard)도, 줍는 상자(LootBox.BeforeDoor)도.
/// 헛간 남쪽 숲 덩어리의 나무가 걸을 수 있는 헛간 앞마당까지 번져 문을 가렸고, 방앗간 문 앞에 광주리 · 수레가 놓였다.
/// </summary>
public class BuildingYardTests
{
    private static MapBlock Find(ChapterMap map, float x)
    {
        foreach (MapBlock b in map.Blocks)
            if (b.Kind == MapBlockKind.Building && Mathf.Abs(b.Center.x - x) < 0.5f) return b;
        Assert.Fail($"건물 덩어리 x={x} 없음");
        return default;
    }

    [Test]
    public void ForestSpill_KeepsBarnFrontYardClear()
    {
        ChapterMap map = ZoneMapTable.Of(0);
        MapBlock barn = Find(map, -210.8f);
        float front = barn.Center.y - barn.Size.z * 0.5f;
        Assert.IsTrue(PixelDress.BuildingYard(map, new Vector3(barn.Center.x, 0f, front - 3f)), "문 앞 3m");
        Assert.IsTrue(PixelDress.BuildingYard(map, new Vector3(barn.Center.x + barn.Size.x * 0.5f + 2f, 0f, front - 6f)), "앞마당 귀퉁이");
        Assert.IsTrue(PixelDress.BuildingYard(map, new Vector3(barn.Center.x - barn.Size.x * 0.5f - 1f, 0f, barn.Center.y)), "옆벽 1m");
        Assert.IsFalse(PixelDress.BuildingYard(map, new Vector3(barn.Center.x, 0f, front - 9f)), "앞마당 밖");
        Assert.IsFalse(PixelDress.BuildingYard(map, new Vector3(barn.Center.x - barn.Size.x * 0.5f - 4f, 0f, barn.Center.y)), "옆 4m 는 숲이 와도 된다");
    }

    [Test]
    public void LootBox_NotBeforeMillDoor()
    {
        ChapterMap map = ZoneMapTable.Of(0);
        MapBlock mill = Find(map, -58f);
        float front = mill.Center.y - mill.Size.z * 0.5f;
        Assert.IsTrue(LootBox.BeforeDoor(map, new Vector3(mill.Center.x + 1f, 0f, front - 2f)), "문 앞 2m");
        Assert.IsTrue(LootBox.BeforeDoor(map, new Vector3(mill.Center.x + mill.Size.x * 0.5f + 1.0f, 0f, mill.Center.y)), "옆벽 1m 는 처마 밑");
        Assert.IsTrue(LootBox.BeforeDoor(map, new Vector3(mill.Center.x, 0f, mill.Center.y + mill.Size.z * 0.5f + 1.2f)), "뒷벽 1.2m 도 처마 밑");
        Assert.IsFalse(LootBox.BeforeDoor(map, new Vector3(mill.Center.x + mill.Size.x * 0.5f + 3.0f, 0f, mill.Center.y)), "옆벽 3m 는 괜찮다");
        Assert.IsTrue(LootBox.BeforeDoor(map, new Vector3(mill.Center.x - 2f, 0f, mill.Center.y + mill.Size.z * 0.5f + 3f)), "뒤 3m 는 지붕이 덮는다");
        Assert.IsFalse(LootBox.BeforeDoor(map, new Vector3(mill.Center.x, 0f, mill.Center.y + mill.Size.z * 0.5f + 5f)), "뒤 5m 는 괜찮다");
        Assert.IsFalse(LootBox.BeforeDoor(map, new Vector3(mill.Center.x, 0f, front - 6f)), "문에서 6m 는 괜찮다");
    }
}
