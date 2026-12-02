using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 【점검】 3D 캐릭터 시안 찍기 (2026-11-26) — 3D 도깨비를 지금 도트 도깨비 · 한옥 곁에 세워
/// 가까이(앞 비스듬 · 옆 · 뒤) · 게임 카메라(낮 · 밤)로 찍는다. Temp/charshots/*.png
/// </summary>
public static class Char3DShowcase
{
    private static readonly Vector3 Origin = new(3200f, 0f, 3000f);

    [MenuItem("Dokkaebi/Debug/3D 캐릭터 시안 찍기 (Temp·charshots)")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("[CharShow] Edit mode 에서만"); return; }
        System.IO.Directory.CreateDirectory("Temp/charshots");
        var made = new List<Object>();
        var lights = new List<Light>();
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.enabled) { l.enabled = false; lights.Add(l); }
        var amb = (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor, RenderSettings.fog);
        Shader.SetGlobalVector("_VisionCenter", Vector4.zero);
        Shader.SetGlobalVector("_SeeThroughPos", Vector4.zero);
        try
        {
            Texture2D atlas = CharCraft.LoadAtlas(); made.Add(atlas);
            Material mat = PropKit.SolidMaterial(atlas); mat.name = "Char3D"; made.Add(mat);
            var sunGo = new GameObject("CharShowSun") { hideFlags = HideFlags.HideAndDontSave }; made.Add(sunGo);
            var sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(50f, 140f, 0f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Quad); made.Add(ground); ground.hideFlags = HideFlags.HideAndDontSave;
            var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.34f, 0.39f, 0.17f) }; made.Add(gm);
            ground.GetComponent<Renderer>().sharedMaterial = gm;
            ground.transform.SetPositionAndRotation(Origin + Vector3.down * 0.005f, Quaternion.Euler(90f, 0f, 0f)); ground.transform.localScale = Vector3.one * 60f;

            var bones = CharCraft.Dokkaebi();
            int tris = 0; foreach (var b in bones) tris += b.Kit.Tris;
            GameObject ch = CharCraft.Build(bones, mat, "Dokkaebi3D", made); made.Add(ch); ch.hideFlags = HideFlags.HideAndDontSave;
            foreach (Transform t in ch.GetComponentsInChildren<Transform>()) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
            ch.transform.SetPositionAndRotation(Origin, Quaternion.Euler(0f, 180f, 0f));   // 남(카메라 쪽)을 본다

            // 비교용 — 지금 도트 도깨비(서 있기 남쪽 첫 칸)를 게임과 같은 세운 판으로 옆에
            var tex = Resources.Load<Texture2D>("Enemies/Dokkaebi/Idle_south");
            var cardGo = new GameObject("CharShowSprite") { hideFlags = HideFlags.HideAndDontSave }; made.Add(cardGo);
            var quad = new Mesh { name = "CharShowQuad" }; made.Add(quad);
            quad.SetVertices(new List<Vector3> { new(-0.5f, 0f, 0f), new(0.5f, 0f, 0f), new(-0.5f, 1f, 0f), new(0.5f, 1f, 0f) });
            quad.SetUVs(0, new List<Vector2> { new(0f, 0f), new(1f, 0f), new(0f, 1f), new(1f, 1f) });
            quad.SetNormals(new List<Vector3> { Vector3.back, Vector3.back, Vector3.back, Vector3.back });
            quad.SetTriangles(new[] { 0, 2, 1, 2, 3, 1 }, 0);
            cardGo.AddComponent<MeshFilter>().sharedMesh = quad;
            var fig = new Material(SeeThrough.LitShader()) { name = "CharShowFigure" }; made.Add(fig);
            fig.SetFloat("_Cutoff", 0.5f); fig.SetFloat("_AlphaClip", 1f); fig.EnableKeyword("_ALPHATEST_ON"); fig.SetFloat("_Cull", 0f);
            fig.SetFloat("_Smoothness", 0f); fig.SetFloat("_FlatDepth", 1f); fig.SetFloat("_SeeThrough", 0f); fig.renderQueue = (int)RenderQueue.AlphaTest;
            var cr = cardGo.AddComponent<MeshRenderer>(); cr.sharedMaterial = fig;
            var block = new MaterialPropertyBlock(); block.SetTexture("_BaseMap", tex);
            int n = Mathf.Max(1, tex.width / EnemySprite.Frame); block.SetVector("_BaseMap_ST", new Vector4(1f / n, 1f, 0f, 0f)); cr.SetPropertyBlock(block);
            float size = EnemySprite.Frame / EnemySprite.PixelsPerMeter;
            cardGo.transform.SetPositionAndRotation(Origin + new Vector3(-1.6f, 0f, 0f), ArtCatalog.CardTilt);
            cardGo.transform.localScale = new Vector3(size, size, 1f);

            var hanok = new GameObject("CharShowHanok") { hideFlags = HideFlags.HideAndDontSave }; made.Add(hanok);
            foreach (string fld in new[] { "materials", "tileMeters" })
                (typeof(HouseMesh).GetField(fld, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.GetValue(null) as System.Collections.IDictionary)?.Clear();
            ClosedHanok.Build(hanok.transform, new MapBlock(MapBlockKind.Building, 0f, 0f, 8f, 3f, 5f), 0);
            hanok.transform.position = Origin + new Vector3(5.5f, 0f, 8f);

            var camGo = new GameObject("CharShowCam") { hideFlags = HideFlags.HideAndDontSave }; made.Add(camGo);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.1f, 0.12f, 0.1f);
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 200f;

            PropShowcase.Day(sun);
            Vector3 c = Origin + Vector3.up * 1.05f;
            cam.fieldOfView = 30f;
            foreach (var (tag, yaw, pitch, dist) in new[] { ("front", 20f, 12f, 6.2f), ("side", 90f, 10f, 6.2f), ("back", 200f, 18f, 6.2f), ("high", 25f, 45f, 7f) })
            {
                Quaternion q = Quaternion.Euler(pitch, yaw, 0f);
                camGo.transform.SetPositionAndRotation(c - q * Vector3.forward * dist, q);
                PropShowcase.Save(cam, $"Temp/charshots/dokkaebi_{tag}.png", 1000, 1000);
            }
            cam.fieldOfView = 35f;
            Vector3 target = Origin + new Vector3(0.8f, 0f, 1.4f);
            camGo.transform.SetPositionAndRotation(target - PropShowcase.GameRot * Vector3.forward * 30.9f, PropShowcase.GameRot);
            PropShowcase.Save(cam, "Temp/charshots/dokkaebi_game.png", 1920, 1080);
            // 게임 화면 가까이 (게임 카메라 각도 그대로 · 가운데만)
            camGo.transform.SetPositionAndRotation(Origin + Vector3.up * 0.9f - PropShowcase.GameRot * Vector3.forward * 9f, PropShowcase.GameRot);
            PropShowcase.Save(cam, "Temp/charshots/dokkaebi_gameclose.png", 1200, 900);
            PropShowcase.Night(sun);
            PropShowcase.Save(cam, "Temp/charshots/dokkaebi_night.png", 1200, 900);
            Debug.Log($"[CharShow] 3D 도깨비 세모 {tris}");
        }
        finally
        {
            foreach (Object o in made) if (o != null) Object.DestroyImmediate(o);
            foreach (Light l in lights) if (l != null) l.enabled = true;
            (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor, RenderSettings.fog) = amb;
        }
        Debug.Log("[CharShow] 끝 → Temp/charshots");
    }
}
