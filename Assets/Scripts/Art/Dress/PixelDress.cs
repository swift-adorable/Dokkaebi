using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 【장 맵 도트 꾸미기】 (2026-11-17 · 결정 2-148 그림 교체) — 로우폴리 · 그림 나무 대신 도트 그림(Resources/World — 「도깨비의 세계」
/// 색감으로 새로 그린 우리 그림)으로 장 맵을 꾸민다. 지금은 0장(대숲 밤길 · 고목 뒤 수풀)만.
///   · 바닥: 에디터 「0장 도트 바닥 굽기」가 구운 그림(Chapter0_PixelGround) — 길 · 냇물 · 진흙 둑 · 바위 땅 · 풀 (같은 길을 Paths 에서 읽는다)
///   · 덩어리: 대숲 → 대나무, 바위 → 이끼 바위 · 절벽, 냇물 → 둑의 갈대 · 버드나무, 고목 → 녹나무 고목, 울타리 → 가시 덤불,
///     수풀 → 덤불 · 고사리, 담 → 숲. 집(헛간 · 방앗간)은 아직 로우폴리 그대로(도트 그림이 없다)
///   · 빈 땅: 고사리 · 풀 · 버섯 · 돌 · 그루터기를 흩고, 길가에 이정표 · 등롱, 집 둘레에 허수아비 · 장작 같은 살림
///   · 그림은 한 장(아틀라스)으로 묶고 32m 칸마다 메쉬 하나로 합친다 — 휴대폰 그리기 횟수를 줄인다
///   · 막히는 것(콜라이더)은 장 맵 굽기가 만든 그레이박스 그대로 — 여기는 보이는 것만
/// 같은 장은 늘 같은 모습(씨앗 고정).
/// </summary>
public static class PixelDress
{
    /// <summary>
    /// 그림 폴더 (결정 2-148) — 「도깨비의 세계」 색감으로 새로 그린 소품(World: dkbpl 화풍 1.0 + dkbworld 색감 0.3, 우리 그림 · 커밋 가능).
    /// 받은 팩(Wild, nanasha)은 선 · 색이 참고 장면과 달라 더는 쓰지 않는다 — World 가 비어 있을 때만 예전 그림으로 돌아간다.
    /// </summary>
    public const string Folder = "World";
    public static bool Has(int chapter) => chapter == 0;

    // ── 그림 묶음 (World 파일 이름 — 「이름」 · 「이름_b」 변형이 있으면 섞는다) ─────────────
    // 받은 팩 60여 종을 참고 장면에 실제로 나오는 28종으로 줄였다 — 종류가 많으면 난잡해 보인다.
    private static readonly string[] ForestTrees = { "tree_pine", "tree_zelkova", "tree_fir" };
    private static readonly string[] SpookyTrees = { "tree_dead", "tree_maple" };
    private const string BambooClump = "bamboo";
    private static readonly string[] BigRocks = { "rock_big", "rock_pillar" };
    private static readonly string[] Stones = { "rock_pile", "rock_moss" };
    private static readonly string[] Under = { "bush", "fern" };                 // 나무 밑 · 숲 가장자리
    private static readonly string[] Bank = { "reeds", "reeds", "rock_moss" };
    private static readonly string[] Jars = { "jars" };
    private static readonly string[] Woodpile = { "woodpile" };
    private static readonly string[] Yard = { "cart", "basket" };

    /// <summary>
    /// 테 무리 (결정 2-148) — 참고 장면의 무리는 늘 「큰 것 하나 + 작은 것 둘셋」이고 한 무리에 종류는 둘까지.
    /// Hero = 무리의 중심(뒤쪽), Small = 그 앞 · 옆에 붙는 것.
    /// </summary>
    private static readonly (string[] Hero, string[] Small)[] RimSets =
    {
        (new[] { "rock_big" }, new[] { "rock_pile", "fern" }),            // 바위 무리
        (new[] { "tree_pine", "tree_zelkova" }, new[] { "bush", "fern" }),  // 나무 한 그루 + 덤불
        (new[] { "log" }, new[] { "mushrooms", "fern" }),                     // 쓰러진 통나무 (그루터기는 두 번 그려도 나무 통째로 나와 뺐다)
        (new[] { "silvergrass" }, new[] { "grass", "silvergrass" }),        // 억새
        (new[] { "bush" }, new[] { "flowers", "grass" }),                   // 꽃 덤불
    };
    private static readonly (string[] Hero, string[] Small) EerieSet = (new[] { "tree_dead" }, new[] { "lily", "mushrooms" });

    private const string OldTree = "tree_old";
    private const string Waymark = "jangseung";
    private const string Lantern = "lantern";

    // ── 길 (바닥 굽기와 함께 쓴다) ──────────────────────────────────
    /// <summary>
    /// 0장 길 — 본문 순서: 헛간(출발) → 봇짐 → 첫 대숲 아래로 동쪽 → 언덕 남쪽 → 냇물 건너기 → 방앗간 갈림 → 고목 양옆 두 갈래 → 0-2 수풀.
    /// </summary>
    public static readonly Vector2[][] Chapter0Paths =
    {
        // 큰길 — 헛간(출발) → 봇짐 → 대숲 밤길 → 언덕 아래 → 냇물 여울 → 고목 앞
        new Vector2[] { new(-203.6f, -26.5f), new(-199.8f, -24.9f), new(-194.4f, -22.5f), new(-188.2f, -19.8f), new(-181.9f, -17f), new(-176.3f, -14.3f), new(-171.5f, -11.7f), new(-166.9f, -8.9f), new(-162.5f, -6.2f), new(-158f, -3.6f), new(-153.3f, -1.3f), new(-148.3f, 0.9f), new(-143.2f, 3f), new(-138f, 4.9f), new(-132.7f, 6.4f), new(-127.5f, 7.3f), new(-122.3f, 7.6f), new(-117f, 7.3f), new(-111.8f, 6.6f), new(-106.6f, 5.6f), new(-101.6f, 4.4f), new(-96.9f, 2.9f), new(-92.4f, 1f), new(-88f, -1.2f), new(-83.4f, -3.4f), new(-78.6f, -5.6f), new(-73.4f, -7.8f), new(-67.9f, -10f), new(-62.3f, -12.2f), new(-56.7f, -14.6f), new(-51.3f, -17.1f), new(-46f, -19.8f), new(-40.7f, -22.6f), new(-35.4f, -25.5f), new(-30.4f, -28.5f), new(-25.5f, -31.5f), new(-20.8f, -34.6f), new(-16.2f, -37.7f), new(-11.8f, -40.9f), new(-7.7f, -44.1f), new(-3.9f, -47.3f), new(0.5f, -51.6f), new(4.6f, -56.2f), new(8f, -60.3f), new(10.4f, -63.1f), new(7.1f, -76.7f) },
        // 고목 남쪽 갈래 (금줄)
        new Vector2[] { new(7.1f, -76.7f), new(8.7f, -79.8f), new(11f, -84.3f), new(13.6f, -89f), new(16.1f, -92.7f), new(19.3f, -96f), new(22.6f, -98.4f), new(26.1f, -99.7f), new(30.1f, -100f), new(34.3f, -99.3f), new(38.1f, -97.7f), new(41.2f, -95f), new(43.8f, -91.4f), new(46.1f, -87.7f), new(48.2f, -83.7f), new(49.9f, -79.6f), new(51.1f, -76.7f) },
        // 고목 북쪽 갈래 (금줄)
        new Vector2[] { new(7.1f, -76.7f), new(8.2f, -73.8f), new(9.9f, -69.6f), new(12.1f, -65.7f), new(15f, -62.4f), new(18.4f, -59.3f), new(22.1f, -56.7f), new(26f, -54.6f), new(30.2f, -53f), new(34.1f, -52.7f), new(37.7f, -54.2f), new(41.1f, -57f), new(44.1f, -60.7f), new(46.2f, -64.5f), new(48.2f, -69.2f), new(49.9f, -73.6f), new(51.1f, -76.7f) },
        // 읍내 → 북쪽 들 → 방앗간 마을 → 노량 나루 길목
        new Vector2[] { new(-78.6f, -5.6f), new(-77.5f, -2f), new(-76f, 2.8f), new(-74.2f, 8.7f), new(-72.4f, 15f), new(-70.9f, 21.4f), new(-70f, 27.4f), new(-69.6f, 32.4f), new(-69.5f, 37.4f), new(-69.6f, 42.6f), new(-69.9f, 47.8f), new(-70.4f, 53f), new(-70.9f, 58.1f), new(-71.5f, 63.3f), new(-72.2f, 68.4f), new(-73.1f, 73.3f), new(-74.1f, 78.3f), new(-75.3f, 83.3f), new(-76.4f, 88.4f), new(-77.5f, 93.7f), new(-78.6f, 99.2f), new(-79.5f, 104.2f), new(-80.4f, 109.5f), new(-81.4f, 114.8f), new(-82.3f, 120.3f), new(-83.2f, 125.8f), new(-84.1f, 131.4f), new(-85f, 136.9f), new(-85.8f, 142.3f), new(-86.6f, 147.7f), new(-87.3f, 153.1f), new(-88f, 158.5f), new(-88.7f, 163.9f), new(-89.4f, 169.2f), new(-90.1f, 174.6f), new(-90.8f, 180f), new(-91.6f, 185.4f), new(-92.5f, 190.9f), new(-93.4f, 196.4f), new(-94.4f, 202.1f), new(-95.3f, 207.7f), new(-96.3f, 213.2f), new(-97.2f, 218.5f), new(-98f, 223.7f), new(-98.7f, 228.5f), new(-99.5f, 234.5f), new(-100.4f, 240.2f), new(-101f, 245.6f), new(-101.5f, 250.6f), new(-101.7f, 255.5f), new(-101.6f, 260.1f), new(-100.3f, 267f), new(-98.2f, 273.5f), new(-95.9f, 279.1f), new(-96f, 280f) },
        // 냇물 다리 → 남서 반도 — 냇가 쉼터 → 남서 곶 길목
        new Vector2[] { new(-153.3f, -1.3f), new(-154f, -4.5f), new(-155.1f, -8.9f), new(-156.3f, -14.2f), new(-157.6f, -19.9f), new(-158.9f, -25.9f), new(-159.9f, -31.8f), new(-160.5f, -37.2f), new(-160.9f, -42.4f), new(-161.1f, -47.5f), new(-161.2f, -52.7f), new(-161.1f, -57.9f), new(-160.7f, -63f), new(-160.1f, -68.1f), new(-159.1f, -73.1f), new(-157.8f, -78.1f), new(-156.2f, -83f), new(-154.4f, -87.9f), new(-152.3f, -92.8f), new(-149.9f, -97.5f), new(-147.4f, -102f), new(-144.7f, -106.2f), new(-141.2f, -110.7f), new(-137.1f, -114.8f), new(-132.9f, -118.7f), new(-128.5f, -122.5f), new(-124.2f, -126.4f), new(-120.3f, -130.6f), new(-117.1f, -134.4f), new(-113.8f, -138.3f), new(-110.6f, -142.2f), new(-107.5f, -146.3f), new(-104.7f, -150.4f), new(-102.2f, -154.8f), new(-100.2f, -159.3f), new(-98.6f, -164f), new(-97.2f, -169f), new(-96f, -174.1f), new(-95.3f, -179.3f), new(-95f, -184.6f), new(-95.2f, -189.9f), new(-95.9f, -195.2f), new(-97.3f, -200.1f), new(-99.4f, -205.3f), new(-102f, -210.8f), new(-104.9f, -216.1f), new(-107.9f, -221.2f), new(-110.6f, -225.8f), new(-112.9f, -229.7f), new(-114.5f, -232.6f) },
        // 0-2 북쪽 바닷가 — 움막 → 동쪽 곶 길목
        new Vector2[] { new(51.1f, -76.7f), new(52.7f, -73.6f), new(54.2f, -70.4f), new(55.8f, -67.3f), new(57.3f, -64.2f), new(58.9f, -61f), new(60.5f, -57.9f), new(62f, -54.8f), new(63.6f, -51.6f), new(65.7f, -48.9f), new(67.9f, -46.2f), new(70.1f, -43.4f), new(72.2f, -40.6f), new(74.5f, -38f), new(76.8f, -35.3f), new(79.2f, -32.8f), new(81.7f, -30.3f), new(84.4f, -28.1f), new(87.2f, -26.1f), new(90.2f, -24.3f), new(93.4f, -22.7f), new(96.5f, -21.2f), new(99.7f, -19.8f), new(103f, -18.5f), new(106.3f, -17.3f), new(109.6f, -16.3f), new(113f, -15.2f), new(116.3f, -14.3f), new(119.7f, -13.4f), new(123.1f, -12.7f), new(126.6f, -12.1f), new(130.1f, -11.6f), new(133.5f, -11.3f), new(137f, -11.4f), new(140.5f, -11.5f), new(144f, -11.9f), new(147.5f, -12.4f), new(150.9f, -13.2f), new(154.2f, -14.1f), new(157.5f, -15.5f), new(160.6f, -17f), new(163.8f, -18.5f), new(167f, -20f), new(170.2f, -21.3f), new(173.6f, -22.2f), new(177f, -22.9f), new(180.5f, -22.8f), new(184f, -22.5f), new(187.5f, -22f), new(190.9f, -21.3f), new(194.3f, -20.5f), new(197.7f, -19.6f), new(200.1f, -19f) },
        // 0-2 가운데 골짜기 — 야영지 → 남쪽 갯가 길목
        new Vector2[] { new(149.7f, -12.8f), new(151.1f, -16f), new(152.7f, -19.1f), new(154.2f, -22.3f), new(155.7f, -25.5f), new(157.2f, -28.6f), new(158.6f, -31.8f), new(160f, -35f), new(161.3f, -38.3f), new(162.6f, -41.5f), new(163.7f, -44.9f), new(164.6f, -48.2f), new(165.5f, -51.6f), new(166.1f, -55.1f), new(166.6f, -58.5f), new(167.1f, -62f), new(167.3f, -65.5f), new(167.5f, -69f), new(167.6f, -72.5f), new(167.7f, -76f), new(167.7f, -79.5f), new(167.7f, -83f), new(167.5f, -86.5f), new(167.4f, -90f), new(167.2f, -93.5f), new(167f, -97f), new(166.8f, -100.5f), new(166.5f, -103.9f), new(166.1f, -107.4f), new(165.8f, -110.9f), new(165.4f, -114.4f), new(164.9f, -117.8f), new(164.4f, -121.3f), new(163.8f, -124.8f), new(163.2f, -128.2f), new(162.5f, -131.6f), new(161.7f, -135.1f), new(161f, -138.5f), new(160.2f, -141.9f), new(159.3f, -145.3f), new(158.4f, -148.6f), new(157.3f, -152f), new(156.2f, -155.3f), new(155f, -158.6f), new(153.8f, -161.9f), new(152.6f, -165.2f), new(151.3f, -168.4f), new(150.1f, -171.7f), new(148.8f, -175f), new(147.6f, -178.2f), new(146.3f, -181.5f), new(145.1f, -184.8f), new(144f, -188.1f), new(142.8f, -191.4f), new(141.5f, -194.6f), new(140.1f, -197.9f), new(138.8f, -201.1f), new(137.5f, -204.3f), new(136.3f, -207.6f), new(135.4f, -211f), new(135f, -214.5f), new(135.4f, -217.9f), new(137f, -221f), new(139f, -223.9f), new(141.4f, -226.3f), new(144.1f, -228.5f), new(147f, -230.6f), new(150f, -232.4f), new(153f, -234.2f), new(156.1f, -235.8f), new(157.3f, -236.4f) },
        // trail11
        new Vector2[] { new(-63f, 149f), new(-66.8f, 150.9f), new(-71.1f, 150.2f), new(-75f, 148.4f), new(-78.7f, 146.5f), new(-82.5f, 144.5f), new(-85f, 143f) },
        // trail12
        new Vector2[] { new(-16.1f, -78.4f), new(-15.3f, -78.3f), new(-15.9f, -75.4f), new(-17.2f, -72.7f), new(-18.4f, -69.9f), new(-18.5f, -66.9f), new(-17.3f, -64.2f), new(-15.9f, -61.5f), new(-14.5f, -58.9f), new(-13.2f, -56.2f), new(-12f, -53.4f), new(-10.7f, -50.7f), new(-8.9f, -48.4f), new(-6.1f, -47.5f), new(-3.2f, -47.9f), new(-2.2f, -48.2f), new(-2.6f, -48.6f) },
        // trail16
        new Vector2[] { new(101f, -239f), new(104.1f, -235.7f), new(106.6f, -231.8f), new(109.7f, -227.5f), new(112.9f, -225.9f), new(116.4f, -225.2f), new(120.6f, -224.6f), new(124.3f, -224f), new(128f, -222.7f), new(132.5f, -220.8f), new(135f, -219f) },
        // trail19
        new Vector2[] { new(-145.9f, -162.6f), new(-143f, -160.6f), new(-139.9f, -159.3f), new(-136.4f, -159.6f), new(-132.9f, -160f), new(-129.4f, -160.4f), new(-126f, -160.4f), new(-122.5f, -160.2f), new(-119f, -159.8f), new(-115.5f, -159.1f), new(-112.3f, -157.8f), new(-109.4f, -155.9f), new(-107.2f, -153.3f), new(-105f, -151f) },
        // trail20
        new Vector2[] { new(-65f, -125f), new(-63f, -123f), new(-66.8f, -124.9f), new(-71f, -125.8f), new(-74.1f, -128.9f), new(-77f, -132.3f), new(-79.9f, -135.8f), new(-83.3f, -139.3f), new(-88f, -140.9f), new(-92.7f, -141.1f), new(-97.2f, -141.1f), new(-101.7f, -141f), new(-106.2f, -140.2f), new(-110.7f, -139.2f), new(-113f, -139f) },
        // trail23
        new Vector2[] { new(-223f, 63f), new(-222.8f, 58.5f), new(-220.6f, 55f), new(-217.2f, 52.1f), new(-213.7f, 49.1f), new(-210.3f, 46.2f), new(-207.2f, 42.6f), new(-207f, 37.9f), new(-207.3f, 33.5f), new(-208.3f, 29.4f), new(-208.3f, 25.1f), new(-207.5f, 20.9f), new(-206.9f, 16.6f), new(-204.8f, 12.9f), new(-200.3f, 11.1f), new(-196.8f, 8.2f), new(-193.4f, 4.8f), new(-191.3f, 2f), new(-190.6f, -1.5f), new(-190.8f, -6.3f), new(-191.6f, -10.6f), new(-191.3f, -14.8f), new(-189.6f, -18.4f), new(-189f, -19f) },
        // trail24
        new Vector2[] { new(-203f, 97f), new(-204.8f, 93.1f), new(-206.1f, 88.9f), new(-208.7f, 85f), new(-211.4f, 81.4f), new(-213.9f, 78.5f), new(-215f, 75.2f), new(-215.9f, 70.7f), new(-218.8f, 67.1f), new(-222f, 64f), new(-223f, 63f) },
        // loop1
        new Vector2[] { new(-203f, 97f), new(-198.8f, 97.8f), new(-195.9f, 101.2f), new(-193.5f, 105.1f), new(-191f, 108.9f), new(-189f, 112f), new(-188.5f, 115.7f), new(-187.2f, 119.2f), new(-187.1f, 123.2f), new(-186.8f, 127f), new(-185.1f, 130.5f), new(-182.6f, 133.4f), new(-179.3f, 136.7f), new(-176.1f, 139.9f), new(-172.9f, 143f), new(-170f, 145.5f), new(-168.2f, 148.7f), new(-165.7f, 152.8f), new(-161.9f, 156.2f), new(-158.5f, 159.1f), new(-155.2f, 162.2f), new(-152.3f, 164.9f), new(-151f, 168.3f), new(-149.1f, 172.5f), new(-145.1f, 175.4f), new(-141.8f, 178.2f), new(-141f, 179f), new(-139f, 181f) },
        // loop2
        new Vector2[] { new(-139f, 181f), new(-136f, 184.3f), new(-135.4f, 188.5f), new(-135.9f, 193f), new(-136.4f, 197.6f), new(-135.7f, 202.5f), new(-132.8f, 206.6f), new(-129.9f, 209.9f), new(-127.9f, 213.7f), new(-127.8f, 218.4f), new(-126.2f, 221.5f), new(-123.2f, 223.6f), new(-118.9f, 225.8f), new(-117f, 227f), new(-115f, 229f) },
        // loop3
        new Vector2[] { new(-115f, 229f), new(-111.9f, 232.2f), new(-109f, 235.8f), new(-106.1f, 239.5f), new(-102.1f, 242.3f), new(-97.9f, 243.9f), new(-93.9f, 245.9f), new(-89f, 246.9f), new(-84.2f, 246.9f), new(-79.2f, 246.3f), new(-75.8f, 244.9f), new(-73.4f, 242.1f), new(-71f, 237.9f), new(-68.6f, 233.8f), new(-65.8f, 230.1f), new(-62.5f, 227.4f), new(-59.5f, 224.3f), new(-56.2f, 221.3f), new(-52.2f, 218.8f), new(-48.2f, 217.1f), new(-47f, 217f), new(-49f, 217f) },
        // loop4
        new Vector2[] { new(-115f, -143f), new(-118.5f, -143f), new(-122f, -143.2f), new(-125.5f, -143.5f), new(-129f, -143.8f), new(-132.4f, -144.2f), new(-135.2f, -144.4f) },
        // loop5
        new Vector2[] { new(-163f, -167f), new(-162.9f, -171.5f), new(-161.2f, -175.4f), new(-159.9f, -179.5f), new(-158.5f, -183.6f), new(-157f, -187.2f), new(-155.8f, -191.3f), new(-154f, -195.5f), new(-152.3f, -199.8f), new(-148.3f, -202.5f), new(-144.4f, -204.9f), new(-140.6f, -207.4f), new(-136.9f, -210.2f), new(-133.8f, -213.4f), new(-131.3f, -216.9f), new(-127.8f, -219.2f), new(-123.3f, -220.8f), new(-118.8f, -221.9f), new(-114.3f, -220.7f), new(-110.1f, -219.2f), new(-109f, -219f), new(-107.2f, -220f) },
        // loop6
        new Vector2[] { new(-115f, -143f), new(-110.5f, -143.1f), new(-106.2f, -142.8f), new(-102f, -144f), new(-97.6f, -145f), new(-93.1f, -145.2f), new(-88.2f, -144.7f), new(-84.7f, -143.6f), new(-81.9f, -141.2f), new(-79.9f, -138.3f), new(-77.7f, -134.1f), new(-76.3f, -129.7f), new(-73.4f, -126f), new(-69.1f, -124.6f), new(-65f, -125f) },
        // loop7
        new Vector2[] { new(63f, -115.7f), new(63f, -119.2f), new(63.2f, -122.7f), new(64f, -126.1f), new(65.8f, -129f), new(66.5f, -132.5f), new(66.7f, -135.9f), new(66.5f, -139.4f), new(66.7f, -142.8f), new(67.4f, -146.2f), new(67.4f, -149.7f), new(66.4f, -153.1f), new(65.9f, -156.5f), new(66f, -160f), new(66.8f, -163.4f), new(68.4f, -166.3f), new(69f, -167f) },
        // loop8
        new Vector2[] { new(69f, -167f), new(72.2f, -170.1f), new(75.8f, -172.9f), new(79.6f, -175.5f), new(83.3f, -178.1f), new(87.1f, -180.8f), new(90.9f, -184f), new(93.4f, -187.5f), new(96f, -190.5f), new(98.5f, -194.3f), new(100.5f, -198.7f), new(102.3f, -203.2f), new(104.2f, -207.6f), new(107.3f, -210.6f), new(110.9f, -213.2f), new(113f, -215f), new(116.2f, -218.2f), new(117f, -222.5f), new(117f, -225f) },
        // trail7
        new Vector2[] { new(-135.6f, 187.1f), new(-135.8f, 187.1f), new(-132.6f, 185.8f), new(-129.2f, 186.1f), new(-126.2f, 187.9f), new(-123.4f, 190f), new(-120.6f, 192.1f), new(-117.6f, 193.8f), new(-114.3f, 195f), new(-110.8f, 195.3f), new(-107.4f, 194.5f), new(-104.2f, 193.1f), new(-100.8f, 192.2f), new(-97.4f, 191.6f), new(-93.9f, 191.1f), new(-93f, 191f), new(-92.5f, 191.1f) },
        // westN
        new Vector2[] { new(-96.2f, 278.3f), new(-95f, 277.8f), new(-97.8f, 275.7f), new(-100.6f, 273.6f), new(-103.4f, 271.5f), new(-106.1f, 269.3f), new(-108.9f, 267.2f), new(-111.6f, 265f), new(-114.3f, 262.8f), new(-116.9f, 260.4f), new(-119.3f, 257.8f), new(-121.6f, 255.3f), new(-124f, 252.6f), new(-126f, 249.8f), new(-127.8f, 246.8f), new(-129.4f, 243.7f), new(-131f, 240.6f), new(-132.2f, 237.3f), new(-133.3f, 234f), new(-133.9f, 230.5f), new(-134.1f, 227f), new(-134.1f, 223.5f), new(-134.1f, 220f), new(-134.1f, 216.5f), new(-134.1f, 213f), new(-133.1f, 209.9f), new(-131.3f, 208.3f) },
        // 0-2 북동 — 움막 → 길목
        new Vector2[] { new(-47.5f, 217f), new(-47.3f, 219.2f), new(-44.8f, 216.8f), new(-42.5f, 214.1f), new(-40.4f, 211.3f), new(-38.8f, 208.3f), new(-37.7f, 204.9f), new(-37.7f, 201.5f), new(-39.1f, 198.2f), new(-41.1f, 195.4f), new(-43.5f, 192.9f), new(-46.2f, 190.6f), new(-48.8f, 188.3f), new(-51.5f, 186f), new(-54.4f, 184.1f), new(-57.4f, 182.4f), new(-60.5f, 180.8f), new(-63.7f, 179.3f), new(-67f, 178f), new(-70.4f, 177.5f), new(-73.9f, 177.5f), new(-77.4f, 177.5f), new(-80.9f, 177.6f), new(-84.4f, 178f), new(-87.8f, 178.2f), new(-90.5f, 177.9f) },
        // forestE
        new Vector2[] { new(-21f, -65f), new(-20.5f, -66f), new(-19.1f, -69.2f), new(-17.5f, -72.3f), new(-16.4f, -75.6f), new(-16f, -79.1f), new(-16f, -82.6f), new(-16f, -86.1f), new(-16f, -89.6f), new(-16.3f, -93.1f), new(-17f, -96.5f), new(-18.3f, -99.8f), new(-19.7f, -103f), new(-21.5f, -106f), new(-23.9f, -108.5f), new(-26.7f, -110.5f), new(-29.9f, -112.1f), new(-33f, -113.6f), new(-36f, -115.4f), new(-39.1f, -117.1f), new(-42.3f, -118.5f), new(-45.6f, -119.6f), new(-49f, -120.5f), new(-52.4f, -121.2f), new(-55.8f, -122.1f), new(-59.2f, -123f), new(-62.7f, -123f) },
        // west02
        new Vector2[] { new(53.9f, -71.1f), new(52.9f, -70.7f), new(51.5f, -73.9f), new(50.6f, -77.3f), new(50.2f, -80.8f), new(50.1f, -84.3f), new(50.2f, -87.8f), new(50.3f, -91.3f), new(50.1f, -94.7f), new(49.6f, -98.2f), new(49.3f, -101.7f), new(49.2f, -105.2f), new(48.9f, -108.7f), new(47.8f, -112f), new(46.6f, -115.3f), new(45.7f, -118.7f), new(44.9f, -122.1f), new(44.4f, -125.5f), new(44.3f, -129f), new(44.4f, -132.5f), new(44.3f, -136f), new(44.3f, -139.5f), new(44.2f, -143f), new(44.3f, -146.5f), new(45.1f, -149.9f), new(46.5f, -153.1f), new(48.1f, -156.2f), new(50.1f, -159.1f), new(52.4f, -161.7f), new(54.8f, -164.2f), new(57.7f, -166.3f), new(60.8f, -167.8f), new(64f, -169.2f), new(67.2f, -170f), new(69.6f, -167.5f) },
        // west02b
        new Vector2[] { new(49.3f, -101.7f), new(51.7f, -104.2f), new(54.2f, -106.7f), new(56.7f, -109.2f), new(59.1f, -111.7f), new(61.5f, -114.2f), new(62.7f, -115.4f) },
        // dam
        new Vector2[] { new(-153f, 21f), new(-149.5f, 20.8f), new(-146f, 20.6f), new(-142.5f, 20.5f), new(-139f, 20.5f), new(-135.5f, 20.6f), new(-132f, 20.7f), new(-128.6f, 21.4f), new(-126.1f, 23.7f), new(-124.7f, 26.9f), new(-124.2f, 30.4f), new(-124.1f, 33.9f), new(-124.4f, 37.4f), new(-124.9f, 40.8f), new(-125.6f, 44.3f), new(-126.4f, 47.7f), new(-127.3f, 51f), new(-128.3f, 54.4f), new(-128.9f, 56.7f) },
        // damS
        new Vector2[] { new(-128f, 21f), new(-127.3f, 17.6f), new(-126.5f, 14.2f), new(-125.3f, 10.9f), new(-124f, 7.6f), new(-124f, 7.5f) },
        // millLane
        new Vector2[] { new(-71.2f, 20.3f), new(-70f, 20f), new(-68.5f, 20f), new(-67f, 20f), new(-65.5f, 20f), new(-64f, 20f), new(-62.5f, 20f) },
        // lane31
        new Vector2[] { new(-111f, -57.7f), new(-111.1f, -55.2f), new(-111.6f, -57.7f), new(-112.1f, -60.1f), new(-113.5f, -62.2f), new(-115.5f, -63.6f), new(-117.7f, -64.6f), new(-120.2f, -65.2f), new(-122.7f, -65.1f), new(-125.2f, -64.9f), new(-126.9f, -63.5f), new(-128.1f, -61.3f), new(-130.5f, -61.3f), new(-133f, -61.3f), new(-135.5f, -61.3f), new(-138f, -61.4f), new(-140.5f, -61.4f), new(-143f, -61.4f), new(-145.5f, -61.5f), new(-148f, -61.5f), new(-150.5f, -61.5f), new(-153f, -61.5f), new(-155.5f, -61.5f), new(-158f, -61.6f), new(-160.5f, -61.6f) },
        // lane33
        new Vector2[] { new(-117f, -170.7f), new(-114.6f, -171.3f), new(-112.2f, -171.9f), new(-109.7f, -172.5f), new(-107.3f, -173.1f), new(-104.9f, -173.7f), new(-102.5f, -174.4f), new(-100f, -175f), new(-97.6f, -175.6f), new(-95.4f, -176.8f), new(-93f, -177.5f), new(-90.5f, -177.7f), new(-89f, -177.6f), new(-95.4f, -178.5f) },
        // lane34
        new Vector2[] { new(-79f, -116.7f), new(-78.6f, -114.2f), new(-78f, -113.6f), new(-77.5f, -116f), new(-77.3f, -118.5f), new(-76.6f, -120.9f), new(-75.3f, -123f), new(-74.1f, -124.7f), new(-73.4f, -126f) },
        // lane35
        new Vector2[] { new(-106f, 105.3f), new(-105.9f, 106.2f), new(-104.5f, 104.2f), new(-102.5f, 102.6f), new(-100.3f, 101.4f), new(-98f, 100.4f), new(-95.6f, 100.3f), new(-93.1f, 100.5f), new(-90.6f, 100.4f), new(-88.1f, 100.2f), new(-85.6f, 100.3f), new(-83.1f, 100.5f), new(-80.6f, 100.4f) },
        // lane37
        new Vector2[] { new(144f, -39.7f), new(142.9f, -37.4f), new(142.9f, -37.4f), new(144f, -39.7f), new(145.4f, -41.7f), new(147.7f, -42.6f), new(150.2f, -42.7f), new(152.7f, -42.6f), new(155.2f, -42.3f), new(157.7f, -42.2f), new(160f, -42.4f), new(161.4f, -44.5f), new(163.7f, -44.9f) },
        // lane38
        new Vector2[] { new(186f, -37.7f), new(187.3f, -35.6f), new(186.5f, -37.2f), new(185f, -39.2f), new(182.9f, -40.5f), new(180.5f, -41f), new(178.1f, -41.5f), new(175.7f, -42.3f), new(173.2f, -42.8f), new(170.8f, -43.3f), new(168.3f, -43.9f), new(165.9f, -44.4f), new(163.7f, -44.9f) },
        // lane39
        new Vector2[] { new(120f, -234.7f), new(120f, -236.9f), new(122f, -236.3f), new(124.9f, -235.4f), new(128.3f, -234.2f), new(132.1f, -232.8f), new(135.8f, -231.5f), new(139.2f, -230.3f), new(142.1f, -229.2f), new(144.1f, -228.5f) },
        // lane40
        new Vector2[] { new(165f, -227.7f), new(165.7f, -225.3f), new(166.5f, -222.9f), new(167.1f, -220.8f), new(166.1f, -223.1f), new(165.7f, -225.6f), new(165.5f, -228.1f), new(165.1f, -230.5f), new(163.6f, -232.5f), new(161.5f, -233.8f), new(159.1f, -234.4f), new(156.6f, -234.3f), new(154.1f, -234f), new(152.8f, -234f) },
        // linkG1
        new Vector2[] { new(-71.5f, 150f), new(-70.4f, 151f), new(-68.5f, 151.5f), new(-66.9f, 152.4f) },
        // linkG3
        new Vector2[] { new(-137f, 58.4f), new(-134.7f, 57.4f), new(-132.6f, 56.2f), new(-130.1f, 55.6f), new(-127.6f, 55.6f), new(-125.2f, 55.7f), new(-122.7f, 55.8f), new(-120.2f, 55.8f), new(-117.7f, 55.8f), new(-115.2f, 55.8f), new(-112.7f, 56f), new(-110.2f, 56.4f), new(-107.8f, 57.2f), new(-105.5f, 58f), new(-103.1f, 58.8f), new(-100.6f, 59.3f), new(-98.2f, 59.6f), new(-95.7f, 59.8f), new(-93.2f, 59.8f), new(-90.7f, 59.7f), new(-88.2f, 59.6f), new(-85.7f, 59.6f), new(-83.2f, 59.6f), new(-80.7f, 59.6f), new(-78.2f, 59.5f), new(-75.7f, 59.7f), new(-73.2f, 60.2f), new(-70.8f, 60.8f), new(-71.2f, 60.8f) },
        // gateG3_1
        new Vector2[] { new(-94f, 63.3f), new(-94f, 61.8f), new(-94f, 60.3f) },
        // linkG4
        new Vector2[] { new(-207.1f, 18.1f), new(-208.9f, 18.9f), new(-210.5f, 20.1f) },
        // linkG5
        new Vector2[] { new(-190.9f, -0.2f), new(-191.2f, -0.3f), new(-193.2f, 0.2f), new(-195.6f, 0.6f), new(-198.1f, 0.9f), new(-200.6f, 0.7f), new(-203f, 0f) },
        // linkG6
        new Vector2[] { new(-77.3f, -1.3f), new(-77.6f, -1.2f), new(-78.6f, -3.5f), new(-79.3f, -5.9f), new(-80.2f, -8.2f), new(-81.1f, -10.5f), new(-81.6f, -13f), new(-81.9f, -15.5f), new(-82f, -18f), new(-82.1f, -20.5f), new(-82.7f, -22.8f), new(-84.2f, -24.8f), new(-86.1f, -26.5f), new(-87.9f, -28.3f), new(-89.2f, -30.3f), new(-90.4f, -32.6f), new(-91.2f, -34.9f), new(-92f, -37.3f), new(-93.8f, -38.9f), new(-96.2f, -39.6f), new(-98.2f, -40.1f) },
        // linkG7
        new Vector2[] { new(-160.4f, -36.6f), new(-162.2f, -35.7f), new(-163f, -35.3f) },
        // linkG11
        new Vector2[] { new(165.5f, -51.6f), new(166.9f, -53f), new(168f, -54.6f), new(169.3f, -56f), new(170.4f, -57f) },
        // linkG13
        new Vector2[] { new(167.3f, -66.1f), new(168.4f, -66.3f), new(167f, -67.7f), new(165.3f, -68.8f), new(164.4f, -69.3f) },
        // linkG14
        new Vector2[] { new(50.4f, -75f), new(49.9f, -75.2f), new(50.7f, -77.6f), new(51f, -80f), new(51f, -82.5f), new(51.1f, -85f), new(50.1f, -85f) },
        // linkG15
        new Vector2[] { new(164.5f, -120.7f), new(164.9f, -120.8f), new(166f, -118.5f), new(166.8f, -116.2f), new(167.7f, -113.8f), new(169.1f, -111.8f), new(170.5f, -109.7f), new(171.7f, -107.5f), new(173.4f, -105.7f), new(175.3f, -104f), new(177.2f, -102.5f), new(179.3f, -101.1f), new(181.6f, -100.2f), new(184.1f, -99.5f), new(186.4f, -98.7f) },
        // linkG17
        new Vector2[] { new(-135.2f, -144.4f), new(-137.1f, -144.1f), new(-137.6f, -146.6f), new(-137.7f, -149f), new(-137.9f, -151.5f), new(-138f, -154f), new(-138f, -156.5f), new(-138f, -159f), new(-137.9f, -161.5f), new(-137.8f, -163.9f), new(-137.4f, -159.5f) },
        // linkG18
        new Vector2[] { new(-161f, -176f), new(-160.1f, -175.7f), new(-160.1f, -174.2f), new(-160.5f, -171.8f), new(-160.4f, -169.3f), new(-159f, -167.2f), new(-156.7f, -166.3f), new(-154.3f, -165.9f), new(-151.8f, -165.5f), new(-149.3f, -165.4f), new(-145.9f, -162.6f) },
        // linkG20
        new Vector2[] { new(-95.5f, -191.9f), new(-93.6f, -191.5f), new(-92.2f, -191f) },
        // linkG21
        new Vector2[] { new(103.9f, -206.8f), new(102.1f, -207.6f), new(100.2f, -208.4f), new(98.4f, -209.2f), new(97.2f, -208.1f), new(96.3f, -206.4f), new(95.2f, -204.7f), new(94.2f, -203.5f) },
    };

    /// <summary>길마다 반폭 (m) — 큰길은 넓게(제로존 포장길), 흙길은 기본(DressPlan.PathHalfWidth).</summary>
    /// <summary>0장 밭 (가운데 · 크기 · 이랑이 가로인가) — 지도 사진(MapRender3D) · 도트 바닥(PixelGroundBaker) · 꾸밈(DressPlan)이 같이 쓴다 (2026-11-24 남해도판).
    /// 마을 곁 길가에만 둔다 — 밭으로 가는 길은 밭 가장자리에서 멈춘다.</summary>
    public static readonly (Vector2 c, Vector2 size, bool alongX)[] Chapter0Fields =
    {
        (new Vector2(-217.2f, 20.6f), new Vector2(8.9f, 19.7f), false), (new Vector2(-170.6f, -32.2f), new Vector2(10.0f, 18.0f), false),
        (new Vector2(-86.2f, -169.0f), new Vector2(8.3f, 19.6f), false), (new Vector2(-85.5f, -194.8f), new Vector2(8.4f, 15.7f), false),
        (new Vector2(-64.4f, 159.5f), new Vector2(18.0f, 9.8f), true), (new Vector2(177.0f, -57.0f), new Vector2(8.2f, 19.4f), false),
        (new Vector2(157.4f, -69.5f), new Vector2(9.2f, 16.3f), false), (new Vector2(87.7f, -201.4f), new Vector2(8.6f, 17.0f), false),
    };

    /// <summary>0장 나루 (물가 자리 x · z, 바다 쪽 방향 x · z) — 지도 사진(MapRender3D.Docks)과 게임 소품이 같은 자리에 세운다.
    /// 이 둘레 12m 는 그림 나무를 세우지 않고(잔교 · 배가 가리지 않게), 맵 표에서도 바닷가 숲 띠를 걷었다 (결정 2-166).</summary>
    public static readonly Vector4[] Chapter0Docks =
    {
        new(154.92f, -240.57f, -0.174f, -0.985f), new(-61.89f, -136.74f, 0.643f, -0.766f), new(-67.28f, 145.28f, 0.174f, -0.985f),
    };

    public static bool NearDock(int chapter, Vector2 p, float r)
    {
        if (chapter != 0) return false;
        foreach (Vector4 d in Chapter0Docks)
            if ((new Vector2(d.x + d.z * 4f, d.y + d.w * 4f) - p).sqrMagnitude < r * r) return true;
        return false;
    }

    /// <summary>
    /// 결정 2-184 (할 일 「잔교 둘레 붉은 줄기 나무가 한 줄로」) — 나루 둘레를 12m 원으로 칼같이 비우면 숲이 원 테두리에서 잘려
    /// 소나무 밑동이 원호를 따라 한 줄로 늘어섰다. 비우는 반지름을 노이즈로 9.5 ~ 13.5m 흔들고, 그 밖 6m 띠에서는 큰 나무만 차츰 성기게 남긴다.
    /// 난수(c.R)를 쓰지 않아 다른 꾸밈 자리는 그대로다.
    /// </summary>
    public static bool DockClear(int chapter, string sprite, Vector2 p)
    {
        if (chapter != 0) return false;
        foreach (Vector4 d in Chapter0Docks)
        {
            float dist = (new Vector2(d.x + d.z * 4f, d.y + d.w * 4f) - p).magnitude;
            if (dist > 20f) continue;
            float r = 9.5f + 4f * Mathf.PerlinNoise(p.x * 0.21f + 5f, p.y * 0.21f + 11f);
            if (dist < r) return true;
            if (sprite.StartsWith("tree_") && Hash01(p) > (dist - r) / 6f) return true;
        }
        return false;
    }

    /// <summary>자리마다 정해진 0 ~ 1 (난수 차례를 건드리지 않는 거르기용).</summary>
    public static float Hash01(Vector2 p)
    {
        float h = Mathf.Sin(p.x * 12.9898f + p.y * 78.233f) * 43758.5453f;
        return h - Mathf.Floor(h);
    }

    public static (Vector2 c, Vector2 size, bool alongX)[] FieldsOf(int chapter) => chapter == 0 ? Chapter0Fields : System.Array.Empty<(Vector2, Vector2, bool)>();

    public static readonly float[] Chapter0PathHalfWidths = { 3.4f, 2.8f, 2.8f, 2.8f, 2.8f, 3.1f, 2.8f, 1.69f, 2.04f, 1.83f, 2.04f, 1.78f, 1.81f, 1.68f, 2.03f, 2.03f, 1.75f, 1.87f, 1.76f, 1.71f, 1.78f, 1.79f, 1.83f, 1.85f, 1.85f, 1.85f, 1.85f, 1.75f, 2.6f, 2f, 2f, 1.8f, 1.8f, 1.8f, 1.8f, 1.8f, 1.8f, 1.8f, 1.8f, 1.5f, 1.8f, 1.8f, 1.5f, 1.5f, 1.8f, 1.5f, 1.5f, 1.5f, 1.5f, 1.8f, 1.5f, 1.5f, 1.5f, 1.5f };

    /// <summary>그 장의 길 (미터). 지금은 0장만.</summary>
    public static Vector2[][] Paths(int chapter) => chapter == 0 ? (smooth0 ??= AroundPlots(Smooth(Chapter0Paths), Chapter0PathHalfWidths, LockSiteTable.Plots(0))) : System.Array.Empty<Vector2[]>();

    /// <summary>
    /// 집터 자리(LockSiteTable.Plots) 안을 지나는 길 점을 가장 가까운 변 밖으로 민다 — 길이 집터 담을 따라 돌아간다 (v8 · 덕코프: 건물 자리가 먼저, 길은 그 둘레).
    /// 길 반폭 + 1.5m 를 띄운다. 밀린 점끼리 다시 한 번 부드럽게.
    /// </summary>
    private static Vector2[][] AroundPlots(Vector2[][] lines, float[] halfWidths, IEnumerable<Rect> plots)
    {
        var rects = new List<Rect>(plots);
        if (rects.Count == 0) return lines;
        var result = new Vector2[lines.Length][];
        for (int k = 0; k < lines.Length; k++)
        {
            float m = (k < halfWidths.Length ? halfWidths[k] : 2f) + 1.5f;
            // 점을 밀고, 앞 점과 다른 변으로 밀렸으면 그 사이에 네모 모서리를 끼운다 (모서리를 대각선으로 가로지르지 않게)
            var list = new List<Vector2>();
            int prevRect = -1, prevSide = -1;
            // v7 (2026-11-24 사용자 「집으로 이어지는 길이 끊겨있는 것처럼」) — 집 안(대문)에서 시작하는 집 앞 길은 그 집터의
            //   대문 앞 통로(가운데 ±2.6m, 집 남쪽)로는 밀지 않는다. 길이 대문까지 닿고, 집 지붕 밑으로 들어간 끝은 집에 가려진다.
            int ownRect = -1;
            for (int ri = 0; ri < rects.Count && lines[k].Length > 0; ri++)
                if (rects[ri].Contains(lines[k][0])) { ownRect = ri; break; }
            foreach (Vector2 q0 in lines[k])
            {
                Vector2 q = q0;
                int hitRect = -1, side = -1;
                for (int ri = 0; ri < rects.Count; ri++)
                {
                    Rect r0 = rects[ri];
                    if (ri == ownRect && Mathf.Abs(q.x - r0.center.x) <= 2.6f && q.y < r0.center.y) continue;
                    Rect r = Rect.MinMaxRect(r0.xMin - m, r0.yMin - m - LockSiteTable.DoorClear, r0.xMax + m, r0.yMax + m);
                    if (!r.Contains(q)) continue;
                    float dl = q.x - r.xMin, dr = r.xMax - q.x, db = q.y - r.yMin, dt = r.yMax - q.y;
                    float best = Mathf.Min(Mathf.Min(dl, dr), Mathf.Min(db, dt));
                    side = best == dl ? 0 : best == dr ? 1 : best == db ? 2 : 3;
                    q = side == 0 ? new Vector2(r.xMin, q.y) : side == 1 ? new Vector2(r.xMax, q.y) : side == 2 ? new Vector2(q.x, r.yMin) : new Vector2(q.x, r.yMax);
                    hitRect = ri;
                    if (prevRect == ri && prevSide >= 0 && prevSide != side && (prevSide < 2) != (side < 2))
                    {
                        float cx = (side < 2 ? side : prevSide) == 0 ? r.xMin : r.xMax;
                        float cz = (side >= 2 ? side : prevSide) == 2 ? r.yMin : r.yMax;
                        list.Add(new Vector2(cx, cz));
                    }
                    break;
                }
                list.Add(q);
                prevRect = hitRect; prevSide = side;
            }
            var pts = list.ToArray();
            for (int pass = 0; pass < 2; pass++)   // 모서리를 둥글게
                for (int i = 1; i < pts.Length - 1; i++)
                {
                    Vector2 avg = (pts[i - 1] + pts[i] * 2f + pts[i + 1]) * 0.25f;
                    bool inside = false;
                    foreach (Rect r0 in rects) if (Rect.MinMaxRect(r0.xMin - m + 0.5f, r0.yMin - m + 0.5f - LockSiteTable.DoorClear, r0.xMax + m - 0.5f, r0.yMax + m - 0.5f).Contains(avg)) inside = true;
                    if (!inside) pts[i] = avg;
                }
            result[k] = pts;
        }
        return result;
    }

    private static Vector2[][] smooth0;

    /// <summary>
    /// 꺾은선 길을 부드러운 곡선으로 (결정 2-150 v2 · 사용자 「각지게 만든 부분들을 좀 더 자연스럽게」) — 캐트멀-롬 곡선으로 2m 남짓 간격 점을 다시 찍는다.
    /// 끝점은 그대로라 갈림(Junctions) · 길목 자리는 바뀌지 않는다.
    /// </summary>
    private static Vector2[][] Smooth(Vector2[][] lines)
    {
        var result = new Vector2[lines.Length][];
        for (int k = 0; k < lines.Length; k++)
        {
            Vector2[] l = lines[k];
            var pts = new List<Vector2> { l[0] };
            for (int i = 0; i < l.Length - 1; i++)
            {
                Vector2 p0 = l[Mathf.Max(0, i - 1)], p1 = l[i], p2 = l[i + 1], p3 = l[Mathf.Min(l.Length - 1, i + 2)];
                int steps = Mathf.Max(2, Mathf.CeilToInt(Vector2.Distance(p1, p2) / 2f));
                for (int s = 1; s <= steps; s++)
                {
                    float t = s / (float)steps, t2 = t * t, t3 = t2 * t;
                    pts.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            result[k] = pts.ToArray();
        }
        return result;
    }

    /// <summary>길까지의 거리 (m).</summary>
    public static float PathDistance(int chapter, Vector2 q)
    {
        float best = float.MaxValue;
        Vector2[][] paths = Paths(chapter);
        Rect[] boxes = BoxesOf(chapter, paths);
        for (int k = 0; k < paths.Length; k++)
        {
            Vector2[] line = paths[k];
            // 넓은 길은 그만큼 가깝게 친다 — 쓰는 쪽은 모두 DressPlan.PathHalfWidth 를 기준으로 본다 (결정 2-150)
            float extra = chapter == 0 && k < Chapter0PathHalfWidths.Length ? Chapter0PathHalfWidths[k] - DressPlan.PathHalfWidth : 0f;
            // 길을 감싼 네모까지의 거리가 이미 가장 가까운 것보다 멀면 건너뛴다 (같은 값 · 남해도판은 길이 많아 도트 바닥 굽기가 느렸다)
            Rect bx = boxes[k];
            float ox = Mathf.Max(0f, Mathf.Max(bx.xMin - q.x, q.x - bx.xMax)), oz = Mathf.Max(0f, Mathf.Max(bx.yMin - q.y, q.y - bx.yMax));
            if (Mathf.Sqrt(ox * ox + oz * oz) - extra >= best) continue;
            for (int i = 1; i < line.Length; i++)
            {
                Vector2 a = line[i - 1], ab = line[i] - a;
                float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(0.001f, ab.sqrMagnitude));
                best = Mathf.Min(best, Vector2.Distance(q, a + ab * t) - extra);
            }
        }
        return best;
    }

    private static Rect[] boxes0;
    private static Rect[] BoxesOf(int chapter, Vector2[][] paths)
    {
        if (chapter == 0 && boxes0 != null && boxes0.Length == paths.Length) return boxes0;
        var r = new Rect[paths.Length];
        for (int k = 0; k < paths.Length; k++)
        {
            Vector2 lo = new(float.MaxValue, float.MaxValue), hi = new(float.MinValue, float.MinValue);
            foreach (Vector2 p in paths[k]) { lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); }
            r[k] = Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
        }
        if (chapter == 0) boxes0 = r;
        return r;
    }

    // ── 만들기 ───────────────────────────────────────────────────
    private static Texture2D atlas;
    private static Material material;
    private static readonly Dictionary<string, (Rect uv, int w, int h)> rects = new();

    private sealed class Ctx
    {
        public ChapterMap Map;
        public System.Random Rnd;
        public readonly List<(string sprite, Vector3 pos, float ppm, bool flip)> Cards = new();
        public readonly List<Vector2> Taken = new();
        public float R => (float)Rnd.NextDouble();
        public float Range(float a, float b) => a + (b - a) * R;
        public string Pick(string[] set) => set[Rnd.Next(set.Length)];
    }

    /// <summary>그 장의 도트 꾸밈을 parent 아래에 「~px_칸」 자식들로 단다. 만든 조각 수.</summary>
    public static int Build(int chapter, Transform parent)
    {
        ChapterMap map = ZoneMapTable.Of(chapter);
        if (map == null || !Has(chapter) || !EnsureAtlas())
            return 0;

        var c = new Ctx { Map = map, Rnd = new System.Random(9100 + chapter) };
        DressPlan.ClearCache();
        // 【막힌 곳 테두리】 (결정 2-150 · 사용자 「대나무 그냥 여러개 박아두고 접근 못하는게 너무 성의 없어 … 벽을 세우던가 길과 길이 아닌 곳을 한 눈에」)
        // 테두리를 먼저 세워 자리를 잡는다 — 덩어리 속 나무 · 대나무는 그 안쪽에만 선다.
        foreach (MapBlock b in map.Blocks)
            Border(c, b);
        foreach (MapBlock b in map.Blocks)
            Block(c, b);
        foreach (MapStream st in map.Streams)
            StreamBanks(c, st);
        Landmarks(c);
        OuterForest(c);
        // 【배치 틀 v2】 (결정 2-148 · 사용자 「소품들 너무 난잡하게 마구잡이로 막 배치하지말고」)
        //   참고 장면: 장면을 감싸는 건 큰 덩어리(숲 · 바위 벽)이고, 소품은 그 덩어리에 붙은 무리로만. 풀밭에 낱개로 흩어진 것은 없다.
        //   ① 숲 — 노이즈로 짙기를 정해 제각각인 모양으로, 가장자리는 덤불 · 풀로 서서히 성겨지게 (v3)
        //   ② 공터 테 — 들어오는 길 반대편 반원에만, 「큰 것 하나 + 작은 것 둘셋」
        //   ③ 길가 — 굽이마다 작은 무리 하나 (예전: 9m 마다 좌우 번갈아)
        //   ④ 나머지 풀밭은 비운다
        int n0 = c.Cards.Count;
        ForestMasses(c);
        int n1 = c.Cards.Count;
        ClearingRims(c);
        int n2 = c.Cards.Count;
        PathBends(c);
        Debug.Log($"[PixelDress] 덩어리 · 표지 · 담 밖 {n0} · 숲 덩어리 {n1 - n0} · 공터 테 {n2 - n1} · 길 굽이 {c.Cards.Count - n2}");
        return Emit(c, parent);
    }

    /// <summary>
    /// 1m 에 몇 칸 — 모든 그림을 캐릭터 · 바닥 · 건물과 같은 칸 크기로 (2026-11-17 사용자 「이미지마다 느낌이 너무 달라 어색」).
    /// </summary>
    private static float PpmOf(string sprite) => BuildingSprite.PixelsPerMeter;

    /// <summary>이름 또는 그 변형(이름_b) 중 하나 — 같은 나무가 줄지어 서지 않게.</summary>
    private static string Variant(Ctx c, string name)
    {
        string b = name + "_b";
        return rects.ContainsKey(b) && c.R < 0.5f ? b : name;
    }

    private static void Add(Ctx c, string sprite, Vector3 p, float scale = 1f)
    {
        sprite = Variant(c, sprite);
        if (!rects.ContainsKey(sprite))
            return;
        if (LockSiteTable.InAnySite(c.Map, new Vector2(p.x, p.z), 1.2f))
            return;   // 집(잠긴 곳 · 열린 집) 자리 · 문 앞은 비운다 (결정 2-149)
        if (DockClear(c.Map.Chapter, sprite, new Vector2(p.x, p.z)))
            return;   // 나루 둘레는 비운다 (결정 2-166 · 2-184 가장자리는 들쭉날쭉 · 차츰 성기게)
        if (!SitsRight(c.Map, sprite, new Vector2(p.x, p.z)))
            return;   // 결정 2-179 — 있어야 할 곳에만
        c.Cards.Add((sprite, p, PpmOf(sprite), c.R < 0.5f));   // scale 은 쓰지 않는다 — 크기를 흔들면 도트 굵기가 다시 제각각이 된다
        c.Taken.Add(new Vector2(p.x, p.z));
    }

    /// <summary>
    /// 결정 2-179 (사용자 11-30 「있어야 할 곳에만」 · 화면 검증 조사) — 꾸밈 그림을 거른다.
    ///   · 물(바다 · 냇물 · 못) 위에는 물풀(lily · reeds)만 — 바다 위에 나무가 섰다
    ///   · 밭 이랑 안에는 아무것도 — 밭고랑에 큰 바위가 섰다
    ///   · 0장 장승은 맵 굽기가 마을 들머리 길 양쪽에 한 쌍으로 세운다 — 꾸밈의 홀로 선 장승(옛 좌표 · 숲속)은 뺀다
    ///   · 억새 · 마른 나무는 집 자리에서 5m 밖 — 마당 한가운데 마른 덤불이 섰다
    /// </summary>
    private static bool SitsRight(ChapterMap map, string sprite, Vector2 p)
    {
        bool waterPlant = sprite.StartsWith("lily") || sprite.StartsWith("reeds");
        if (!waterPlant && WaterWalk.IsWet(map, p)) return false;
        foreach (var (fc, size, _) in FieldsOf(map.Chapter))
            if (Mathf.Abs(p.x - fc.x) < size.x * 0.5f + 0.6f && Mathf.Abs(p.y - fc.y) < size.y * 0.5f + 0.6f) return false;
        if (map.Chapter == 0 && sprite.StartsWith(Waymark)) return false;
        if ((sprite.StartsWith("silvergrass") || sprite.StartsWith("tree_dead")) && (LockSiteTable.InAnySite(map, p, 5f) || NearPath(map.Chapter, p, 4f))) return false;   // 길가 · 마당 앞 홀로 선 마른 덤불 (화면 검증 3차)
        if (sprite.StartsWith("tree_") && sprite != OldTree && LockSiteTable.InAnySite(map, p, 4f)) return false;   // 마당 한가운데 소나무 (화면 검증 3차)
        // 결정 2-180 (사용자 11-30 「나머지 소품 배치도 여전히 엉망」) — 억새 · 마른 나무는 숲 가 · 바위 · 대숲 · 물가 · 바닷가에 기대어서만.
        // 풀밭 한가운데 마른 덤불이 점점이 흩어져 마구잡이로 보였다.
        if ((sprite.StartsWith("silvergrass") || sprite.StartsWith("tree_dead")) && !NearCoverOrWater(map, p)) return false;
        // 바위도 마찬가지 — 풀밭 · 마당 한가운데 홀로 놓인 둥근 바위가 남았다 (화면 검증 2차, 방앗간 앞 · 마을 가)
        if ((sprite.StartsWith("rock_") || sprite.StartsWith("stone_")) && !NearCoverOrWater(map, p)) return false;
        return true;
    }

    /// <summary>숲 · 바위 · 대숲 · 덤불 가장자리 3m 안, 또는 물(냇물 · 못 · 바다)에서 4m 안.</summary>
    private static bool NearCoverOrWater(ChapterMap map, Vector2 p)
    {
        var p3 = new Vector3(p.x, 0f, p.y);
        foreach (MapBlock b in map.Blocks)
            if (b.Kind is MapBlockKind.Forest or MapBlockKind.Boundary or MapBlockKind.Rock or MapBlockKind.Bamboo or MapBlockKind.Bush && b.Contains(p3, 3f)) return true;
        for (int a = 0; a < 8; a++)
        {
            float r = a * Mathf.PI / 4f;
            if (WaterWalk.IsWet(map, p + new Vector2(Mathf.Cos(r), Mathf.Sin(r)) * 4f)) return true;
        }
        return false;
    }

    /// <summary>길 가장자리에서 gap m 안인가 (길 반폭 + gap).</summary>
    private static bool NearPath(int chapter, Vector2 p, float gap)
    {
        Vector2[][] roads = Paths(chapter);
        for (int k = 0; k < roads.Length; k++)
        {
            float r = (chapter == 0 && k < Chapter0PathHalfWidths.Length ? Chapter0PathHalfWidths[k] : DressPlan.PathHalfWidth) + gap, r2 = r * r;
            Vector2[] line = roads[k];
            for (int i = 1; i < line.Length; i++)
            {
                Vector2 a = line[i - 1], ab = line[i] - a;
                if (p.x < Mathf.Min(a.x, a.x + ab.x) - r || p.x > Mathf.Max(a.x, a.x + ab.x) + r || p.y < Mathf.Min(a.y, a.y + ab.y) - r || p.y > Mathf.Max(a.y, a.y + ab.y) + r) continue;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                if ((a + ab * t - p).sqrMagnitude <= r2) return true;
            }
        }
        return false;
    }

    private static bool Free(Ctx c, Vector2 p, float gap)
    {
        foreach (Vector2 q in c.Taken)
            if ((q - p).sqrMagnitude < gap * gap)
                return false;
        return true;
    }

    private static void Block(Ctx c, MapBlock b)
    {
        var center = new Vector3(b.Center.x, 0f, b.Center.y);
        switch (b.Kind)
        {
            case MapBlockKind.Bamboo:
                // 대숲은 빽빽하게 한 덩이, 가장자리는 고사리 · 풀만 (예전: 억새 · 덤불을 섞어 어수선)
                // 가장자리는 노이즈로 들쭉날쭉 — 네모난 대숲은 인공적이다 (v3)
                // 안은 빽빽하게 (막힌 곳과 그림이 어긋나지 않게), 밖으로 4m 까지 성기게 번져 네모 윤곽을 지운다 (v3 · 사용자 「대나무 숲은 좀 더 자연스럽게」)
                Blob(c, b, 6f, 1.6f, new[] { BambooClump }, new[] { "fern", "grass" });
                break;
            case MapBlockKind.Boundary:
                // 남쪽 담 앞 큰 나무는 북쪽 땅(걷는 곳)을 가린다 — 남쪽은 낮은 덤불만.
                bool south = b.Center.y < 0f && b.Size.x > b.Size.z;
                Fill(c, b, south ? 1.8f : 2.2f, p => Add(c, south ? c.Pick(Under) : c.Pick(ForestTrees), p));
                break;
            case MapBlockKind.Rock:
                // 바위 벽 — 큰 바위를 겹쳐 세우고 발치에만 잔돌 · 고사리
                Add(c, BigRocks[1], center + new Vector3(0f, 0f, b.Size.z * 0.15f));
                Blob(c, b, 5f, 2.0f, new[] { "rock_big", "rock_big", "rock_pillar", "tree_pine" }, new[] { "rock_pile", "rock_moss", "fern" });
                break;
            case MapBlockKind.Water:
                // 물가 — 돌 테는 바닥이 그린다. 소품은 갈대 무리만 띄엄띄엄(길이 건너는 곳은 비운다).
                Edge(c, b, 3.0f, 0.6f, p =>
                {
                    if (PathDistance(c.Map.Chapter, new Vector2(p.x, p.z)) < 3.5f) return;
                    // 겹친 물 네모(저수지)의 테가 다른 네모 안이면 물 한가운데다 — 갈대를 세우지 않는다 (2026-11-26)
                    c.Map.WaterDistance(new Vector2(p.x, p.z), out bool inWater);
                    if (inWater) return;
                    if (c.R < 0.3f) Group(c, p, 0.8f, c.Rnd.Next(2, 4), Bank);
                });
                break;
            case MapBlockKind.Tree:
                // 고목 덩이 — 고목을 앞에, 뒤 · 옆으로 굵은 나무를 둘러 한 덩이로.
                foreach (Vector3 off in new[] { new Vector3(-2.6f, 0f, 2.2f), new Vector3(2.4f, 0f, 2.6f), new Vector3(0f, 0f, 3.8f), new Vector3(-3.6f, 0f, -0.4f), new Vector3(3.4f, 0f, 0f) })
                    Add(c, off.z > 3f ? "tree_zelkova" : off.x < 0f ? "tree_pine" : "tree_fir", center + off);
                Add(c, OldTree, center + new Vector3(0f, 0f, -b.Size.z * 0.15f));
                // 덩어리가 크면(맵 2배) 나머지를 숲으로 채운다 — 가장자리는 들쭉날쭉
                Blob(c, b, 6f, 2.2f, ForestTrees, Under);   // 고목 숲도 노이즈 윤곽 (네모 · 위아래 울타리 → 자연스러운 숲)
                // 발치 — 앞쪽 반원에만 꽃무릇 · 덤불 두 무리
                Group(c, center + new Vector3(-b.Size.x * 0.4f, 0f, -b.Size.z * 0.5f), 0.8f, 3, new[] { "lily", "bush" });
                Group(c, center + new Vector3(b.Size.x * 0.4f, 0f, -b.Size.z * 0.5f), 0.8f, 2, new[] { "fern", "mushrooms" });
                break;
            case MapBlockKind.Fence:
                Fill(c, b, 1.6f, p => Add(c, "bush", p));
                break;
            case MapBlockKind.Forest:
                // 숲 덩어리 (결정 2-150 · 제로존) — 나무를 겹쳐 빽빽하게, 가장자리는 들쭉날쭉.
                // 앞(남) · 옆 가장자리는 덤불 · 고사리 한 줄 — 숲이 땅에 앉고, 여기부터 못 간다는 게 보이게.
                Blob(c, b, 7f, 2.0f, ForestTrees, Under);
                Edge(c, b, 1.5f, -0.6f, p =>
                {
                    if (p.z > b.Center.y + b.Size.z * 0.5f - 1.2f) return;   // 뒤(북) 변은 나무가 가린다
                    if (c.R < 0.8f && Free(c, new Vector2(p.x, p.z), 0.7f)) Add(c, c.R < 0.65f ? c.Pick(Under) : "fern", p);
                });
                break;
            case MapBlockKind.Bush:
                Fill(c, b, 1.5f, p => Add(c, c.R < 0.15f ? "silvergrass" : c.Pick(Under), p));
                break;
            case MapBlockKind.Building:
                // 집 그림 (결정 2-150 — 헛간 · 방앗간이 회색 상자로 남아 있었다). 넓적하면 헛간, 아니면 방앗간(물레방아).
                // 0장은 그림 대신 들어가지 못하는 3D 한옥(ClosedHanok)이 선다 (2026-11-20 사용자 「이미지로 넣은 한옥도 직접 만들어 · 들어가지 못하게」)
                if (c.Map.Chapter != 0)
                    AddFixed(c, b.Size.x > b.Size.z * 1.5f ? "story_barn" : "story_mill", new Vector3(b.Center.x, 0f, b.Center.y - b.Size.z * 0.5f - 0.2f));
                // 집 둘레 살림 — 장독은 벽에 붙여 무리로, 장작은 문 옆, 수레 · 광주리는 마당 한쪽.
                Group(c, center + new Vector3(-b.Size.x * 0.5f - 1.5f, 0f, b.Size.z * 0.1f), 0.7f, c.Rnd.Next(2, 4), Jars);
                Group(c, center + new Vector3(b.Size.x * 0.5f + 2.4f, 0f, -b.Size.z * 0.5f - 1.0f), 0.6f, 2, Woodpile);   // 장작은 앞 모서리 곁 — 앞벽보다 남쪽이라 지붕에 안 가린다
                // 수레 · 광주리는 동쪽 옆벽 곁 — 문(남쪽 벽 가운데) 앞에 두니 수레가 문을 막았다 (사용자 12-03 「소품 배치도 엉망」).
                // 옆벽 뒤편(북쪽)은 55° 로 내려다볼 때 처마 · 지붕 뒤에 반쯤 가려 무엇인지 안 읽혀(12-03 화면 검증), 옆벽 앞쪽 절반 · 처마에서 2m 밖으로.
                // 장독 · 장작도 처마(약 0.5m) 밑에 들지 않게 벽에서 1.5m 넘게 띄운다.
                Group(c, center + new Vector3(b.Size.x * 0.5f + 3.6f, 0f, -b.Size.z * 0.3f), 0.9f, 2, Yard);
                break;
        }
    }

    /// <summary>
    /// 막힌 덩어리의 테두리 (결정 2-150) — 참고 장면은 걷지 못하는 곳을 늘 벽 · 울타리 · 절벽으로 두른다.
    ///   · 남 · 북 변(카메라와 마주 보는 변): 담 그림 토막을 끊김 없이 잇는다 — 대숲은 대울타리, 바위는 절벽, 고목 · 수풀은 싸리 울타리, 맵 가장자리는 돌담
    ///   · 동 · 서 변: 담 토막을 세우면 막대처럼 보여(결정 2-143 1차) 큰 바위 · 돌무더기를 촘촘히 줄 세운다
    ///   · 길이 덩어리 곁을 지나도 테두리는 덩어리 위에만 선다(덩어리는 원래 막혀 있다)
    /// </summary>
    private static void Border(Ctx c, MapBlock b)
    {
        string wall = b.Kind switch
        {
            MapBlockKind.Bamboo => null,   // 대숲은 울타리로 두르지 않는다 — 네모 액자처럼 보였다 (v3). 대가 덩어리 밖으로 번져 나간다(Spill)
            MapBlockKind.Rock => null,   // 바위 언덕도 네모 절벽 테 대신 노이즈 윤곽 (v4)
            MapBlockKind.Fence => "wall_brush",
            MapBlockKind.Boundary => null,   // v8 · 사용자 「하단 쪽에 벽 타일이 이상하게 배치」 — 맵 끝은 빽빽한 숲(OuterForest)이 감싼다. 돌담 줄은 뺀다
            _ => null,
        };
        if (wall == null || !rects.ContainsKey(wall))
            return;

        float hx = b.Size.x * 0.5f, hz = b.Size.z * 0.5f;
        float seg = rects[wall].w / PpmOf(wall);   // 무늬 주기가 토막 폭을 나눠 떨어져 그대로 이으면 이음매가 없다 (make_walls.py)
        bool horizontal = b.Size.x >= b.Size.z;
        if (b.Kind == MapBlockKind.Boundary)
        {
            // 맵 가장자리 담 — 긴 변 하나뿐. 남쪽 담은 카메라 앞이라 낮은 돌담, 나머지는 바위 줄.
            if (horizontal)
                Run(c, wall, new Vector2(b.Center.x - hx, b.Center.y), new Vector2(b.Center.x + hx, b.Center.y), seg);
            else
                Rocks(c, new Vector2(b.Center.x, b.Center.y - hz), new Vector2(b.Center.x, b.Center.y + hz));
            return;
        }
        if (b.Kind == MapBlockKind.Fence && !horizontal)
        {
            Rocks(c, new Vector2(b.Center.x, b.Center.y - hz), new Vector2(b.Center.x, b.Center.y + hz));
            return;
        }
        // 남 · 북 변은 담, 동 · 서 변은 바위 줄 — 담은 덩어리 안쪽으로 0.3m 들여 세운다
        Run(c, wall, new Vector2(b.Center.x - hx, b.Center.y - hz + 0.3f), new Vector2(b.Center.x + hx, b.Center.y - hz + 0.3f), seg);
        Run(c, wall, new Vector2(b.Center.x - hx, b.Center.y + hz - 0.3f), new Vector2(b.Center.x + hx, b.Center.y + hz - 0.3f), seg);
        if (b.Kind == MapBlockKind.Rock)   // 바위 덩어리만 옆면을 바위 줄로 — 대숲 · 수풀 옆면은 덩어리 안의 대 · 덤불이 가장자리까지 차서 충분하다 (v2: 점선처럼 보였다)
        {
            Rocks(c, new Vector2(b.Center.x - hx + 0.4f, b.Center.y - hz + 1.2f), new Vector2(b.Center.x - hx + 0.4f, b.Center.y + hz - 1.2f));
            Rocks(c, new Vector2(b.Center.x + hx - 0.4f, b.Center.y - hz + 1.2f), new Vector2(b.Center.x + hx - 0.4f, b.Center.y + hz - 1.2f));
        }
    }

    /// <summary>a → b 를 담 토막으로 잇는다 (양 끝은 토막 반만큼 안쪽에서 시작).</summary>
    private static void Run(Ctx c, string wall, Vector2 a, Vector2 b, float seg)
    {
        float len = Vector2.Distance(a, b);
        int n = Mathf.Max(1, Mathf.CeilToInt(len / seg));
        for (int i = 0; i < n; i++)
        {
            Vector2 q = Vector2.Lerp(a, b, (i + 0.5f) / n);
            AddFixed(c, wall, new Vector3(q.x, 0f, q.y));
        }
    }

    /// <summary>a → b 를 바위 줄로 — 큰 바위와 돌무더기를 번갈아 1.3m 마다.</summary>
    private static void Rocks(Ctx c, Vector2 a, Vector2 b)
    {
        float len = Vector2.Distance(a, b);
        int n = Mathf.Max(1, Mathf.CeilToInt(len / 1.3f));
        for (int i = 0; i <= n; i++)
        {
            Vector2 q = Vector2.Lerp(a, b, i / (float)n) + new Vector2(c.Range(-0.25f, 0.25f), 0f);
            AddFixed(c, i % 3 == 2 ? "rock_pile" : "rock_big", new Vector3(q.x, 0f, q.y));
        }
    }

    /// <summary>집 자리 검사 없이 · 뒤집기 없이 세운다 — 담 토막은 이어져야 해서 좌우를 뒤집지 않는다.</summary>
    private static void AddFixed(Ctx c, string sprite, Vector3 p)
    {
        sprite = Variant(c, sprite);
        if (!rects.ContainsKey(sprite))
            return;
        c.Cards.Add((sprite, p, PpmOf(sprite), false));
        c.Taken.Add(new Vector2(p.x, p.z));
    }

    /// <summary>길가 표지 — 출발 자리 장승 · 길목(철수) 등롱 한 쌍 · 갈림길 장승.</summary>
    private static void Landmarks(Ctx c)
    {
        foreach (MapAnchor a in c.Map.Anchors)
        {
            if (a.Kind == MapAnchorKind.Start)
                Add(c, Waymark, a.Position + new Vector3(2.4f, 0f, 2f));
            else if (a.Kind == MapAnchorKind.Extraction)
            {
                Add(c, Lantern, a.Position + new Vector3(-2f, 0f, 1.2f));
                Add(c, Lantern, a.Position + new Vector3(2f, 0f, 1.2f));
            }
        }
        Add(c, Waymark, new Vector3(-17.5f, 0f, 3.5f));   // 방앗간 갈림
        Add(c, Waymark, new Vector3(16f, 0f, 4.5f));      // 고목 앞 두 갈래
    }

    /// <summary>담 밖 숲 — 바닥 그림 밖 6m 띠까지 빽빽하게. 남쪽은 낮은 덤불(걷는 땅을 가리지 않게).</summary>
    private static void OuterForest(Ctx c)
    {
        Vector2 h = c.Map.HalfSize;
        for (float x = -h.x - 6f; x <= h.x + 6f; x += 2.3f)
        for (float z = -h.y - 6f; z <= h.y + 8f; z += 2.3f)
        {
            if (Mathf.Abs(x) < h.x + 1.5f && Mathf.Abs(z) < h.y + 1.5f)
                continue;
            var p = new Vector3(x + c.Range(-0.8f, 0.8f), 0f, z + c.Range(-0.8f, 0.8f));
            Add(c, p.z < -h.y ? c.Pick(Under) : c.Pick(ForestTrees), p);
        }
    }

    // ── 배치 틀 ─────────────────────────────────────────────────────

    /// <summary>한 자리에 n개를 뭉쳐 놓는다 — 반지름 spread 안에 겹치지 않게. 막힌 곳 · 공터 안 · 길 위는 건너뛴다.</summary>
    private static int Group(Ctx c, Vector3 at, float spread, int n, string[] set)
    {
        int placed = 0;
        for (int i = 0; i < n * 3 && placed < n; i++)
        {
            float a = c.Range(0f, Mathf.PI * 2f), r = c.Range(0f, spread);
            var p = at + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r * 0.7f);
            var q = new Vector2(p.x, p.z);
            DressPlan.Spot spot = DressPlan.Classify(c.Map, q);
            if (spot is DressPlan.Spot.Clearing or DressPlan.Spot.Path or DressPlan.Spot.Water || !Free(c, q, 0.55f))
                continue;
            Add(c, set[c.Rnd.Next(set.Length)], p);
            placed++;
        }
        return placed;
    }

    /// <summary>「큰 것 하나 + 작은 것 둘셋」 — 큰 것은 뒤(북쪽), 작은 것은 그 앞 · 옆 반원에.</summary>
    private static void HeroGroup(Ctx c, Vector3 at, (string[] Hero, string[] Small) set)
    {
        var q = new Vector2(at.x, at.z);
        if (DressPlan.Classify(c.Map, q) is DressPlan.Spot.Clearing or DressPlan.Spot.Path or DressPlan.Spot.Water)
            return;
        Add(c, set.Hero[c.Rnd.Next(set.Hero.Length)], at + new Vector3(0f, 0f, 0.4f));
        int n = c.Rnd.Next(2, 4);
        for (int i = 0, placed = 0; i < n * 4 && placed < n; i++)
        {
            float a = c.Range(Mathf.PI * 1.05f, Mathf.PI * 1.95f);   // 앞(남쪽) 반원
            float r = c.Range(0.8f, 1.5f);
            var p = at + new Vector3(Mathf.Cos(a) * r * 1.2f, 0f, Mathf.Sin(a) * r * 0.7f);
            var pq = new Vector2(p.x, p.z);
            if (DressPlan.Classify(c.Map, pq) is DressPlan.Spot.Clearing or DressPlan.Spot.Path or DressPlan.Spot.Water || !Free(c, pq, 0.6f))
                continue;
            Add(c, set.Small[c.Rnd.Next(set.Small.Length)], p);
            placed++;
        }
    }

    /// <summary>
    /// 공터 테 — 들어오는 길들의 반대편 반원에만 무리 2 ~ 3개(큰 공터는 4). 입구 쪽은 비워 시원하게.
    /// 이미 덩어리(대숲 · 바위 · 고목)가 둘러싼 쪽은 건너뛴다 — 덩어리가 테 노릇을 한다.
    /// </summary>
    private static void ClearingRims(Ctx c)
    {
        foreach (DressPlan.Clearing cl in DressPlan.Clearings(c.Map))
        {
            // 길이 들어오는 방향들의 평균 → 그 반대가 「등」
            Vector2 entry = Vector2.zero;
            for (int k = 0; k < 24; k++)
            {
                float a = k / 24f * Mathf.PI * 2f;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                if (PathDistance(c.Map.Chapter, cl.Center + dir * (cl.Radius + 2f)) < DressPlan.PathHalfWidth + 0.5f)
                    entry += dir;
            }
            float back = entry.sqrMagnitude > 0.01f ? Mathf.Atan2(-entry.y, -entry.x) : Mathf.PI * 0.5f;   // 길이 없으면 북쪽이 등
            int groups = cl.Big ? 4 : c.Rnd.Next(2, 4);
            float ring = cl.Radius + DressPlan.RimWidth * 0.5f;
            for (int i = 0; i < groups; i++)
            {
                float a = back + (i - (groups - 1) * 0.5f) * (Mathf.PI * 0.85f / Mathf.Max(1, groups - 1)) + c.Range(-0.12f, 0.12f);
                var q = cl.Center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * ring;
                var p = new Vector3(q.x, 0f, q.y);
                if (PathDistance(c.Map.Chapter, q) < DressPlan.PathHalfWidth + 1.6f || c.Map.IsBlocked(p, 0.6f) || Near(c.Map, p, 1.5f) || !Free(c, q, 2.4f))
                    continue;
                HeroGroup(c, p, c.R < 0.12f ? EerieSet : RimSets[c.Rnd.Next(RimSets.Length)]);
            }
        }
    }

    /// <summary>길 굽이 — 꺾이는 점의 바깥쪽에 작은 무리 하나(풀 · 돌). 곧은 길가는 비운다.</summary>
    private static void PathBends(Ctx c)
    {
        foreach (Vector2[] line in Paths(c.Map.Chapter))
            for (int i = 1; i < line.Length - 1; i++)
            {
                Vector2 d0 = (line[i] - line[i - 1]).normalized, d1 = (line[i + 1] - line[i]).normalized;
                if (Vector2.Dot(d0, d1) > 0.94f || c.R < 0.35f)
                    continue;   // 거의 곧은 곳 · 셋에 하나는 비운다
                Vector2 outward = (d0 - d1).normalized;
                Vector2 q = line[i] + outward * c.Range(3.0f, 3.8f);
                var p = new Vector3(q.x, 0f, q.y);
                if (DressPlan.ClearingDistance(c.Map, q, out _) < DressPlan.RimWidth || !Free(c, q, 3f) || c.Map.IsBlocked(p, 0.6f) || Near(c.Map, p, 1.5f))
                    continue;
                HeroGroup(c, p, c.R < 0.5f ? RimSets[0] : RimSets[3]);
            }
    }

    /// <summary>
    /// 숲 (결정 2-148 v3 · 사용자 「조금만 더 자연스럽게」) — 격자에 덩어리를 박지 않고, 노이즈 두 겹으로 「숲 짙기」를 정한다.
    ///   짙기 높음 → 나무(겹쳐 서도 된다) · 가장자리(조금 낮음) → 덤불 · 고사리 · 그보다 낮음 → 풀포기가 드문드문 · 나머지 → 빈 풀밭.
    ///   그래서 숲 모양이 제각각이고, 숲에서 풀밭으로 서서히 성겨진다. 길 · 공터 · 물 · 덩어리 곁은 짙기를 깎는다.
    /// </summary>
    private static void ForestMasses(Ctx c)
    {
        ChapterMap map = c.Map;
        const float Step = 1.9f;
        foreach (ZoneArea area in map.Areas)
            for (float x = area.Bounds.xMin + 2f; x < area.Bounds.xMax - 1f; x += Step)
            for (float z = area.Bounds.yMin + 2f; z < area.Bounds.yMax - 1f; z += Step)
            {
                var q = new Vector2(x + c.Range(-0.8f, 0.8f), z + c.Range(-0.8f, 0.8f));
                var p = new Vector3(q.x, 0f, q.y);
                float dens = Mathf.PerlinNoise(q.x * 0.028f + 31f, q.y * 0.028f + 7f) * 0.7f + Mathf.PerlinNoise(q.x * 0.09f + 3f, q.y * 0.09f + 57f) * 0.3f;
                // 【들은 트인다】 (2026-11-24 사용자 「못가게 막아둔 곳이 너무 많고」) — 예전(결정 2-150)엔 길에서 멀수록 숲이 짙어져
                // 큰 판에서는 길 사이가 다 숲이 됐다. 이제 들 한가운데도 트이고, 나무는 노이즈가 높은 곳에만 낱그루 · 작은 무리로.
                // 길 · 공터 · 물 · 자리 곁은 숲이 물러난다 (거리만큼 짙기를 깎는다)
                float road = PathDistance(map.Chapter, q), clear = DressPlan.ClearingDistance(map, q, out _), wet = DressPlan.WaterDistance(map, q, out _);
                dens -= Mathf.Clamp01((6f - road) / 6f) * 0.45f + Mathf.Clamp01((5f - clear) / 5f) * 0.45f + Mathf.Clamp01((3f - wet) / 3f) * 0.4f;
                if (road < DressPlan.PathHalfWidth + 0.8f || clear < 0.5f || wet < 1f || map.IsBlocked(p, 0.6f) || Near(map, p, 1.2f) || NearAnchor(map, p, 4f))
                    continue;

                if (dens > 0.80f)   // 나무 자리는 맵 표(산자락 숲 · 냇가 줄 · 마을 숲 · 낱그루)가 정한다 — 노이즈 나무는 아주 드물게만
                {
                    if (!Free(c, q, 1.25f) || c.R < 0.5f) continue;
                    bool spooky = Mathf.PerlinNoise(q.x * 0.05f + 90f, q.y * 0.05f + 12f) > 0.68f;
                    Add(c, spooky && c.R < 0.5f ? c.Pick(SpookyTrees) : c.Pick(ForestTrees), p);
                }
                else if (dens > 0.60f)
                {
                    if (c.R < 0.45f && Free(c, q, 0.9f))
                        Add(c, c.R < 0.75f ? c.Pick(Under) : "silvergrass", p);
                }
                else if (dens > 0.47f)
                {
                    if (c.R < 0.16f && Free(c, q, 1.2f))
                        Add(c, c.R < 0.7f ? "grass" : c.R < 0.5f ? "flowers" : "rock_moss", p);
                }
            }
    }

    /// <summary>
    /// 【덩어리를 노이즈 윤곽으로】 (v4 · 사용자 「대나무 숲은 좀 더 자연스럽게」) — 네모 덩어리를 그대로 채우지 않고,
    /// 가장자리에서 안팎 reach m 를 노이즈가 정한 윤곽으로 채운다. 깊은 안쪽(2m 넘게)은 늘 채워 막힌 곳과 그림이 크게 어긋나지 않는다.
    /// 윤곽 바로 바깥 띠에는 덤불 · 풀(small)이 드문드문 — 숲이 땅에 스며든다.
    /// </summary>
    private static void Blob(Ctx c, MapBlock b, float reach, float spacing, string[] big, string[] small)
    {
        float hx = b.Size.x * 0.5f + reach, hz = b.Size.z * 0.5f + reach;
        for (float x = -hx; x <= hx; x += spacing)
        for (float z = -hz; z <= hz; z += spacing)
        {
            var p = new Vector3(b.Center.x + x + c.Range(-0.35f, 0.35f) * spacing, 0f, b.Center.y + z + c.Range(-0.35f, 0.35f) * spacing);
            float sd = Mathf.Max(Mathf.Abs(p.x - b.Center.x) - b.Size.x * 0.5f, Mathf.Abs(p.z - b.Center.y) - b.Size.z * 0.5f);   // 안이면 음수
            float n = Mathf.PerlinNoise(p.x * 0.09f + 23f, p.z * 0.09f + 61f) * 0.7f + Mathf.PerlinNoise(p.x * 0.3f + 2f, p.z * 0.3f + 8f) * 0.3f;
            float edge = (n - 0.5f) * reach * 3.4f;   // 윤곽이 바깥으로 · 안으로 몇 m 씩 흔들린다 (v4: ±2m 는 여전히 벽처럼 보여 ±4m 넘게)
            var q = new Vector2(p.x, p.z);
            if (sd < -2f || sd < edge)
            {
                if (sd >= 0f)   // 덩어리 밖으로 번진 대 — 길 · 공터 · 물 위엔 세우지 않는다
                {
                    DressPlan.Spot spot = DressPlan.Classify(c.Map, q);
                    if (spot is DressPlan.Spot.Clearing or DressPlan.Spot.Path or DressPlan.Spot.Water || c.Map.IsBlocked(p, 0.3f) || BuildingYard(c.Map, p)) continue;
                }
                Add(c, big[c.Rnd.Next(big.Length)], p);
            }
            else if (sd < edge + 2.5f && c.R < 0.35f && Free(c, q, 0.9f) && !BuildingYard(c.Map, p))
            {
                DressPlan.Spot spot = DressPlan.Classify(c.Map, q);
                if (spot is DressPlan.Spot.Wild or DressPlan.Spot.Rim or DressPlan.Spot.PathEdge)
                    Add(c, small[c.Rnd.Next(small.Length)], p);
            }
        }
    }

    /// <summary>
    /// 덩어리 밖으로 번지기 — 가장자리에서 depth m 까지, 멀어질수록 · 노이즈가 낮을수록 드물게. 가까운 곳은 big, 먼 곳은 small(덤불 · 풀).
    /// 덩어리 자체는 반듯한 네모(길찾기 · 부딪힘)라도 그림의 윤곽은 들쭉날쭉해진다.
    /// </summary>
    private static void Spill(Ctx c, MapBlock b, float depth, float spacing, System.Action<Vector3> big, System.Action<Vector3> small, float strength = 0.4f)
    {
        float hx = b.Size.x * 0.5f + depth, hz = b.Size.z * 0.5f + depth;
        for (float x = -hx; x <= hx; x += spacing)
        for (float z = -hz; z <= hz; z += spacing)
        {
            var p = new Vector3(b.Center.x + x + c.Range(-0.4f, 0.4f) * spacing, 0f, b.Center.y + z + c.Range(-0.4f, 0.4f) * spacing);
            float dx = Mathf.Abs(p.x - b.Center.x) - b.Size.x * 0.5f, dz = Mathf.Abs(p.z - b.Center.y) - b.Size.z * 0.5f;
            float out_ = Mathf.Max(dx, dz);
            if (out_ <= 0f || out_ > depth) continue;
            var q = new Vector2(p.x, p.z);
            DressPlan.Spot spot = DressPlan.Classify(c.Map, q);
            if (spot is DressPlan.Spot.Clearing or DressPlan.Spot.Path or DressPlan.Spot.Water || c.Map.IsBlocked(p, 0.3f) || BuildingYard(c.Map, p))
                continue;
            float n = Mathf.PerlinNoise(p.x * 0.13f + 17f, p.z * 0.13f + 29f);
            float keep = (1f - out_ / depth) * (strength + n);
            if (c.R > keep) continue;
            if (out_ < depth * 0.55f && Free(c, q, spacing * 0.6f)) big(p);
            else if (Free(c, q, 0.8f)) small(p);
        }
    }

    /// <summary>덩어리 가장자리를 깎을지 — 가장자리에서 depth m 안쪽은 노이즈만큼만 남긴다.</summary>
    private static bool Ragged(MapBlock b, Vector3 p, float depth)
    {
        float edge = Mathf.Min(b.Size.x * 0.5f - Mathf.Abs(p.x - b.Center.x), b.Size.z * 0.5f - Mathf.Abs(p.z - b.Center.y));
        float n = Mathf.PerlinNoise(p.x * 0.16f + 5f, p.z * 0.16f + 41f);
        return edge > depth * n;
    }

    /// <summary>
    /// 건물 덩어리(0장 헛간 · 방앗간)의 둘레 2m · 문 앞마당(남쪽, 건물 폭 + 양옆 2.5m, 깊이 7m)인가 — 숲 · 대숲이 덩어리 밖으로 번질 때 비운다.
    /// 헛간 남쪽 숲 덩어리의 나무가 걸을 수 있는 헛간 앞마당까지 번져 문을 가렸다 (2026-12-03 화면 검증 · 사용자 「소품 배치도 엉망」).
    /// </summary>
    public static bool BuildingYard(ChapterMap map, Vector3 p)
    {
        foreach (MapBlock b in map.Blocks)
        {
            if (b.Kind != MapBlockKind.Building) continue;
            if (b.Contains(p, 2f)) return true;
            float front = b.Center.y - b.Size.z * 0.5f;
            if (Mathf.Abs(p.x - b.Center.x) < b.Size.x * 0.5f + 2.5f && p.z < front && p.z > front - 7f) return true;
        }
        return false;
    }

    private static bool Near(ChapterMap map, Vector3 p, float r)
    {
        foreach (MapBlock b in map.Blocks)
            if (b.Kind != MapBlockKind.Boundary && b.Contains(p, r))
                return true;
        return false;
    }

    private static bool NearAnchor(ChapterMap map, Vector3 p, float r)
    {
        foreach (MapAnchor a in map.Anchors)
            if ((a.Position - p).sqrMagnitude < r * r)
                return true;
        return false;
    }

    private static void Fill(Ctx c, MapBlock b, float spacing, System.Action<Vector3> place)
    {
        int nx = Mathf.Max(1, Mathf.RoundToInt(b.Size.x / spacing)), nz = Mathf.Max(1, Mathf.RoundToInt(b.Size.z / spacing));
        for (int ix = 0; ix < nx; ix++)
        for (int iz = 0; iz < nz; iz++)
            place(new Vector3(b.Center.x - b.Size.x * 0.5f + (ix + 0.5f) * b.Size.x / nx + c.Range(-0.35f, 0.35f) * spacing, 0f,
                b.Center.y - b.Size.z * 0.5f + (iz + 0.5f) * b.Size.z / nz + c.Range(-0.35f, 0.35f) * spacing));
    }

    /// <summary>덩어리 둘레(out m 바깥)를 spacing 간격으로.</summary>
    /// <summary>굽이치는 냇물 둑 (결정 2-159) — 물 네모의 Edge 와 같게, 둑을 따라 3m 마다 양쪽에 갈대 무리를 띄엄띄엄(길이 건너는 곳은 비운다).</summary>
    private static void StreamBanks(Ctx c, MapStream st)
    {
        const float Spacing = 3f;
        float carry = 0f;
        for (int i = 1; i < st.Line.Length; i++)
        {
            Vector2 a = st.Line[i - 1], d = st.Line[i] - a;
            float len = d.magnitude;
            if (len < 1e-4f) continue;
            Vector2 dir = d / len, side = new(-dir.y, dir.x);
            float t = carry;
            for (; t < len; t += Spacing)
            {
                float hw = Mathf.Lerp(st.HalfWidth[i - 1], st.HalfWidth[i], t / len) + 0.6f;
                foreach (float sgn in new[] { -1f, 1f })
                {
                    Vector2 q = a + dir * t + side * (hw * sgn) + new Vector2(c.Range(-0.4f, 0.4f), c.Range(-0.4f, 0.4f));
                    if (PathDistance(c.Map.Chapter, q) < 3.5f) continue;
                    if (c.R < 0.3f) Group(c, new Vector3(q.x, 0f, q.y), 0.8f, c.Rnd.Next(2, 4), Bank);
                }
            }
            carry = t - len;
        }
    }

    private static void Edge(Ctx c, MapBlock b, float spacing, float outward, System.Action<Vector3> place)
    {
        float hx = b.Size.x * 0.5f + outward, hz = b.Size.z * 0.5f + outward;
        for (float x = -hx; x <= hx; x += spacing)
        {
            place(new Vector3(b.Center.x + x + c.Range(-0.4f, 0.4f), 0f, b.Center.y - hz + c.Range(-0.4f, 0.4f)));
            place(new Vector3(b.Center.x + x + c.Range(-0.4f, 0.4f), 0f, b.Center.y + hz + c.Range(-0.4f, 0.4f)));
        }
        for (float z = -hz + spacing; z < hz; z += spacing)
        {
            place(new Vector3(b.Center.x - hx + c.Range(-0.4f, 0.4f), 0f, b.Center.y + z + c.Range(-0.4f, 0.4f)));
            place(new Vector3(b.Center.x + hx + c.Range(-0.4f, 0.4f), 0f, b.Center.y + z + c.Range(-0.4f, 0.4f)));
        }
    }

    // ── 아틀라스 · 메쉬 ─────────────────────────────────────────────

    /// <summary>굽기용 — 지금 아틀라스 · 재질 (없으면 만든다).</summary>
    public static (Texture2D atlas, Material material) AtlasForBake() { EnsureAtlas(); return (atlas, material); }

    private static bool EnsureAtlas()
    {
        if (atlas != null && material != null)
            return true;
        Texture2D[] all = Resources.LoadAll<Texture2D>(Folder);
        if (all.Length == 0)
            return false;
        atlas = new Texture2D(16, 16, TextureFormat.RGBA32, false) { name = "WildAtlas", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        Rect[] uv = atlas.PackTextures(all, 2, 4096, false);
        atlas.filterMode = FilterMode.Point;
        rects.Clear();
        for (int i = 0; i < all.Length; i++)
            rects[all[i].name] = (uv[i], all[i].width, all[i].height);
        atlas.Apply(false, Application.isPlaying);   // 플레이 중엔 CPU 쪽 사본을 버린다 — 에디터에선 굽기가 PNG 로 저장한다
        foreach (Texture2D t in all)
            Resources.UnloadAsset(t);

        material = new Material(BuildingSprite.Material()) { name = "WildAtlas" };
        material.SetFloat("_FlatDepth", 2f);   // 합친 덩어리 — 정점의 TEXCOORD1(판 밑동)으로 깊이를 잰다
        material.SetTexture("_BaseMap", atlas);
        material.SetTexture("_MainTex", atlas);
        return true;
    }

    /// <summary>마지막 Build 의 카드(그림 · 자리 · 칸 밀도) — 굽기가 나무 밑동 막이를 세운다.</summary>
    public static List<(string sprite, Vector3 pos, float ppm)> LastCards { get; } = new();

    /// <summary>걸음을 막는 그림 — 나무 · 대 · 큰 바위 · 장승 (v8 · 사용자 「갈 수 있는 곳과 없는 곳의 차이를 잘 모르겠다」 → 나무는 모두 막는다).</summary>
    public static bool Blocks(string sprite) => sprite.StartsWith("tree_") || sprite.StartsWith("bamboo") || sprite.StartsWith("rock_big") || sprite.StartsWith("rock_pillar") || sprite == "jangseung";

    /// <summary>그림 폭(m).</summary>
    public static float WidthOf(string sprite, float ppm) => rects.TryGetValue(sprite, out var r) ? r.w / ppm : 1f;

    private static int Emit(Ctx c, Transform parent)
    {
        LastCards.Clear();
        foreach (var (sprite, pos, ppm, _) in c.Cards) LastCards.Add((sprite, pos, ppm));
        var groups = new Dictionary<(int, int), (List<Vector3> v, List<Vector2> uv, List<Vector3> n, List<int> t, List<Vector3> b)>();
        Quaternion tilt = ArtCatalog.CardTilt;
        Vector3 right = tilt * Vector3.right, up = tilt * Vector3.up, normal = tilt * Vector3.back;

        foreach (var (sprite, pos, ppm, flip) in c.Cards)
        {
            (Rect uv, int w, int h) = rects[sprite];
            float W = w / ppm, H = h / ppm;
            var key = (Mathf.FloorToInt(pos.x / 32f), Mathf.FloorToInt(pos.z / 32f));
            if (!groups.TryGetValue(key, out var g))
                groups[key] = g = (new List<Vector3>(), new List<Vector2>(), new List<Vector3>(), new List<int>(), new List<Vector3>());
            int i0 = g.v.Count;
            g.v.Add(pos - right * (W * 0.5f));
            g.v.Add(pos + right * (W * 0.5f));
            g.v.Add(pos - right * (W * 0.5f) + up * H);
            g.v.Add(pos + right * (W * 0.5f) + up * H);
            float u0 = flip ? uv.xMax : uv.xMin, u1 = flip ? uv.xMin : uv.xMax;
            g.uv.Add(new Vector2(u0, uv.yMin)); g.uv.Add(new Vector2(u1, uv.yMin));
            g.uv.Add(new Vector2(u0, uv.yMax)); g.uv.Add(new Vector2(u1, uv.yMax));
            for (int k = 0; k < 4; k++) { g.n.Add(normal); g.b.Add(pos); }   // 판 밑동 — 셰이더가 「곧게 선 높이」 깊이를 잰다 (_FlatDepth 2)
            g.t.AddRange(new[] { i0, i0 + 2, i0 + 1, i0 + 2, i0 + 3, i0 + 1 });
        }

        HideFlags meshFlags = Application.isPlaying ? HideFlags.None : HideFlags.DontSave;
        HideFlags objectFlags = Application.isPlaying ? HideFlags.NotEditable : HideFlags.DontSave | HideFlags.NotEditable;
        foreach (var pair in groups)
        {
            var mesh = new Mesh { name = $"~px_{pair.Key.Item1}_{pair.Key.Item2}", indexFormat = IndexFormat.UInt32, hideFlags = meshFlags };
            mesh.SetVertices(pair.Value.v);
            mesh.SetUVs(0, pair.Value.uv);
            mesh.SetUVs(1, pair.Value.b);
            mesh.SetNormals(pair.Value.n);
            mesh.SetTriangles(pair.Value.t, 0);
            mesh.RecalculateBounds();
            if (Application.isPlaying) mesh.UploadMeshData(true);
            var go = new GameObject(mesh.name) { hideFlags = objectFlags };
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
        }
        return c.Cards.Count;
    }
}
