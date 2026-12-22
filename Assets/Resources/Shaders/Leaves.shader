// A painted tree on a canvas: its green can turn to another colour, fall away in patches, and sway in the wind.
Shader "LiberSilvae/Leaves"
{
    Properties
    {
        [PerRendererData] _MainTex ("Painting", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Turn ("Colour the leaves turn to", Color) = (0.8,0.6,0.2,1)
        _Amount ("How far they have turned", Range(0,1)) = 0
        _Fall ("How many have fallen", Range(0,1)) = 0
        _Sway ("How far the top moves", Float) = 0
        _Phase ("Its own time", Float) = 0
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 at : TEXCOORD1; };

            sampler2D _MainTex;
            fixed4 _Color, _Turn;
            float4 _ClipRect;
            float _Amount, _Fall, _Sway, _Phase;

            v2f vert(appdata v)
            {
                v2f o;
                o.at = v.vertex;
                float t = _Time.y + _Phase;
                v.vertex.x += v.uv.y * _Sway * (sin(t * 1.1) + 0.4 * sin(t * 2.7 + 1.3));
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                float green = c.g - 0.5 * (c.r + c.b);
                float leaf = smoothstep(0.01, 0.08, green);
                float light = dot(c.rgb, float3(0.3, 0.59, 0.11));
                float base = max(0.05, dot(_Turn.rgb, float3(0.3, 0.59, 0.11)));
                c.rgb = lerp(c.rgb, saturate(_Turn.rgb * (0.12 + light / base * 0.95)), leaf * _Amount);
                float2 cell = floor(i.uv * 46);
                float when = frac(sin(dot(cell, float2(12.9898, 78.233))) * 43758.5453);
                c.a *= saturate((when - _Fall * 1.12) * 9 + 1);
                c *= i.color;
                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.at.xy, _ClipRect);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
