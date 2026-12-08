Shader "WalldoffStudios/AimIndicatorsV2/ConeIndicator"
{
    Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
        _MainColor ("Main Color", Color) = (1, 1, 1, 1)
        _FillColor ("Fill Color", Color) = (0, 1, 1, 1)
        _Fill ("Fill Amount", Range(0, 1)) = 0
        _Brightness ("Brightness", Float) = 1
        _DistortionAmount ("Distortion", Float) = 0.017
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
        ZWrite [_ZWrite]
        ZTest LEqual
        Cull back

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
                float2 offsetUV : TEXCOORD1;
            };

            sampler2D _MainTex;
            float4 _MainColor;
            float4 _FillColor;
            float _Fill;
            float _Brightness;
            float _Range;
            float _Lengths [361];
            float _DistortionAmount;

            // Runtime cone shape, no mesh rebuild needed when these change.
            float _FOV;
            float _Points;
            float _Is2D;

            v2f vert (appdata v)
            {
                v2f o;

                // settings.w = vertex index along the arc, settings.x = 0 for the
                // apex and 1 for arc vertices. The direction is derived here from
                // the current FOV, so lerping _FOV animates the whole cone.
                float index = v.settings.w;
                float angle = radians(-_FOV * 0.5 + (_FOV / _Points) * index);
                float s = sin(angle);
                float c = cos(angle);
                float3 dir = lerp(float3(s, 0.0, c), float3(s, c, 0.0), _Is2D);

                // The 1 unit inset matches V1 (its ring vertices sat one unit in
                // from the hit direction), compensated by the default offset of 1.
                float len = _Lengths[(int)index];
                float3 localSpacePos = dir * (v.settings.x * (len * _Range - 1.0));

                o.vertex = UnityObjectToClipPos(float4(localSpacePos, v.vertex.w));
                o.uv = v.uv;
                // Sample the radial texture by the rendered radius so obstructed rays
                // keep their rings in place instead of compressing the artwork
                // (identical to the previous mapping for unobstructed rays).
                float fullLength = max(_Range - 1.0, 0.0001);
                float renderedLength = max(len * _Range - 1.0, 0.0);
                o.offsetUV = float2(0.0, v.uv.y * renderedLength / fullLength + _DistortionAmount);

                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float4 indicator = tex2D(_MainTex, i.offsetUV);

                const float fillDelta = saturate(sign(_Fill + _DistortionAmount - i.offsetUV.y));

                float4 fillColor = (_FillColor * fillDelta) * indicator;
                float4 mainColor = indicator * _MainColor;
                float4 lerpedColor = lerp(mainColor, fillColor, fillDelta) * _Brightness;
                return lerpedColor;
            }
            ENDCG
        }
    }
}
