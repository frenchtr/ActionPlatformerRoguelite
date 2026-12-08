Shader "Custom/BrawlToonShader"
{
    Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
        _Color ("Lit Color", Color) = (1, 1, 1, 1)

        [Header(Shadow Settings)]
        _ShadowTint ("Shadow Tint Color", Color) = (0.3, 0.3, 0.5, 1)
        _StepThreshold ("Shadow Threshold", Range(0.0, 1.0)) = 0.5
        _StepSmoothness ("Shadow Smoothness", Range(0.0, 0.5)) = 0.05
        _ShadowStrength ("Shadow Strength", Range(0.0, 1.0)) = 0.8
        _SelfShadingSize ("Self Shading Size", Range(0.0, 1.0)) = 0.5

        [Header(Rim Light Settings)]
        _RimColor ("Rim Light Color", Color) = (1, 0.9, 0.7, 1)
        _RimPower ("Rim Power", Range(0.5, 8.0)) = 3.0
        _RimIntensity ("Rim Intensity", Range(0.0, 2.0)) = 1.0

        [Header(Specular Settings)]
        _SpecColor ("Specular Color", Color) = (1, 1, 1, 1)
        _SpecSize ("Specular Size", Range(0.001, 0.5)) = 0.05
        _SpecSmoothness ("Specular Smoothness", Range(0.0, 0.1)) = 0.01
        _HighlightStrength ("Highlight Strength", Range(0.0, 2.0)) = 1.0

        [Header(Color Tuning)]
        _Saturation ("Saturation", Range(0.0, 2.0)) = 1.0
        _Brightness ("Brightness", Range(0.0, 2.0)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }
        LOD 200

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);

        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _Color;
            float4 _ShadowTint;
            float4 _RimColor;
            float4 _SpecColor;
            float _StepThreshold;
            float _StepSmoothness;
            float _ShadowStrength;
            float _SelfShadingSize;
            float _RimPower;
            float _RimIntensity;
            float _SpecSize;
            float _SpecSmoothness;
            float _HighlightStrength;
            float _Saturation;
            float _Brightness;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "FORWARD_LIT"
            Tags { "LightMode" = "UniversalForward" }

            Stencil
            {
                Ref 1
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float4 shadowCoord : TEXCOORD3;
                float fogFactor : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS);
                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.normalWS = normalInputs.normalWS;
                output.shadowCoord = GetShadowCoord(positionInputs);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.fogFactor = ComputeFogFactor(positionInputs.positionCS.z);
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float4 textureColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * _Color;
                float3 normalWS = normalize(input.normalWS);
                float3 viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                Light mainLight = GetMainLight(input.shadowCoord);
                float3 lightDirectionWS = normalize(mainLight.direction);

                float selfShadeOffset = (_SelfShadingSize - 0.5) * 0.5;
                float threshold = saturate(_StepThreshold + selfShadeOffset);
                float smoothness = max(_StepSmoothness, 0.0001);
                float normalDotLight = saturate(dot(normalWS, lightDirectionWS));
                float toonBand = smoothstep(threshold - smoothness, threshold + smoothness, normalDotLight);
                float lightAttenuation = saturate(mainLight.distanceAttenuation * mainLight.shadowAttenuation);
                float litAmount = toonBand * lightAttenuation;

                float3 shadowColor = textureColor.rgb * _ShadowTint.rgb;
                float3 toonColor = lerp(textureColor.rgb, shadowColor, (1.0 - litAmount) * _ShadowStrength);
                toonColor *= lerp(1.0.xxx, mainLight.color, litAmount);
                toonColor += SampleSH(normalWS) * textureColor.rgb;

                float3 halfDirectionWS = normalize(lightDirectionWS + viewDirectionWS);
                float normalDotHalf = saturate(dot(normalWS, halfDirectionWS));
                float specularEdge = saturate(1.0 - _SpecSize);
                float specular = smoothstep(
                    specularEdge - _SpecSmoothness,
                    specularEdge + max(_SpecSmoothness, 0.0001),
                    normalDotHalf);
                toonColor += _SpecColor.rgb * specular * litAmount * _HighlightStrength;

                float rim = pow(saturate(1.0 - dot(normalWS, viewDirectionWS)), _RimPower);
                toonColor += _RimColor.rgb * rim * _RimIntensity * lerp(0.35, 1.0, litAmount);

                float luminance = dot(toonColor, float3(0.2126, 0.7152, 0.0722));
                toonColor = lerp(luminance.xxx, toonColor, _Saturation) * _Brightness;
                toonColor = MixFog(toonColor, input.fogFactor);
                return float4(toonColor, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "SHADOW_CASTER"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.0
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

            struct ShadowVaryings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            ShadowVaryings ShadowVert(ShadowAttributes input)
            {
                ShadowVaryings output = (ShadowVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS);

                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 lightDirectionWS = normalize(_LightPosition - positionInputs.positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif

                float3 biasedPositionWS = ApplyShadowBias(
                    positionInputs.positionWS,
                    normalInputs.normalWS,
                    lightDirectionWS);
                output.positionCS = TransformWorldToHClip(biasedPositionWS);

                #if UNITY_REVERSED_Z
                    output.positionCS.z = min(output.positionCS.z, UNITY_NEAR_CLIP_VALUE * output.positionCS.w);
                #else
                    output.positionCS.z = max(output.positionCS.z, UNITY_NEAR_CLIP_VALUE * output.positionCS.w);
                #endif
                return output;
            }

            float4 ShadowFrag(ShadowVaryings input) : SV_Target
            {
                return 0.0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DEPTH_ONLY"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct DepthAttributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct DepthVaryings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            DepthVaryings DepthVert(DepthAttributes input)
            {
                DepthVaryings output = (DepthVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            float4 DepthFrag(DepthVaryings input) : SV_Target
            {
                return 0.0;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
