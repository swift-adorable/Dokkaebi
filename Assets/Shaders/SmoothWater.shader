// 매끈한 3D 결의 물 (2026-11-26 사용자 「물이 파란 비닐 같음」) — 비치는 물.
// 물 두께(장면 깊이 − 물 낯 깊이)로 얕은 곳은 비쳐 바닥이 보이고 깊을수록 짙은 남색 · 물가에는 얇은 흰 띠.
// 낯은 잔물결 + 빗방울 동그라미로 흔들려 하늘 · 달빛을 부서지게 비춘다. 시야 어둠은 SeeThroughLit 과 같다.
// 카메라 깊이 그림(_CameraDepthTexture)이 있어야 한다 — 없으면 늘 깊은 물로 보인다.
Shader "Dokkaebi/SmoothWater"
{
    Properties
    {
        _Shallow ("Shallow", Color) = (0.30, 0.46, 0.44, 1)
        _Deep ("Deep", Color) = (0.06, 0.13, 0.24, 1)
        _Clarity ("Clarity (작을수록 맑다)", Float) = 1.6
        _Foam ("Foam", Color) = (0.85, 0.88, 0.86, 1)
        _FoamWidth ("Foam Width (m)", Float) = 0.08
        _Rain ("Rain (빗방울 무늬 0 ~ 1)", Range(0,1)) = 0
        _Smoothness ("Smoothness", Range(0,1)) = 0.93
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Deep, _Foam;
                float _Clarity, _FoamWidth;
                half _Rain, _Smoothness;
            CBUFFER_END

            TEXTURE2D(_VisionRays);
            SAMPLER(sampler_VisionRays);
            float4 _VisionCenter;
            float _VisionDark, _VisionGray, _VisionLit;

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
                return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x), lerp(Hash21(i + float2(0, 1)), Hash21(i + float2(1, 1)), f.x), f.y);
            }
            // 빗방울 — 칸마다 한 방울, 저마다 다른 때에 퍼지는 동그라미
            float Drops(float2 p, float t)
            {
                float2 cell = floor(p), f = frac(p) - 0.5;
                float h = 0;
                for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    float2 c = cell + float2(x, y);
                    float r = Hash21(c);
                    float2 o = float2(Hash21(c + 7.1), Hash21(c + 3.3)) - 0.5;
                    float age = frac(t * 0.9 + r);
                    float d = length(f - float2(x, y) - o * 0.8);
                    float ring = d - age * 0.55;
                    h += sin(ring * 40.0) * exp(-ring * ring * 160.0) * (1.0 - age);
                }
                return h;
            }
            float Height(float2 p, float t)
            {
                float h = VNoise(p * 0.9 + float2(t * 0.18, t * 0.11)) * 0.6 + VNoise(p * 2.3 - float2(t * 0.25, -t * 0.07)) * 0.4;
                return h * 0.6 + Drops(p * 1.7, t) * 0.08 * _Rain;
            }

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float4 screen : TEXCOORD1; float fog : TEXCOORD2; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.screen = ComputeScreenPos(p.positionCS);
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.screen.xy / i.screen.w;
                float sceneEye = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float waterEye = LinearEyeDepth(i.positionCS.z, _ZBufferParams);
                float3 view = normalize(_WorldSpaceCameraPos - i.positionWS);
                float thick = max(0.0, sceneEye - waterEye) * view.y;          // 대략 곧은 물 깊이
                float depthK = 1.0 - exp(-thick * _Clarity);

                float t = _Time.y;
                float2 p = i.positionWS.xz;
                float e = 0.05;
                float h0 = Height(p, t);
                float3 n = normalize(float3(-(Height(p + float2(e, 0), t) - h0) / e * 0.18, 1.0, -(Height(p + float2(0, e), t) - h0) / e * 0.18));

                half3 body = lerp(_Shallow.rgb, _Deep.rgb, depthK);
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = n;
                inputData.viewDirectionWS = view;
                inputData.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                inputData.fogCoord = i.fog;
                inputData.bakedGI = SampleSH(n);
                inputData.normalizedScreenSpaceUV = uv;
                inputData.shadowMask = half4(1, 1, 1, 1);
                SurfaceData s = (SurfaceData)0;
                s.albedo = body;
                s.smoothness = _Smoothness;
                s.occlusion = 1;
                s.alpha = 1;
                s.specular = half3(0.04, 0.04, 0.04);
                half4 col = UniversalFragmentPBR(inputData, s);

                float foam = saturate(1.0 - thick / max(_FoamWidth, 0.001));
                foam *= step(0.45, VNoise(p * 6.0 + t * 0.3) * 0.6 + 0.4 * foam);
                half3 lit = inputData.bakedGI * 1.3 + GetMainLight().color * saturate(GetMainLight().direction.y) * 0.6;   // 흰 물결도 빛만큼만 밝게 (밤에 하얀 테가 떴다)
                col.rgb = lerp(col.rgb, _Foam.rgb * lit, foam * 0.45);
                half alpha = saturate(lerp(0.25, 0.97, depthK) + foam * 0.5);

                col.rgb = MixFog(col.rgb, i.fog);
                col.rgb = ApplyVision(col.rgb, i.positionWS);
                return half4(col.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
