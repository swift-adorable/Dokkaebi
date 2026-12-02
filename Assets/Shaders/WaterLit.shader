// 0장 물 낯 (저수지 · 냇물 · 논물 · 바다, 2026-11-26) — 전엔 URP Lit 그대로라 밤에 시야 어둠을 받지 않아 물만 파랗게 빛났다.
// URP Lit 과 같은 조명(반들반들 · 하늘 반사) + SeeThroughLit 과 같은 시야 어둠(ApplyVision — 고치면 둘 다).
// 비쳐 보이기 · 판 깊이는 없다 (물은 땅에 붙은 낯이라 주인공을 가리지 않는다). 그림자는 받기만.
Shader "Dokkaebi/WaterLit"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _Smoothness ("Smoothness", Range(0,1)) = 0.86
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Smoothness;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        // SeeThroughLit.shader 의 ApplyVision 과 같다 (PlayerVision.cs 가 넣는 전역 값)
        TEXTURE2D(_VisionRays);
        SAMPLER(sampler_VisionRays);
        float4 _VisionCenter;
        float _VisionDark;
        float _VisionGray;
        float _VisionLit;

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
            half3 outside = lerp(c, gray, _VisionGray) * _VisionDark;
            return lerp(outside, c * _VisionLit, m);
        }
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
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ _LIGHT_LAYERS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float fog : TEXCOORD3;
            };

            // 결정 2-180 — 잔물결: 화면 가로로 누운 짧은 밝은 줄(3 ~ 6 도트)이 드문드문, 천천히 흘러가며 깜박인다.
            // 게임 도트 칸(1m = 23.5칸)에 맞춰 끊고, 게임 카메라(35° 돌아간 직교)의 화면 가로를 따라 눕힌다 — 땅 축으로 그으면 비스듬히 보였다.
            float WaterHash(float2 c) { return frac(sin(dot(c, float2(127.1, 311.7))) * 43758.5453); }
            half Ripple(float3 positionWS)
            {
                float2 right = normalize(UNITY_MATRIX_V[0].xz + float2(1e-5, 0));
                float2 fwd = float2(-right.y, right.x);
                float2 px = floor(float2(dot(positionWS.xz, right), dot(positionWS.xz, fwd)) * 23.5);
                float t = _Time.y;
                px.x += floor(t * 1.5);                       // 천천히 옆으로 흐른다
                float2 cell = floor(px / float2(16.0, 7.0));
                float2 in_ = px - cell * float2(16.0, 7.0);
                float h = WaterHash(cell);
                float len = 3.0 + floor(h * 4.0);
                float start = floor(WaterHash(cell + 7.3) * (16.0 - len));
                float on = step(0.72, h) * step(start, in_.x) * step(in_.x, start + len - 1.0) * step(in_.y, 0.5);
                float blink = step(0.35, frac(t * 0.25 + h * 5.0));   // 줄마다 제 박자로 나타났다 사라진다
                return (half)(on * blink);
            }

            Varyings vert(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = normalize(i.normalWS);
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                inputData.fogCoord = i.fog;
                inputData.bakedGI = SampleSH(inputData.normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo.rgb;
                surface.smoothness = _Smoothness;
                surface.occlusion = 1;
                surface.alpha = 1;
                surface.normalTS = half3(0, 0, 1);

                half4 color = UniversalFragmentPBR(inputData, surface);
                color.rgb += Ripple(i.positionWS) * albedo.rgb * _MainLightColor.rgb * 0.5;   // 환경광(밤 푸른 하늘빛)은 더하지 않는다 — 밤에 물만 떠 보였다
                color.rgb = MixFog(color.rgb, i.fog);
                color.rgb = ApplyVision(color.rgb, i.positionWS);
                return half4(color.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings vert(Attributes i) { Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); return o; }
            half frag(Varyings i) : SV_Target { return 0; }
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
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings vert(Attributes i) { Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(i.normalOS); return o; }
            half4 frag(Varyings i) : SV_Target { return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
