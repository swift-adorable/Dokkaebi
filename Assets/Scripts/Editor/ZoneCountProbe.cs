using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 【점검】 구역마다 네모 넓이 · 걷는 땅 넓이 · 적 · 상자 수 (결정 2-163 전 · 후) — Temp/ZoneCountProbe.txt 에 표로 적는다.
/// </summary>
public static class ZoneCountProbe
{
    public const string OutPath = "Temp/ZoneCountProbe.txt";

    [MenuItem("Dokkaebi/Debug/구역 적 · 상자 수 (걷는 땅)")]
    public static void Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("| 구역 | 네모 ㎡ | 걷는 땅 ㎡ | 적 전 → 후 | 1천㎡당 전 → 후 | 상자 전 → 후 | 잰 ms |");
        sb.AppendLine("|---|---:|---:|---|---|---|---:|");
        ZoneWalkArea.ClearCache();

        foreach (ChapterMap map in ZoneMapTable.All)
        foreach (ZoneArea a in map.Areas)
        {
            float walk = ZoneWalkArea.Of(map, a.ZoneId);   // 처음 (JIT 포함)
            var sw = System.Diagnostics.Stopwatch.StartNew();
            ZoneWalkArea.Compute(map, a.ZoneId);            // 두 번째 — 순수 계산 시간
            long ms = sw.ElapsedMilliseconds;
            float rect = a.Bounds.width * a.Bounds.height;
            int e0 = PopulationTable.LegacyCount(map.Chapter, rect), e1 = PopulationTable.Count(map.Chapter, walk);
            int b0 = PopulationTable.LegacyBoxCount(rect), b1 = PopulationTable.BoxCount(walk);
            float k = walk > 0f ? 1000f / walk : 0f;
            sb.AppendLine($"| {a.ZoneId} | {rect:0} | {walk:0} | {e0} → {e1} | {e0 * k:0.00} → {e1 * k:0.00} | {b0} → {b1} | {ms} |");
        }

        File.WriteAllText(OutPath, sb.ToString());
        Debug.Log($"[ZoneCountProbe]\n{sb}");
    }
}
