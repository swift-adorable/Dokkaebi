using System.Diagnostics;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>【점검】 0장에 들어갈 때 도는 무거운 일을 하나씩 잰다 (사용자 「소굴 → 0장 로딩이 너무 길어」 11-30).</summary>
public static class LoadTimeProbe
{
    [MenuItem("Dokkaebi/Debug/0장 들어갈 때 무거운 일 재기")]
    public static void Run()
    {
        ChapterMap map = ZoneMapTable.Of(0);
        var sw = Stopwatch.StartNew();
        var px = MapRaster.Render(map, _ => true);
        long render = sw.ElapsedMilliseconds;
        sw.Restart();
        int w = MapRaster.WidthOf(map), h = MapRaster.HeightOf(map);
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels32(px); tex.Apply(false);
        long upload = sw.ElapsedMilliseconds;
        Object.DestroyImmediate(tex);
        sw.Restart();
        var fog = MapMemory.Fog(0);
        long fogMs = sw.ElapsedMilliseconds;
        Debug.Log($"[LoadProbe] 지도 그림 {w}×{h} 그리기 {render}ms · 올리기 {upload}ms · 안개 {fog.Width}×{fog.Height} {fogMs}ms");
    }
}
