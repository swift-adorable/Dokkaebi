using UnityEditor;

/// <summary>【점검 · Play】 소굴에서 바로 구역으로 출발 — 넘어가는 시간을 [LoadTime] 기록으로 잰다.</summary>
public static class DepartProbe
{
    [MenuItem("Dokkaebi/Debug/소굴에서 바로 출발 (Play)")]
    public static void Run() { if (EditorApplication.isPlaying) SceneFlow.Depart(); }

    /// <summary>0장 지도 구역 격자를 뒤에서 미리 (소굴에 있는 동안 하는 일과 같다).</summary>
    [MenuItem("Dokkaebi/Debug/0장 지도 격자 미리 만들기")]
    public static void Prewarm0() => MapRaster.Prewarm(ZoneMapTable.Of(0));

    /// <summary>0장으로 — 세이브의 목표 구역과 상관없이 (넘김 시간 재기).</summary>
    [MenuItem("Dokkaebi/Debug/소굴에서 0장으로 바로 (Play)")]
    public static void Chapter0()
    {
        if (!EditorApplication.isPlaying) return;
        typeof(SceneFlow).GetMethod("Load", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { "Chapter0" });
    }
}
