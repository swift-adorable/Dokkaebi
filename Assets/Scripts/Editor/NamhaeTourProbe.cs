using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 【개발용】 0장 남해도판(결정 2-164)을 Play 중에 둘러보며 찍는다 — 바닷가 · 마을 · 저수지와 계단 논 · 방앗간 만 · 고목 목 · 숲 오솔길.
/// 자리는 맵 표 좌표이고, 막힌 곳이면 가장 가까운 걸을 수 있는 자리(나선으로 찾기)로 옮겨 선다. Temp/screens/namhae_{이름}.png
/// </summary>
public static class NamhaeTourProbe
{
    private static readonly (string name, Vector2 at)[] Spots =
    {
        ("coast_west", new Vector2(-222f, 95f)), ("coast_northwest", new Vector2(-196f, 160f)), ("coast_north02", new Vector2(150f, 8f)),
        ("coast_east02", new Vector2(204f, -170f)), ("coast_south01", new Vector2(-73f, -230f)), ("coast_south02", new Vector2(55f, -258f)),
        ("village_barn", new Vector2(-200f, -8f)), ("village_mill", new Vector2(-90f, 62f)), ("village_hut02", new Vector2(150f, -45f)),
        ("reservoir_paddies", new Vector2(-122f, 14f)), ("mill_bay", new Vector2(-66f, 12f)), ("neck_tree", new Vector2(8f, -86f)),
        ("forest_trail", new Vector2(44f, -150f)),
        // 결정 2-166 — 지도와 나란히 볼 자리
        ("bridge_main", new Vector2(-146f, 6f)), ("dam_south", new Vector2(-142f, 13f)), ("dam_east", new Vector2(-118f, 33f)),
        ("paddies", new Vector2(-99f, 14f)), ("field_west", new Vector2(-212f, 12f)),
        ("house_center", new Vector2(-111f, -64f)), ("house_mill", new Vector2(-106f, 98f)), ("house_hut02", new Vector2(144f, -46f)),
        ("house_south01", new Vector2(-117f, -176f)), ("house_camp02", new Vector2(120f, -240f)),
        ("dock_camp02", new Vector2(154.9f, -236.6f)), ("reservoir", new Vector2(-124f, 38f)), ("dock_south01", new Vector2(-61.9f, -132.7f)), ("dock_north01", new Vector2(-67.3f, 141.3f)),
    };
    /// <summary>나루 자리 — 굽기 기록([Props3D] 나루)에서 읽어 덧붙인다.</summary>
    public static readonly List<Vector2> Docks = new();

    private static readonly List<(string name, Vector2 at)> spots = new();
    private static int step;
    private static double nextAt;

    private static string prefix = "namhae";

    [MenuItem("Dokkaebi/Debug/0장 남해도 둘러보기 찍기")]
    public static void Run() => Tour(true);

    /// <summary>결정 2-168 — 장 조명 · 날씨 · 시야를 그대로 둔 채(밤 · 비) 같은 자리를 찍는다. Temp/screens/namhaeraw_{이름}.png</summary>
    /// <summary>【점검】 집터마다(열린 집 · 닫힌 한옥) 문 앞에 서서 밝게 찍는다 — Temp/screens/site_{이름}.png (사용자 11-30 「담벼락은 짓다 말은곳도」).</summary>
    [MenuItem("Dokkaebi/Debug/0장 집터마다 찍기 (Play)")]
    public static void RunSites()
    {
        if (!EditorApplication.isPlaying) return;
        System.IO.Directory.CreateDirectory("Temp/screens");
        prefix = "site"; Bright();
        spots.Clear();
        foreach (LockedSite ls in Object.FindObjectsByType<LockedSite>(FindObjectsInactive.Exclude))
            spots.Add(($"L{spots.Count:00}_{ls.name}", new Vector2(ls.transform.position.x, ls.transform.position.z - 6f)));
        GameObject closed = GameObject.Find("ClosedHanok");
        if (closed != null)
            foreach (Transform c in closed.transform)
                spots.Add(($"C{spots.Count:00}_{c.name}", new Vector2(c.position.x, c.position.z - 5f)));
        step = 0; nextAt = EditorApplication.timeSinceStartup + 0.3;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
    }

    /// <summary>【점검】 도트 그림 소품(결정 2-177 · 2-178) 종류마다 둘씩, 소품 2.5m 남쪽에 서서 찍는다 — 바닥 그늘이 붙었는지. Temp/screens/prop_{이름}.png</summary>
    [MenuItem("Dokkaebi/Debug/0장 도트 소품 곁마다 찍기 (Play)")]
    public static void RunProps()
    {
        if (!EditorApplication.isPlaying) return;
        System.IO.Directory.CreateDirectory("Temp/screens");
        prefix = "prop"; Bright();
        spots.Clear();
        var seen = new Dictionary<string, int>();
        GameObject root = GameObject.Find("Sprites");
        if (root != null)
            foreach (Transform c in root.transform)
            {
                if (!c.name.StartsWith("Prop_")) continue;
                seen.TryGetValue(c.name, out int k);
                if (k >= 2) continue;
                seen[c.name] = k + 1;
                spots.Add(($"{c.name.Substring(5)}{k}", new Vector2(c.position.x + 1.5f, c.position.z - 2.5f)));
            }
        step = 0; nextAt = EditorApplication.timeSinceStartup + 0.3;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
    }

    [MenuItem("Dokkaebi/Debug/0장 남해도 둘러보기 찍기 (조명 · 날씨 그대로)")]
    public static void RunRaw() => Tour(false);

    private static void Tour(bool bright)
    {
        if (!EditorApplication.isPlaying) return;
        System.IO.Directory.CreateDirectory("Temp/screens");
        prefix = bright ? "namhae" : "namhaeraw";
        if (bright) Bright();
        spots.Clear(); spots.AddRange(Spots);
        try
        {
            foreach (string line in System.IO.File.ReadAllLines(System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.Personal), "Library/Logs/Unity/Editor.log")))
                if (line.StartsWith("[Props3D] 나루 "))
                {
                    string[] t = line.Substring(11).Split(' ');
                    var d = new Vector2(float.Parse(t[0]), float.Parse(t[1]));
                    if (!spots.Exists(x => (x.at - d).sqrMagnitude < 4f)) spots.Add(($"dock_{spots.Count}", d));
                }
        }
        catch (System.Exception e) { Debug.LogWarning($"[NamhaeTour] 나루 자리를 못 읽음 {e.Message}"); }
        step = 0; nextAt = EditorApplication.timeSinceStartup + 0.3;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
    }

    /// <summary>
    /// 비교 사진용 밝게 (이번 판만 · 놀이 규칙은 그대로) — 0장은 본문대로 늘 궂은비(WeatherTable.For)라 날씨 칸을 바꿔도 비가 왔다.
    /// 이번 판 조건의 날씨만 맑음 · 보름으로 바꾸고, 시야 어둠을 끄고, 장 조명(무드 · 볼륨)을 걷어 밝은 해 하나로 비춘다.
    /// </summary>
    [MenuItem("Dokkaebi/Debug/밝게 찍기 (이번 판만 · 맑음 · 시야 끔)")]
    public static void Bright()
    {
        if (!EditorApplication.isPlaying) return;
        if (RaidManager.HasInstance)
        {
            RaidConditions c = RaidManager.Current;
            c.moon = MoonPhase.Full;
            c.weather = new RaidWeather(0, Season.Spring, WeatherSlot.Clear, false);
            RaidManager.Instance.Set(c);
        }
        PlayerVision.Enabled = false;
        foreach (var cl in Object.FindObjectsByType<ChapterLighting>(FindObjectsInactive.Exclude)) cl.enabled = false;
        foreach (var v in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Exclude)) v.weight = 0f;
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            if (l.type == LightType.Directional) { l.color = new Color(1f, 0.97f, 0.9f); l.intensity = 1.6f; l.shadowStrength = 0.6f; }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.66f, 0.72f);
        RenderSettings.ambientEquatorColor = new Color(0.5f, 0.52f, 0.5f);
        RenderSettings.ambientGroundColor = new Color(0.36f, 0.34f, 0.3f);
        RenderSettings.fog = false;
        // 이번 판 날씨가 안개면 화면 안개 덮개(FogOverlayUI)가 남아 사진을 하얗게 덮는다 — 비교 사진에서는 끈다 (결정 2-168)
        foreach (Canvas cv in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
            if (cv.name.StartsWith("FogOverlayCanvas")) cv.enabled = false;
        foreach (ParticleSystem ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude))
            if (ps.transform.root.name.StartsWith("Weather")) ps.gameObject.SetActive(false);
        Debug.Log("[NamhaeTour] 밝게 — 맑음 · 보름 · 시야 끔 · 해 하나 (이번 판만)");
    }

    private static Vector3 Stand(ChapterMap map, Vector2 q)
    {
        for (float r = 0f; r < 40f; r += 1f)
            for (int a = 0; a < Mathf.Max(1, (int)(r * 6f)); a++)
            {
                float t = a * Mathf.PI * 2f / Mathf.Max(1, (int)(r * 6f));
                var p = new Vector3(q.x + Mathf.Cos(t) * r, 0f, q.y + Mathf.Sin(t) * r);
                if (map.InBounds(p, 1f) && !map.IsBlocked(p, 0.8f) && !WaterWalk.Blocks(map, p)) return p;   // 물에는 세우지 않는다 (결정 2-179)
            }
        return new Vector3(q.x, 0f, q.y);
    }

    private static void Tick()
    {
        if (EditorApplication.timeSinceStartup < nextAt || !EditorApplication.isPlaying) return;
        int i = step / 2;
        if (i >= spots.Count) { EditorApplication.update -= Tick; PlayerVision.Enabled = true; Debug.Log("[NamhaeTour] 끝"); return; }
        if (step % 2 == 0)
        {
            var movement = Object.FindAnyObjectByType<PlayerMovement>();
            if (movement != null)
            {
                Vector3 p = Stand(ZoneMapTable.Of(0), spots[i].at); p.y = movement.transform.position.y;
                if (movement.TryGetComponent(out Rigidbody b)) { b.position = p; b.linearVelocity = Vector3.zero; }
                movement.transform.position = p;
                // 순간이동하면 날씨 입자(비 · 안개 티끌)가 먼 거리 속도를 물려받아 화면 가득 하얗게 늘어진다 — 찍기 전에 비운다 (결정 2-168)
                foreach (ParticleSystem ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude))
                    if (ps.transform.root.name.StartsWith("Weather")) { ps.Clear(true); }
                Debug.Log($"[NamhaeTour] {spots[i].name} {p}");
            }
            nextAt = EditorApplication.timeSinceStartup + 1.6;
        }
        else
        {
            // 이번 판이 안개면 시야 덮개(FogOverlayUI)가 화면 대부분을 회색으로 덮는다 — 소품 비교 사진에서는 끈다 (밤빛 · 비 · 시야 어둠은 그대로)
            foreach (Canvas cv in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
                if (cv.name.StartsWith("FogOverlayCanvas")) cv.enabled = false;
            ScreenCapture.CaptureScreenshot($"Temp/screens/{prefix}_{spots[i].name}.png", prefix == "prop" ? 1 : 2);   // 소품 곁 찍기는 화면 그대로 1배
            // 화면 네 모서리가 닿는 땅(y=0) — 지도 조각을 같은 모양으로 비틀어 나란히 놓으려고
            Camera cam = Camera.main;
            if (cam != null)
            {
                var sb = new System.Text.StringBuilder($"[NamhaeCorners] {spots[i].name}");
                foreach (Vector2 sp in new[] { new Vector2(0f, cam.pixelHeight), new Vector2(cam.pixelWidth, cam.pixelHeight), new Vector2(cam.pixelWidth, 0f), new Vector2(0f, 0f) })
                {
                    Ray r = cam.ScreenPointToRay(sp);
                    float t = r.direction.y < -1e-4f ? -r.origin.y / r.direction.y : 0f;
                    Vector3 g = r.origin + r.direction * t;
                    sb.Append($" {g.x:F2} {g.z:F2}");
                }
                Debug.Log(sb.ToString());
                Debug.Log($"[NamhaeStats] {spots[i].name} drawcalls {UnityStats.drawCalls} · setpass {UnityStats.setPassCalls} · 세모 {UnityStats.triangles} · 정점 {UnityStats.vertices} · 프레임 {UnityStats.frameTime * 1000f:F1}ms (편집기)");
            }
            nextAt = EditorApplication.timeSinceStartup + 0.5;
        }
        step++;
    }
}
