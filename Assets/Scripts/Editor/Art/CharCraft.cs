using System.Collections.Generic;
using UnityEngine;
using static PropKit;

/// <summary>
/// 【3D 캐릭터 시안】 (2026-11-26 사용자 「나도 3d로 할래」 — 덕코프처럼 캐릭터도 3D)
/// 소품 짓기 도구(PropKit)로 부위별 몸을 지어 뼈마다 따로 메시를 낸다 — 재질 그림은 캐릭터용 한 장(Art/Char3D/Char3D_Atlas.png, 같은 칸 짜임).
/// 모델은 +z(앞)를 본다 · 원점 = 두 발 사이 땅. 뼈 피벗은 그 뼈의 관절 자리, 메시는 피벗 기준 좌표로 낸다.
/// </summary>
public static class CharCraft
{
    public const string AtlasPath = "Assets/Art/Char3D/Char3D_Atlas.png";

    // 캐릭터 재질 칸 (char_atlas_gen.py 와 같은 번호 — PropKit 의 M 칸 자리를 빌려 쓴다)
    public const M Skin = (M)0, SkinShade = (M)1, Hair = (M)2, Pants = (M)3, PantsShade = (M)4, Handle = (M)5, ClubHead = (M)6, Face = (M)7, Ivory = (M)8, Sash = (M)9;

    public sealed class Bone
    {
        public string Name; public string Parent; public Vector3 Pivot;
        public PropKit Kit = new();
        public Bone(string name, string parent, Vector3 pivot) { Name = name; Parent = parent; Pivot = pivot; }
    }

    /// <summary>도깨비(잡귀) — 푸른 살 · 긴 검은 머리채와 상투 · 붉은 눈 · 이 드러낸 웃음 · 맨 윗몸 · 넉넉한 삼베 바지와 대님 · 오른손에 방망이.</summary>
    public static List<Bone> Dokkaebi()
    {
        var bones = new List<Bone>
        {
            new("Hips", null, new Vector3(0f, 0.92f, 0f)),
            new("Chest", "Hips", new Vector3(0f, 0.98f, 0f)),
            new("Head", "Chest", new Vector3(0f, 1.6f, 0.02f)),
            new("ArmL", "Chest", new Vector3(-0.44f, 1.5f, 0f)),
            new("ArmR", "Chest", new Vector3(0.44f, 1.5f, 0f)),
            new("ForeL", "ArmL", new Vector3(-0.52f, 1.16f, -0.02f)),
            new("ForeR", "ArmR", new Vector3(0.52f, 1.16f, -0.02f)),
            new("LegL", "Hips", new Vector3(-0.17f, 0.9f, 0f)),
            new("LegR", "Hips", new Vector3(0.17f, 0.9f, 0f)),
            new("ShinL", "LegL", new Vector3(-0.18f, 0.5f, 0f)),
            new("ShinR", "LegR", new Vector3(0.18f, 0.5f, 0f)),
        };
        Bone B(string n) => bones.Find(b => b.Name == n);
        foreach (Bone b in bones) b.Kit.Seed(new Vector2(b.Pivot.x * 7f, b.Pivot.y * 3f), 900);

        // 허리 · 허리끈 (엉덩이 뼈)
        var hips = B("Hips").Kit;
        hips.Lathe(G.Solid, Pants, new Vector3(0f, 0.78f, 0f), new[] { new Vector2(0.3f, 0f), new Vector2(0.34f, 0.08f), new Vector2(0.34f, 0.18f), new Vector2(0.31f, 0.22f) }, 14, Vector3.forward);
        hips.Lathe(G.Solid, Sash, new Vector3(0f, 0.95f, 0f), new[] { new Vector2(0.315f, 0f), new Vector2(0.33f, 0.03f), new Vector2(0.33f, 0.08f), new Vector2(0.31f, 0.1f) }, 14, Vector3.forward);
        hips.Prism(G.Solid, Sash, new Vector3(0.12f, 0.98f, 0.3f), new Vector3(0.16f, 0.72f, 0.33f), 4, 0.03f, 0.02f);   // 늘어진 끈 끝
        hips.Prism(G.Solid, Sash, new Vector3(0.18f, 0.98f, 0.29f), new Vector3(0.24f, 0.76f, 0.31f), 4, 0.03f, 0.02f);

        // 윗몸 — 넓은 가슴 · 어깨 근육 · 배 (맨살)
        var chest = B("Chest").Kit;
        chest.Lump(G.Solid, Skin, new Vector3(0f, 1.3f, 0.01f), new Vector3(0.78f, 0.62f, 0.46f), 0f, 2, 0.05f, 0.5f);
        chest.Lump(G.Solid, Skin, new Vector3(0f, 1.08f, 0.03f), new Vector3(0.58f, 0.34f, 0.38f), 0f, 1, 0.04f, 0.5f);
        foreach (float s in new[] { -1f, 1f })
        {
            chest.Lump(G.Solid, Skin, new Vector3(s * 0.37f, 1.49f, 0f), new Vector3(0.26f, 0.22f, 0.27f), 0f, 1, 0.04f, 0.5f);      // 어깨
            chest.Lump(G.Solid, Skin, new Vector3(s * 0.15f, 1.39f, 0.17f), new Vector3(0.3f, 0.2f, 0.16f), s * 8f, 1, 0.03f, 0.5f);   // 가슴 근육 (같은 살 · 빛이 결을 만든다)
            for (int k = 0; k < 3; k++)
                chest.Lump(G.Solid, Skin, new Vector3(s * 0.075f, 1.22f - k * 0.1f, 0.17f - k * 0.005f), new Vector3(0.13f, 0.09f, 0.1f), 0f, 0, 0.03f, 0.5f);   // 배 근육
            chest.Lump(G.Solid, Skin, new Vector3(s * 0.2f, 1.56f, -0.02f), new Vector3(0.22f, 0.12f, 0.24f), 0f, 1, 0.03f, 0.5f);   // 승모근 (목과 어깨 잇기)
        }
        chest.Prism(G.Solid, Skin, new Vector3(0f, 1.52f, 0.02f), new Vector3(0f, 1.64f, 0.03f), 8, 0.13f, 0.12f);        // 목

        // 머리 — 큰 머리(덕코프처럼 조금 크게) · 얼굴 칸 · 뾰족 귀 · 머리채 · 상투
        var head = B("Head").Kit;
        head.Lathe(G.Solid, Face, new Vector3(0f, 1.6f, 0.03f), new[] {
            new Vector2(0.001f, 0f), new Vector2(0.11f, 0.01f), new Vector2(0.16f, 0.06f), new Vector2(0.19f, 0.15f), new Vector2(0.2f, 0.24f),
            new Vector2(0.19f, 0.32f), new Vector2(0.15f, 0.39f), new Vector2(0.08f, 0.43f), new Vector2(0.001f, 0.44f) }, 16, Vector3.forward, 0.5f, false, null, 0f, 1f, null, null, 2f);
        head.Lump(G.Solid, Skin, new Vector3(0f, 1.73f, 0.21f), new Vector3(0.09f, 0.07f, 0.08f), 0f, 0, 0.02f, 0.5f);      // 넓적코
        foreach (float s in new[] { -1f, 1f })
            head.Prism(G.Solid, Skin, new Vector3(s * 0.18f, 1.8f, 0.02f), new Vector3(s * 0.31f, 1.9f, -0.02f), 5, 0.05f, 0.005f);   // 뾰족 귀
        head.Lump(G.Solid, Hair, new Vector3(0f, 1.94f, -0.04f), new Vector3(0.44f, 0.24f, 0.44f), 0f, 1, 0.08f, 0.15f);        // 정수리 머리
        head.Lump(G.Solid, Hair, new Vector3(0f, 1.78f, -0.13f), new Vector3(0.44f, 0.36f, 0.24f), 0f, 1, 0.08f, 0.3f);         // 뒷머리
        head.Lump(G.Solid, Hair, new Vector3(0f, 1.42f, -0.2f), new Vector3(0.46f, 0.66f, 0.18f), 0f, 1, 0.12f, 0.2f);          // 등으로 늘어진 머리채
        foreach (float s in new[] { -1f, 1f })
            head.Lump(G.Solid, Hair, new Vector3(s * 0.19f, 1.7f, -0.02f), new Vector3(0.1f, 0.34f, 0.22f), 0f, 1, 0.1f, 0.2f);  // 옆머리
        head.Lump(G.Solid, Hair, new Vector3(0f, 2.07f, -0.06f), new Vector3(0.15f, 0.13f, 0.15f), 0f, 1, 0.06f, 0.3f);         // 상투
        head.Prism(G.Solid, Hair, new Vector3(0f, 2.12f, -0.06f), new Vector3(0.02f, 2.22f, -0.04f), 5, 0.035f, 0.005f);       // 상투 끝

        // 팔 — 굵은 위팔 · 아래팔 · 큰 손 (오른손 방망이)
        foreach (float s in new[] { -1f, 1f })
        {
            var arm = B(s < 0 ? "ArmL" : "ArmR").Kit;
            arm.Prism(G.Solid, Skin, new Vector3(s * 0.45f, 1.5f, 0f), new Vector3(s * 0.52f, 1.16f, -0.02f), 8, 0.125f, 0.095f);
            arm.Lump(G.Solid, Skin, new Vector3(s * 0.48f, 1.36f, 0.05f), new Vector3(0.19f, 0.2f, 0.18f), 0f, 1, 0.04f, 0.5f);   // 알통
            arm.Lump(G.Solid, Skin, new Vector3(s * 0.52f, 1.17f, -0.02f), new Vector3(0.14f, 0.13f, 0.14f), 0f, 0, 0.03f, 0.5f);   // 팔꿈치
            var fore = B(s < 0 ? "ForeL" : "ForeR").Kit;
            fore.Prism(G.Solid, Skin, new Vector3(s * 0.52f, 1.16f, -0.02f), new Vector3(s * 0.53f, 0.87f, 0.07f), 8, 0.1f, 0.075f);
            fore.Lump(G.Solid, SkinShade, new Vector3(s * 0.53f, 0.81f, 0.08f), new Vector3(0.15f, 0.17f, 0.15f), 0f, 1, 0.06f, 0.5f);   // 주먹
        }
        var foreR = B("ForeR").Kit;
        foreR.Prism(G.Solid, Handle, new Vector3(0.53f, 0.82f, 0.05f), new Vector3(0.56f, 0.38f, 0.22f), 6, 0.035f, 0.035f);
        foreR.Prism(G.Solid, ClubHead, new Vector3(0.56f, 0.4f, 0.21f), new Vector3(0.6f, 0.06f, 0.36f), 9, 0.1f, 0.13f, ClubHead, 0f, 0f, 0.08f);   // 방망이 머리 (울퉁불퉁)
        for (int i = 0; i < 7; i++)
        {
            float t = 0.15f + i * 0.11f, a = i * 2.2f;
            Vector3 c = Vector3.Lerp(new Vector3(0.56f, 0.4f, 0.21f), new Vector3(0.6f, 0.06f, 0.36f), t) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.12f;
            foreR.Lump(G.Solid, ClubHead, c, Vector3.one * 0.06f, a * 30f, 0, 0.1f, 0.5f);   // 옹이 혹
        }

        // 다리 — 넉넉한 바지(무릎 아래로 부풀었다 대님에서 조임) · 맨발
        foreach (float s in new[] { -1f, 1f })
        {
            var leg = B(s < 0 ? "LegL" : "LegR").Kit;
            leg.Lathe(G.Solid, Pants, new Vector3(s * 0.17f, 0.5f, 0f), new[] { new Vector2(0.17f, 0f), new Vector2(0.19f, 0.15f), new Vector2(0.19f, 0.3f), new Vector2(0.17f, 0.42f) }, 12, Vector3.forward);
            var shin = B(s < 0 ? "ShinL" : "ShinR").Kit;
            shin.Lathe(G.Solid, Pants, new Vector3(s * 0.18f, 0.12f, 0f), new[] { new Vector2(0.11f, 0f), new Vector2(0.17f, 0.08f), new Vector2(0.2f, 0.22f), new Vector2(0.19f, 0.34f), new Vector2(0.17f, 0.4f) }, 12, Vector3.forward);
            shin.Lathe(G.Solid, PantsShade, new Vector3(s * 0.18f, 0.09f, 0f), new[] { new Vector2(0.105f, 0f), new Vector2(0.115f, 0.02f), new Vector2(0.115f, 0.06f), new Vector2(0.1f, 0.07f) }, 10, Vector3.forward);   // 대님
            shin.Prism(G.Solid, SkinShade, new Vector3(s * 0.18f, 0f, -0.03f), new Vector3(s * 0.18f, 0.1f, 0f), 7, 0.08f, 0.07f);   // 발목
            shin.Lump(G.Solid, SkinShade, new Vector3(s * 0.19f, 0.045f, 0.08f), new Vector3(0.17f, 0.1f, 0.28f), 0f, 1, 0.05f, 0.45f);   // 발
            for (int k = -1; k <= 1; k++)
                shin.Lump(G.Solid, Ivory, new Vector3(s * 0.19f + k * 0.045f, 0.035f, 0.22f), new Vector3(0.035f, 0.03f, 0.04f), 0f, 0, 0.02f, 0.5f);   // 발톱
        }
        foreach (Bone b in bones) b.Kit.CloseStats();
        return bones;
    }

    /// <summary>뼈 목록 → 게임오브젝트 뼈대 (메시는 피벗 기준). material 은 캐릭터 재질.</summary>
    public static GameObject Build(List<Bone> bones, Material material, string name, List<Object> made = null)
    {
        var root = new GameObject(name);
        var map = new Dictionary<string, Transform>();
        foreach (Bone b in bones)
        {
            var go = new GameObject(b.Name);
            Transform parent = b.Parent == null ? root.transform : map[b.Parent];
            go.transform.SetParent(parent, false);
            Vector3 parentPivot = b.Parent == null ? Vector3.zero : bones.Find(x => x.Name == b.Parent).Pivot;
            go.transform.localPosition = b.Pivot - parentPivot;
            map[b.Name] = go.transform;
            Mesh m = b.Kit.ToMesh(G.Solid, name + "_" + b.Name);
            if (m == null) continue;
            var v = m.vertices; for (int i = 0; i < v.Length; i++) v[i] -= b.Pivot; m.vertices = v; m.RecalculateBounds();
            made?.Add(m);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
        return root;
    }

    /// <summary>캐릭터 재질 그림 (점 필터) — 저장된 PNG 를 읽는다.</summary>
    public static Texture2D LoadAtlas()
    {
        var tex = new Texture2D(Atlas, Atlas, TextureFormat.RGBA32, false) { name = "Char3D_Atlas", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        string full = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), AtlasPath);
        if (System.IO.File.Exists(full)) tex.LoadImage(System.IO.File.ReadAllBytes(full), false);
        tex.filterMode = FilterMode.Point; tex.wrapMode = TextureWrapMode.Clamp; tex.name = "Char3D_Atlas";
        return tex;
    }
}
