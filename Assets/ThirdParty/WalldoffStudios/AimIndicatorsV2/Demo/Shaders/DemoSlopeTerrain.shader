Shader "WalldoffStudios/AimIndicatorsV2/Demo Slope Terrain"
{
    Properties
    {
        [MainTexture] _BaseMap("Ground Pattern", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (0.52, 0.57, 0.63, 1)
        _SlopeDarkColor("Cool-facing Slope Tint", Color) = (0.58, 0.72, 0.92, 1)
        _SlopeLightColor("Warm-facing Slope Tint", Color) = (1.22, 1.08, 0.78, 1)
        _SlopeDirection("Slope Tint Direction (XZ)", Vector) = (0.65, 0.76, 0, 0)
        _SlopeStrength("Slope Tint Strength", Range(0, 1)) = 0.52
        _SlopeContrast("Slope Contrast", Range(0.1, 8)) = 2.2
        _Metallic("Metallic", Range(0, 1)) = 0
        _Smoothness("Smoothness", Range(0, 1)) = 0.18

        [HideInInspector] _Cutoff("Alpha Cutoff", Range(0, 1)) = 0.5
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _BaseMap_ST("Base Map ST", Vector) = (1, 1, 0, 0)
        [HideInInspector] _BumpScale("Normal Scale", Float) = 1
        [HideInInspector][NoScaleOffset] _BumpMap("Normal Map", 2D) = "bump" {}
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
        }
        LOD 250

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }

            Cull [_Cull]
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex SlopeTerrainVertex
            #pragma fragment SlopeTerrainFragment

            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _SlopeDarkColor;
                half4 _SlopeLightColor;
                float4 _SlopeDirection;
                half _SlopeStrength;
                half _SlopeContrast;
                half _Metallic;
                half _Smoothness;
                half _Cutoff;
                half _BumpScale;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                float4 shadowCoord : TEXCOORD3;
                half fogFactor : TEXCOORD4;
                half3 vertexTint : TEXCOORD5;
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Evaluate the stylized hill gradient at vertices, then let the
            // rasterizer blend it continuously across the terrain. Using the
            // transformed mesh normals here keeps shallow slopes smooth and
            // avoids the unstable direction normalization that caused bands on
            // nearly-flat triangles.
            half3 GetVertexNormalTint(half3 normalWS)
            {
                half2 tintDirection = normalize(
                    _SlopeDirection.xy + half2(0.0001h, 0.0h));
                half slopeAmount = saturate(
                    length(normalWS.xz) * _SlopeContrast);
                half signedSlope = dot(normalWS.xz, tintDirection);
                half facing = saturate(
                    0.5h + signedSlope * _SlopeContrast);
                facing = facing * facing * (3.0h - 2.0h * facing);

                half3 slopeTint = lerp(
                    _SlopeDarkColor.rgb,
                    _SlopeLightColor.rgb,
                    facing);
                half tintWeight = saturate(slopeAmount * _SlopeStrength);
                return lerp(half3(1.0h, 1.0h, 1.0h), slopeTint, tintWeight);
            }

            Varyings SlopeTerrainVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs positionInputs =
                    GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInputs =
                    GetVertexNormalInputs(input.normalOS);

                half3 vertexNormalWS = normalize(normalInputs.normalWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.positionWS = positionInputs.positionWS;
                output.normalWS = vertexNormalWS;
                output.vertexTint = GetVertexNormalTint(vertexNormalWS);
                output.shadowCoord = GetShadowCoord(positionInputs);
                output.fogFactor = ComputeFogFactor(positionInputs.positionCS.z);
                output.positionCS = positionInputs.positionCS;
                return output;
            }

            half4 SlopeTerrainFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half3 normalWS = NormalizeNormalPerPixel(input.normalWS);
                half4 pattern = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = pattern.rgb * _BaseColor.rgb * input.vertexTint;
                surfaceData.alpha = 1.0h;
                surfaceData.metallic = _Metallic;
                surfaceData.specular = half3(0.0h, 0.0h, 0.0h);
                surfaceData.smoothness = _Smoothness;
                surfaceData.normalTS = half3(0.0h, 0.0h, 1.0h);
                surfaceData.occlusion = 1.0h;
                surfaceData.emission = half3(0.0h, 0.0h, 0.0h);
                surfaceData.clearCoatMask = 0.0h;
                surfaceData.clearCoatSmoothness = 0.0h;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.shadowCoord = input.shadowCoord;
                inputData.fogCoord = input.fogFactor;
                inputData.vertexLighting = half3(0.0h, 0.0h, 0.0h);
                inputData.bakedGI = SampleSH(normalWS);
                inputData.normalizedScreenSpaceUV =
                    GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1.0h, 1.0h, 1.0h, 1.0h);

                // Preserve the demo's DBuffer indicator decals. Their albedo is
                // applied after the normal-derived terrain tint, so artwork colors
                // remain clean while the receiver still shows hill direction.
                #if defined(_DBUFFER)
                    ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData);
                #endif

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                color.a = 1.0h;
                return color;
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
        UsePass "Universal Render Pipeline/Lit/Meta"
    }

    FallBack Off
}
