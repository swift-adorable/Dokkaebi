using UnityEditor;
using UnityEngine;

/// <summary>
/// 【개발용】 소굴 건물 · 돌문을 게임 카메라(정사영 · 같은 각도)로 하나씩 찍는다 (2026-11-25 · 처마 밑 살림 · 돌문 점검).
/// 플레이 중. 폰 화면(2400×1080, 게임 카메라 크기)으로 한 장 + 가까이(0.45배) 한 장 → Temp/screens/bclose_&lt;이름&gt;_{phone|near}.png
/// </summary>
public static class BunkerCloseShots
{
    [MenuItem("Dokkaebi/Debug/소굴 건물 · 돌문 가까이 찍기")]
    public static void Run()
    {
        if (!EditorApplication.isPlaying) { Debug.LogWarning("[BunkerClose] 플레이 중에만."); return; }
        Camera main = Camera.main;
        if (main == null) { Debug.LogWarning("[BunkerClose] 카메라 없음"); return; }
        System.IO.Directory.CreateDirectory("Temp/screens");
        int n = 0;
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
        {
            if (t.name != "Hanok3D" && t.name != "Scenery_StoneGate" && t.name != "Bunker Store House") continue;
            string name = t.name == "Hanok3D" ? t.parent.name.Replace(" ", "_") : t.name == "Bunker Store House" ? "store" : "gate";
            Vector3 focus = t.position + Vector3.up * 1.2f;
            Shot(main, focus, 1f, 2400, 1080, $"Temp/screens/bclose_{name}_phone.png");
            Shot(main, focus, 0.45f, 1600, 1000, $"Temp/screens/bclose_{name}_near.png");
            n++;
            // 돌문은 닫힌 모습도 — 세이브가 5장에 들어가 문판이 내려앉았어도 (점검용, 찍고 되돌린다)
            Transform slab = name == "gate" ? t.Find("StoneGateSlab") : null;
            if (slab != null && slab.localPosition.sqrMagnitude > 0.01f)
            {
                Vector3 was = slab.localPosition;
                slab.localPosition = Vector3.zero;
                Shot(main, focus, 1f, 2400, 1080, "Temp/screens/bclose_gate_closed_phone.png");
                Shot(main, focus, 0.45f, 1600, 1000, "Temp/screens/bclose_gate_closed_near.png");
                Shot(main, focus + new Vector3(0f, 0.8f, 0f), 0.25f, 1600, 1000, "Temp/screens/bclose_gate_closed_detail.png");
                slab.localPosition = was;
            }
        }
        // 바닥 — 화로 곁 · 가운데 너른 바닥 · 샘 (2026-11-25)
        foreach (var (name, at) in new[] { ("hearth", BunkerLayout.HearthPosition), ("center", new Vector3(3f, 0f, 2f)), ("spring", BunkerLayout.SpringPosition) })
            Shot(main, at + Vector3.up * 0.5f, 0.45f, 1600, 1000, $"Temp/screens/bclose_{name}_near.png");
        Debug.Log($"[BunkerClose] {n}곳 찍음");
    }

    private static void Shot(Camera main, Vector3 focus, float zoom, int w, int h, string path)
    {
        var go = new GameObject("CloseShotCamera");
        var cam = go.AddComponent<Camera>();
        cam.CopyFrom(main);
        cam.transform.rotation = main.transform.rotation;
        cam.transform.position = focus - cam.transform.forward * 40f;
        cam.farClipPlane = 200f;
        if (cam.orthographic) cam.orthographicSize = main.orthographicSize * zoom;
        else cam.fieldOfView = main.fieldOfView * zoom;
        var rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = null;
        Object.Destroy(rt);
        Object.Destroy(tex);
        Object.Destroy(go);
    }
}
