// Vesper Coil zemini: palet rengi (_BaseMap, tek hücre) × dokusuz, dünya uzayında desen: kaldırım karosu (tek ızgara, kavşakta
// üst üste binen parçalar aynı rengi çizer), asfalt tanesi ve lekesi, arsa betonu. Desen türü TEXCOORD2.x (VesperCoilBuilder.MeshBuilder).
// Işık: güneş (gölgeli) + ortam (SH) + sis. Mat_FutureGround sahnede referanslı (build'de kalır).
Shader "BlobSurvivor/FutureGround"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _Pattern ("Desen gücü", Range(0, 2)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Pattern;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 pattern : TEXCOORD2; // x: desen türü
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half fog : TEXCOORD3;
                half pattern : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.pattern = (half)input.pattern.x;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float ValueNoise(float2 p)
            {
                float2 c = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash(c), b = Hash(c + float2(1, 0)), d = Hash(c + float2(0, 1)), e = Hash(c + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(d, e, f.x), f.y);
            }

            // Derz: karo kenarında 0, içinde 1; fwidth ile uzakta titremez.
            float Seam(float2 p, float2 size, float width)
            {
                float2 d = size * 0.5 - abs(frac(p / size) - 0.5) * size;
                float2 w = fwidth(p);
                float2 s = smoothstep(width - w, width + w, d);
                return min(s.x, s.y);
            }

            // 1 kaldırım: şaşırtmalı 1.2 × 0.8 m karo · 2 asfalt: tane + geniş leke · 3 arsa: beton lekesi.
            half PatternShade(half pattern, float2 world)
            {
                int kind = (int)round(pattern);
                float grain = ValueNoise(world * 4.0) - 0.5;
                if (kind == 1)
                {
                    float2 p = world;
                    float row = floor(p.y / 0.8);
                    p.x += frac(row * 0.5) * 1.2;
                    float2 cell = floor(p / float2(1.2, 0.8));
                    float tile = Hash(cell) - 0.5;
                    float seam = Seam(p, float2(1.2, 0.8), 0.035);
                    return (half)((1.0 + tile * 0.08 + grain * 0.04) * lerp(0.8, 1.0, seam));
                }
                if (kind == 2)
                {
                    float blot = ValueNoise(world * 0.3) - 0.5;
                    float patch = ValueNoise(world * 0.08) - 0.5;
                    return (half)(1.0 + grain * 0.12 + blot * 0.18 + patch * 0.12);
                }
                if (kind == 3)
                {
                    float blot = ValueNoise(world * 0.5) - 0.5;
                    float patch = ValueNoise(world * 0.12) - 0.5;
                    return (half)(1.0 + grain * 0.08 + blot * 0.2 + patch * 0.14);
                }
                return 1.0h;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                albedo *= lerp(1.0h, PatternShade(i.pattern, i.positionWS.xz), _Pattern);
                half3 n = half3(SafeNormalize(float3(i.normalWS)));
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half ndl = saturate(dot(n, sun.direction));
                half3 direct = sun.color * (ndl * sun.shadowAttenuation * sun.distanceAttenuation);
                half3 c = albedo * (direct + SampleSH(n));
                return half4(MixFog(c, i.fog), 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 ShadowVert(ShadowAttributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDir = normalize(_LightPosition - positionWS);
            #else
                float3 lightDir = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDir));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return positionCS;
            }

            half4 ShadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct DepthAttributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 DepthVert(DepthAttributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformObjectToHClip(input.positionOS.xyz);
            }

            half DepthFrag() : SV_Target { return 0; }
            ENDHLSL
        }
        // SSAO vb. için derinlik + normal (PC renderer'da SSAO açık; bu geçiş yoksa ekranda beyaz leke / siyah nokta)
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex DNVert
            #pragma fragment DNFrag
            #pragma multi_compile_instancing

            struct DNAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct DNVaryings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
            };

            DNVaryings DNVert(DNAttributes input)
            {
                DNVaryings o;
                UNITY_SETUP_INSTANCE_ID(input);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }

            half4 DNFrag(DNVaryings i) : SV_Target
            {
                return half4(half3(SafeNormalize(float3(i.normalWS))), 0.0h);
            }
            ENDHLSL
        }

    }

    FallBack "Universal Render Pipeline/Simple Lit"
}
