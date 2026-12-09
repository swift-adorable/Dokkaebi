using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 【점검】 2026-12-07 디버그 창 정리 — Play 중 디버그 창을 열어 Temp/screens/debugpanel_{n}.png 로 찍는다.
/// 탭이 있으면(ShowTab) 탭마다 한 장, 없으면(옛 창) 한 장.
/// </summary>
public static class PlaytestPanelShot
{
    private static int step, tabs;
    private static bool shot;
    private static double at;
    private static PlaytestPanelUI ui;
    private static MethodInfo showTab;

    [MenuItem("Dokkaebi/Debug/디버그 창 찍기 (Play)")]
    public static void Run()
    {
        if (!EditorApplication.isPlaying) return;
        System.IO.Directory.CreateDirectory("Temp/screens");
        ui = PlaytestPanelUI.EnsureInstance();
        ui.Toggle();
        showTab = typeof(PlaytestPanelUI).GetMethod("ShowTab", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo f = typeof(PlaytestPanelUI).GetField("Tabs", BindingFlags.Static | BindingFlags.Public);
        tabs = f != null ? ((System.Array)f.GetValue(null)).Length : 1;
        step = 0; shot = false; at = EditorApplication.timeSinceStartup + 0.8;
        // 첫 장(플레이어 탭)은 이동 속도 ×2 로 찍어 켜진 색 · 이름표를 본다. 끝나면 ×1 로
        PlayerMovement.DebugSpeedScale = 2f;
        if (showTab != null) showTab.Invoke(ui, new object[] { 0 });
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
        if (EditorApplication.timeSinceStartup < at) return;
        // 찍기는 그 프레임 끝에 일어난다 — 같은 프레임에 탭을 바꾸면 다음 탭이 찍힌다. 찍고 0.4초 뒤에 바꾼다
        if (!shot)
        {
            ScreenCapture.CaptureScreenshot($"Temp/screens/debugpanel_{step}.png");
            shot = true; at = EditorApplication.timeSinceStartup + 0.4; return;
        }
        shot = false;
        step++;
        if (step >= tabs)
        {
            EditorApplication.update -= Tick;
            PlayerMovement.DebugSpeedScale = 1f;
            Debug.Log($"[PlaytestPanelShot] 끝 — {tabs}장");
            return;
        }
        if (showTab != null) showTab.Invoke(ui, new object[] { step });
        at = EditorApplication.timeSinceStartup + 0.8;
    }
}
