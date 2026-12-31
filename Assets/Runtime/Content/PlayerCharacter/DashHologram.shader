Shader "ActionPlatformerRoguelite/DashHologram"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.35, 0.95, 1, 1)
        _Opacity ("Opacity", Range(0, 1)) = 1
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 2.5
        _RimStrength ("Rim Strength", Range(0, 2)) = 1.2
        _ScanFrequency ("Scan Frequency", Float) = 24
        _ScanSpeed ("Scan Speed", Float) = 1.5
        _ScanStrength ("Scan Strength", Range(0, 1)) = 0.35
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
            Name "DashHologram"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Opacity;
                half _FresnelPower;
                half _RimStrength;
                half _ScanFrequency;
                half _ScanSpeed;
                half _ScanStrength;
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
                float fogFactor : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normal = GetVertexNormalInputs(input.normalOS);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = normal.normalWS;
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normal = input.normalWS;
                float normalLength = length(normal);
                normal = normalLength > 0.001 ? normal / normalLength : float3(0, 1, 0);
                float3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                float fresnel = pow(saturate(1.0 - abs(dot(normal, view))), _FresnelPower);
                float scan = sin((input.positionWS.y * _ScanFrequency) + (_Time.y * _ScanSpeed));
                scan = scan * 0.5 + 0.5;
                float hologram = saturate(0.45 + fresnel * _RimStrength + scan * _ScanStrength);
                float alpha = saturate(_BaseColor.a * _Opacity * hologram);
                float3 color = _BaseColor.rgb * (0.65 + fresnel * _RimStrength);
                color = MixFog(color, input.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
