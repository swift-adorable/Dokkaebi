using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 【0장만 다시 굽기】 (결정 2-149 · 맵 2배) — 맵(그레이박스 · 길찾기) → 장 꾸미기 → 도트 바닥을 한 번에.
/// 「장 맵 굽기 (전부)」는 일곱 장을 다 구워 오래 걸린다 — 0장만 고칠 때 쓴다.
/// </summary>
public static class Chapter0Rebake
{
    [MenuItem("Dokkaebi/Map/0장만 다시 굽기 (맵 · 꾸밈 · 도트 바닥)")]
    public static void Run()
    {
        ZoneMapBaker.EnsureLayers();
        ChapterMap map = ZoneMapTable.Of(0);
        LockSiteTable.ClearCache();
        DressPlan.ClearCache();
        // 0장이 열린 유일한 씬이면 Bake 가 닫지 못해, 옛 내용 위에 새 맵을 또 얹어 저장했다(굽기마다 Map_Ch0 가 하나씩 쌓여 19개 —
        // 옛 대숲 · 경계의 보이지 않는 충돌체가 새 집 방을 막았다). 빈 씬을 먼저 열어 0장을 닫히게 한다.
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        ZoneMapBaker.Bake(map);
        Scene scene = EditorSceneManager.OpenScene(ZoneMapBaker.PathFor(map), OpenSceneMode.Single);
        SceneArtDresser.Dress(scene, map);
        PixelGroundBaker.Bake(scene, map);
        MapRender3D.BuildGameProps(scene, map, $"{SceneArtDresser.GeneratedFolder}/Chapter0_Props3D.asset");   // 결정 2-166 — 지도에 있는 다리 · 논 · 저수지 · 나루 · 살림을 게임에도 (2-180 물 칸 지도를 쓰므로 길찾기보다 먼저)
        ChapterArtBake.Bake(scene, 0);   // v8 — 꾸밈을 애셋으로 (씬을 열 때 다시 만들지 않게) · 길찾기
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Chapter0Rebake] 0장 {map.HalfSize.x * 2f:0}×{map.HalfSize.y * 2f:0}m 다시 구움");
    }

    /// <summary>
    /// 0장 꾸밈(PixelDress) · 나무 밑동 막이 · 길찾기 · 게임 소품만 다시 — 도트 바닥(약 1시간)과 맵 덩어리는 그대로 (결정 2-179 — 꾸밈 거르기 · 물을 뺀 길찾기를 넣을 때).
    /// </summary>
    [MenuItem("Dokkaebi/Map/0장 꾸밈 · 길찾기 · 소품 다시 (도트 바닥 빼고)")]
    public static void DressAndProps()
    {
        ChapterMap map = ZoneMapTable.Of(0);
        LockSiteTable.ClearCache();
        DressPlan.ClearCache();
        Scene scene = EditorSceneManager.OpenScene(ZoneMapBaker.PathFor(map), OpenSceneMode.Single);
        SceneArtDresser.Dress(scene, map);
        PixelGroundBaker.Reattach(scene, map);   // Dress 가 뿌리째 지운 도트 바닥 판을 구운 그림으로 다시 붙인다
        MapRender3D.BuildGameProps(scene, map, $"{SceneArtDresser.GeneratedFolder}/Chapter0_Props3D.asset");   // 물 칸 지도(2-180)를 길찾기보다 먼저
        ChapterArtBake.Bake(scene, 0);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[Chapter0Rebake] 0장 꾸밈 · 길찾기 · 소품 다시 구움");
    }

    /// <summary>
    /// 0장 맵 덩어리(충돌체) · 꾸밈 · 길찾기 · 게임 소품 — 도트 바닥은 구운 그림을 다시 붙인다 (결정 2-180 — 잔교 길목의 바닷가 숲 띠를 뺄 때).
    /// 덩어리가 바뀌어도 바닥 그림이 그대로라, 덩어리를 크게 바꿀 때는 「0장만 다시 굽기」를 쓴다.
    /// </summary>
    [MenuItem("Dokkaebi/Map/0장 맵 덩어리 · 꾸밈 · 길찾기 · 소품 다시 (도트 바닥 빼고)")]
    public static void MapDressAndProps()
    {
        ZoneMapBaker.EnsureLayers();
        ChapterMap map = ZoneMapTable.Of(0);
        LockSiteTable.ClearCache();
        DressPlan.ClearCache();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        ZoneMapBaker.Bake(map);
        DressAndProps();
        Debug.Log("[Chapter0Rebake] 0장 맵 덩어리 · 꾸밈 · 길찾기 · 소품 다시 구움");
    }

    /// <summary>0장 게임 소품(Props3D · 결정 2-166)만 다시 — 도트 바닥은 오래 걸려(약 1시간) 소품만 고칠 때 쓴다.</summary>
    [MenuItem("Dokkaebi/Map/0장 게임 소품만 다시 (다리 · 논 · 저수지 · 나루 · 살림)")]
    public static void PropsOnly()
    {
        ChapterMap map = ZoneMapTable.Of(0);
        LockSiteTable.ClearCache();
        DressPlan.ClearCache();
        Scene scene = EditorSceneManager.OpenScene(ZoneMapBaker.PathFor(map), OpenSceneMode.Single);
        MapRender3D.BuildGameProps(scene, map, $"{SceneArtDresser.GeneratedFolder}/Chapter0_Props3D.asset");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }
}
