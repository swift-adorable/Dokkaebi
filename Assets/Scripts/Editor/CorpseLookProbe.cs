using UnityEditor;
using UnityEngine;

/// <summary>
/// 【점검】 시체 모양 (2026-11-26) — Play 중 주인공 둘레에 그림 있는 다섯 종(+ 그림 없는 유형)의 시체를 방향을 바꿔 놓고,
/// 쓰러지는 재생이 끝난 뒤 게임 화면을 찍는다. Temp/screens/corpse_look.png (밝게) · corpse_look_raw.png (장 조명 그대로)
/// </summary>
public static class CorpseLookProbe
{
    private static double at;
    private static string file;
    private static readonly System.Collections.Generic.List<GameObject> made = new();

    [MenuItem("Dokkaebi/Debug/시체 모양 찍기 (Play · 밝게)")]
    public static void RunBright() => Run(true);

    [MenuItem("Dokkaebi/Debug/시체 모양 찍기 (Play · 조명 그대로)")]
    public static void RunRaw() => Run(false);

    private static void Run(bool bright)
    {
        if (!EditorApplication.isPlaying) return;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Corpse.prefab");
        var player = Object.FindAnyObjectByType<PlayerMovement>();
        if (prefab == null || player == null) { Debug.LogWarning("[CorpseProbe] 프리팹 · 주인공 없음"); return; }
        if (bright) NamhaeTourProbe.Bright();
        foreach (GameObject g in made) if (g != null) Object.Destroy(g);
        made.Clear();
        Vector3 c = player.transform.position;
        (string sp, int dir, Vector2 off)[] set =
        {
            ("Dokkaebi", 1, new Vector2(-3.2f, -2.2f)), ("Gumiho", 3, new Vector2(0f, -2.4f)), ("JoseonSoldier", 1, new Vector2(3.2f, -2.2f)),
            ("Bulgasari", 1, new Vector2(-3.4f, -4.8f)), ("DokkaebiFire", 2, new Vector2(0f, -5f)), (null, 2, new Vector2(3.2f, -4.8f)),
        };
        foreach (var (sp, dir, off) in set)
        {
            var go = Object.Instantiate(prefab, new Vector3(c.x + off.x, 1f, c.z + off.y), Quaternion.identity);
            go.name = "~CorpseProbe_" + (sp ?? "none");
            CorpseLook.Dress(go, sp, dir);
            made.Add(go);
        }
        System.IO.Directory.CreateDirectory("Temp/screens");
        file = $"Temp/screens/corpse_look{(bright ? "" : "_raw")}.png";
        at = EditorApplication.timeSinceStartup + 1.8;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
        if (EditorApplication.timeSinceStartup < at) return;
        EditorApplication.update -= Tick;
        foreach (Canvas cv in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
            if (cv.name.StartsWith("FogOverlayCanvas")) cv.enabled = false;
        ScreenCapture.CaptureScreenshot(file, 2);
        Debug.Log($"[CorpseProbe] 끝 → {file}");
    }
}
