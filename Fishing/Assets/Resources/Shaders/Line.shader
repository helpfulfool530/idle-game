// The fishing line and the rain: thin, a little shiny, drawn after the water.
Shader "Fishing/Line"
{
    Properties { _Tint ("Tint", Color) = (0.8,0.85,0.8,0.7) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Common.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
            CBUFFER_END
            struct A { float4 pos : POSITION; float4 c : COLOR; };
            struct V { float4 clip : SV_POSITION; float4 c : COLOR; float3 pos : TEXCOORD0; };
            V vert(A i) { V o; o.pos = TransformObjectToWorld(i.pos.xyz); o.clip = TransformWorldToHClip(o.pos); o.c = i.c * _Tint; return o; }
            half4 frag(V i) : SV_Target
            {
                float3 l = SkyLight(float3(0, 1, 0)) * 1.1 + _MainLightColor.rgb * 0.35 + Lamp(i.pos, float3(0, 1, 0), 1);
                return half4(InAir(i.c.rgb * l, i.pos), i.c.a);
            }
            ENDHLSL
        }
    }
}
