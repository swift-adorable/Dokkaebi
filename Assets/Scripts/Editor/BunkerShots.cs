using UnityEditor;
using UnityEngine;

/// <summary>
/// 【개발용】 소굴 자리마다 게임 카메라로 찍는다 (고목 뿌리 굴 3D 점검 · 2026-11-24).
/// 플레이 중 주인공을 자리마다 옮기고 카메라가 따라온 뒤 게임 화면을 찍는다 → Temp/screens/bunker_*.png
/// </summary>
public static class BunkerShots
{
    private static readonly (string name, Vector3 at)[] Spots =
    {
        ("spawn", new Vector3(0f, 0f, -3f)), ("trunk", new Vector3(0f, 0f, 6.5f)), ("stash", new Vector3(-12.6f, 0f, 6.8f)),
        ("spring", new Vector3(10.2f, 0f, 5.8f)), ("west", new Vector3(-12.5f, 0f, -4.5f)), ("east", new Vector3(12.8f, 0f, -4.6f)),
        ("start", new Vector3(0f, 0f, -11.5f)),
    };

    private static int step;
    private static double nextAt;

    [MenuItem("Dokkaebi/Debug/소굴 자리마다 찍기 (게임 카메라)")]
    public static void Run()
    {
        if (!EditorApplication.isPlaying) { Debug.LogWarning("[BunkerShots] 플레이 중에만."); return; }
        System.IO.Directory.CreateDirectory("Temp/screens");
        step = 0; nextAt = EditorApplication.timeSinceStartup + 0.2;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
        if (EditorApplication.timeSinceStartup < nextAt) return;
        int spot = step / 2;
        if (spot >= Spots.Length) { EditorApplication.update -= Tick; Debug.Log("[BunkerShots] 끝"); return; }
        if (step % 2 == 0)
        {
            var player = Object.FindAnyObjectByType<PlayerMovement>(FindObjectsInactive.Exclude);
            if (player != null)
            {
                Vector3 to = new(Spots[spot].at.x, player.transform.position.y, Spots[spot].at.z);
                if (player.TryGetComponent(out Rigidbody rb)) { rb.position = to; rb.linearVelocity = Vector3.zero; }
                player.transform.position = to;
            }
            nextAt = EditorApplication.timeSinceStartup + 1.6;   // 카메라가 따라올 때까지
        }
        else
        {
            ScreenCapture.CaptureScreenshot($"Temp/screens/bunker_{Spots[spot].name}.png");
            nextAt = EditorApplication.timeSinceStartup + 0.5;
        }
        step++;
    }
}
