Shader "WalldoffStudios/AimIndicatorsV2/ParabolicIndicator"
{
    Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
        _MainColor ("Main Color", Color) = (1, 1, 1, 1)
        _FillColor ("Fill Color", Color) = (0, 1, 1, 1)
        _Fill ("Fill Amount", Range(0, 1)) = 0
        _Brightness ("Brightness", Float) = 1
        _PathScale ("Path Scale", Float) = 1
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp("Stencil Comparison", Float) = 8
        [Enum(UnityEngine.Rendering.StencilOp)] _StencilOp("Stencil Operation", Float) = 0
        [Enum(Off,0,On,1)]_ZWrite ("ZWrite", Float) = 0.0
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline"
            "RenderType"="Transparent"
            "Queue"="Transparent"
        }

        Stencil
        {
            Ref 1
            Comp [_StencilComp]
            Pass [_StencilOp]
            Fail keep
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZTest LEqual
        ZWrite [_ZWrite]
        Cull off

        Pass
        {
            CGPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 settings : TEXCOORD1;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 texUV : TEXCOORD1;
            };

            sampler2D _MainTex;
            float4 _MainColor;
            float4 _FillColor;
            float _Fill;
            float _Brightness;
            float4 _VertPoints [800];

            // Texture repeats scale with the real path length, so the texture
            // keeps its density while the curve stretches with aim distance.
            float _PathScale;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(_VertPoints[(int)v.settings.w].xyz);
                o.uv = v.uv;
                o.texUV = float2(v.uv.x, v.uv.y * _PathScale);

                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float4 indicator = tex2D(_MainTex, i.texUV);
                float4 mainColor = indicator * _MainColor;

                // uv.y is the 0..1 fraction along the path
                float fillDelta = saturate(sign(_Fill - i.uv.y));

                float3 fillColor = _FillColor * fillDelta;
                float3 lerpedColor = lerp(mainColor.rgb, fillColor.rgb, fillDelta) * _Brightness;

                float alfaLerp = lerp(mainColor.a, _FillColor.a * indicator.a, fillDelta);
                return float4(lerpedColor, alfaLerp);
            }
            ENDCG
        }
    }
}
