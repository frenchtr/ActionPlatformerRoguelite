Shader "ActionPlatformerRoguelite/Prototype/ShadowstepCloak"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.55, 0.82, 0.95, 1)
        _Distort ("Distortion", Range(0, 0.08)) = 0.028
        _Shimmer ("Shimmer", Range(0, 0.04)) = 0.01
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 2.4
        _RimStrength ("Rim Strength", Range(0, 2)) = 1.15
        _BodyAlpha ("Body Alpha", Range(0, 1)) = 0.42
        _RimAlpha ("Rim Alpha", Range(0, 1)) = 0.88
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ShadowstepCloak"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Distort;
                half _Shimmer;
                half _FresnelPower;
                half _RimStrength;
                half _BodyAlpha;
                half _RimAlpha;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normal = GetVertexNormalInputs(input.normalOS);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = normal.normalWS;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normal = input.normalWS;
                float normalLength = length(normal);
                normal = normalLength > 0.001 ? normal / normalLength : float3(0, 1, 0);
                float3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                float fresnel = pow(1.0 - saturate(dot(normal, view)), _FresnelPower);

                float wave = sin(_Time.y * 7.5 + input.positionWS.y * 14.0 + input.positionWS.x * 6.0);
                float ripple = cos(_Time.y * 5.2 + input.positionWS.x * 11.0 - input.positionWS.y * 8.0);
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float2 offset = normal.xy * _Distort + float2(wave, ripple) * _Shimmer;
                float3 refractR = SampleSceneColor(screenUV + offset);
                float3 refractG = SampleSceneColor(screenUV + offset * 0.82);
                float3 refractB = SampleSceneColor(screenUV + offset * 1.18);
                float3 cloak = float3(refractR.r, refractG.g, refractB.b);
                cloak = lerp(cloak, cloak * _Tint.rgb, 0.28);
                cloak += _Tint.rgb * fresnel * _RimStrength;

                half alpha = lerp(_BodyAlpha, _RimAlpha, fresnel);
                return half4(cloak, alpha);
            }
            ENDHLSL
        }
    }
}
