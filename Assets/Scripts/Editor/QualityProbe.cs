using UnityEditor;
using UnityEngine;

/// <summary>【점검】 에디터 Play 를 폰과 같은 품질(Mobile)로 — 폰에서만 나는 그림 문제를 에디터에서 다시 보려고. 다시 누르면 PC 로.</summary>
public static class QualityProbe
{
    [MenuItem("Dokkaebi/Debug/품질 Mobile ↔ PC 바꾸기")]
    public static void Toggle()
    {
        int want = QualitySettings.GetQualityLevel() == 0 ? 1 : 0;
        QualitySettings.SetQualityLevel(want, true);
        Debug.Log($"[QualityProbe] 품질 → {QualitySettings.names[want]} ({want})");
    }
}
