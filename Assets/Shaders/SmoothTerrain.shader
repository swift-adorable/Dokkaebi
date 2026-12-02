// 매끈한 3D 결의 땅 (2026-11-26 사용자 「모양이 단순 · 땅이 텅 빔 · 재질이 싸 보임」) — 촬영 재질(Poly Haven CC0) 여섯 겹을 섞어 칠한다.
// 섞는 비율은 굽는 코드가 1m 8칸 그림 둘(_Splat0 = 풀 · 마른 풀 · 흙길 · 진흙, _Splat1 = 숲 바닥 · 물 밑 자갈 · 젖음 · -)에 담는다.
// 재질 밝기를 높이처럼 써서 경계가 무르지 않게(높은 돌 · 풀포기가 먼저 드러난다) · 반복 무늬는 두 크기로 겹쳐 지운다.
// 정점 알파 = 접지 그늘. 시야 어둠은 SeeThroughLit 과 같다.
Shader "Dokkaebi/SmoothTerrain"
{
    Properties
    {
        [NoScaleOffset] _L0 ("풀", 2D) = "gray" {}
        [NoScaleOffset] _L1 ("마른 풀", 2D) = "gray" {}
        [NoScaleOffset] _L2 ("흙길", 2D) = "gray" {}
        [NoScaleOffset] _L3 ("진흙", 2D) = "gray" {}
        [NoScaleOffset] _L4 ("숲 바닥", 2D) = "gray" {}
        [NoScaleOffset] _L5 ("물 밑 자갈", 2D) = "gray" {}
        [NoScaleOffset][Normal] _N0 ("N0", 2D) = "bump" {}
        [NoScaleOffset][Normal] _N1 ("N1", 2D) = "bump" {}
        [NoScaleOffset][Normal] _N2 ("N2", 2D) = "bump" {}
        [NoScaleOffset][Normal] _N3 ("N3", 2D) = "bump" {}
        [NoScaleOffset][Normal] _N4 ("N4", 2D) = "bump" {}
        [NoScaleOffset][Normal] _N5 ("N5", 2D) = "bump" {}
        [NoScaleOffset] _Splat0 ("Splat0", 2D) = "black" {}
        [NoScaleOffset] _Splat1 ("Splat1", 2D) = "black" {}
        _Rect ("Rect (x0, z0, 1/폭, 1/깊이)", Vector) = (0,0,1,1)
        _Tile ("Tile (m)", Vector) = (3,3,3,3)
        _Tile2 ("Tile (m) 숲 · 자갈", Vector) = (3,3,0,0)
        _Tint ("빛깔 맞춤 (곱)", Color) = (1,1,1,1)
        _T0 ("T0", Color) = (1,1,1,1) _T1 ("T1", Color) = (1,1,1,1) _T2 ("T2", Color) = (1,1,1,1)
        _T3 ("T3", Color) = (1,1,1,1) _T4 ("T4", Color) = (1,1,1,1) _T5 ("T5", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Rect, _Tile, _Tile2;
            half4 _Tint, _T0, _T1, _T2, _T3, _T4, _T5;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_L0); SAMPLER(sampler_L0);
            TEXTURE2D(_L1); TEXTURE2D(_L2); TEXTURE2D(_L3); TEXTURE2D(_L4); TEXTURE2D(_L5);
            TEXTURE2D(_N0); SAMPLER(sampler_N0);
            TEXTURE2D(_N1); TEXTURE2D(_N2); TEXTURE2D(_N3); TEXTURE2D(_N4); TEXTURE2D(_N5);
            TEXTURE2D(_Splat0); SAMPLER(sampler_Splat0);
            TEXTURE2D(_Splat1);

            TEXTURE2D(_VisionRays); SAMPLER(sampler_VisionRays);
            float4 _VisionCenter; float _VisionDark, _VisionGray, _VisionLit;
            half3 ApplyVision(half3 c, float3 positionWS)
            {
                if (_VisionCenter.z < 0.5) return c;
                float2 d = positionWS.xz - _VisionCenter.xy;
                float dist = length(d);
                float u = frac(atan2(d.x, d.y) * 0.15915494) + 0.5 / max(_VisionCenter.w, 1.0);
                float l = SAMPLE_TEXTURE2D_LOD(_VisionRays, sampler_VisionRays, float2(u, 0.5), 0).r;
                float e = l - dist;
                half m = saturate(e / max(fwidth(e) * 1.5, 0.02) + 0.5);
                half3 gray = dot(c, half3(0.3, 0.59, 0.11));
                return lerp(lerp(c, gray, _VisionGray) * _VisionDark, c * _VisionLit, m);
            }

            float Hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float VNoise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x), lerp(Hash21(i + float2(0, 1)), Hash21(i + float2(1, 1)), f.x), f.y); }

            // 반복 지우기 — 두 크기 · 돌린 자리에서 읽어 노이즈로 섞는다
            #define LAYER(T, uv, uv2, m) lerp(SAMPLE_TEXTURE2D(T, sampler_L0, uv), SAMPLE_TEXTURE2D(T, sampler_L0, uv2), m)
            #define LAYERN(T, uv, uv2, m) lerp(SAMPLE_TEXTURE2D(T, sampler_N0, uv), SAMPLE_TEXTURE2D(T, sampler_N0, uv2), m)

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; half4 color : TEXCOORD2; float fog : TEXCOORD3; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS; o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.color = i.color; o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 w = i.positionWS.xz;
                float2 suv = (w - _Rect.xy) * _Rect.zw;
                half4 s0 = SAMPLE_TEXTURE2D(_Splat0, sampler_Splat0, suv);
                half4 s1 = SAMPLE_TEXTURE2D(_Splat1, sampler_Splat0, suv);
                float m = smoothstep(0.35, 0.65, VNoise(w * 0.09));
                float2 r = float2(w.x * 0.8 - w.y * 0.6, w.x * 0.6 + w.y * 0.8) * 0.61 + 17.3;   // 돌리고 키운 자리

                half4 a0 = LAYER(_L0, w / _Tile.x, r / _Tile.x, m) * _T0;   // 겹마다 빛깔 맞춤 — 촬영 재질끼리 밝기 · 빛깔이 제각각이다
                half4 a1 = LAYER(_L1, w / _Tile.y, r / _Tile.y, m) * _T1;
                half4 a2 = LAYER(_L2, w / _Tile.z, r / _Tile.z, m) * _T2;
                half4 a3 = LAYER(_L3, w / _Tile.w, r / _Tile.w, m) * _T3;
                half4 a4 = LAYER(_L4, w / _Tile2.x, r / _Tile2.x, m) * _T4;
                half4 a5 = LAYER(_L5, w / _Tile2.y, r / _Tile2.y, m) * _T5;

                // 높이 섞기 — 재질 밝기를 높이로
                half wt[6] = { s0.r, s0.g, s0.b, s0.a, s1.r, s1.g };
                half hl[6] = { Luminance(a0.rgb), Luminance(a1.rgb), Luminance(a2.rgb), Luminance(a3.rgb), Luminance(a4.rgb), Luminance(a5.rgb) };
                half mx = 0;
                [unroll] for (int k = 0; k < 6; k++) { wt[k] = wt[k] + hl[k] * 0.35 * step(0.001, wt[k]); mx = max(mx, wt[k]); }
                half sum = 0;
                [unroll] for (int k2 = 0; k2 < 6; k2++) { wt[k2] = max(0, wt[k2] - (mx - 0.22)); sum += wt[k2]; }
                [unroll] for (int k3 = 0; k3 < 6; k3++) wt[k3] /= max(sum, 1e-4);

                half3 albedo = a0.rgb * wt[0] + a1.rgb * wt[1] + a2.rgb * wt[2] + a3.rgb * wt[3] + a4.rgb * wt[4] + a5.rgb * wt[5];
                albedo *= _Tint.rgb * lerp(0.86, 1.1, VNoise(w * 0.035 + 7.0));          // 큰 얼룩
                albedo *= lerp(1.0, 0.62, s1.b);                                          // 물가 젖음

                half3 nt = UnpackNormal(LAYERN(_N0, w / _Tile.x, r / _Tile.x, m)) * wt[0] + UnpackNormal(LAYERN(_N1, w / _Tile.y, r / _Tile.y, m)) * wt[1]
                         + UnpackNormal(LAYERN(_N2, w / _Tile.z, r / _Tile.z, m)) * wt[2] + UnpackNormal(LAYERN(_N3, w / _Tile.w, r / _Tile.w, m)) * wt[3]
                         + UnpackNormal(LAYERN(_N4, w / _Tile2.x, r / _Tile2.x, m)) * wt[4] + UnpackNormal(LAYERN(_N5, w / _Tile2.y, r / _Tile2.y, m)) * wt[5];
                float3 g = normalize(i.normalWS);
                float3 t = normalize(float3(1, 0, 0) - g * g.x), b = cross(g, t);
                float3 n = normalize(t * nt.x + b * -nt.y + g * max(nt.z, 0.2));   // uv = (x, z) — 위로 보는 땅에서 탄젠트 x · 바이탄젠트 z

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS; inputData.normalWS = n;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                inputData.fogCoord = i.fog; inputData.bakedGI = SampleSH(n);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);
                SurfaceData s = (SurfaceData)0;
                s.albedo = albedo; s.smoothness = lerp(0.08, 0.45, s1.b); s.occlusion = i.color.a; s.alpha = 1; s.normalTS = half3(0, 0, 1);
                half4 col = UniversalFragmentPBR(inputData, s);
                col.rgb = MixFog(col.rgb, i.fog);
                col.rgb = ApplyVision(col.rgb, i.positionWS);
                return half4(col.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; };
            V vert(A i) { V o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); return o; }
            half frag(V i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct V { float4 positionCS : SV_POSITION; float3 n : TEXCOORD0; };
            V vert(A i) { V o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.n = TransformObjectToWorldNormal(i.normalOS); return o; }
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
