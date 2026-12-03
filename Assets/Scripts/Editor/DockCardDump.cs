using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 【점검】 구운 꾸밈 그림 카드(Chapter0_Art.asset 의 px_* 메시, 네 꼭짓점 = 카드 하나)의 밑동 자리 · 너비를 잔교 30m 안만 Temp/dock_cards.csv 로,
/// 같은 둘레의 맵 덩어리(숲 · 바위 · 덤불)를 Temp/dock_blocks.csv 로 남긴다. 잔교 둘레 나무가 한 줄로 서는 까닭을 위에서 내려다본 그림으로 보려고.
/// </summary>
public static class DockCardDump
{
    [MenuItem("Dokkaebi/Debug/잔교 둘레 꾸밈 카드 자리 뽑기")]
    public static void Run()
    {
        var sb = new StringBuilder("dock,x,z,w,h\n");
        Object[] all = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Generated/Chapter0_Art.asset");
        int n = 0;
        foreach (Object o in all)
        {
            if (o is not Mesh m || !m.name.StartsWith("px_")) continue;
            Vector3[] v = m.vertices;
            for (int i = 0; i + 3 < v.Length; i += 4)
            {
                Vector3 b = (v[i] + v[i + 1]) * 0.5f;
                int k = 0;
                foreach (Vector4 d in PixelDress.Chapter0Docks)
                {
                    k++;
                    if ((new Vector2(b.x - d.x, b.z - d.y)).magnitude > 30f) continue;
                    sb.Append($"{k},{b.x:0.00},{b.z:0.00},{(v[i + 1] - v[i]).magnitude:0.00},{(v[i + 2] - v[i]).magnitude:0.00}\n");
                    n++;
                }
            }
        }
        System.IO.File.WriteAllText("Temp/dock_cards.csv", sb.ToString());
        var bs = new StringBuilder("dock,kind,cx,cz,sx,sz\n");
        ChapterMap map = ZoneMapTable.Of(0);
        foreach (MapBlock bl in map.Blocks)
        {
            int k = 0;
            foreach (Vector4 d in PixelDress.Chapter0Docks)
            {
                k++;
                if ((bl.Center - new Vector2(d.x, d.y)).magnitude > 40f) continue;
                bs.Append($"{k},{bl.Kind},{bl.Center.x:0.00},{bl.Center.y:0.00},{bl.Size.x:0.00},{bl.Size.z:0.00}\n");
            }
        }
        System.IO.File.WriteAllText("Temp/dock_blocks.csv", bs.ToString());
        Debug.Log($"[DockCardDump] 카드 {n}장 · Temp/dock_cards.csv · Temp/dock_blocks.csv");
    }
}
