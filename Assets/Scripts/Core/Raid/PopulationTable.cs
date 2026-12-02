using UnityEngine;

/// <summary>
/// 【구역에 미리 세우는 적 수 · 바깥 상자 수】 (결정 2-140 · 2-149 · 2-163) — 판이 열릴 때 정해진 수만큼 세워 두고, 다 쓰러뜨리면 더 나오지 않는다.
///   · 넓이 = 구역의 **걸어서 닿는 땅** 넓이(ZoneWalkArea · 결정 2-163). 전에는 구역 네모 넓이라 섬 모양 맵(바다 · 해안 숲)에서
///     수가 상한에 묶여 듬성해졌다(남해도판 0-1: 걷는 땅 1천㎡당 1.55 → 0.72마리).
///   · 기준: 걷는 땅 ReferenceWalkArea 에 18마리. 장마다 +3. 넓이의 AreaPower 제곱에 비례 · Min ~ Max.
///   · 상자: 기준 넓이에 BoxBase 개 · 같은 지수 · BoxMin ~ BoxMax (집 안 가구는 따로).
///   · 출발 자리 22m 안 · 길목 8m 안에는 세우지 않는다. 무리끼리 10m 띄운다
/// 수치는 [임시값] — 플레이해 보며 맞춘다.
/// </summary>
public static class PopulationTable
{
    /// <summary>걷는 땅 기준 넓이(㎡) — 여기에 BaseCount 마리 · BoxBase 개.</summary>
    public const float ReferenceWalkArea = 7800f;
    public const int BaseCount = 18;
    public const int PerChapter = 3;
    public const int Min = 8, Max = 96;
    /// <summary>넓이 지수 — 0.5(제곱근)면 넓은 맵이 듬성하고, 1이면 휴대폰에 너무 많다.</summary>
    public const float AreaPower = 0.75f;

    public const int BoxBase = 10;
    public const int BoxMin = 5, BoxMax = 32;

    public const float MinFromStart = 22f;
    public const float MinFromExtraction = 8f;
    public const float PackGap = 10f;

    /// <summary>그 장 · 걷는 땅 넓이(㎡)에 세울 적 수.</summary>
    public static int Count(int chapter, float walkArea)
        => Mathf.Clamp(Mathf.RoundToInt((BaseCount + PerChapter * Mathf.Max(0, chapter)) * Scale(walkArea)), Min, Max);

    /// <summary>걷는 땅 넓이(㎡)에 놓을 바깥 상자 수.</summary>
    public static int BoxCount(float walkArea)
        => Mathf.Clamp(Mathf.RoundToInt(BoxBase * Scale(walkArea)), BoxMin, BoxMax);

    private static float Scale(float walkArea) => Mathf.Pow(Mathf.Max(1f, walkArea) / ReferenceWalkArea, AreaPower);

    // ── 비교용 — 결정 2-163 전 (구역 네모 넓이) ──────────────────────────
    public const float LegacyReferenceArea = 99f * 90f;

    public static int LegacyCount(int chapter, float rectArea)
        => Mathf.Clamp(Mathf.RoundToInt((BaseCount + PerChapter * Mathf.Max(0, chapter)) * Mathf.Pow(Mathf.Max(1f, rectArea) / LegacyReferenceArea, 0.75f)), 8, 48);

    public static int LegacyBoxCount(float rectArea)
        => Mathf.Clamp(Mathf.RoundToInt(BoxBase * Mathf.Pow(rectArea / LegacyReferenceArea, 0.75f)), 5, 16);
}
