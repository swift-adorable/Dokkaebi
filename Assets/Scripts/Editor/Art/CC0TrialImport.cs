using UnityEditor;

/// <summary>
/// 매끈한 3D 시안 (2026-11-26) — Poly Haven CC0 재질 · 모델(Assets/Art/CC0_Trial) 들여오기 설정.
/// 법선 그림(*_nor_gl_*)은 법선 맵으로, 잎 알파(*_alpha_*) · 모델 빛깔(*_diff_*)은 읽을 수 있게(알파를 합쳐 잘라 그리기 위해), 바닥 재질은 반복.
/// </summary>
public class CC0TrialImport : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Art/CC0_Trial/")) return;
        var ti = (TextureImporter)assetImporter;
        ti.wrapMode = UnityEngine.TextureWrapMode.Repeat;
        ti.anisoLevel = 8;
        ti.maxTextureSize = 1024;
        if (assetPath.Contains("_nor_gl_")) { ti.textureType = TextureImporterType.NormalMap; return; }
        if (assetPath.Contains("_rough_")) { ti.sRGBTexture = false; }
        if (assetPath.Contains("/models/") && (assetPath.Contains("_alpha_") || assetPath.Contains("_diff_"))) ti.isReadable = true;
    }
}
