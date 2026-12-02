using System.Collections.Generic;
using UnityEngine;
using K = MapBlockKind;
using AK = MapAnchorKind;

/// <summary>그레이박스 덩어리의 종류 — 색 · 높이 · 막히는지를 정한다 (결정 2-86).</summary>
public enum MapBlockKind
{
    /// <summary>맵 가장자리 담.</summary>
    Boundary,
    /// <summary>대숲 — 키 큰 덩어리. 막힌다.</summary>
    Bamboo,
    /// <summary>바위 · 언덕.</summary>
    Rock,
    /// <summary>헛간 · 방앗간 같은 건물.</summary>
    Building,
    /// <summary>수풀 — 낮다. 막힌다.</summary>
    Bush,
    /// <summary>고목 — 장의 표지.</summary>
    Tree,
    /// <summary>물 — 무릎까지 오는 냇물. 막히지 않는다(보이기만).</summary>
    Water,
    /// <summary>울타리 · 담.</summary>
    Fence,
    /// <summary>좌판 · 아궁이 · 돌 탁자 — 허리 높이. 막힌다.</summary>
    Stall,
    /// <summary>우물 — 둥근 돌 테두리.</summary>
    Well,
    /// <summary>장승 · 기둥 · 화로 · 물레방아 — 가는 덩어리. 길게 늘이면 장승 담장.</summary>
    Post,
    /// <summary>꽃밭 — 발목 높이. 막히지 않는다(보이기만).</summary>
    Flowerbed,
    /// <summary>장 끝의 금줄 — 그 너머는 끊긴 밤길(들어갈 수 없다). 구역 사이의 금줄(MapGate)과 다르다.</summary>
    Geumjul,
    /// <summary>【숲 덩어리】 (결정 2-150) — 덕코프 제로존처럼 맵 가장자리(섬 모양 경계)와 길 사이를 메우는 빽빽한 나무숲. 걷지 못하고 시야를 막는다.</summary>
    Forest,
    /// <summary>【논】 (결정 2-162) — 물 댄 논 한 배미. 걸어 지나간다(막지 않는다) · 둘레 논두렁은 바닥 그림이 그린다.</summary>
    Paddy,
}

/// <summary>맵 위 자리 표시 — 런타임이 보스 · 조각 · 길목 등을 여기 놓는다 (결정 2-86).</summary>
public enum MapAnchorKind
{
    /// <summary>이 구역으로 들어오면 서는 자리.</summary>
    Start,
    Extraction,
    Boss,
    /// <summary>기억의 조각 (옛 방 자리 — 방은 결정 2-100에서 뺐다).</summary>
    Pickup,
    /// <summary>0-1 젖은 봇짐.</summary>
    Bundle,
    BerryTree,
    /// <summary>0-2 큰 요괴.</summary>
    Gift,
    /// <summary>기억의 조각 — 본문이 정한 자리(주막 부뚜막 밑 · 포목전 기둥 …). (옛 방(榜)은 결정 2-100에서 뺐다.)</summary>
    Piece,
    /// <summary>이야기 표지 — 서브 퀘스트 · 환경 연출 자리(처마 · 절구 · 아궁이 · 화로 …). 지금은 씬 표시만 — 레이어 · 아트 작업 때 쓴다.</summary>
    Landmark,
    /// <summary>역행 비밀 통로 입구 — 이전 장으로 간다 (결정 2-52 · 2-88). 장마다 하나(1 ~ 6장). 그 구역을 끝낸 뒤에만 나타난다.</summary>
    Secret,
    /// <summary>비밀 통로로 오면 서는 자리 — 다음 장의 통로가 여기로 온다. 장마다 하나(0 ~ 5장).</summary>
    SecretExit,
}

/// <summary>덩어리 하나 — 바닥(y = 0) 위에 놓인 상자. Center는 바닥 위 x · z, 높이는 Size.y.</summary>
public readonly struct MapBlock
{
    public readonly MapBlockKind Kind;
    public readonly Vector2 Center;
    public readonly Vector3 Size;

    public MapBlock(MapBlockKind kind, float x, float z, float sizeX, float height, float sizeZ)
    {
        Kind = kind;
        Center = new Vector2(x, z);
        Size = new Vector3(sizeX, height, sizeZ);
    }

    public bool Solid => Kind != MapBlockKind.Water && Kind != MapBlockKind.Flowerbed && Kind != MapBlockKind.Paddy;

    /// <summary>바닥(XZ)에서 이 점이 덩어리 안인가 — 반지름만큼 넓혀 본다.</summary>
    public bool Contains(Vector3 p, float radius = 0f)
        => Mathf.Abs(p.x - Center.x) <= Size.x * 0.5f + radius
           && Mathf.Abs(p.z - Center.y) <= Size.z * 0.5f + radius;
}

public readonly struct MapAnchor
{
    public readonly MapAnchorKind Kind;
    public readonly string ZoneId;
    public readonly Vector3 Position;
    /// <summary>이야기 속 자리 이름 (조각 · 표지). 없으면 null.</summary>
    public readonly string Label;

    public MapAnchor(MapAnchorKind kind, string zoneId, float x, float z, string label = null)
    {
        Kind = kind;
        ZoneId = zoneId;
        Position = new Vector3(x, 0f, z);
        Label = label;
    }
}

/// <summary>구역 하나의 땅 — 맵 안의 직사각형.</summary>
public readonly struct ZoneArea
{
    public readonly string ZoneId;
    public readonly Rect Bounds;   // x · z

    public ZoneArea(string zoneId, float xMin, float zMin, float xMax, float zMax)
    {
        ZoneId = zoneId;
        Bounds = Rect.MinMaxRect(xMin, zMin, xMax, zMax);
    }

    public bool Contains(Vector3 p) => Bounds.Contains(new Vector2(p.x, p.z));
}

/// <summary>금줄 — 아직 열리지 않은 구역으로 가는 길을 막는다. 그 구역이 열리면 걷힌다.</summary>
public readonly struct MapGate
{
    public readonly string ZoneId;
    public readonly MapBlock Block;

    public MapGate(string zoneId, float x, float z, float sizeX, float sizeZ)
    {
        ZoneId = zoneId;
        Block = new MapBlock(MapBlockKind.Fence, x, z, sizeX, 3f, sizeZ);
    }
}

/// <summary>장 하나의 맵 (장 하나 = 맵 하나 · 구역은 그 안의 땅 — Story 2절 · 결정 2-86).</summary>
public sealed class ChapterMap
{
    public readonly int Chapter;
    public readonly string SceneName;
    /// <summary>바닥의 반 폭 (x, z). 바닥은 원점 가운데.</summary>
    public readonly Vector2 HalfSize;
    public readonly MapBlock[] Blocks;
    public readonly ZoneArea[] Areas;
    public readonly MapAnchor[] Anchors;
    public readonly MapGate[] Gates;
    /// <summary>굽이치는 냇물 (결정 2-159) — 막지 않는다. 물 네모(MapBlock.Water)와 함께 WaterDistance 가 읽는다.</summary>
    public readonly MapStream[] Streams;

    public ChapterMap(int chapter, string sceneName, Vector2 halfSize,
        MapBlock[] blocks, ZoneArea[] areas, MapAnchor[] anchors, MapGate[] gates, MapStream[] streams = null)
    {
        Streams = streams ?? System.Array.Empty<MapStream>();
        Chapter = chapter;
        SceneName = sceneName;
        HalfSize = halfSize;
        Blocks = blocks;
        Areas = areas;
        Anchors = anchors;
        Gates = gates;
    }

    /// <summary>
    /// 물가까지의 거리 (물 안이면 0) · 물 안인지 — 물 네모(못)와 굽이치는 냇물을 함께 본다.
    /// 멀리(12m 넘게) 떨어진 곳은 대강의 거리(늘 12 이상)라 가까운 판정에만 쓴다.
    /// </summary>
    public float WaterDistance(Vector2 p, out bool inside)
    {
        inside = false;
        float best = float.MaxValue;
        foreach (MapBlock b in Blocks)
        {
            if (b.Kind != MapBlockKind.Water) continue;
            if (b.Contains(new Vector3(p.x, 0f, p.y))) inside = true;
            float dx = Mathf.Max(0f, Mathf.Abs(p.x - b.Center.x) - b.Size.x * 0.5f);
            float dz = Mathf.Max(0f, Mathf.Abs(p.y - b.Center.y) - b.Size.z * 0.5f);
            best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dz * dz));
        }
        foreach (MapStream s in Streams)
        {
            float d = s.SignedDistance(p);
            if (d <= 0f) inside = true;
            best = Mathf.Min(best, Mathf.Max(0f, d));
        }
        return best;
    }

    public bool InBounds(Vector3 p, float margin = 0f)
        => Mathf.Abs(p.x) <= HalfSize.x - margin && Mathf.Abs(p.z) <= HalfSize.y - margin;

    /// <summary>막힌 덩어리 안인가 (반지름만큼 넓혀).</summary>
    public bool IsBlocked(Vector3 p, float radius = 0f)
    {
        foreach (MapBlock b in Blocks)
            if (b.Solid && b.Contains(p, radius))
                return true;

        return false;
    }

    public ZoneArea? AreaOf(string zoneId)
    {
        foreach (ZoneArea a in Areas)
            if (a.ZoneId == zoneId)
                return a;

        return null;
    }

    /// <summary>이 점이 속한 구역. 어느 구역에도 없으면 null.</summary>
    public string ZoneAt(Vector3 p)
    {
        foreach (ZoneArea a in Areas)
            if (a.Contains(p))
                return a.ZoneId;

        return null;
    }

    public List<MapAnchor> AnchorsOf(MapAnchorKind kind, string zoneId)
    {
        var list = new List<MapAnchor>();

        foreach (MapAnchor a in Anchors)
            if (a.Kind == kind && a.ZoneId == zoneId)
                list.Add(a);

        return list;
    }

    /// <summary>
    /// 적이 나와도 되는 자리인가 — 바닥 안 · 덩어리 밖 · 열린 구역의 땅.
    /// 닫힌 구역(금줄 너머)에서는 나오지 않는다.
    /// </summary>
    public bool CanStand(Vector3 p, System.Func<string, bool> isOpen, float radius = 0.8f)
    {
        if (!InBounds(p, 2f) || IsBlocked(p, radius) || WaterWalk.Blocks(this, p))   // 물에는 서지 못한다 (결정 2-179)
            return false;

        string zone = ZoneAt(p);
        return zone != null && (isOpen == null || isOpen(zone));
    }
}

/// <summary>
/// 【그레이박스 맵 표】 (결정 2-86) — 장마다 덩어리 · 구역 땅 · 자리 · 금줄을 적는다.
/// 「Dokkaebi/Map/장 맵 굽기」가 이 표로 씬을 만든다(Raid 씬을 복사해 바닥만 바꾸고 덩어리를 얹는다).
/// 런타임(ZoneMap)은 같은 표에서 출발 자리 · 길목 · 조각 · 열매 나무 자리를 읽는다.
/// 모양은 단색 덩어리 — 아트가 들어오면 장면만 갈아 끼운다. 자리는 표를 고치면 바뀐다. 수치는 [임시값].
/// </summary>
public static class ZoneMapTable
{
    public const string ScenePrefix = "Chapter";

    public static string SceneFor(int chapter) => $"{ScenePrefix}{chapter}";

    public static bool IsMapScene(string sceneName)
        => !string.IsNullOrEmpty(sceneName) && sceneName.StartsWith(ScenePrefix) && Of(ChapterOfScene(sceneName)) != null;

    public static int ChapterOfScene(string sceneName)
        => int.TryParse(sceneName.Substring(ScenePrefix.Length), out int n) ? n : -1;

    public static ChapterMap Of(int chapter)
    {
        foreach (ChapterMap m in maps)
            if (m.Chapter == chapter)
                return m;

        return null;
    }

    public static IReadOnlyList<ChapterMap> All => maps;

    /// <summary>그 장의 맵에서 첫 번째 그 종류 자리 (구역 무관). 없으면 null.</summary>
    public static MapAnchor? FirstOf(int chapter, MapAnchorKind kind)
    {
        ChapterMap map = Of(chapter);
        if (map == null)
            return null;

        foreach (MapAnchor a in map.Anchors)
            if (a.Kind == kind)
                return a;

        return null;
    }

    private static MapBlock B(MapBlockKind k, float x, float z, float sx, float h, float sz) => new(k, x, z, sx, h, sz);

    /// <summary>
    /// 【섬 가장자리 — 0장】 (결정 2-160 · 2-161 · 2-162) — 걷는 땅(길 · 마을 · 들판을 따라 자란 섬) 밖은 다 막는다:
    /// 언덕 둘레는 바위 벼랑, 대숲 밤길 · 동쪽 대숲 곁은 대숲, 나머지는 숲. 설계 스크립트(~/Dokkaebi-art/map0_gen.py)가 2m 칸 네모로 낸 숫자.
    /// 숫자 = (가운데 x, z, 폭 x, 폭 z) 넷씩.
    /// </summary>
    private static MapBlock[] Chapter0Shore()
    {
        float[] forest =
        {
            0f, -299f, 544f, 22f,   -49f, -287f, 446f, 2f,   187f, -284f, 22f, 8f,   240f, -284f, 64f, 8f,
            -51f, -281f, 442f, 10f,   206f, -282f, 4f, 8f,   188f, -279f, 20f, 2f,   210f, -279f, 4f, 2f,
            243f, -279f, 58f, 2f,   189f, -276f, 18f, 4f,   244f, -277f, 56f, 2f,   -113f, -275f, 318f, 2f,
            113f, -273f, 114f, 6f,   245f, -275f, 54f, 2f,   -114f, -273f, 316f, 2f,   55f, -270f, 2f, 8f,
            171f, -258f, 2f, 32f,   190f, -273f, 16f, 2f,   222f, -272f, 8f, 4f,   250f, -271f, 44f, 6f,
            -116f, -256f, 312f, 32f,   52f, -269f, 4f, 6f,   173f, -257f, 2f, 30f,   184f, -270f, 4f, 4f,
            193f, -271f, 6f, 2f,   202f, -270f, 4f, 4f,   215f, -254f, 6f, 36f,   41f, -254f, 2f, 32f,
            57f, -268f, 2f, 4f,   72f, -268f, 12f, 4f,   128f, -267f, 84f, 6f,   175f, -257f, 2f, 26f,
            210f, -266f, 4f, 8f,   220f, -249f, 4f, 42f,   62f, -265f, 8f, 6f,   251f, -221f, 42f, 94f,
            70f, -264f, 8f, 4f,   178f, -264f, 4f, 4f,   226f, -230f, 8f, 72f,   129f, -263f, 82f, 2f,
            102f, -258f, 20f, 8f,   125f, -261f, 22f, 2f,   155f, -261f, 30f, 2f,   211f, -247f, 2f, 30f,
            43f, -249f, 2f, 22f,   126f, -259f, 16f, 2f,   156f, -252f, 28f, 16f,   181f, -257f, 6f, 6f,
            91f, -255f, 2f, 6f,   123f, -257f, 18f, 2f,   141f, -257f, 2f, 2f,   177f, -252f, 2f, 12f,
            46f, -249f, 4f, 14f,   61f, -254f, 6f, 4f,   118f, -254f, 8f, 4f,   127f, -255f, 6f, 2f,
            206f, -243f, 8f, 26f,   101f, -252f, 18f, 4f,   179f, -252f, 2f, 4f,   201f, -236f, 2f, 36f,
            199f, -236f, 2f, 32f,   101f, -249f, 14f, 2f,   197f, -235f, 2f, 30f,   101f, -247f, 10f, 2f,
            101f, -245f, 6f, 2f,   195f, -237f, 2f, 18f,   157f, -243f, 26f, 2f,   147f, -241f, 2f, 2f,
            154f, -241f, 8f, 2f,   166f, -241f, 8f, 2f,   193f, -237f, 2f, 10f,   -186f, -239f, 172f, 2f,
            -29f, -239f, 138f, 2f,   165f, -239f, 6f, 2f,   -189f, -237f, 166f, 2f,   -30f, -237f, 136f, 2f,
            -195f, -234f, 154f, 4f,   -26f, -233f, 128f, 6f,   213f, -235f, 2f, 2f,   217f, -235f, 2f, 2f,
            -196f, -231f, 152f, 2f,   -201f, -229f, 142f, 2f,   -23f, -229f, 122f, 2f,   205f, -224f, 6f, 12f,
            -207f, -227f, 130f, 2f,   -21f, -225f, 118f, 6f,   87f, -227f, 2f, 2f,   221f, -226f, 2f, 4f,
            -208f, -219f, 128f, 14f,   -84f, -225f, 4f, 2f,   44f, -222f, 4f, 4f,   -9f, -220f, 94f, 4f,
            221f, -207f, 2f, 30f,   -58f, -218f, 4f, 4f,   214f, -213f, 8f, 14f,   -55f, -217f, 2f, 2f,
            -7f, -216f, 90f, 4f,   219f, -205f, 2f, 26f,   -119f, -196f, 10f, 36f,   -55f, -200f, 6f, 28f,
            -6f, -201f, 88f, 26f,   -209f, -211f, 126f, 2f,   -125f, -195f, 2f, 34f,   -113f, -196f, 2f, 32f,
            -51f, -171f, 2f, 82f,   -210f, -209f, 124f, 2f,   -127f, -194f, 2f, 32f,   -111f, -195f, 2f, 30f,
            -216f, -196f, 112f, 24f,   -153f, -207f, 6f, 2f,   -129f, -193f, 2f, 30f,   -131f, -192f, 2f, 28f,
            -109f, -193f, 2f, 26f,   213f, -203f, 6f, 6f,   -159f, -197f, 2f, 14f,   -133f, -191f, 2f, 26f,
            217f, -200f, 2f, 8f,   -157f, -199f, 2f, 6f,   -136f, -190f, 4f, 24f,   -107f, -191f, 2f, 22f,
            81f, -199f, 6f, 6f,   -139f, -189f, 2f, 22f,   215f, -198f, 2f, 4f,   -142f, -184f, 4f, 28f,
            -105f, -190f, 2f, 16f,   -145f, -183f, 2f, 26f,   198f, -195f, 4f, 2f,   -147f, -183f, 2f, 22f,
            223f, -190f, 2f, 8f,   228f, -192f, 4f, 4f,   -59f, -163f, 2f, 58f,   56f, -191f, 4f, 2f,
            113f, -183f, 18f, 18f,   225f, -189f, 2f, 6f,   -149f, -181f, 2f, 18f,   123f, -180f, 2f, 20f,
            227f, -181f, 2f, 18f,   -16f, -187f, 68f, 2f,   29f, -149f, 18f, 78f,   103f, -181f, 2f, 14f,
            129f, -179f, 10f, 18f,   -62f, -162f, 4f, 48f,   -57f, -183f, 2f, 6f,   -53f, -158f, 2f, 56f,
            -17f, -158f, 66f, 56f,   101f, -180f, 2f, 12f,   135f, -174f, 2f, 24f,   160f, -183f, 4f, 6f,
            229f, -179f, 2f, 14f,   -217f, -182f, 110f, 4f,   -151f, -178f, 2f, 12f,   17f, -147f, 2f, 74f,
            99f, -178f, 2f, 12f,   137f, -171f, 2f, 22f,   -219f, -179f, 106f, 2f,   -55f, -155f, 2f, 50f,
            97f, -176f, 2f, 8f,   -220f, -177f, 104f, 2f,   -153f, -176f, 2f, 4f,   -57f, -156f, 2f, 44f,
            95f, -175f, 2f, 6f,   139f, -167f, 2f, 22f,   -229f, -175f, 86f, 2f,   -179f, -173f, 10f, 6f,
            93f, -173f, 2f, 6f,   -231f, -126f, 82f, 96f,   -185f, -170f, 2f, 8f,   -65f, -171f, 2f, 6f,
            19f, -142f, 2f, 64f,   90f, -172f, 4f, 4f,   119f, -173f, 6f, 2f,   232f, -173f, 4f, 2f,
            254f, -115f, 36f, 118f,   87f, -170f, 2f, 4f,   141f, -162f, 2f, 20f,   -181f, -168f, 6f, 4f,
            84f, -168f, 4f, 4f,   89f, -169f, 2f, 2f,   130f, -169f, 8f, 2f,   235f, -107f, 2f, 126f,
            81f, -165f, 2f, 6f,   132f, -167f, 4f, 2f,   143f, -158f, 2f, 20f,   233f, -106f, 2f, 124f,
            79f, -163f, 2f, 6f,   83f, -165f, 2f, 2f,   133f, -165f, 2f, 2f,   -185f, -123f, 6f, 82f,
            77f, -160f, 2f, 8f,   231f, -123f, 2f, 82f,   -189f, -118f, 2f, 88f,   -83f, -159f, 10f, 6f,
            -67f, -157f, 6f, 10f,   75f, -157f, 2f, 10f,   145f, -148f, 2f, 28f,   206f, -125f, 4f, 70f,
            223f, -126f, 2f, 68f,   229f, -121f, 2f, 78f,   -179f, -121f, 6f, 74f,   193f, -132f, 10f, 52f,
            203f, -123f, 2f, 70f,   210f, -125f, 4f, 66f,   221f, -126f, 2f, 64f,   226f, -120f, 4f, 76f,
            57f, -142f, 2f, 28f,   147f, -147f, 2f, 18f,   200f, -128f, 4f, 56f,   216f, -124f, 8f, 64f,
            -175f, -150f, 2f, 8f,   55f, -136f, 2f, 36f,   59f, -143f, 2f, 22f,   187f, -130f, 2f, 48f,
            -155f, -151f, 2f, 2f,   -65f, -147f, 2f, 10f,   149f, -145f, 2f, 14f,   176f, -151f, 4f, 2f,
            53f, -135f, 2f, 30f,   185f, -128f, 2f, 44f,   -67f, -147f, 2f, 2f,   183f, -127f, 2f, 38f,
            151f, -141f, 2f, 6f,   -172f, -124f, 4f, 32f,   -175f, -115f, 2f, 46f,   -61f, -137f, 2f, 2f,
            -168f, -124f, 4f, 24f,   -165f, -123f, 2f, 22f,   -162f, -122f, 4f, 20f,   -57f, -131f, 2f, 2f,
            149f, -130f, 6f, 4f,   -159f, -121f, 2f, 18f,   -11f, -128f, 54f, 4f,   145f, -109f, 2f, 42f,
            181f, -119f, 2f, 22f,   -157f, -120f, 2f, 16f,   73f, -126f, 2f, 4f,   143f, -108f, 2f, 40f,
            154f, -108f, 4f, 40f,   179f, -121f, 2f, 14f,   -155f, -120f, 2f, 12f,   -10f, -125f, 52f, 2f,
            149f, -107f, 6f, 38f,   177f, -123f, 2f, 6f,   -9f, -123f, 50f, 2f,   -153f, -119f, 2f, 6f,
            -8f, -121f, 48f, 2f,   141f, -105f, 2f, 34f,   -4f, -119f, 40f, 2f,   139f, -105f, 2f, 30f,
            -3f, -117f, 38f, 2f,   -1f, -115f, 34f, 2f,   137f, -103f, 2f, 26f,   -8f, -113f, 16f, 2f,
            11f, -113f, 10f, 2f,   81f, -99f, 2f, 30f,   135f, -102f, 2f, 24f,   157f, -100f, 2f, 28f,
            -169f, -111f, 2f, 2f,   -45f, -71f, 2f, 82f,   13f, -111f, 6f, 2f,   74f, -108f, 12f, 8f,
            83f, -97f, 2f, 30f,   133f, -101f, 2f, 22f,   -49f, -108f, 6f, 4f,   -42f, -71f, 4f, 78f,
            15f, -109f, 2f, 2f,   67f, -107f, 2f, 6f,   85f, -95f, 2f, 30f,   131f, -100f, 2f, 20f,
            -173f, -107f, 2f, 2f,   -38f, -71f, 4f, 74f,   88f, -93f, 4f, 30f,   128f, -99f, 4f, 18f,
            -34f, -72f, 4f, 68f,   92f, -91f, 4f, 30f,   125f, -99f, 2f, 14f,   195f, -105f, 6f, 2f,
            -47f, -67f, 2f, 74f,   -30f, -88f, 4f, 32f,   75f, -103f, 10f, 2f,   96f, -90f, 4f, 28f,
            121f, -98f, 6f, 12f,   197f, -103f, 2f, 2f,   -27f, -88f, 2f, 28f,   76f, -100f, 8f, 4f,
            108f, -97f, 20f, 10f,   -112f, -99f, 4f, 2f,   -49f, -64f, 2f, 72f,   64f, -97f, 4f, 6f,
            201f, -94f, 2f, 12f,   -52f, -63f, 4f, 70f,   -25f, -87f, 2f, 22f,   77f, -96f, 6f, 4f,
            -56f, -62f, 4f, 68f,   78f, -92f, 4f, 4f,   106f, -91f, 16f, 2f,   159f, -91f, 2f, 2f,
            -174f, -87f, 4f, 6f,   79f, -88f, 2f, 4f,   104f, -89f, 12f, 2f,   205f, -89f, 2f, 2f,
            103f, -83f, 10f, 10f,   155f, -87f, 2f, 2f,   -180f, -81f, 4f, 6f,   199f, -82f, 2f, 4f,
            -186f, -78f, 4f, 8f,   -76f, -79f, 36f, 2f,   -232f, -76f, 80f, 4f,   -75f, -77f, 34f, 2f,
            102f, -77f, 8f, 2f,   230f, -61f, 4f, 34f,   -74f, -75f, 32f, 2f,   100f, -75f, 8f, 2f,
            227f, -60f, 2f, 32f,   -233f, -62f, 78f, 24f,   -73f, -72f, 30f, 4f,   222f, -64f, 8f, 20f,
            -192f, -70f, 4f, 4f,   -31f, -71f, 2f, 2f,   131f, -71f, 2f, 2f,   -72f, -56f, 28f, 28f,
            216f, -67f, 4f, 6f,   103f, -66f, 6f, 4f,   -191f, -64f, 6f, 4f,   217f, -62f, 2f, 4f,
            -31f, -50f, 2f, 24f,   -191f, -57f, 6f, 6f,   -29f, -50f, 2f, 20f,   -27f, -49f, 2f, 18f,
            156f, -57f, 4f, 2f,   187f, -56f, 2f, 4f,   -23f, -53f, 6f, 6f,   238f, -55f, 4f, 2f,
            257f, -43f, 30f, 26f,   -193f, -51f, 2f, 6f,   237f, -53f, 2f, 2f,   -237f, -49f, 70f, 2f,
            -197f, -49f, 6f, 2f,   -24f, -49f, 4f, 2f,   39f, 130f, 14f, 360f,   -238f, -41f, 68f, 14f,
            -25f, -46f, 2f, 4f,   31f, 131f, 2f, 358f,   47f, 131f, 2f, 358f,   -200f, -41f, 4f, 10f,
            29f, 132f, 2f, 356f,   50f, 132f, 4f, 356f,   240f, -41f, 4f, 10f,   -195f, -41f, 6f, 6f,
            24f, 133f, 8f, 354f,   53f, 133f, 2f, 354f,   -203f, -39f, 2f, 6f,   -71f, -41f, 26f, 2f,
            17f, 134f, 6f, 352f,   55f, 134f, 2f, 352f,   210f, -39f, 4f, 6f,   -70f, -39f, 24f, 2f,
            11f, -35f, 6f, 10f,   57f, 135f, 2f, 350f,   -67f, -37f, 18f, 2f,   -35f, -37f, 2f, 2f,
            59f, -35f, 2f, 6f,   93f, -36f, 2f, 4f,   -69f, -33f, 6f, 6f,   -60f, -35f, 4f, 2f,
            6f, -33f, 4f, 6f,   241f, -33f, 2f, 6f,   -239f, -33f, 66f, 2f,   -59f, -33f, 2f, 2f,
            -241f, -31f, 62f, 2f,   -242f, -23f, 60f, 14f,   12f, 140f, 4f, 340f,   244f, -29f, 4f, 2f,
            260f, 140f, 24f, 340f,   -54f, -27f, 4f, 2f,   5f, -22f, 6f, 12f,   62f, 141f, 8f, 338f,
            247f, 141f, 2f, 338f,   -6f, -24f, 4f, 4f,   9f, 142f, 2f, 336f,   -139f, -22f, 6f, 4f,
            1f, -17f, 2f, 14f,   67f, 144f, 2f, 332f,   70f, 146f, 4f, 328f,   -243f, -15f, 58f, 2f,
            3f, -13f, 2f, 6f,   7f, 147f, 2f, 326f,   74f, 147f, 4f, 326f,   -244f, -13f, 56f, 2f,
            78f, 148f, 4f, 324f,   245f, 148f, 2f, 324f,   -246f, -11f, 52f, 2f,   81f, 149f, 2f, 322f,
            243f, 149f, 2f, 322f,   -247f, -7f, 50f, 6f,   83f, 150f, 2f, 320f,   240f, 150f, 4f, 320f,
            86f, 151f, 4f, 318f,   214f, 151f, 8f, 318f,   226f, 151f, 4f, 318f,   235f, 151f, 6f, 318f,
            5f, -1f, 2f, 10f,   220f, 152f, 4f, 316f,   230f, 152f, 4f, 316f,   -248f, -3f, 48f, 2f,
            93f, 153f, 6f, 314f,   205f, 153f, 10f, 314f,   -249f, 0f, 46f, 4f,   3f, 1f, 2f, 6f,
            175f, 1f, 6f, 6f,   199f, 154f, 2f, 312f,   127f, 3f, 6f, 6f,   196f, 155f, 4f, 310f,
            223f, 155f, 2f, 310f,   -250f, 3f, 44f, 2f,   -213f, 3f, 6f, 2f,   -12f, 4f, 4f, 4f,
            89f, 156f, 2f, 308f,   192f, 156f, 4f, 308f,   -251f, 5f, 42f, 2f,   -214f, 5f, 4f, 2f,
            98f, 157f, 4f, 306f,   137f, 157f, 10f, 306f,   189f, 157f, 2f, 306f,   -252f, 8f, 40f, 4f,
            -227f, 9f, 6f, 6f,   -215f, 7f, 2f, 2f,   -22f, 99f, 12f, 186f,   5f, 158f, 2f, 304f,
            103f, 158f, 6f, 304f,   187f, 158f, 2f, 304f,   -3f, 159f, 6f, 302f,   3f, 159f, 2f, 302f,
            110f, 10f, 4f, 4f,   147f, 159f, 10f, 302f,   185f, 159f, 2f, 302f,   -253f, 13f, 38f, 6f,
            -14f, 160f, 4f, 300f,   -8f, 160f, 4f, 300f,   118f, 12f, 4f, 4f,   171f, 160f, 26f, 300f,
            -232f, 14f, 4f, 4f,   1f, 161f, 2f, 298f,   124f, 161f, 4f, 298f,   131f, 161f, 2f, 298f,
            155f, 161f, 6f, 298f,   107f, 162f, 2f, 296f,   115f, 162f, 6f, 296f,   128f, 162f, 4f, 296f,
            -254f, 21f, 36f, 10f,   -11f, 163f, 2f, 294f,   110f, 163f, 4f, 294f,   120f, 163f, 4f, 294f,
            -29f, 92f, 2f, 148f,   -31f, 93f, 2f, 146f,   -34f, 93f, 4f, 142f,   -40f, 92f, 8f, 136f,
            -255f, 29f, 34f, 6f,   -45f, 94f, 2f, 132f,   -49f, 40f, 6f, 20f,   -256f, 36f, 32f, 8f,
            -53f, 40f, 2f, 16f,   -55f, 40f, 2f, 12f,   -57f, 39f, 2f, 6f,   -257f, 49f, 30f, 18f,
            -241f, 48f, 2f, 4f,   -48f, 51f, 4f, 2f,   -47f, 105f, 2f, 106f,   -207f, 65f, 2f, 22f,
            -209f, 63f, 2f, 14f,   -205f, 67f, 2f, 22f,   -49f, 105f, 2f, 98f,   -258f, 60f, 28f, 4f,
            -203f, 59f, 2f, 2f,   -56f, 62f, 12f, 8f,   -259f, 63f, 26f, 2f,   -261f, 187f, 22f, 246f,
            -55f, 105f, 10f, 78f,   -249f, 189f, 2f, 242f,   -232f, 70f, 4f, 4f,   -61f, 105f, 2f, 74f,
            -247f, 190f, 2f, 240f,   -245f, 75f, 2f, 2f,   -63f, 110f, 2f, 68f,   -203f, 79f, 2f, 2f,
            -65f, 111f, 2f, 66f,   -242f, 195f, 8f, 230f,   -67f, 112f, 2f, 64f,   -69f, 114f, 2f, 60f,
            -199f, 87f, 2f, 2f,   -197f, 89f, 2f, 2f,   -237f, 200f, 2f, 220f,   -195f, 91f, 2f, 2f,
            -71f, 116f, 2f, 52f,   -234f, 201f, 4f, 218f,   -193f, 93f, 2f, 2f,   -190f, 95f, 4f, 2f,
            -162f, 101f, 4f, 14f,   -230f, 101f, 4f, 10f,   -186f, 97f, 8f, 2f,   -167f, 104f, 6f, 16f,
            -226f, 204f, 4f, 212f,   -179f, 100f, 18f, 4f,   -158f, 100f, 4f, 4f,   -73f, 120f, 2f, 44f,
            -211f, 206f, 6f, 208f,   -178f, 103f, 16f, 2f,   -159f, 104f, 2f, 4f,   -138f, 104f, 4f, 4f,
            -75f, 122f, 2f, 40f,   -215f, 207f, 2f, 206f,   -205f, 125f, 6f, 42f,   -177f, 106f, 14f, 4f,
            -231f, 208f, 2f, 204f,   -220f, 208f, 8f, 204f,   -201f, 126f, 2f, 40f,   -229f, 209f, 2f, 202f,
            -176f, 110f, 12f, 4f,   -163f, 109f, 2f, 2f,   -199f, 127f, 2f, 34f,   -177f, 113f, 10f, 2f,
            -77f, 123f, 2f, 22f,   -197f, 128f, 2f, 28f,   -178f, 115f, 4f, 2f,   -179f, 117f, 2f, 2f,
            -195f, 131f, 2f, 22f,   -193f, 136f, 2f, 8f,   -191f, 135f, 2f, 2f,   -53f, 147f, 6f, 6f,
            -207f, 228f, 2f, 164f,   -124f, 149f, 4f, 6f,   -203f, 151f, 6f, 6f,   -51f, 151f, 2f, 2f,
            -204f, 158f, 4f, 8f,   -198f, 157f, 4f, 6f,   -201f, 158f, 2f, 4f,   -39f, 161f, 6f, 2f,
            -205f, 164f, 2f, 4f,   -198f, 166f, 8f, 8f,   -193f, 238f, 2f, 144f,   -191f, 239f, 2f, 142f,
            -205f, 240f, 2f, 140f,   -197f, 240f, 6f, 140f,   -189f, 240f, 2f, 140f,   -29f, 180f, 2f, 20f,
            -202f, 241f, 4f, 138f,   -187f, 241f, 2f, 138f,   -185f, 242f, 2f, 136f,   -183f, 243f, 2f, 134f,
            -31f, 182f, 2f, 12f,   -176f, 245f, 12f, 130f,   -151f, 193f, 6f, 26f,   -33f, 183f, 2f, 6f,
            -167f, 246f, 6f, 128f,   -155f, 246f, 2f, 128f,   -145f, 190f, 6f, 16f,   -104f, 183f, 8f, 2f,
            -160f, 205f, 8f, 42f,   -107f, 185f, 10f, 2f,   -76f, 205f, 12f, 42f,   -141f, 191f, 2f, 10f,
            -111f, 187f, 6f, 2f,   -83f, 213f, 2f, 54f,   -67f, 203f, 6f, 34f,   -63f, 203f, 2f, 30f,
            -61f, 203f, 2f, 26f,   -21f, 194f, 10f, 4f,   -59f, 204f, 2f, 20f,   -85f, 218f, 2f, 44f,
            -57f, 205f, 2f, 18f,   -20f, 203f, 8f, 14f,   -146f, 199f, 4f, 2f,   -55f, 205f, 2f, 14f,
            -147f, 201f, 2f, 2f,   -121f, 204f, 6f, 8f,   -103f, 202f, 2f, 4f,   -125f, 203f, 2f, 2f,
            -111f, 209f, 14f, 14f,   -53f, 207f, 2f, 10f,   -25f, 205f, 2f, 6f,   -147f, 206f, 2f, 4f,
            -150f, 207f, 4f, 2f,   -152f, 217f, 4f, 18f,   -120f, 210f, 4f, 4f,   -87f, 224f, 2f, 32f,
            -19f, 213f, 6f, 6f,   -119f, 215f, 2f, 6f,   -112f, 217f, 12f, 2f,   -18f, 263f, 4f, 94f,
            -111f, 219f, 10f, 2f,   -109f, 221f, 6f, 2f,   -89f, 230f, 2f, 20f,   -68f, 221f, 4f, 2f,
            -108f, 223f, 4f, 2f,   -69f, 223f, 2f, 2f,   -21f, 232f, 2f, 20f,   -107f, 225f, 2f, 2f,
            -24f, 230f, 4f, 12f,   -161f, 268f, 6f, 84f,   -153f, 231f, 2f, 10f,   -77f, 227f, 10f, 2f,
            -27f, 229f, 2f, 6f,   -78f, 229f, 8f, 2f,   -157f, 270f, 2f, 80f,   -151f, 233f, 2f, 6f,
            -79f, 232f, 6f, 4f,   -124f, 234f, 4f, 4f,   -121f, 239f, 2f, 10f,   -91f, 237f, 2f, 6f,
            -80f, 236f, 4f, 4f,   -123f, 238f, 2f, 4f,   -119f, 241f, 2f, 10f,   -52f, 239f, 4f, 6f,
            -23f, 237f, 2f, 2f,   -153f, 242f, 2f, 8f,   -117f, 242f, 2f, 8f,   -81f, 239f, 2f, 2f,
            -115f, 243f, 2f, 6f,   -113f, 243f, 2f, 2f,   -21f, 278f, 2f, 64f,   -153f, 280f, 2f, 60f,
            -23f, 280f, 2f, 60f,   -151f, 282f, 2f, 56f,   -25f, 282f, 2f, 56f,   -148f, 283f, 4f, 54f,
            -27f, 283f, 2f, 54f,   -143f, 284f, 6f, 52f,   -29f, 266f, 2f, 16f,   -139f, 285f, 2f, 50f,
            -137f, 286f, 2f, 48f,   -31f, 264f, 2f, 4f,   -135f, 289f, 2f, 42f,   -118f, 291f, 4f, 38f,
            -127f, 292f, 14f, 36f,   -115f, 292f, 2f, 36f,   -53f, 292f, 6f, 36f,   -42f, 292f, 8f, 36f,
            -58f, 293f, 4f, 34f,   -48f, 293f, 4f, 34f,   -37f, 293f, 2f, 34f,   -29f, 293f, 2f, 34f,
            -113f, 294f, 2f, 32f,   -66f, 294f, 12f, 32f,   -33f, 294f, 6f, 32f,   -111f, 295f, 2f, 30f,
            -74f, 295f, 4f, 30f,   -105f, 296f, 10f, 28f,   -77f, 296f, 2f, 28f,   -99f, 297f, 2f, 26f,
            -79f, 297f, 2f, 26f,   -89f, 298f, 18f, 24f,   227f, -273f, 2f, 2f,   227f, -271f, 2f, 2f,
            227f, -269f, 2f, 2f,   59f, -269f, 2f, 2f,   61f, -269f, 2f, 2f,   63f, -269f, 2f, 2f,
            65f, -269f, 2f, 2f,   223f, -269f, 2f, 2f,   225f, -269f, 2f, 2f,   223f, -267f, 2f, 2f,
            225f, -267f, 2f, 2f,   227f, -267f, 2f, 2f,   229f, -267f, 2f, 2f,   -51f, -213f, 2f, 2f,
            217f, -205f, 2f, 2f,   225f, -193f, 2f, 2f,   229f, -189f, 2f, 2f,   229f, -187f, 2f, 2f,
            19f, -187f, 2f, 2f,   19f, -185f, 2f, 2f,   -55f, -185f, 2f, 2f,   17f, -185f, 2f, 2f,
            -55f, -183f, 2f, 2f,   19f, -183f, 2f, 2f,   -55f, -181f, 2f, 2f,   19f, -181f, 2f, 2f,
            19f, -179f, 2f, 2f,   -57f, -179f, 2f, 2f,   19f, -177f, 2f, 2f,   19f, -175f, 2f, 2f,
            -185f, -175f, 2f, 2f,   87f, -155f, 2f, 2f,   89f, -155f, 2f, 2f,   91f, -155f, 2f, 2f,
            93f, -155f, 2f, 2f,   95f, -155f, 2f, 2f,   97f, -155f, 2f, 2f,   99f, -155f, 2f, 2f,
            101f, -155f, 2f, 2f,   103f, -155f, 2f, 2f,   105f, -155f, 2f, 2f,   107f, -155f, 2f, 2f,
            109f, -155f, 2f, 2f,   111f, -155f, 2f, 2f,   113f, -155f, 2f, 2f,   115f, -155f, 2f, 2f,
            117f, -155f, 2f, 2f,   119f, -155f, 2f, 2f,   121f, -155f, 2f, 2f,   123f, -155f, 2f, 2f,
            125f, -155f, 2f, 2f,   127f, -155f, 2f, 2f,   129f, -155f, 2f, 2f,   87f, -153f, 2f, 2f,
            89f, -153f, 2f, 2f,   127f, -153f, 2f, 2f,   129f, -153f, 2f, 2f,   87f, -151f, 2f, 2f,
            89f, -151f, 2f, 2f,   127f, -151f, 2f, 2f,   129f, -151f, 2f, 2f,   87f, -149f, 2f, 2f,
            89f, -149f, 2f, 2f,   127f, -149f, 2f, 2f,   129f, -149f, 2f, 2f,   87f, -147f, 2f, 2f,
            89f, -147f, 2f, 2f,   127f, -147f, 2f, 2f,   129f, -147f, 2f, 2f,   87f, -145f, 2f, 2f,
            89f, -145f, 2f, 2f,   127f, -145f, 2f, 2f,   129f, -145f, 2f, 2f,   87f, -143f, 2f, 2f,
            89f, -143f, 2f, 2f,   127f, -143f, 2f, 2f,   129f, -143f, 2f, 2f,   87f, -141f, 2f, 2f,
            89f, -141f, 2f, 2f,   127f, -141f, 2f, 2f,   129f, -141f, 2f, 2f,   87f, -139f, 2f, 2f,
            89f, -139f, 2f, 2f,   127f, -139f, 2f, 2f,   129f, -139f, 2f, 2f,   87f, -137f, 2f, 2f,
            89f, -137f, 2f, 2f,   127f, -137f, 2f, 2f,   129f, -137f, 2f, 2f,   87f, -135f, 2f, 2f,
            89f, -135f, 2f, 2f,   127f, -135f, 2f, 2f,   129f, -135f, 2f, 2f,   87f, -133f, 2f, 2f,
            89f, -133f, 2f, 2f,   127f, -133f, 2f, 2f,   129f, -133f, 2f, 2f,   87f, -131f, 2f, 2f,
            89f, -131f, 2f, 2f,   127f, -131f, 2f, 2f,   129f, -131f, 2f, 2f,   87f, -129f, 2f, 2f,
            89f, -129f, 2f, 2f,   127f, -129f, 2f, 2f,   129f, -129f, 2f, 2f,   87f, -127f, 2f, 2f,
            89f, -127f, 2f, 2f,   127f, -127f, 2f, 2f,   129f, -127f, 2f, 2f,   147f, -127f, 2f, 2f,
            149f, -127f, 2f, 2f,   151f, -127f, 2f, 2f,   87f, -125f, 2f, 2f,   89f, -125f, 2f, 2f,
            127f, -125f, 2f, 2f,   129f, -125f, 2f, 2f,   87f, -123f, 2f, 2f,   89f, -123f, 2f, 2f,
            127f, -123f, 2f, 2f,   129f, -123f, 2f, 2f,   87f, -121f, 2f, 2f,   89f, -121f, 2f, 2f,
            127f, -121f, 2f, 2f,   129f, -121f, 2f, 2f,   91f, -121f, 2f, 2f,   93f, -121f, 2f, 2f,
            95f, -121f, 2f, 2f,   97f, -121f, 2f, 2f,   99f, -121f, 2f, 2f,   101f, -121f, 2f, 2f,
            103f, -121f, 2f, 2f,   105f, -121f, 2f, 2f,   107f, -121f, 2f, 2f,   109f, -121f, 2f, 2f,
            111f, -121f, 2f, 2f,   113f, -121f, 2f, 2f,   115f, -121f, 2f, 2f,   117f, -121f, 2f, 2f,
            119f, -121f, 2f, 2f,   121f, -121f, 2f, 2f,   123f, -121f, 2f, 2f,   125f, -121f, 2f, 2f,
            247f, -29f, 2f, 2f,   -231f, 7f, 2f, 2f,   -231f, 9f, 2f, 2f,   -231f, 11f, 2f, 2f,
            -233f, 11f, 2f, 2f,   -229f, 107f, 2f, 2f,   -201f, 155f, 2f, 2f,   -203f, 163f, 2f, 2f,
            -203f, 165f, 2f, 2f,   -203f, 167f, 2f, 2f,   -205f, 167f, 2f, 2f,   -205f, 169f, 2f, 2f,
            -203f, 169f, 2f, 2f,   -203f, 171f, 2f, 2f,   -201f, 171f, 2f, 2f,   -153f, 207f, 2f, 2f,
            -157f, 227f, 2f, 2f,   -157f, 229f, 2f, 2f,
        };
        float[] bamboo =
        {
            -169f, 7f, 10f, 10f,   -211f, 6f, 2f, 4f,   -213f, 7f, 2f, 2f,   -191f, 41f, 18f, 2f,
            -169f, 41f, 2f, 2f,   -194f, 43f, 12f, 2f,   -196f, 45f, 8f, 2f,   -198f, 47f, 8f, 2f,
            -200f, 49f, 8f, 2f,   -202f, 51f, 8f, 2f,   -204f, 53f, 8f, 2f,   -204f, 55f, 4f, 2f,
            -203f, 57f, 2f, 2f,
        };
        float[] rock =
        {
            108f, -165f, 16f, 18f,   97f, -164f, 6f, 16f,   119f, -164f, 6f, 16f,   92f, -163f, 4f, 14f,
            124f, -163f, 4f, 14f,   88f, -162f, 4f, 12f,   128f, -162f, 4f, 12f,   85f, -138f, 2f, 56f,
            131f, -138f, 2f, 56f,   83f, -138f, 2f, 52f,   133f, -138f, 2f, 52f,   81f, -138f, 2f, 48f,
            135f, -138f, 2f, 48f,   79f, -142f, 2f, 36f,   137f, -138f, 2f, 44f,   77f, -140f, 2f, 32f,
            139f, -138f, 2f, 36f,   75f, -138f, 2f, 28f,   141f, -137f, 2f, 30f,   143f, -138f, 2f, 20f,
            108f, -114f, 44f, 12f,   108f, -107f, 36f, 2f,   109f, -105f, 30f, 2f,   108f, -103f, 20f, 2f,
            -176f, 42f, 12f, 4f,   -185f, 48f, 6f, 12f,   -169f, 43f, 2f, 2f,   -190f, 49f, 4f, 10f,
            -178f, 46f, 8f, 4f,   -193f, 50f, 2f, 8f,   -195f, 69f, 2f, 42f,   -180f, 51f, 4f, 6f,
            -197f, 69f, 2f, 38f,   -199f, 69f, 2f, 34f,   -201f, 69f, 2f, 30f,   -203f, 69f, 2f, 18f,
            -177f, 88f, 34f, 8f,   -176f, 93f, 32f, 2f,   -176f, 95f, 24f, 2f,   -176f, 97f, 12f, 2f,
        };
        var list = new List<MapBlock>();
        void Add(MapBlockKind k, float[] v, float h)
        {
            for (int i = 0; i + 3 < v.Length; i += 4)
                list.Add(new MapBlock(k, v[i], v[i + 1], v[i + 2], h, v[i + 3]));
        }
        Add(MapBlockKind.Forest, forest, 8f);
        Add(MapBlockKind.Bamboo, bamboo, 6f);
        Add(MapBlockKind.Rock, rock, 3f);
        // 결정 2-180 — 잔교 길목(뭍 5m ~ 잔교 끝)에 걸친 바닷가 숲 띠는 뺀다. 바다를 메운 보이지 않는 숲 충돌체가
        // 잔교 위를 막아 올라설 수 없었다(점검 「물가로 걸어 들어가 보기」). 바다는 이제 물 칸 지도(WaterWalk)가 막는다.
        list.RemoveAll(b => b.Kind == MapBlockKind.Forest && OnDockWay(b));
        return list.ToArray();
    }

    /// <summary>이 덩어리가 0장 잔교 길목(뭍 쪽 5m ~ 잔교 끝, 반폭 1.6m)과 겹치나.</summary>
    public static bool OnDockWay(MapBlock b)
    {
        foreach (Vector4 d in PixelDress.Chapter0Docks)
        {
            var shore = new Vector2(d.x, d.y); var dir = new Vector2(d.z, d.w); var side = new Vector2(-dir.y, dir.x);
            for (float t = -5f; t <= WaterWalk.DockLength; t += 0.5f)
                for (float s = -1.6f; s <= 1.6f; s += 0.8f)
                {
                    Vector2 p = shore + dir * t + side * s;
                    if (b.Contains(new Vector3(p.x, 0f, p.y))) return true;
                }
        }
        return false;
    }

    /// <summary>덩어리 배열 뒤에 더 붙인다.</summary>
    private static MapBlock[] Also(this MapBlock[] a, MapBlock[] more)
    {
        var r = new MapBlock[a.Length + more.Length];
        a.CopyTo(r, 0);
        more.CopyTo(r, a.Length);
        return r;
    }
    private static MapAnchor A(MapAnchorKind k, string zone, float x, float z, string label = null) => new(k, zone, x, z, label);
    private static MapAnchor L(string zone, float x, float z, string label) => new(MapAnchorKind.Landmark, zone, x, z, label);
    private static MapGate G(string zone, float x, float z, float sx, float sz) => new(zone, x, z, sx, sz);
    private static ZoneArea Z(string zone, float xMin, float zMin, float xMax, float zMax) => new(zone, xMin, zMin, xMax, zMax);

    // ── 0장 — 대숲 밤길(0-1) · 고목 뒤 수풀(0-2) ─────────────────────────
    //
    // 본문 0-1: 헛간 뒤 대숲으로 → 길가의 젖은 봇짐 → 잡귀 셋 → 언덕 · 무릎까지 오는 강물 · 불 꺼진 방앗간 → 늙은 고목.
    // 본문 0-2: 고목 뒤편 수풀 — 큰 요괴가 불을 싣는 구슬을 떨어뜨린다.
    // 【새 판 — 섬】 (결정 2-162 · 2026-11-23 사용자 「꼭 지금 원본을 유지하지 않아도 돼 아예 새로 만들어도 된단 말이야」)
    //   (안 C · 2026-11-24) 산골 저수지와 두 냇물 — 망운산 골짜기 저수지에서 두 냇물이 갈라져 북동 만 · 남쪽 만으로 흐르고, 저수지 아래 비탈에 계단 논.
    //   · 큰길은 서해안 헛간 마을에서 저수지 둑을 지나 읍내 → 고목 목, 곁길은 북쪽 들(방앗간) · 남서 반도(냇가 쉼터). 0-2 는 북쪽 바닷가와 가운데 골짜기
    //   · 판 544×620m. 서쪽 큰 몸통 = 0-1 대숲 밤길, 남동 몸통 = 0-2 고목 뒤 수풀. 두 몸통이 붙는 좁은 목에 고목 · 금줄 두 갈래(유일한 길)
    //   · 마을마다 집 두 채(집터 자리 LockSiteTable.Chapter0Plots) · 길목은 섬 끝 곶에
    //   · 설계 스크립트: ~/Dokkaebi-art/map0_namhae/ (extract.py — 윤곽 · layout.py · gen.py — 길 · 마을을 정하면 걷는 땅 · 숲 덩어리 · 집터 자리를 낸다)
    /// <summary>【0장 해안선】 (2026-11-24) 남해도 본섬 윤곽 760점 — 땅 · 바다를 가른다(지도 굽기가 바닷가 물빛 · 나루를 그린다). 다른 장은 없다(null).</summary>
    public static Vector2[] CoastOf(int chapter) => chapter == 0 ? Chapter0Coast : null;
    private static readonly Vector2[] Chapter0Coast =
    {
        new(-86.5f, 290f), new(-82.8f, 289.9f), new(-79.6f, 288.1f), new(-77.3f, 285.3f), new(-74.4f, 283f), new(-71f, 281.6f),
        new(-67.4f, 280.7f), new(-63.8f, 280.4f), new(-60.2f, 281f), new(-56.7f, 279.8f), new(-53.6f, 277.9f), new(-50f, 277.3f),
        new(-46.3f, 277.7f), new(-42.6f, 277.8f), new(-39.1f, 278.7f), new(-35.9f, 280.5f), new(-32.4f, 280.2f), new(-28.9f, 279f),
        new(-26f, 276.9f), new(-25.6f, 273.2f), new(-26.4f, 269.6f), new(-27.6f, 266.2f), new(-28.1f, 262.5f), new(-26.9f, 259.1f),
        new(-23.9f, 257f), new(-20.6f, 255.3f), new(-19.2f, 252.1f), new(-18.8f, 248.4f), new(-17.6f, 245f), new(-17.5f, 241.7f),
        new(-19.9f, 239f), new(-21.3f, 235.5f), new(-23.1f, 232.3f), new(-23.8f, 228.8f), new(-22.3f, 225.5f), new(-19.5f, 223.2f),
        new(-17f, 220.4f), new(-16.3f, 216.9f), new(-18.3f, 213.8f), new(-20f, 210.6f), new(-22.3f, 207.6f), new(-23.3f, 204.3f),
        new(-22f, 200.8f), new(-21.5f, 197.2f), new(-22.4f, 193.6f), new(-24.2f, 190.4f), new(-26.7f, 187.8f), new(-29.7f, 185.7f),
        new(-31.5f, 182.5f), new(-30.2f, 179.1f), new(-27.7f, 176.4f), new(-26.6f, 173f), new(-26f, 169.4f), new(-25.3f, 165.7f),
        new(-26.3f, 162.5f), new(-29.9f, 162.2f), new(-33.5f, 161.6f), new(-36.8f, 160f), new(-40.1f, 158.3f), new(-43.2f, 156.2f),
        new(-46.2f, 154.1f), new(-48.8f, 151.5f), new(-51.8f, 149.3f), new(-53.6f, 146.2f), new(-54.9f, 142.8f), new(-58.2f, 141.3f),
        new(-61.7f, 141.9f), new(-64.3f, 144.4f), new(-67.9f, 144.8f), new(-70.5f, 142.4f), new(-71.7f, 138.9f), new(-72.8f, 135.4f),
        new(-73.8f, 131.9f), new(-74f, 128.1f), new(-74.9f, 124.6f), new(-76.6f, 121.4f), new(-77.1f, 117.8f), new(-76.6f, 114.1f),
        new(-75.5f, 110.6f), new(-74f, 107.2f), new(-72.5f, 103.9f), new(-70.8f, 100.6f), new(-69.8f, 97.1f), new(-69.5f, 93.4f),
        new(-68.7f, 89.8f), new(-67.2f, 86.4f), new(-65f, 83.5f), new(-62.4f, 80.9f), new(-60.8f, 77.6f), new(-59f, 74.4f),
        new(-57.4f, 71f), new(-56.1f, 67.6f), new(-54f, 64.5f), new(-51.2f, 62.1f), new(-48.3f, 59.9f), new(-45.9f, 57.1f),
        new(-45.2f, 53.5f), new(-46.6f, 50.3f), new(-49.7f, 48.2f), new(-52.3f, 45.6f), new(-54.4f, 42.6f), new(-55.8f, 39.2f),
        new(-55.5f, 35.7f), new(-53.1f, 32.9f), new(-50.1f, 30.8f), new(-46.8f, 29.3f), new(-43.2f, 28.8f), new(-39.6f, 27.5f),
        new(-36.2f, 26.4f), new(-32.7f, 25f), new(-30.2f, 22.4f), new(-28.2f, 19.4f), new(-25.6f, 16.7f), new(-22.4f, 15f),
        new(-18.7f, 15f), new(-15.5f, 16.7f), new(-12.6f, 18.9f), new(-9.3f, 20.4f), new(-5.7f, 19.3f), new(-2.7f, 17.3f),
        new(0.4f, 15.3f), new(2.9f, 12.6f), new(5.5f, 9.9f), new(8.6f, 8.1f), new(9.9f, 4.8f), new(9.7f, 1.2f),
        new(10f, -2.5f), new(10.4f, -6.2f), new(10.3f, -9.9f), new(9f, -13.3f), new(7.8f, -16.8f), new(8.8f, -20.2f),
        new(10.8f, -23.3f), new(12.5f, -26.5f), new(12.9f, -30.2f), new(13.1f, -33.9f), new(14.5f, -37.2f), new(17.8f, -38.7f),
        new(21.4f, -39.2f), new(25.1f, -39.7f), new(28.2f, -41.5f), new(30.3f, -44.6f), new(33.2f, -46.9f), new(36.6f, -48.2f),
        new(40.3f, -48.4f), new(43.7f, -47f), new(46.6f, -44.7f), new(49.5f, -42.5f), new(52.9f, -40.8f), new(56f, -38.9f),
        new(57.7f, -35.8f), new(57.3f, -32.2f), new(55.5f, -29f), new(52.2f, -27.5f), new(49.4f, -25.5f), new(51.8f, -22.8f),
        new(55f, -20.9f), new(58.5f, -19.9f), new(62.2f, -19.4f), new(65.7f, -18.3f), new(68.8f, -16.3f), new(72f, -14.4f),
        new(75.3f, -12.7f), new(78.1f, -10.4f), new(79.4f, -7f), new(78.2f, -3.5f), new(78.1f, 0f), new(80.8f, 2.5f),
        new(84.3f, 3.5f), new(87.9f, 4.5f), new(91.1f, 6.4f), new(93.6f, 9f), new(95.9f, 11.8f), new(99.2f, 13.5f),
        new(102.2f, 15.8f), new(104.8f, 18.3f), new(108.1f, 19.6f), new(111.5f, 18.2f), new(115.1f, 17.6f), new(118.6f, 18.6f),
        new(122.2f, 19.4f), new(125.9f, 18.9f), new(129f, 17.2f), new(131.7f, 14.8f), new(135.4f, 14.5f), new(139f, 14.5f),
        new(142.8f, 14.5f), new(146.4f, 14.5f), new(150.2f, 14.5f), new(153.8f, 14.5f), new(157.6f, 14.5f), new(161.2f, 14.5f),
        new(165f, 14.5f), new(168.6f, 14.5f), new(172.3f, 14.5f), new(176f, 14.5f), new(179.7f, 14.5f), new(183.4f, 14.4f),
        new(186.8f, 13.2f), new(188.7f, 10f), new(191.3f, 7.4f), new(193.7f, 4.6f), new(196.8f, 2.5f), new(200f, 0.8f),
        new(203.4f, -0.8f), new(206.9f, -1.8f), new(210.6f, -1.9f), new(214.1f, -1.2f), new(217.2f, 0.9f), new(220f, 3.3f),
        new(223.4f, 4.6f), new(226.6f, 3.2f), new(227.9f, -0.3f), new(229.8f, -3.3f), new(233f, -5.1f), new(236.6f, -5.3f),
        new(240.1f, -6.2f), new(243f, -8.5f), new(245.4f, -11.4f), new(247.2f, -14.5f), new(249f, -17.8f), new(249.8f, -21.4f),
        new(250.9f, -24.9f), new(251.3f, -28.5f), new(250.5f, -32.1f), new(248.8f, -35.3f), new(246.7f, -38.4f), new(246f, -42f),
        new(246f, -45.7f), new(246.2f, -49.4f), new(246.3f, -53.1f), new(246.2f, -56.8f), new(244.4f, -60f), new(241.4f, -61.7f),
        new(239.6f, -58.5f), new(236.8f, -56.3f), new(233.2f, -55.7f), new(229.6f, -56.5f), new(226.7f, -58.8f), new(225.4f, -62.2f),
        new(224.8f, -65.9f), new(225.6f, -69.4f), new(228.1f, -72.1f), new(231.3f, -73.9f), new(234.4f, -75.9f), new(236f, -79.1f),
        new(236.3f, -82.7f), new(234.6f, -86f), new(232.2f, -88.8f), new(229.5f, -91.3f), new(226.6f, -93.5f), new(224.1f, -96.2f),
        new(222.3f, -99.4f), new(221.8f, -103.1f), new(223.2f, -106.5f), new(223.9f, -110.1f), new(223.4f, -113.7f), new(223.5f, -117.4f),
        new(224.5f, -121f), new(226.3f, -124.1f), new(229.1f, -126.6f), new(231.7f, -129.1f), new(232.3f, -132.6f), new(232.3f, -136.3f),
        new(232.3f, -140f), new(232f, -143.7f), new(230.9f, -147.2f), new(230.3f, -150.9f), new(230.7f, -154.5f), new(231.7f, -158.1f),
        new(232.5f, -161.7f), new(233.7f, -165.1f), new(236.6f, -167.4f), new(238f, -170.7f), new(237.7f, -174.4f), new(236.7f, -178f),
        new(236f, -181.6f), new(235.6f, -185.2f), new(233.4f, -188.2f), new(230.9f, -190.8f), new(228.1f, -193.4f), new(225.6f, -196f),
        new(223.2f, -198.8f), new(220.7f, -201.5f), new(219f, -204.7f), new(219.5f, -208.4f), new(221.5f, -211.5f), new(221.5f, -215.1f),
        new(221.7f, -218.7f), new(223.2f, -222.1f), new(222.3f, -225.5f), new(220.7f, -228.8f), new(220.5f, -232.4f), new(219f, -235.8f),
        new(217.4f, -239f), new(214.1f, -238.8f), new(211.3f, -236.5f), new(209.6f, -233.3f), new(207.7f, -230.2f), new(204.4f, -228.4f),
        new(200.9f, -227.5f), new(197.6f, -228.6f), new(196f, -231.8f), new(195.1f, -235.5f), new(194.9f, -239.1f), new(196.2f, -242.5f),
        new(197.8f, -245.8f), new(199.9f, -248.9f), new(202.6f, -251.4f), new(206f, -252.9f), new(209.6f, -253.1f), new(211.8f, -255.5f),
        new(212.3f, -259.1f), new(213.9f, -262.4f), new(217.3f, -263.7f), new(220.9f, -263.2f), new(224.4f, -262.1f), new(228.1f, -261.5f),
        new(231.2f, -263.2f), new(232.1f, -266.6f), new(231.6f, -270.3f), new(230.7f, -273.9f), new(228.7f, -276.9f), new(225.4f, -278.4f),
        new(221.8f, -278.8f), new(218.1f, -279f), new(215f, -281f), new(213.5f, -284.2f), new(214.4f, -287.8f), new(211.9f, -289.9f),
        new(208.3f, -290f), new(204.6f, -289.9f), new(200.9f, -289.7f), new(197.3f, -289.2f), new(194.9f, -286.7f), new(194.3f, -283f),
        new(192.7f, -279.8f), new(189.6f, -278.2f), new(185.8f, -278.4f), new(182.2f, -278.4f), new(179.2f, -280.5f), new(178f, -283.9f),
        new(177.6f, -287.6f), new(175.2f, -289.9f), new(171.6f, -290f), new(167.9f, -289.8f), new(165.7f, -287.1f), new(165.8f, -283.5f),
        new(166.6f, -279.9f), new(167.4f, -276.3f), new(168.7f, -272.8f), new(170.8f, -269.8f), new(172.6f, -266.7f), new(173f, -263f),
        new(173.2f, -259.3f), new(174.4f, -255.8f), new(175.1f, -252.2f), new(174.1f, -248.7f), new(171.5f, -246.1f), new(168.5f, -243.8f),
        new(165.2f, -242.3f), new(161.6f, -241.7f), new(158f, -241f), new(154.3f, -240.9f), new(150.6f, -241.3f), new(147.1f, -242.4f),
        new(144.7f, -245.1f), new(143.7f, -248.6f), new(143f, -252.2f), new(143.8f, -255.8f), new(144.5f, -259.4f), new(143.8f, -263.1f),
        new(141.6f, -265.9f), new(138.1f, -266.5f), new(135.3f, -264.4f), new(133.6f, -261.1f), new(130.9f, -258.6f), new(127.4f, -257.6f),
        new(123.8f, -258.2f), new(120.4f, -259.6f), new(117f, -261f), new(113.9f, -263f), new(110.9f, -263.2f), new(110f, -259.6f),
        new(109.3f, -256f), new(108.6f, -252.4f), new(106.9f, -249.1f), new(103.6f, -247.9f), new(100f, -248.6f), new(96.8f, -250.4f),
        new(94.6f, -253.5f), new(94.4f, -257f), new(95.9f, -260.4f), new(97.2f, -263.9f), new(97.7f, -267.5f), new(97.3f, -271.1f),
        new(94.6f, -273.3f), new(90.9f, -274f), new(87.3f, -273.8f), new(83.6f, -273.1f), new(79.9f, -272.7f), new(76.3f, -272.1f),
        new(72.7f, -271.6f), new(69f, -271.1f), new(65.3f, -271.5f), new(61.7f, -272f), new(58.2f, -273.3f), new(56.3f, -276.2f),
        new(55.6f, -279.7f), new(52.2f, -280.7f), new(48.5f, -280.7f), new(44.9f, -280.4f), new(42.9f, -277.7f), new(40.9f, -274.8f),
        new(37.5f, -273.3f), new(34.1f, -271.8f), new(31.2f, -269.6f), new(31.3f, -266.1f), new(33.1f, -262.9f), new(34.3f, -259.4f),
        new(35.9f, -256.1f), new(38.4f, -253.5f), new(39.4f, -250f), new(38.8f, -246.3f), new(37.1f, -243.2f), new(34f, -241.3f),
        new(31f, -239.1f), new(28.4f, -236.4f), new(27.9f, -232.8f), new(27.5f, -229.2f), new(25.2f, -226.4f), new(22.5f, -223.9f),
        new(21.3f, -220.4f), new(20.5f, -216.8f), new(19.2f, -213.3f), new(18.9f, -209.7f), new(18.9f, -206f), new(18.5f, -202.3f),
        new(18.2f, -198.7f), new(17.5f, -195f), new(16.6f, -191.4f), new(15.6f, -187.9f), new(14.5f, -184.4f), new(15.1f, -180.8f),
        new(16.4f, -177.3f), new(16.9f, -173.7f), new(16.9f, -169.9f), new(16.8f, -166.3f), new(17.3f, -162.6f), new(18.2f, -159f),
        new(19f, -155.4f), new(20.2f, -151.9f), new(20.8f, -148.3f), new(21f, -144.6f), new(22f, -141.1f), new(23.8f, -137.9f),
        new(26.1f, -135f), new(28.3f, -132f), new(30.3f, -129f), new(32.7f, -126.2f), new(33.5f, -122.8f), new(32.2f, -119.3f),
        new(29.9f, -116.5f), new(27f, -114.2f), new(23.8f, -112.4f), new(20.2f, -111.6f), new(16.5f, -111.6f), new(13f, -112.8f),
        new(9.8f, -114.5f), new(6.4f, -116f), new(2.8f, -116.8f), new(-0.9f, -116.4f), new(-4.5f, -115.4f), new(-8f, -115f),
        new(-11.7f, -115.4f), new(-15.2f, -116.6f), new(-18.5f, -118.5f), new(-21.2f, -120.9f), new(-24.4f, -122.5f), new(-28.1f, -123.2f),
        new(-31.2f, -125f), new(-33.8f, -127.6f), new(-35.9f, -130.7f), new(-38.6f, -133f), new(-42.2f, -133.2f), new(-45.9f, -132.7f),
        new(-49.5f, -132.4f), new(-53.2f, -132.7f), new(-56.7f, -133.9f), new(-59.9f, -135.8f), new(-62.6f, -138.3f), new(-65f, -141.1f),
        new(-65.9f, -144.6f), new(-64.5f, -148f), new(-62.3f, -150.9f), new(-61f, -154.4f), new(-60.4f, -158f), new(-60.4f, -161.7f),
        new(-60.7f, -165.3f), new(-60.1f, -169f), new(-58.5f, -172.3f), new(-55.9f, -174.9f), new(-53f, -177.2f), new(-51.6f, -180.5f),
        new(-51.7f, -184.2f), new(-51.6f, -187.9f), new(-51.7f, -191.6f), new(-50.4f, -195f), new(-48f, -197.7f), new(-46.5f, -201f),
        new(-46.3f, -204.7f), new(-46.7f, -208.4f), new(-47.5f, -212f), new(-49f, -215.3f), new(-50.6f, -218.7f), new(-52.3f, -221.9f),
        new(-55f, -224.4f), new(-57.6f, -227f), new(-59.8f, -230f), new(-63.1f, -231.6f), new(-66.4f, -233.1f), new(-70f, -234f),
        new(-73.7f, -234.6f), new(-77.1f, -235.9f), new(-80.2f, -237.8f), new(-83.4f, -239.7f), new(-86.7f, -241.3f), new(-89.5f, -243.7f),
        new(-92.8f, -245.2f), new(-96.4f, -244.6f), new(-99.5f, -242.6f), new(-102.6f, -240.7f), new(-106.2f, -239.7f), new(-109.7f, -238.7f),
        new(-113.4f, -238f), new(-116.7f, -236.6f), new(-119.2f, -233.9f), new(-122.4f, -232.2f), new(-126.1f, -232f), new(-129.8f, -232.1f),
        new(-133.5f, -231.8f), new(-137.2f, -231.3f), new(-140.8f, -230.8f), new(-144.4f, -230.1f), new(-147.6f, -228.5f), new(-148.4f, -224.9f),
        new(-147.6f, -221.4f), new(-146.6f, -217.8f), new(-147.3f, -214.2f), new(-149.8f, -211.7f), new(-153.3f, -210.8f), new(-157f, -211.3f),
        new(-160.6f, -212.2f), new(-163.9f, -211.1f), new(-164.6f, -207.6f), new(-163f, -204.3f), new(-160.5f, -201.6f), new(-158.8f, -198.4f),
        new(-159.3f, -194.8f), new(-160.8f, -191.3f), new(-161.8f, -187.8f), new(-163.6f, -184.6f), new(-166f, -181.9f), new(-169.2f, -179.9f),
        new(-172.8f, -179.6f), new(-176.2f, -180.8f), new(-179.7f, -180.4f), new(-182.8f, -178.6f), new(-186.4f, -178f), new(-190.2f, -177.9f),
        new(-193.2f, -176.4f), new(-193.6f, -172.7f), new(-194.4f, -169.2f), new(-196.2f, -166f), new(-196.4f, -162.4f), new(-194f, -159.9f),
        new(-190.4f, -158.7f), new(-187.4f, -156.9f), new(-185.8f, -153.6f), new(-184.8f, -150f), new(-184.4f, -146.3f), new(-185.3f, -142.7f),
        new(-185.8f, -139.2f), new(-183.8f, -136.2f), new(-180.4f, -134.8f), new(-176.7f, -134.5f), new(-173f, -134.3f), new(-169.4f, -133.7f),
        new(-165.9f, -132.6f), new(-162.6f, -130.9f), new(-160.2f, -128.1f), new(-158.5f, -124.8f), new(-156.4f, -121.8f), new(-155.5f, -118.4f),
        new(-157.7f, -115.6f), new(-161.2f, -114.6f), new(-165f, -114.4f), new(-168.6f, -114.1f), new(-171.4f, -112f), new(-173.6f, -109f),
        new(-176.7f, -107.2f), new(-177f, -103.7f), new(-176.9f, -100f), new(-176.6f, -96.3f), new(-177.5f, -92.8f), new(-179.5f, -89.7f),
        new(-182f, -86.9f), new(-185.3f, -85.5f), new(-188.9f, -84.5f), new(-191.9f, -82.5f), new(-194f, -79.5f), new(-195.5f, -76.1f),
        new(-197.3f, -72.9f), new(-198.5f, -69.4f), new(-198.3f, -65.7f), new(-197.9f, -62f), new(-197.9f, -58.3f), new(-198.9f, -54.8f),
        new(-201.8f, -52.6f), new(-204.3f, -49.9f), new(-205.4f, -46.4f), new(-205.7f, -42.8f), new(-206.1f, -39.1f), new(-207.8f, -35.9f),
        new(-210.7f, -33.6f), new(-213.1f, -30.9f), new(-213.9f, -27.4f), new(-213.3f, -23.7f), new(-214f, -20.1f), new(-215.9f, -17f),
        new(-218.5f, -14.4f), new(-221.4f, -12.1f), new(-223.8f, -9.4f), new(-225.6f, -6.1f), new(-227.4f, -2.8f), new(-229.4f, 0.3f),
        new(-231.6f, 3.2f), new(-233.4f, 6.4f), new(-235.3f, 9.5f), new(-236.9f, 12.7f), new(-237.4f, 16.5f), new(-238.6f, 19.9f),
        new(-239.8f, 23.4f), new(-241.5f, 26.7f), new(-242.9f, 30.1f), new(-243.3f, 33.8f), new(-243.5f, 37.4f), new(-244.2f, 41.1f),
        new(-245.1f, 44.6f), new(-244.9f, 48.4f), new(-244.7f, 52f), new(-245.6f, 55.6f), new(-246.6f, 59.1f), new(-248.9f, 61.9f),
        new(-251.3f, 64.6f), new(-251.1f, 68.2f), new(-248.8f, 71.1f), new(-248.3f, 74.6f), new(-250.3f, 77.8f), new(-249.8f, 81.4f),
        new(-248.5f, 84.8f), new(-247.6f, 88.4f), new(-245.5f, 91.2f), new(-241.9f, 91.9f), new(-238.6f, 93.3f), new(-236.5f, 96.3f),
        new(-235.3f, 99.8f), new(-234.1f, 103.3f), new(-233.7f, 107f), new(-233.7f, 110.6f), new(-233.1f, 114.3f), new(-232.4f, 117.9f),
        new(-230.9f, 121.1f), new(-227.4f, 121.5f), new(-224.4f, 119.5f), new(-221.2f, 117.8f), new(-217.5f, 117.6f), new(-214.6f, 119.7f),
        new(-212.6f, 122.9f), new(-211.1f, 126.2f), new(-210f, 129.7f), new(-210.4f, 133.3f), new(-212.3f, 136.4f), new(-214.7f, 139.3f),
        new(-213.6f, 142.6f), new(-210.9f, 145f), new(-208.3f, 147.7f), new(-206.5f, 150.8f), new(-205.5f, 154.4f), new(-204.8f, 158f),
        new(-205.2f, 161.7f), new(-207.8f, 164.1f), new(-210.5f, 166.3f), new(-209.4f, 169.8f), new(-207.8f, 173f), new(-204.9f, 175.3f),
        new(-201.9f, 177.4f), new(-198.9f, 176f), new(-197.6f, 172.5f), new(-194.9f, 170.3f), new(-191.4f, 171.2f), new(-188.9f, 173.8f),
        new(-186.6f, 176.7f), new(-184.4f, 179.6f), new(-183.3f, 183.2f), new(-181f, 185f), new(-177.6f, 183.5f), new(-174f, 183.9f),
        new(-170.3f, 184.7f), new(-166.7f, 185.6f), new(-163.2f, 186.5f), new(-159.5f, 186.5f), new(-155.8f, 186.4f), new(-152.5f, 184.8f),
        new(-149.4f, 183.1f), new(-145.8f, 183.9f), new(-143.2f, 186.5f), new(-142f, 190f), new(-142.4f, 193.5f), new(-144.9f, 196.2f),
        new(-147.8f, 198.5f), new(-150.4f, 201f), new(-153f, 203.8f), new(-155.1f, 206.8f), new(-157.1f, 209.9f), new(-159.1f, 213f),
        new(-161.1f, 216f), new(-161.6f, 219.6f), new(-161f, 223.2f), new(-160.3f, 226.9f), new(-160.3f, 230.6f), new(-158.6f, 233.7f),
        new(-156.3f, 236.5f), new(-155.9f, 240.1f), new(-156.9f, 243.6f), new(-156.1f, 247.1f), new(-154.2f, 250.3f), new(-153.7f, 253.9f),
        new(-152.7f, 257.3f), new(-149.3f, 258.6f), new(-145.7f, 259.4f), new(-142.3f, 260.8f), new(-140.2f, 263.8f), new(-139.2f, 267.3f),
        new(-137.8f, 270.8f), new(-136.3f, 274.1f), new(-133.4f, 276.3f), new(-129.8f, 276.6f), new(-126.1f, 276.6f), new(-122.4f, 276.6f),
        new(-118.7f, 276.7f), new(-115.2f, 277.7f), new(-112.9f, 280.4f), new(-111.3f, 283.7f), new(-108f, 285.1f), new(-104.4f, 286.1f),
        new(-100.9f, 287.1f), new(-97.3f, 287.8f), new(-93.6f, 288.5f), new(-90.1f, 289.4f),
    };
    private static readonly ChapterMap chapter0 = new(
        0, SceneFor(0), new Vector2(272f, 310f),
        new[]
        {
            B(MapBlockKind.Boundary, 0f, 311f, 546f, 4f, 2f),
            B(MapBlockKind.Boundary, 0f, -311f, 546f, 4f, 2f),
            B(MapBlockKind.Boundary, -273f, 0f, 2f, 4f, 624f),
            B(MapBlockKind.Boundary, 273f, 0f, 2f, 4f, 624f),

            B(MapBlockKind.Tree, 29.1f, -76.7f, 24f, 12f, 24f),   // 고목
            B(MapBlockKind.Fence, 29.1f, 132.7f, 4f, 3f, 356.7f),   // 금줄 울 북
            B(MapBlockKind.Fence, 29.1f, -209.3f, 4f, 3f, 203.3f),   // 금줄 울 남
            B(MapBlockKind.Bush, 63.6f, -37.2f, 12f, 1.4f, 10f),   // 고목 뒤 수풀
            B(MapBlockKind.Bush, 72.2f, -117.7f, 10f, 1.4f, 8f),   // 고목 뒤 수풀
            B(MapBlockKind.Water, -146f, 34f, 30f, 0.08f, 18f),   // 산골 저수지
            B(MapBlockKind.Water, -157f, 44f, 16f, 0.08f, 12f),   // 산골 저수지 골짜기 쪽
            B(MapBlockKind.Water, -135f, 31f, 14f, 0.08f, 12f),   // 산골 저수지 둑 모퉁이
            B(MapBlockKind.Water, -142f, 45f, 10f, 0.08f, 6f),   // 산골 저수지 북쪽 후미
            B(MapBlockKind.Water, -162f, 36f, 6f, 0.08f, 9f),   // 산골 저수지 서쪽 후미
            B(MapBlockKind.Water, -166f, 50f, 9f, 0.08f, 5f),   // 산골 저수지 골짜기 물길
            B(MapBlockKind.Water, -172f, 53f, 6f, 0.08f, 3.5f),   // 산골 저수지 물 들어오는 골
            B(MapBlockKind.Building, -210.8f, -5.6f, 12f, 5f, 6f),   // 헛간
            B(MapBlockKind.Bamboo, -186.4f, 27.4f, 36f, 6f, 22f),   // 대숲 밤길
            B(MapBlockKind.Rock, -176.3f, 69f, 30f, 3f, 26f),   // 망운산 봉우리
            B(MapBlockKind.Rock, 108.1f, -137.8f, 38f, 3f, 32f),   // 금산 봉우리
            B(MapBlockKind.Building, -58f, 20f, 8f, 5f, 8f),   // 방앗간 — 냇물 남쪽 뭍, 물레방아 쪽이 냇물

            // 논 (결정 2-162) — 방앗간 마을 곁 북쪽 들 한 덩이(3 × 2 배미). 걷는 땅(막지 않는다) · 논두렁은 그림이 테로 그린다
            B(MapBlockKind.Paddy, -109f, 28f, 12f, 0.05f, 7f),
            B(MapBlockKind.Paddy, -97f, 29.5f, 11f, 0.05f, 7f),
            B(MapBlockKind.Paddy, -87f, 28.5f, 8f, 0.05f, 6f),
            B(MapBlockKind.Paddy, -111f, 19.5f, 11f, 0.05f, 8f),
            B(MapBlockKind.Paddy, -99f, 20.5f, 11f, 0.05f, 8f),
            B(MapBlockKind.Paddy, -88f, 21f, 8f, 0.05f, 7f),
        }.Also(Chapter0Shore()),
        new[]
        {
            new ZoneArea("0-1", -267f, -305f, 27.1f, 305f),
            new ZoneArea("0-2", 31.1f, -305f, 267f, 305f),
        },
        new[]
        {
            A(MapAnchorKind.Start, "0-1", -203.6f, -26.5f),
            A(MapAnchorKind.Bundle, "0-1", -176.3f, -15.7f),
            A(MapAnchorKind.Extraction, "0-1", -96f, 280f),
            A(MapAnchorKind.Extraction, "0-1", -112f, -231f),
            A(MapAnchorKind.Pickup, "0-1", -222.3f, 63.3f),
            A(MapAnchorKind.Pickup, "0-1", -21.2f, -66f),
            A(MapAnchorKind.BerryTree, "0-1", -160.5f, 20.2f),
            A(MapAnchorKind.BerryTree, "0-1", -42.7f, 11.6f),
            A(MapAnchorKind.BerryTree, "0-1", -159f, -136f),
            A(MapAnchorKind.SecretExit, "0-1", -145f, -44.4f, "냇가 — 1장 우물에서"),   // 결정 2-179 — 냇물에 들어가지 못해 물가로 4m
            A(MapAnchorKind.Start, "0-2", 59.1f, -76.7f),
            A(MapAnchorKind.Gift, "0-2", 189.9f, -94.7f),
            A(MapAnchorKind.Extraction, "0-2", 237f, -14f),
            A(MapAnchorKind.Extraction, "0-2", 181.3f, -241.2f),
            A(MapAnchorKind.Pickup, "0-2", 72.2f, -66f),
            A(MapAnchorKind.Pickup, "0-2", 215.8f, -166.5f),
            A(MapAnchorKind.BerryTree, "0-2", 105.2f, -22.9f),
            A(MapAnchorKind.BerryTree, "0-2", 202.9f, -66f),
            A(MapAnchorKind.BerryTree, "0-2", 100.9f, -238.3f),
            L("0-1", -203.6f, -1.3f, "헛간 마을"),
            L("0-1", -114.5f, -142.1f, "냇가 쉼터"),
            L("0-1", -77.2f, 99.2f, "방앗간 마을"),
            L("0-2", 144f, -22.9f, "고목 너머 움막"),
            L("0-2", 122.4f, -228.3f, "동쪽 야영지"),
        },
        new[]
        {
            // 고목 양옆 두 갈래 — 0-2가 열리기 전에는 금줄이 막는다.
            new MapGate("0-2", 29.1f, -98.7f, 4f, 20f),
            new MapGate("0-2", 29.1f, -54.7f, 4f, 20f),
        },
        new[]
        {
            // 북쪽 냇물 — 저수지에서 북동 만으로. 방앗간 길이 다리로 건넌다.
            new MapStream(new Vector2[] { new(-131f, 31f), new(-126.8f, 31.8f), new(-121f, 33f), new(-114.7f, 35f), new(-108f, 37f), new(-101.5f, 38.4f), new(-95f, 39f), new(-88.4f, 37.9f), new(-82f, 36f), new(-75.8f, 33.9f), new(-70f, 32f), new(-64.8f, 30.7f), new(-60f, 30f), new(-51f, 31f), new(-44f, 34f), new(-39f, 36f) }, new[] { 2.2f, 2.3f, 2.45f, 2.62f, 2.81f, 3.02f, 3.23f, 3.46f, 3.7f, 3.95f, 4.21f, 4.47f, 4.74f, 5.02f, 5.31f, 5.6f }),
            // 남쪽 냇물(무릎 냇물) — 저수지에서 남쪽 만으로. 큰길 · 남서 길이 건넌다. 비밀 통로 출구는 물 안.
            new MapStream(new Vector2[] { new(-142f, 28f), new(-142.4f, 22.7f), new(-143f, 16f), new(-143.9f, 9.9f), new(-144.8f, 4.6f), new(-146.1f, -1.3f), new(-147.6f, -6.7f), new(-149.4f, -12.1f), new(-151f, -17.5f), new(-151.9f, -22.9f), new(-152f, -28.3f), new(-151.4f, -33.6f), new(-150.4f, -39f), new(-149f, -44.4f), new(-146.9f, -49.7f), new(-144.1f, -54.9f), new(-141.3f, -60.3f), new(-139f, -66f), new(-138f, -70.9f), new(-137.5f, -76.2f), new(-137f, -81.5f), new(-136.2f, -86.8f), new(-134.6f, -91.8f), new(-132.1f, -96.7f), new(-129f, -101.5f), new(-125.4f, -106.3f), new(-121.5f, -110.7f), new(-117.4f, -114.8f), new(-113.1f, -118.5f), new(-108.4f, -121.9f), new(-103.5f, -125f), new(-98.4f, -127.9f), new(-93f, -130.6f), new(-88f, -132.7f), new(-82.2f, -134.7f), new(-76.4f, -136.6f), new(-70.8f, -138.2f), new(-66.2f, -139.6f), new(-62.8f, -140.6f) }, new[] { 2.2f, 2.22f, 2.25f, 2.29f, 2.33f, 2.37f, 2.42f, 2.47f, 2.52f, 2.57f, 2.62f, 2.68f, 2.74f, 2.8f, 2.86f, 2.92f, 2.98f, 3.04f, 3.11f, 3.17f, 3.24f, 3.31f, 3.38f, 3.45f, 3.52f, 3.59f, 3.67f, 3.74f, 3.81f, 3.89f, 3.97f, 4.04f, 4.12f, 4.2f, 4.28f, 4.36f, 4.44f, 4.52f, 4.6f }),
        });

    // ── 1장 — 비 오는 폐장터 (젖은 장터길 · 북 · 현무) ─────────────────────
    //
    // 본문 1-1: 북쪽 밤길 끝 옛 장터 — 무너진 처마 · 좌판(이 빠진 사발 · 짝 잃은 짚신) · 빗물 고인 바닥 · 잡귀.
    //           옛 주막 부뚜막 밑에서 조각 하나. 어귀를 빠져나가려는데 야광귀가 봇짐을 훔쳐 좌판 지붕 위로 →
    //           좌판의 헌 체를 그것이 지나가는 길목 처마에 건다.
    // 본문 1-2: 골목골목 붉은 팥 · 쿵쿵 발소리 · 장터 깊숙이 무너진 포목전 앞 달걀귀신 → 그 뒤 포목전 기둥에 조각 둘.
    //           장터 끝 우물 너머로 금줄이 보인다 — 북쪽 밤길은 우물 곁을 지나 금줄까지.
    // 본문 1-3: 우물 위 현무 · 등 너머로 길을 가로지르는 금줄 · 얼어붙는 빗방울.
    // 고목(남쪽)에서 들어와 북쪽으로: 1-1 장터 어귀(남) → 1-2 골목(가운데) → 1-3 우물(북).
    // 구역 사이는 장터 뒷줄 건물 · 그 사이 길목(금줄).
    private static readonly ChapterMap chapter1 = new(
        1, SceneFor(1), new Vector2(55f, 85f),
        new[]
        {
            B(K.Boundary, 0, 86, 112, 4, 2), B(K.Boundary, 0, -86, 112, 4, 2),
            B(K.Boundary, -56, 0, 2, 4, 174), B(K.Boundary, 56, 0, 2, 4, 174),

            // 1-1 장터 어귀 — 큰길 양옆 좌판 두 줄(사이로 빠져나갈 틈)
            B(K.Stall, -9, -64, 4, 1.2f, 6), B(K.Stall, -9, -55, 4, 1.2f, 6), B(K.Stall, -9, -46, 4, 1.2f, 6), B(K.Stall, -9, -37, 4, 1.2f, 6),
            B(K.Stall, 9, -64, 4, 1.2f, 6), B(K.Stall, 9, -55, 4, 1.2f, 6), B(K.Stall, 9, -46, 4, 1.2f, 6), B(K.Stall, 9, -37, 4, 1.2f, 6),
            // 옛 주막 — 동쪽(큰길 쪽)으로 문, 안에 부뚜막
            B(K.Building, -36, -44.5f, 16, 4, 1), B(K.Building, -36, -55.5f, 16, 4, 1), B(K.Building, -43.5f, -50, 1, 4, 10),
            B(K.Building, -28.5f, -53, 1, 4, 4), B(K.Building, -28.5f, -46, 1, 4, 2),
            B(K.Stall, -40, -53, 4, 1, 2),
            // 무너진 처마들 · 빗물 웅덩이
            B(K.Building, 32, -62, 14, 4, 10), B(K.Building, 36, -40, 12, 4, 10), B(K.Building, -36, -70, 10, 4, 6), B(K.Building, 26, -78, 8, 4, 6),
            B(K.Water, 0, -70, 6, 0.05f, 4), B(K.Water, -20, -60, 5, 0.05f, 6), B(K.Water, 20, -48, 4, 0.05f, 4),
            // 1-1 | 1-2 — 장터 뒷줄. 길목 둘(서쪽 샛길 · 큰길 처마)
            B(K.Building, -44.5f, -25, 21, 4, 6), B(K.Building, -16, -25, 24, 4, 6), B(K.Building, 29.5f, -25, 51, 4, 6),

            // 1-2 장터 깊은 곳 — 가게 덩어리 사이 골목(팥). 가운데 북쪽에 무너진 포목전과 그 앞 빈터
            B(K.Building, -40, -11, 14, 4, 12), B(K.Building, -20, -11, 14, 4, 12), B(K.Building, 0, -11, 14, 4, 12),
            B(K.Building, 20, -11, 14, 4, 12), B(K.Building, 42, -12, 10, 4, 10),
            B(K.Building, -40, 8, 14, 4, 12), B(K.Building, -22, 8, 12, 4, 12), B(K.Building, 0, 8, 14, 4, 12), B(K.Building, 40, 8, 14, 4, 12),
            B(K.Building, -42, 27, 10, 4, 10), B(K.Building, -20, 26, 14, 4, 12), B(K.Building, 0, 26, 14, 4, 12), B(K.Building, 40, 26, 14, 4, 12),
            B(K.Building, 20, 24, 16, 5, 8),                         // 무너진 포목전
            B(K.Post, 13, 18.5f, 1, 3, 1),                           // 포목전 기둥
            // 1-2 | 1-3 — 장터 끝. 우물로 가는 길목 하나
            B(K.Building, -29.5f, 40, 51, 4, 6), B(K.Building, 29.5f, 40, 51, 4, 6),

            // 1-3 우물 — 우물 · 등 너머 금줄(장 끝)
            B(K.Well, 0, 66, 6, 1.5f, 6),
            B(K.Geumjul, 0, 78, 110, 1.6f, 1),
            B(K.Rock, -36, 60, 10, 3, 8), B(K.Rock, 36, 62, 8, 3, 10), B(K.Building, -40, 48, 10, 4, 6),
            B(K.Stall, 22, 48, 6, 1.2f, 3), B(K.Stall, -18, 70, 6, 1.2f, 3),
        },
        new[]
        {
            Z("1-1", -55, -85, 55, -25),
            Z("1-2", -55, -25, 55, 40),
            Z("1-3", -55, 40, 55, 78),                                // 금줄 너머(끊긴 밤길)는 구역이 아니다
        },
        new[]
        {
            A(AK.Start, "1-1", 0, -80),
            A(AK.Extraction, "1-1", -46, -78), A(AK.Extraction, "1-1", 46, -76),
            A(AK.Boss, "1-1", 0, -33),                               // 야광귀 — 길목 처마 앞
            A(AK.Piece, "1-1", -35, -49.5f, "옛 주막 부뚜막 밑"),
            A(AK.Pickup, "1-1", -20, -40), A(AK.Pickup, "1-1", 22, -54),
            A(AK.BerryTree, "1-1", -48, -34), A(AK.BerryTree, "1-1", 46, -30), A(AK.BerryTree, "1-1", -24, -80),
            L("1-1", 13, -46, "헌 체가 걸린 좌판"),
            L("1-1", 0, -29.5f, "길목 처마 — 체를 거는 자리 (야광귀)"),

            A(AK.Start, "1-2", 0, -20),
            A(AK.Extraction, "1-2", -51, 20), A(AK.Extraction, "1-2", 51, 26),
            A(AK.Boss, "1-2", 20, 11),                               // 달걀귀신 — 포목전 앞
            A(AK.Piece, "1-2", 15.5f, 16.5f, "무너진 포목전 기둥"),
            A(AK.Pickup, "1-2", -30, 17), A(AK.Pickup, "1-2", 30, -2),
            A(AK.BerryTree, "1-2", -51, -14), A(AK.BerryTree, "1-2", 51, -14), A(AK.BerryTree, "1-2", -10, 35),
            L("1-2", -30, -1, "붉은 팥 뿌린 골목"),

            A(AK.Start, "1-3", 0, 46),
            A(AK.Extraction, "1-3", -46, 70), A(AK.Extraction, "1-3", 46, 72),
            A(AK.Boss, "1-3", 0, 57),                                // 현무 — 우물 앞
            A(AK.Pickup, "1-3", -24, 52), A(AK.Pickup, "1-3", 26, 70),
            A(AK.BerryTree, "1-3", -48, 58), A(AK.BerryTree, "1-3", 48, 50), A(AK.BerryTree, "1-3", 12, 74),
            L("1-3", 0, 75, "현무 등 너머 금줄 — 북쪽 밤길 끝"),
            A(AK.Secret, "1-3", -4.5f, 62.5f, "우물 — 물이 땅 밑으로 흘러간다"),
            A(AK.SecretExit, "1-3", 6, 70, "우물 곁 — 2장 상류 강바닥에서"),
        },
        new[]
        {
            G("1-2", -31, -25, 6, 2), G("1-2", 0, -25, 8, 2),
            G("1-3", 0, 40, 8, 2),
        });

    // ── 2장 — 대숲과 물레방아 (물레방아길 · 동 · 청룡) ─────────────────────
    //
    // 본문 2-1: 동쪽 대숲 · 사당 터로 가는 길은 대나무가 빽빽(어둑시니) → 대숲 깊은 곳 오래된 사당 터에서 조각 셋.
    //           대숲을 가르는 강가에 무너져 가는 방앗간 · 멈춘 물레방아 · 방앗간지기.
    // 본문 2-2: 마른 강바닥을 건너 언덕으로 — 언덕 안쪽으로 옮겨진 금줄 · 그 너머 잡귀가 갉는 헛간(어린 도깨비가 깨어난 곳)
    //           · 금줄 바로 너머에 반쯤 걸친 절구 · 헛간 쪽에서 날아온 조각 넷.
    // 본문 2-3: 마른 강바닥을 거슬러 — 물레방아를 지나 한참 위, 바위와 통나무가 무너져 쌓인 자리에 강철이.
    // 본문 2-4: 물레방아 소리를 뒤로하고 동쪽 밤길 끝 — 대숲 끝 금줄 앞에 청룡.
    // 고목(서쪽)에서 들어와 동쪽으로. 강은 북(상류)에서 남으로 맵을 가른다.
    //   2-1 = 강 서쪽 대숲(방앗간 · 사당 터) · 2-2 = 강 건너 남동쪽 언덕 · 2-3 = 북쪽 상류 · 2-4 = 동쪽 끝 대숲.
    //   강 동쪽 둑은 바위 — 마른 강바닥을 건너는 자리 하나(2-2 금줄). 상류는 강바닥 길목(2-3 금줄). 동쪽 끝은 언덕 길에서(2-4 금줄).
    private static readonly ChapterMap chapter2 = new(
        2, SceneFor(2), new Vector2(95f, 70f),
        new[]
        {
            B(K.Boundary, 0, 71, 192, 4, 2), B(K.Boundary, 0, -71, 192, 4, 2),
            B(K.Boundary, -96, 0, 2, 4, 144), B(K.Boundary, 96, 0, 2, 4, 144),

            B(K.Water, -8, 0, 8, 0.06f, 140),                        // 강(지금은 마른 강바닥) — 북에서 남으로
            B(K.Rock, -2, -41, 4, 4, 58), B(K.Rock, -2, 13, 4, 4, 34), // 강 동쪽 둑 — 건너는 자리 z -12 ~ -4
            B(K.Bamboo, -53.5f, 30, 83, 6, 6), B(K.Bamboo, 18, 30, 44, 6, 6),   // 2-1 · 2-2 | 2-3 — 빽빽한 대숲(강바닥만 열림)
            B(K.Bamboo, 40, -37, 6, 6, 66), B(K.Bamboo, 40, 37, 6, 6, 66),      // | 2-4 — 대숲(언덕 길만 열림)

            // 2-1 대숲 — 서쪽 어귀에서 방앗간까지 밤길 · 남쪽으로 사당 터 가는 좁은 길
            B(K.Bamboo, -80, 18, 14, 6, 14), B(K.Bamboo, -58, 16, 14, 6, 16), B(K.Bamboo, -36, 19, 12, 6, 10),
            B(K.Bamboo, -70, -14, 16, 6, 10), B(K.Bamboo, -44, -14, 14, 6, 12),
            B(K.Bamboo, -80, -42, 26, 6, 30), B(K.Bamboo, -46, -44, 14, 6, 26), B(K.Bamboo, -24, -40, 12, 6, 24),
            B(K.Building, -60, -64, 8, 4, 5),                        // 오래된 사당 터
            B(K.Building, -20, 8, 10, 5, 10),                        // 무너져 가는 방앗간
            B(K.Post, -10, 8, 3, 4, 6),                              // 멈춘 물레방아(강 위)

            // 2-2 언덕 너머 — 언덕 바위 · 안쪽으로 옮겨진 금줄 · 그 너머 헛간(들어갈 수 없다)
            B(K.Rock, 18, -22, 12, 3, 8), B(K.Rock, 10, 14, 8, 3, 8), B(K.Rock, 28, 16, 8, 3, 10), B(K.Rock, 28, -32, 6, 3, 6),
            B(K.Geumjul, 18.5f, -44, 37, 1.6f, 1),
            B(K.Building, 18, -58, 12, 5, 8),                        // 갉히는 헛간

            // 2-3 강 상류 — 강을 막은 바위 · 통나무
            B(K.Rock, -8, 62, 20, 4, 6),
            B(K.Bamboo, -60, 52, 30, 6, 12), B(K.Bamboo, -30, 44, 10, 6, 8), B(K.Bamboo, 22, 52, 14, 6, 14), B(K.Rock, -86, 44, 10, 3, 8),

            // 2-4 대숲 끝 — 금줄(장 끝)
            B(K.Geumjul, 88, 0, 1, 1.6f, 140),
            B(K.Bamboo, 60, 30, 20, 6, 30), B(K.Bamboo, 62, -32, 22, 6, 28), B(K.Bamboo, 80, 40, 10, 6, 20), B(K.Bamboo, 80, -44, 8, 6, 20),
        },
        new[]
        {
            Z("2-1", -95, -70, -4, 30),
            Z("2-2", -4, -44, 40, 30),                                // 옮겨진 금줄 너머(헛간)는 구역이 아니다
            Z("2-3", -95, 30, 40, 70),
            Z("2-4", 40, -70, 88, 70),
        },
        new[]
        {
            A(AK.Start, "2-1", -88, 0),
            A(AK.Extraction, "2-1", -88, -64), A(AK.Extraction, "2-1", -30, -64),
            A(AK.Boss, "2-1", -60, -40),                             // 어둑시니 — 사당 터 가는 길
            A(AK.Piece, "2-1", -60, -57, "대숲 깊은 곳 오래된 사당 터"),
            A(AK.Pickup, "2-1", -58, -4), A(AK.Pickup, "2-1", -30, -4),
            A(AK.BerryTree, "2-1", -88, -20), A(AK.BerryTree, "2-1", -48, 2), A(AK.BerryTree, "2-1", -22, -20),
            L("2-1", -20, 0.5f, "방앗간 — 방앗간지기 · 멈춘 물레방아"),
            L("2-1", -60, -24, "사당 터로 가는 길 — 대나무가 빽빽하다"),
            A(AK.SecretExit, "2-1", -70, 2, "대숲 — 3장 약방골에서"),

            A(AK.Start, "2-2", 4, -8),
            A(AK.Extraction, "2-2", 16, 23), A(AK.Extraction, "2-2", 32, -38),
            A(AK.Piece, "2-2", 24, -41, "언덕 위 — 갉히는 헛간에서 날아온 종잇장"),
            A(AK.Pickup, "2-2", 8, 24), A(AK.Pickup, "2-2", 14, -32),
            A(AK.BerryTree, "2-2", 2, 22), A(AK.BerryTree, "2-2", 34, -14), A(AK.BerryTree, "2-2", 6, -30),
            L("2-2", 14, -41, "금줄에 반쯤 걸친 절구"),
            L("2-2", 6, -41, "옮겨진 금줄 — 너머에서 잡귀가 헛간을 갉는다"),

            A(AK.Start, "2-3", -8, 36),
            A(AK.Extraction, "2-3", -80, 60), A(AK.Extraction, "2-3", 30, 64),
            A(AK.Boss, "2-3", -8, 52),                               // 강철이 — 막힌 강 앞에 똬리
            A(AK.Pickup, "2-3", -40, 60), A(AK.Pickup, "2-3", 14, 38),
            A(AK.BerryTree, "2-3", -60, 38), A(AK.BerryTree, "2-3", -30, 64), A(AK.BerryTree, "2-3", 10, 58),
            L("2-3", -8, 57, "바위와 통나무가 무너져 쌓인 자리 — 막힌 강물"),
            A(AK.Secret, "2-3", -8, 67.5f, "막힌 자리 너머 상류 강바닥"),

            A(AK.Start, "2-4", 46, 0),
            A(AK.Extraction, "2-4", 50, 60), A(AK.Extraction, "2-4", 50, -62),
            A(AK.Boss, "2-4", 78, 0),                                // 청룡 — 금줄 앞에 내려앉는다
            A(AK.Pickup, "2-4", 70, 6), A(AK.Pickup, "2-4", 60, -8),
            A(AK.BerryTree, "2-4", 47, 30), A(AK.BerryTree, "2-4", 84, 16), A(AK.BerryTree, "2-4", 47, -30),
            L("2-4", 84, 6, "대숲 끝 금줄 — 동쪽 밤길 끝"),
        },
        new[]
        {
            G("2-2", -2, -8, 4, 8),
            G("2-3", -8, 30, 8, 2),
            G("2-4", 40, 0, 2, 8),
        });

    // ── 3장 — 약방골과 주작의 가마 (불씨길 · 남 · 주작) ───────────────────
    //
    // 본문 3-1: 약재 말리는 냄새 · 골목마다 멍석 · 먼지 앉은 약봉지 선반(조각 다섯) · 골짜기 끝에 주작의 가마.
    //           약방골 한가운데 커다란 부엌 — 부뚜막 · 꺼져 가는 아궁이 · 늙은 요괴(총명탕).
    // 본문 3-2: 불씨 골목의 아궁이 여럿 — 한 아궁이 앞 처녀귀신 · 건너편 골목 아궁이 앞 몽달귀신(둘이 함께) →
    //           마지막 아궁이 앞 두억시니 → 부엌으로 돌아가는 골목 끝 약방 처마 밑 새색시(1회 이벤트) →
    //           부엌에서 부뚜막 밑 서랍의 조각 여섯(구역은 3-2 · 자리는 3-1 부엌).
    // 본문 3-3: 골짜기 끝 가마 · 불길 속 주작 · 가마 재 속 조각 일곱 · 남쪽 밤길은 가마 뒤로 이어져 금줄에 닿는다.
    // 고목(북쪽)에서 들어와 남쪽으로: 3-1 약방골(북) → 3-2 불씨 골목(가운데) → 3-3 골짜기 끝 가마(남).
    private static readonly ChapterMap chapter3 = new(
        3, SceneFor(3), new Vector2(60f, 85f),
        new[]
        {
            B(K.Boundary, 0, 86, 122, 4, 2), B(K.Boundary, 0, -86, 122, 4, 2),
            B(K.Boundary, -61, 0, 2, 4, 174), B(K.Boundary, 61, 0, 2, 4, 174),

            // 3-1 약방골 — 약방들 · 한가운데 부엌(북쪽으로 문, 안에 부뚜막)
            B(K.Building, -34, 64, 16, 4, 10), B(K.Building, 34, 66, 16, 4, 10),
            B(K.Building, -36, 34, 14, 4, 10), B(K.Building, 36, 34, 14, 4, 10), B(K.Building, -12, 72, 8, 4, 6),
            B(K.Building, -5.5f, 51.5f, 7, 4, 1), B(K.Building, 5.5f, 51.5f, 7, 4, 1), B(K.Building, 0, 40.5f, 18, 4, 1),
            B(K.Building, -8.5f, 46, 1, 4, 10), B(K.Building, 8.5f, 46, 1, 4, 10),
            B(K.Stall, -5, 48.5f, 5, 1, 2),                          // 부뚜막 · 아궁이
            // 3-1 | 3-2 — 약방 뒷줄. 골목 어귀 둘
            B(K.Building, -45, 20, 30, 4, 6), B(K.Building, -14, 20, 20, 4, 6), B(K.Building, 32, 20, 56, 4, 6),

            // 3-2 불씨 골목 — 두 줄 사이 넓은 골목, 아궁이들
            B(K.Building, -40, 7, 20, 4, 10), B(K.Building, -14, 7, 16, 4, 10), B(K.Building, 14, 7, 16, 4, 10), B(K.Building, 40, 7, 20, 4, 10),
            B(K.Building, -40, -19, 20, 4, 10), B(K.Building, -14, -19, 16, 4, 10), B(K.Building, 14, -19, 16, 4, 10), B(K.Building, 40, -19, 20, 4, 10),
            B(K.Stall, -14, 1, 3, 1, 2),                             // 아궁이 — 처녀귀신
            B(K.Stall, 14, -13, 3, 1, 2),                            // 건너편 골목 아궁이 — 몽달귀신
            B(K.Stall, -40, 1, 3, 1, 2), B(K.Stall, 40, -13, 3, 1, 2),
            B(K.Stall, -40, -25, 3, 1, 2),                           // 마지막 아궁이 — 두억시니
            // 3-2 | 3-3 — 골짜기가 좁아진다. 가마로 오르는 길 하나
            B(K.Rock, -33, -40, 54, 5, 6), B(K.Rock, 33, -40, 54, 5, 6),

            // 3-3 주작의 가마 — 골짜기 끝 · 가마 · 가마 뒤 남쪽 밤길과 금줄(장 끝)
            B(K.Rock, -40, -60, 40, 6, 34), B(K.Rock, 40, -60, 40, 6, 34),
            B(K.Building, 0, -68, 16, 7, 10),                        // 주작의 가마
            B(K.Geumjul, 0, -81, 120, 1.6f, 1),
        },
        new[]
        {
            Z("3-1", -60, 20, 60, 85),
            Z("3-2", -60, -40, 60, 20),
            Z("3-3", -60, -81, 60, -40),
        },
        new[]
        {
            A(AK.Start, "3-1", 0, 80),
            A(AK.Extraction, "3-1", -52, 46), A(AK.Extraction, "3-1", 52, 48),
            A(AK.Piece, "3-1", -34, 56.5f, "약방 선반 — 먼지 앉은 약봉지 사이"),
            A(AK.Pickup, "3-1", -20, 70), A(AK.Pickup, "3-1", 22, 50),
            A(AK.BerryTree, "3-1", -50, 78), A(AK.BerryTree, "3-1", 50, 80), A(AK.BerryTree, "3-1", -16, 30),
            L("3-1", 4, 46, "약방골 한가운데 부엌 — 늙은 요괴 · 꺼져 가는 아궁이"),
            L("3-1", -18, 58, "멍석에 널린 약재"),
            A(AK.Secret, "3-1", -54, 64, "멍석 골목 끝"),
            A(AK.SecretExit, "3-1", 44, 54, "약방골 — 4장 장승 발치에서"),

            A(AK.Start, "3-2", 0, 14),
            A(AK.Extraction, "3-2", -55, -32), A(AK.Extraction, "3-2", 55, -6),
            A(AK.Boss, "3-2", 0, -6),                                // 처녀귀신 · 몽달귀신 — 골목을 사이에 둔 두 아궁이
            A(AK.Boss, "3-2", -40, -32),                             // 두억시니 — 마지막 아궁이
            A(AK.Piece, "3-2", -5, 44.5f, "부엌 부뚜막 밑 서랍"),    // 자리는 3-1 부엌(본문)
            A(AK.Pickup, "3-2", -26, -6), A(AK.Pickup, "3-2", 26, -30),
            A(AK.BerryTree, "3-2", -55, 8), A(AK.BerryTree, "3-2", 55, 10), A(AK.BerryTree, "3-2", 20, -32),
            L("3-2", -14, -2.5f, "아궁이 — 처녀귀신"),
            L("3-2", 14, -9.5f, "건너편 골목 아궁이 — 몽달귀신"),
            L("3-2", -40, -2.5f, "꺼져 가는 아궁이"),
            L("3-2", 40, -9.5f, "꺼져 가는 아궁이"),
            L("3-2", -36, -29, "마지막 아궁이 — 두억시니"),
            L("3-2", 10, 26, "약방 처마 밑 — 새색시 (1회 이벤트)"), // 부엌으로 돌아가는 골목 끝(3-1 땅)

            A(AK.Start, "3-3", 0, -46),
            A(AK.Extraction, "3-3", -14, -77), A(AK.Extraction, "3-3", 14, -77),
            A(AK.Boss, "3-3", 0, -55),                               // 주작 — 가마 앞
            A(AK.Piece, "3-3", 5, -60, "가마의 재 속"),
            A(AK.Pickup, "3-3", -14, -50), A(AK.Pickup, "3-3", 14, -66),
            A(AK.BerryTree, "3-3", -15, -66), A(AK.BerryTree, "3-3", 15, -50), A(AK.BerryTree, "3-3", 0, -78),
            L("3-3", 0, -77, "가마 뒤 남쪽 밤길 — 금줄"),
        },
        new[]
        {
            G("3-2", -27, 20, 6, 2), G("3-2", 0, 20, 8, 2),
            G("3-3", 0, -40, 12, 2),
        });

    // ── 4장 — 장승 벌판 (장승들길 · 서 · 백호) ────────────────────────────
    //
    // 본문 4-1: 서쪽은 벌판 — 끝없이 늘어선 장승(나무 · 돌) · 벌판 끝 금줄을 장승들이 어깨를 맞대고 붙든다 ·
    //           금줄 너머에서 잡귀 떼(장승 지키기) · 오래된 장승 발치의 조각 여덟 · 벌판 안쪽으로 나무 장승들 사이 두두리.
    //           저 안쪽 높은 바위에서 백호가 지켜본다.
    // 본문 4-2: 벌판 가운데를 가로지르는 가느다란 냇물 · 장승을 긁는 꺼먹살이 → 냇물을 건너면 따라오지 못한다.
    // 본문 4-3: 냇물 너머 벌판 안쪽 — 더 빽빽한 장승 · 장승 담장 사이 좁은 길 하나 · 바위의 백호가 내려와 길 앞을 막는다.
    // 본문 4-4: 좁은 길 끝 장승 하나 — 빗자루에서 난 다른 장승 · 발치의 몽당 빗자루.
    // 고목(동쪽)에서 들어와 서쪽으로: 4-1(동) → 4-2 냇물 앞 → 냇물 건너 4-3 → 북쪽 좁은 길 4-4.
    //   벌판 끝 금줄 = 남쪽 가장자리 전체. 구역 사이는 장승 줄(틈 = 금줄).
    private static readonly ChapterMap chapter4 = new(
        4, SceneFor(4), new Vector2(100f, 65f),
        new[]
        {
            B(K.Boundary, 0, 66, 202, 4, 2), B(K.Boundary, 0, -66, 202, 4, 2),
            B(K.Boundary, -101, 0, 2, 4, 134), B(K.Boundary, 101, 0, 2, 4, 134),
            B(K.Geumjul, 0, -60, 200, 1.6f, 1),                     // 벌판 끝 금줄(장승들이 붙든다)

            // 4-1 | 4-2 — 장승 줄. 틈 둘
            B(K.Post, 30.5f, -54.5f, 1, 2.5f, 21), B(K.Post, 30.5f, -21, 1, 2.5f, 34), B(K.Post, 30.5f, 34.5f, 1, 2.5f, 61),
            // 4-2 | 4-3 — 냇물 서쪽 둑의 빽빽한 장승. 건너는 틈 둘
            B(K.Water, -16, 0, 6, 0.06f, 130),                       // 가느다란 냇물
            B(K.Post, -20.5f, -47.5f, 1, 2.5f, 35), B(K.Post, -20.5f, -10, 1, 2.5f, 28), B(K.Post, -20.5f, 37.5f, 1, 2.5f, 55),

            // 4-1 벌판 어귀 — 늘어선 장승 · 나무 장승들(두두리) · 오래된 장승
            B(K.Post, 80, 22, 1, 2.5f, 24), B(K.Post, 80, -22, 1, 2.5f, 24), B(K.Post, 64, 40, 24, 2.5f, 1), B(K.Post, 64, -40, 24, 2.5f, 1),
            B(K.Post, 40, 28, 1.2f, 2.5f, 1.2f), B(K.Post, 52, 28, 1.2f, 2.5f, 1.2f), B(K.Post, 40, 12, 1.2f, 2.5f, 1.2f),
            B(K.Post, 54, 13, 1.2f, 2.5f, 1.2f), B(K.Post, 46, 30, 1.2f, 2.5f, 1.2f),
            B(K.Post, 70, -32, 1.5f, 2.5f, 1.5f),                    // 오래된 장승
            B(K.Post, 62, 8, 1.2f, 2.5f, 1.2f), B(K.Post, 62, -8, 1.2f, 2.5f, 1.2f), B(K.Post, 72, 18, 1.2f, 2.5f, 1.2f),
            B(K.Post, 72, -14, 1.2f, 2.5f, 1.2f), B(K.Post, 88, -30, 1.2f, 2.5f, 1.2f), B(K.Post, 88, 40, 1.2f, 2.5f, 1.2f),
            B(K.Post, 56, 50, 1.2f, 2.5f, 1.2f), B(K.Post, 76, 54, 1.2f, 2.5f, 1.2f), B(K.Post, 44, -50, 1.2f, 2.5f, 1.2f),
            B(K.Post, 56, -26, 1.2f, 2.5f, 1.2f), B(K.Post, 92, -12, 1.2f, 2.5f, 1.2f),

            // 4-2 냇물 앞 — 꺼먹살이가 긁는 장승들
            B(K.Post, 0, 20, 1.2f, 2.5f, 1.2f), B(K.Post, 10, -30, 1.2f, 2.5f, 1.2f), B(K.Post, 16, 34, 1.2f, 2.5f, 1.2f),
            B(K.Post, 20, -10, 1.2f, 2.5f, 1.2f), B(K.Post, -6, -40, 1.2f, 2.5f, 1.2f),
            B(K.Post, -6, 50, 1.2f, 2.5f, 1.2f), B(K.Post, 24, 20, 1.2f, 2.5f, 1.2f), B(K.Post, 12, 52, 1.2f, 2.5f, 1.2f),
            B(K.Post, -2, -20, 1.2f, 2.5f, 1.2f), B(K.Post, 22, -36, 1.2f, 2.5f, 1.2f),

            // 4-3 벌판 안쪽 — 더 빽빽한 장승 줄 · 높은 바위(백호)
            B(K.Rock, -50, 10, 14, 6, 10),
            B(K.Post, -40, -12, 1, 2.5f, 30), B(K.Post, -62, -28, 1, 2.5f, 40), B(K.Post, -82, 2, 1, 2.5f, 44),
            B(K.Post, -58, 24, 30, 2.5f, 1), B(K.Post, -44, -44, 30, 2.5f, 1),
            B(K.Post, -34, 15, 12, 2.5f, 1), B(K.Post, -90, -20, 1, 2.5f, 20), B(K.Post, -72, -50, 1, 2.5f, 16),

            // 4-4 가장 안쪽 장승 — 장승 담장 사이 좁은 길 · 끝의 빈터
            B(K.Post, -66, 36.5f, 68, 2.5f, 1), B(K.Post, -23, 36.5f, 6, 2.5f, 1),   // 남쪽 담장(어귀 x -32 ~ -26)
            B(K.Post, -45, 44.5f, 50, 2.5f, 1),                                     // 길 북쪽 담장
            B(K.Post, -85, 58.5f, 30, 2.5f, 1), B(K.Post, -70.5f, 51.5f, 1, 2.5f, 13), // 빈터 담장
            B(K.Post, -94, 48, 1.5f, 2.2f, 1.5f),                                   // 빗자루에서 난 다른 장승
            B(K.Boundary, -45, 55, 50, 4, 20), B(K.Boundary, -85, 62, 30, 4, 6),     // 담장 너머 — 들어갈 수 없는 땅을 메운다
        },
        new[]
        {
            Z("4-1", 30, -60, 100, 65),
            Z("4-2", -20, -60, 30, 65),
            Z("4-3", -100, -60, -20, 37),
            Z("4-4", -100, 37, -20, 65),
        },
        new[]
        {
            A(AK.Start, "4-1", 94, 0),
            A(AK.Extraction, "4-1", 60, 55), A(AK.Extraction, "4-1", 60, -52),
            A(AK.Boss, "4-1", 46, 20),                               // 두두리 — 나무 장승들 사이
            A(AK.Piece, "4-1", 70, -29, "오래된 장승 발치"),
            A(AK.Pickup, "4-1", 88, 30), A(AK.Pickup, "4-1", 50, -20),
            A(AK.BerryTree, "4-1", 90, 50), A(AK.BerryTree, "4-1", 90, -45), A(AK.BerryTree, "4-1", 40, 50),
            L("4-1", 34, 20, "나무 장승들 — 두두리가 섞여 선다"),
            L("4-1", 70, -54, "벌판 끝 금줄 — 장승들이 붙든다 · 잡귀 떼가 몰려온다"),
            L("4-1", 88, 22, "늘어선 장승들 — 새겨진 이야기"),
            A(AK.Secret, "4-1", 73, -32, "오래된 장승 뒤"),
            A(AK.SecretExit, "4-1", 90, 10, "벌판 어귀 — 5장 문 그림에서"),

            A(AK.Start, "4-2", 25, 0),
            A(AK.Extraction, "4-2", 0, 52), A(AK.Extraction, "4-2", 2, -52),
            A(AK.Boss, "4-2", 2, -6),                                // 꺼먹살이 — 냇물 앞
            A(AK.Pickup, "4-2", 10, 40), A(AK.Pickup, "4-2", 6, -34),
            A(AK.BerryTree, "4-2", 22, 50), A(AK.BerryTree, "4-2", 22, -50), A(AK.BerryTree, "4-2", -6, 30),
            L("4-2", 2, 22.5f, "꺼먹살이가 긁은 장승"),
            L("4-2", -16, 30, "가느다란 냇물 — 꺼먹살이는 건너지 못한다"),

            A(AK.Start, "4-3", -25, 7),
            A(AK.Extraction, "4-3", -90, -50), A(AK.Extraction, "4-3", -90, 30),
            A(AK.Boss, "4-3", -29, 30),                              // 백호 — 좁은 길 어귀를 막는다
            A(AK.Pickup, "4-3", -70, 15), A(AK.Pickup, "4-3", -48, -36),
            A(AK.BerryTree, "4-3", -92, 14), A(AK.BerryTree, "4-3", -32, -52), A(AK.BerryTree, "4-3", -70, -20),
            L("4-3", -50, 18, "벌판 안쪽 높은 바위 — 백호가 지켜본다"),
            L("4-3", -29, 34.5f, "장승 담장 사이 좁은 길 어귀"),

            A(AK.Start, "4-4", -29, 40.5f),
            A(AK.Extraction, "4-4", -80, 52), A(AK.Extraction, "4-4", -86, 41),
            A(AK.Pickup, "4-4", -50, 40.5f), A(AK.Pickup, "4-4", -88, 55),
            A(AK.BerryTree, "4-4", -76, 40), A(AK.BerryTree, "4-4", -97, 41), A(AK.BerryTree, "4-4", -78, 55),
            L("4-4", -90, 48, "길 끝 장승 — 빗자루에서 난 다른 장승 · 발치의 몽당 빗자루"),
        },
        new[]
        {
            G("4-2", 30.5f, -41, 1, 6), G("4-2", 30.5f, 0, 1, 8),
            G("4-3", -20.5f, -27, 1, 6), G("4-3", -20.5f, 7, 1, 6),
            G("4-4", -29, 36.5f, 6, 1),
        });

    // ── 5장 — 궁궐 문 (돌문 아래 길 · 해태) ─────────────────────────────
    //
    // 본문 5-1: 고목 뿌리 아래 돌문 → 넓은 돌길 · 양옆으로 끝없는 담장 · 바랜 문 그림(처용 · 호랑이 · 용) · 떠도는 지방 ·
    //           담장을 따라 군데군데 화로(지방 보내기) · 돌길은 산허리를 감고 점점 높이 · 산길 모퉁이마다 창귀 →
    //           산허리 위 담장의 바랜 호랑이 그림에서 산군 → 마지막 화로에서 조각 아홉.
    // 본문 5-2: 돌길 끝 오래된 궁궐 문 · 문 앞의 해태 · 해태 곁 돌 탁자 위 두루마리.
    // 본문 5-3: 두루마리를 푼다 → 해태가 궁궐 문을 연다(문 너머는 꽃밭 — 6장).
    // 돌문(남서쪽 아래)에서 들어와 산허리를 갈지자로 감아 오른다: 5-1 돌길(아래 네 굽이) → 5-2 궁궐 문 앞마당 → 5-3 문 앞 단(돌 탁자).
    private static readonly ChapterMap chapter5 = new(
        5, SceneFor(5), new Vector2(60f, 80f),
        new[]
        {
            B(K.Boundary, 0, 81, 122, 4, 2), B(K.Boundary, 0, -81, 122, 4, 2),
            B(K.Boundary, -61, 0, 2, 4, 164), B(K.Boundary, 61, 0, 2, 4, 164),

            B(K.Building, -52, -79, 12, 6, 2),                       // 돌문(뒤)
            // 산허리 — 굽이 사이의 산(담장이 둘러선 돌길)
            B(K.Rock, -8, -53, 104, 8, 14), B(K.Rock, 8, -19, 104, 8, 14), B(K.Rock, -8, 15, 104, 8, 14), B(K.Rock, 8, 45, 104, 8, 6),
            // 담장 화로
            B(K.Post, -30, -61, 1.2f, 1.2f, 1.2f), B(K.Post, 10, -61, 1.2f, 1.2f, 1.2f),
            B(K.Post, -30, -45, 1.2f, 1.2f, 1.2f), B(K.Post, 0, -27, 1.2f, 1.2f, 1.2f),
            B(K.Post, 20, -11, 1.2f, 1.2f, 1.2f), B(K.Post, -20, 7, 1.2f, 1.2f, 1.2f),
            B(K.Post, 24, 41, 1.2f, 1.2f, 1.2f),                     // 마지막 화로

            // 5-2 · 5-3 — 궁궐 문 앞마당 · 문 앞 단(낮은 담 · 가운데 계단)
            B(K.Fence, -32, 64.5f, 56, 2, 1), B(K.Fence, 32, 64.5f, 56, 2, 1),
            B(K.Stall, 12, 70, 4, 1, 2),                             // 돌 탁자
            B(K.Building, 0, 77, 24, 9, 6),                          // 궁궐 문
        },
        new[]
        {
            Z("5-1", -60, -80, 60, 48),
            Z("5-2", -60, 48, 60, 64.5f),
            Z("5-3", -60, 64.5f, 60, 80),
        },
        new[]
        {
            A(AK.Start, "5-1", -52, -72),
            A(AK.Extraction, "5-1", 52, -72), A(AK.Extraction, "5-1", -52, -36),
            A(AK.Boss, "5-1", 52, -53),                              // 창귀 — 산길 모퉁이
            A(AK.Boss, "5-1", 10, 32),                               // 산군 — 산허리 위 호랑이 그림 앞
            A(AK.Piece, "5-1", 24, 38, "마지막 화로 — 지방 사이에 섞인 종이"),
            A(AK.Pickup, "5-1", -20, -36), A(AK.Pickup, "5-1", 30, -2),
            A(AK.BerryTree, "5-1", 56, -30), A(AK.BerryTree, "5-1", -56, -2), A(AK.BerryTree, "5-1", 56, 30),
            L("5-1", -55, -66, "고목 뿌리 아래 돌문 — 네 홈(사신패)"),
            L("5-1", -20, -63, "담장의 바랜 문 그림"),
            L("5-1", -30, -63, "담장 화로"), L("5-1", 10, -63, "담장 화로"), L("5-1", -30, -43, "담장 화로"),
            L("5-1", 0, -29, "담장 화로"), L("5-1", 20, -9, "담장 화로"), L("5-1", -20, 5, "담장 화로"),
            L("5-1", 10, 40, "담장의 바랜 호랑이 그림 — 산군"),
            A(AK.Secret, "5-1", -14, -62, "바랜 문 그림 하나"),
            A(AK.SecretExit, "5-1", -26, -43, "담장 화로 곁 — 6장 꽃밭에서"),

            A(AK.Start, "5-2", -52, 52),
            A(AK.Extraction, "5-2", 50, 52), A(AK.Extraction, "5-2", -20, 59),
            A(AK.Boss, "5-2", 0, 56),                                // 해태 — 궁궐 문 앞 · 돌 탁자 앞을 막는다
            A(AK.Pickup, "5-2", -36, 58), A(AK.Pickup, "5-2", 30, 56),
            A(AK.BerryTree, "5-2", -56, 60), A(AK.BerryTree, "5-2", 56, 58), A(AK.BerryTree, "5-2", 20, 52),

            A(AK.Start, "5-3", 0, 68),
            A(AK.Extraction, "5-3", -40, 70), A(AK.Extraction, "5-3", 40, 70),
            A(AK.Pickup, "5-3", -24, 70), A(AK.Pickup, "5-3", 26, 72),
            A(AK.BerryTree, "5-3", -52, 72), A(AK.BerryTree, "5-3", 52, 72), A(AK.BerryTree, "5-3", -26, 76),
            L("5-3", 12, 67, "해태 곁 돌 탁자 — 두루마리"),
            L("5-3", 0, 72.5f, "궁궐 문 — 문 너머는 꽃밭"),
        },
        new[]
        {
            G("5-2", -52, 45, 16, 2),
            G("5-3", 0, 64.5f, 8, 1),
        });

    // ── 6장 — 결계의 가장자리 (꽃밭 · 구미호) ───────────────────────────
    //
    // 본문 6-1: 궁궐 문 너머 끝없는 꽃밭 · 꽃마다 이름표 · 참봉의 꽃(반쯤 시듦) · 빚쟁이의 꽃(거의 다 짐) ·
    //           한가운데 봉오리도 없는 빈 꽃대 · 시든 꽃에서 빠져나온 혼들이 한쪽으로 흘러간다 · 혼을 따라가다 삼족오.
    // 본문 6-2: 혼들이 흘러간 끝 결계의 가장자리(가장 오래된 금줄) · 희미한 인간 세상 · 저승길 · 구미호.
    // 궁궐 문(남쪽)에서 들어와 북쪽으로: 6-1 꽃밭 → 시든 꽃 덤불 사이 틈(혼이 흘러가는 쪽) → 6-2 가장자리.
    private static readonly ChapterMap chapter6 = new(
        6, SceneFor(6), new Vector2(90f, 70f),
        new[]
        {
            B(K.Boundary, 0, 71, 182, 4, 2), B(K.Boundary, 0, -71, 182, 4, 2),
            B(K.Boundary, -91, 0, 2, 4, 144), B(K.Boundary, 91, 0, 2, 4, 144),

            B(K.Building, 0, -68, 20, 8, 4),                         // 궁궐 문(뒤)
            // 6-1 꽃밭 — 이름표 달린 꽃(막히지 않는다) · 시든 꽃 덤불
            B(K.Flowerbed, -52, -34, 60, 0.3f, 40), B(K.Flowerbed, 50, -36, 56, 0.3f, 36), B(K.Flowerbed, -50, 14, 64, 0.3f, 30),
            B(K.Flowerbed, 50, 14, 64, 0.3f, 30), B(K.Flowerbed, 0, 0, 16, 0.3f, 16), B(K.Flowerbed, 0, -36, 20, 0.3f, 20),
            B(K.Bush, -20, -40, 6, 1.4f, 4), B(K.Bush, 24, -12, 4, 1.4f, 6), B(K.Bush, -60, 0, 6, 1.4f, 6),
            // 6-1 | 6-2 — 시든 꽃 덤불 줄. 혼이 흘러가는 틈 하나
            B(K.Bush, -48, 36, 84, 1.4f, 2), B(K.Bush, 48, 36, 84, 1.4f, 2),

            // 6-2 가장자리 — 가장 오래된 금줄(그 너머 저승길 · 인간 세상)
            B(K.Flowerbed, -60, 50, 50, 0.3f, 14), B(K.Flowerbed, 60, 50, 50, 0.3f, 14),
            B(K.Geumjul, 0, 62, 180, 1.6f, 1),
        },
        new[]
        {
            Z("6-1", -90, -70, 90, 36),
            Z("6-2", -90, 36, 90, 62),
        },
        new[]
        {
            A(AK.Start, "6-1", 0, -60),
            A(AK.Extraction, "6-1", -70, -50), A(AK.Extraction, "6-1", 70, -50),
            A(AK.Boss, "6-1", 0, 18),                                // 삼족오 — 혼을 따라 꽃밭을 가로지르다
            A(AK.Pickup, "6-1", -40, -16), A(AK.Pickup, "6-1", 40, 2),
            A(AK.BerryTree, "6-1", -62, 22), A(AK.BerryTree, "6-1", 62, -18), A(AK.BerryTree, "6-1", -30, -52),
            L("6-1", 0, 0, "꽃밭 한가운데 — 이름표가 빈 꽃대"),
            L("6-1", -10, 8, "참봉의 꽃"),
            L("6-1", 10, 8, "빚쟁이의 꽃"),
            L("6-1", 0, 30, "시든 꽃에서 빠져나온 혼들이 흘러가는 쪽"),
            A(AK.Secret, "6-1", -86, -10, "꽃밭 가장자리 — 반쯤 탄 지방"),

            A(AK.Start, "6-2", 0, 42),
            A(AK.Extraction, "6-2", -50, 52), A(AK.Extraction, "6-2", 50, 52),
            A(AK.Boss, "6-2", 0, 50),                                // 구미호 — 가장자리에서 기다린다
            A(AK.Pickup, "6-2", -30, 46), A(AK.Pickup, "6-2", 30, 56),
            A(AK.BerryTree, "6-2", -70, 44), A(AK.BerryTree, "6-2", 70, 44), A(AK.BerryTree, "6-2", -20, 56),
            L("6-2", 0, 58, "결계의 가장자리 — 가장 오래된 금줄 · 저승길 · 희미한 인간 세상"),
        },
        new[]
        {
            G("6-2", 0, 36, 12, 2),
        });

    /// <summary>
    /// 0장 배율 (결정 2-149 · 2026-11-18 사용자 「지금 맵이 너무 작은거 같아 덕코프는 훨씬 크잖아」) — 160×90m → 320×180m.
    /// 표의 자리 · 덩어리를 그대로 두고 통째로 늘린다(본문 순서 · 구역 나눔은 그대로). 집처럼 「한 채」인 것은 크기를 둔다(고목 덩어리는 금줄과 맞물려야 해서 같이 늘린다). 냇물은 폭만 1.5배(무릎 냇물). 늘어난 빈 땅은 숲 덩어리 · 파밍 집(LockSiteTable)이 채운다.
    /// </summary>
    public const float Chapter0Scale = 1f;   // 결정 2-150 — 표를 미터로 새로 짰다(제로존 기준). 늘리는 배율은 더 쓰지 않는다

    private static ChapterMap Scaled(ChapterMap m, float k)
    {
        static float Len(float v, float k) => v * k;   // 담 · 울타리 · 금줄 두께도 늘린다 — 구역 사이 틈(2m)이 4m가 되어 두께를 두면 새는 틈이 생겼다
        var blocks = new MapBlock[m.Blocks.Length];
        for (int i = 0; i < blocks.Length; i++)
        {
            MapBlock b = m.Blocks[i];
            bool keep = b.Kind is MapBlockKind.Building or MapBlockKind.Stall or MapBlockKind.Well or MapBlockKind.Post;
            float sx = keep ? b.Size.x : Len(b.Size.x, k), sz = keep ? b.Size.z : Len(b.Size.z, k);
            if (b.Kind == MapBlockKind.Water)
            {
                if (b.Size.x < b.Size.z) sx = b.Size.x * 1.5f; else sz = b.Size.z * 1.5f;
            }
            blocks[i] = new MapBlock(b.Kind, b.Center.x * k, b.Center.y * k, sx, b.Size.y, sz);
        }
        var areas = new ZoneArea[m.Areas.Length];
        for (int i = 0; i < areas.Length; i++)
        {
            Rect r = m.Areas[i].Bounds;
            areas[i] = new ZoneArea(m.Areas[i].ZoneId, r.xMin * k, r.yMin * k, r.xMax * k, r.yMax * k);
        }
        var anchors = new MapAnchor[m.Anchors.Length];
        for (int i = 0; i < anchors.Length; i++)
        {
            MapAnchor a = m.Anchors[i];
            anchors[i] = new MapAnchor(a.Kind, a.ZoneId, a.Position.x * k, a.Position.z * k, a.Label);
        }
        var gates = new MapGate[m.Gates.Length];
        for (int i = 0; i < gates.Length; i++)
        {
            MapBlock g = m.Gates[i].Block;
            gates[i] = new MapGate(m.Gates[i].ZoneId, g.Center.x * k, g.Center.y * k, Len(g.Size.x, k), Len(g.Size.z, k));
        }
        return new ChapterMap(m.Chapter, m.SceneName, m.HalfSize * k, blocks, areas, anchors, gates, m.Streams);
    }

    private static readonly ChapterMap[] maps = { chapter0, chapter1, chapter2, chapter3, chapter4, chapter5, chapter6 };
}
