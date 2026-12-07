using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// 【맥 개발 빌드】 (2026-11-26) — 이 맥에서 바로 켜 보는 시험용 앱을 뽑는다.
///   · Mono (빠르게 뽑기) · Development Build · 창 모드 1600 × 900 · 크기 바꿀 수 있음
///   · 결과: Builds/Mac/Dokkaebi.app + Builds/Mac/last_build.txt(요약). Builds/ 는 깃 밖.
/// 대상이 iOS 에서 맥으로 바뀌어 처음엔 그림을 다시 읽느라 오래 걸린다.
/// </summary>
public static class MacBuildMenu
{
    private const string Menu = "Dokkaebi/Build/";
    public const string OutputFolder = "Builds/Mac";
    public const string AppPath = OutputFolder + "/Dokkaebi.app";
    public const string LastReportPath = OutputFolder + "/last_build.txt";

    public static bool ModuleInstalled => BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX);

    [MenuItem(Menu + "맥 개발 빌드 (앱)")]
    public static void BuildDevelopmentApp()
    {
        if (!ModuleInstalled)
        {
            string why = "[MacBuild] 만들지 못함 — Mac Build Support 모듈이 없습니다.";
            Debug.LogError(why);
            Write(LastReportPath, why);
            return;
        }

        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.resizableWindow = true;
        EditorUserBuildSettings.development = true;

        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        Directory.CreateDirectory(OutputFolder);
        Write(LastReportPath, $"빌드 중… {DateTime.Now:HH:mm:ss} 시작");

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = AppPath,
            target = BuildTarget.StandaloneOSX,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.Development,
        };

        // 2026-12-07 — 지금 대상(iOS)인 채로 맥을 뽑으면 URP 셰이더 거르기가 iOS 품질 단계(Mobile 렌더러, SSAO 없음)를 보고
        // SSAO 셰이더를 빼 버려, 맥 앱에서 「ScreenSpaceAmbientOcclusion 자원 없음」이 매 프레임 나며 화면이 검었다.
        // 빌드 동안만 대상을 맥으로 바꾸고 끝나면 되돌린다 (폰 빌드는 iOS 대상을 그대로 쓴다).
        BuildTarget before = EditorUserBuildSettings.activeBuildTarget;
        BuildTargetGroup beforeGroup = BuildPipeline.GetBuildTargetGroup(before);
        if (before != BuildTarget.StandaloneOSX)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX);

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary s = report.summary;

        if (before != BuildTarget.StandaloneOSX)
            EditorUserBuildSettings.SwitchActiveBuildTarget(beforeGroup, before);

        var sb = new StringBuilder();
        sb.AppendLine($"대상: 빌드 동안 {BuildTarget.StandaloneOSX} · 끝나고 {EditorUserBuildSettings.activeBuildTarget}");
        sb.AppendLine($"결과: {s.result} · {s.totalTime.TotalMinutes:F1}분 · 오류 {s.totalErrors} · 경고 {s.totalWarnings} · 크기 {s.totalSize / (1024f * 1024f):F0}MB");
        if (s.result == BuildResult.Succeeded) sb.AppendLine($"앱: {AppPath}");
        foreach (BuildStep step in report.steps)
            foreach (BuildStepMessage m in step.messages)
                if ((m.type == LogType.Error || m.type == LogType.Exception) && !m.content.Contains("com.gamelovers.mcp-unity"))
                    sb.AppendLine($"  [{step.name}] {m.content.Split('\n')[0]}");
        sb.AppendLine("씬: " + string.Join(", ", scenes.Select(Path.GetFileNameWithoutExtension)));

        string text = sb.ToString();
        Write(LastReportPath, text);
        Debug.Log("[MacBuild] " + text);
    }

    private static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }
}
