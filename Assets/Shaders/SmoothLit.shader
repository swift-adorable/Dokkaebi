// 매끈한 3D 결 (2026-11-26 사용자 「도트를 버리고 매끈한 3D」) — 땅 · 나무 · 풀 · 바위가 같이 쓰는 정점 빛깔 셰이더.
// 바탕빛 = 정점 빛깔(굽는 코드가 땅 종류 · 그늘을 칠한다) × 월드 노이즈 결(_Detail — 땅은 크게 · 잎은 작게).
// 조명은 URP Lit 과 같은 함수, 시야 어둠은 SeeThroughLit 과 같다(ApplyVision — 고치면 셋 다: SeeThroughLit · WaterLit · 이것).
Shader "Dokkaebi/SmoothLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _Detail ("Detail (노이즈 결 세기)", Range(0,1)) = 0.35
        _DetailScale ("Detail Scale (1m 당)", Float) = 1.2
        _Smoothness ("Smoothness", Range(0,1)) = 0.12
        _Cull ("Cull", Float) = 2
        [NoScaleOffset] _GroundMap ("Ground Map (땅 빛깔 그림 — 있으면 정점 빛깔에 곱한다)", 2D) = "white" {}
        _GroundRect ("Ground Rect (x0, z0, 1/폭, 1/깊이)", Vector) = (0,0,0,0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _Detail;
            float _DetailScale;
            half _Smoothness;
            half _Cull;
            float4 _GroundRect;
        CBUFFER_END
        TEXTURE2D(_GroundMap);
        SAMPLER(sampler_GroundMap);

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

        float Hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
        float VNoise(float2 p)
        {
            float2 i = floor(p), f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            float a = Hash21(i), b = Hash21(i + float2(1, 0)), c = Hash21(i + float2(0, 1)), d = Hash21(i + float2(1, 1));
            return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
        }
        // 붓 자국 같은 결 — 큰 얼룩 + 잔 얼룩
        float Detail(float3 ws)
        {
            float2 p = ws.xz * _DetailScale + ws.y * 0.7;
            return VNoise(p) * 0.5 + VNoise(p * 2.7 + 13.1) * 0.3 + VNoise(p * 7.3 + 5.7) * 0.2;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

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
            #pragma multi_compile _ _LIGHT_LAYERS
            #define _SPECULARHIGHLIGHTS_OFF 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : TEXCOORD2;
                float fog : TEXCOORD3;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.color = i.color;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 albedo = i.color.rgb * _BaseColor.rgb;
                if (_GroundRect.z > 0) albedo *= SAMPLE_TEXTURE2D(_GroundMap, sampler_GroundMap, (i.positionWS.xz - _GroundRect.xy) * _GroundRect.zw).rgb;   // 땅 — 1m 8칸 빛깔 그림(길 가장자리가 또렷하다)
                albedo *= lerp(1.0, 0.72 + 0.56 * Detail(i.positionWS), _Detail);
                float3 n = normalize(i.normalWS);
                if (_Cull < 0.5 && !front) n.xz = -n.xz;   // 풀잎 · 잎 카드는 양면 — 뒷면도 위를 보게(통째로 뒤집으면 땅을 봐 까만 점이 됐다)

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = n;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                inputData.fogCoord = i.fog;
                inputData.bakedGI = SampleSH(n);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.smoothness = _Smoothness;
                surface.occlusion = i.color.a;   // 정점 알파 = 접지 그늘
                surface.alpha = 1;
                surface.normalTS = half3(0, 0, 1);

                half4 color = UniversalFragmentPBR(inputData, surface);
                color.rgb = MixFog(color.rgb, i.fog);
                color.rgb = ApplyVision(color.rgb, i.positionWS);
                return half4(color.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                float3 nw = TransformObjectToWorldNormal(i.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 ld = normalize(_LightPosition - ws);
                #else
                    float3 ld = _LightDirection;
                #endif
                o.positionCS = TransformWorldToHClip(ApplyShadowBias(ws, nw, ld));
                #if UNITY_REVERSED_Z
                    o.positionCS.z = min(o.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    o.positionCS.z = max(o.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return o;
            }
            half4 frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]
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
            Cull [_Cull]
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
