Shader "WalldoffStudios/Environment/ToonTerrain"
{
    Properties
    {
        [Header(Surface)]
        _StripeColorA ("Stripe Color A", Color) = (0.49, 0.73, 0.32, 1)
        _StripeColorB ("Stripe Color B", Color) = (0.35, 0.58, 0.24, 1)
        _StripeScale ("Stripe Scale", Float) = 0.85
        _StripeSharpness ("Stripe Sharpness", Range(0.01, 0.45)) = 0.16

        [Header(Rough Transition)]
        _RuffColorLight ("Rough Color Light", Color) = (0.44, 0.62, 0.3, 1)
        _RuffColorDark ("Rough Color Dark", Color) = (0.27, 0.41, 0.18, 1)
        _RuffThickness ("Rough Width", Range(0.001, 0.5)) = 0.05
        _RoughDirtGap ("Rough / Dirt Separation", Range(0, 0.25)) = 0.02
        _RuffSoftness ("Transition Softness", Range(0.001, 0.1)) = 0.01
        _RuffEdgeShadowIntensity ("Separator Darkness", Range(0, 1)) = 0.2
        _RuffEdgeShadowWidth ("Separator Width", Range(0.001, 0.1)) = 0.02

        [Header(Hillside Dirt)]
        _SteepBlendStart ("Dirt Slope Start", Range(0, 1)) = 0.28
        _SteepBlendEnd ("Dirt Slope Full", Range(0, 1)) = 0.68
        _DirtColorBottom ("Dirt Color Bottom", Color) = (0.2, 0.12, 0.06, 1)
        _DirtColorTop ("Dirt Color Top", Color) = (0.58, 0.4, 0.22, 1)
        _DirtGradientScale ("Dirt Height Scale", Float) = 0.09
        _DirtGradientOffset ("Dirt Height Offset", Float) = 0.35

        [Header(Boundary Variation)]
        _SeamNoiseScale ("Boundary Noise Scale", Float) = 0.08
        _SeamNoiseStrength ("Boundary Noise Strength", Range(0, 0.5)) = 0.15

        [Header(Toon Lighting)]
        _ToonThreshold ("Light Threshold", Range(0, 1)) = 0.48
        _ToonSmoothness ("Light Softness", Range(0.001, 0.3)) = 0.08

        // Required by the stock URP utility passes used below.
        [HideInInspector] _BaseMap ("Base Map", 2D) = "white" {}
        [HideInInspector] _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
        [HideInInspector] _Cull ("Cull", Float) = 2
        [HideInInspector] _BumpScale ("Normal Scale", Float) = 1
        [HideInInspector][NoScaleOffset] _BumpMap ("Normal Map", 2D) = "bump" {}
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
        LOD 100

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _StripeColorA;
                half4 _StripeColorB;
                float _StripeScale;
                half _StripeSharpness;
                half4 _RuffColorLight;
                half4 _RuffColorDark;
                half _RuffThickness;
                half _RoughDirtGap;
                half _RuffSoftness;
                half _RuffEdgeShadowIntensity;
                half _RuffEdgeShadowWidth;
                half _SteepBlendStart;
                half _SteepBlendEnd;
                half4 _DirtColorBottom;
                half4 _DirtColorTop;
                float _DirtGradientScale;
                float _DirtGradientOffset;
                float _SeamNoiseScale;
                half _SeamNoiseStrength;
                half _ToonThreshold;
                half _ToonSmoothness;
            CBUFFER_END

            float TerrainHash(float2 coordinate)
            {
                return frac(sin(dot(coordinate, float2(127.1, 311.7))) * 43758.5453);
            }

            half TerrainNoise(float2 coordinate)
            {
                float2 cell = floor(coordinate);
                float2 fraction = frac(coordinate);
                fraction = fraction * fraction * (3.0 - 2.0 * fraction);

                float bottom = lerp(
                    TerrainHash(cell),
                    TerrainHash(cell + float2(1.0, 0.0)),
                    fraction.x);
                float top = lerp(
                    TerrainHash(cell + float2(0.0, 1.0)),
                    TerrainHash(cell + float2(1.0, 1.0)),
                    fraction.x);
                return (half)lerp(bottom, top, fraction.y);
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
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
                output.normalWS = NormalizeNormalPerVertex(normalInputs.normalWS);
                output.fogFactor = ComputeFogFactor(positionInputs.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half3 normalWS = NormalizeNormalPerPixel(input.normalWS);

                float stripeCoordinate = (input.positionWS.x + input.positionWS.z * 0.68) * _StripeScale;
                half stripeWave = 0.5h + 0.5h * sin(stripeCoordinate * TWO_PI);
                half stripeMask = smoothstep(
                    0.5h - _StripeSharpness,
                    0.5h + _StripeSharpness,
                    stripeWave);
                half3 surfaceColor = lerp(_StripeColorA.rgb, _StripeColorB.rgb, stripeMask);

                // Keep horizontal tops striped, add a rough shoulder, and turn
                // increasingly steep faces into height-graded hillside dirt.
                half slope = 1.0h - saturate(normalWS.y);
                float boundaryNoiseScale = max(abs(_SeamNoiseScale), 0.0001);
                half boundaryNoise = TerrainNoise(input.positionWS.xz * boundaryNoiseScale);
                half noisySlope = saturate(
                    slope + (boundaryNoise - 0.5h) * _SeamNoiseStrength * 0.35h);

                half transitionSoftness = max(_RuffSoftness, 0.0001h);
                half dirtStart = saturate(_SteepBlendStart);
                half dirtEnd = max(saturate(_SteepBlendEnd), dirtStart + 0.001h);
                half roughEnd = saturate(dirtStart - _RoughDirtGap);
                half roughStart = saturate(roughEnd - _RuffThickness);

                half grassToRough = smoothstep(
                    roughStart - transitionSoftness,
                    roughStart + transitionSoftness,
                    noisySlope);
                half dirtMask = smoothstep(dirtStart, dirtEnd, noisySlope);

                half roughNoise = TerrainNoise(
                    input.positionWS.xz * max(boundaryNoiseScale * 64.0, 0.25));
                half roughTone = lerp(0.5h, roughNoise, 0.25h);
                half3 roughColor = lerp(_RuffColorDark.rgb, _RuffColorLight.rgb, roughTone);

                half dirtHeight = saturate(
                    input.positionWS.y * _DirtGradientScale + _DirtGradientOffset);
                half3 dirtColor = lerp(_DirtColorBottom.rgb, _DirtColorTop.rgb, dirtHeight);

                surfaceColor = lerp(surfaceColor, roughColor, grassToRough);
                surfaceColor = lerp(surfaceColor, dirtColor, dirtMask);

                // A narrow dark band keeps the rough shoulder distinct from both
                // the striped top and the dirt face as the terrain is raised.
                half separatorWidth = max(_RuffEdgeShadowWidth, 0.0001h);
                half roughMask = grassToRough * (1.0h - dirtMask);
                half topEdge = (1.0h - smoothstep(
                    0.0h,
                    separatorWidth,
                    abs(noisySlope - roughStart))) * roughMask;
                half separatorCenter = (roughEnd + dirtStart) * 0.5h;
                half separatorHalfWidth = max(
                    separatorWidth,
                    (dirtStart - roughEnd) * 0.5h);
                half roughDirtSeparator = 1.0h - smoothstep(
                    separatorHalfWidth,
                    separatorHalfWidth + transitionSoftness,
                    abs(noisySlope - separatorCenter));
                half separatorMask = saturate(max(topEdge, roughDirtSeparator));
                surfaceColor *= 1.0h - separatorMask * _RuffEdgeShadowIntensity;

                // Aim Indicators V2 decals store their albedo in URP's DBuffer.
                #if defined(_DBUFFER)
                    ApplyDecalToBaseColor(input.positionCS, surfaceColor);
                #endif

                // Calculate this per pixel. Interpolating cascade-dependent shadow
                // coordinates across large terrain triangles produces warped shadows.
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(
                    shadowCoord,
                    input.positionWS,
                    half4(1.0h, 1.0h, 1.0h, 1.0h));

                half ndotl = saturate(dot(normalWS, mainLight.direction));
                half lightSoftness = max(_ToonSmoothness, 0.0001h);
                half toonDiffuse = smoothstep(
                    _ToonThreshold - lightSoftness,
                    _ToonThreshold + lightSoftness,
                    ndotl);

                // Shadows attenuate direct light exactly once. Ambient light remains,
                // so shaded faces and received shadows do not collapse to black.
                half directAttenuation = mainLight.distanceAttenuation * mainLight.shadowAttenuation;
                half3 ambientLighting = max(SampleSH(normalWS), half3(0.0h, 0.0h, 0.0h));
                half3 directLighting = mainLight.color * (toonDiffuse * directAttenuation);
                half3 finalColor = surfaceColor * (ambientLighting + directLighting);

                finalColor = MixFog(finalColor, input.fogFactor);
                return half4(finalColor, 1.0h);
            }
            ENDHLSL
        }

        // Keep the terrain compatible with realtime shadows and URP DBuffer decals.
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }

    Fallback Off
}
