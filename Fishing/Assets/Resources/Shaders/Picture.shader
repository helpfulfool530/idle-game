// A picture that a camera has drawn on nothing, laid over the screen: its colours are already weighed with how much of each pixel they cover. It runs out softly at its right edge.
Shader "Fishing/Picture"
{
    Properties { _MainTex ("Picture", 2D) = "black" {} _Edge ("Width of the soft edge on the right, as a share", Float) = 0.05 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); float _Edge;
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; float4 tint : COLOR; }; struct V { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float a : TEXCOORD1; };
            V vert(A i) { V o; o.clip = TransformObjectToHClip(i.pos.xyz); o.uv = i.uv; o.a = i.tint.a; return o; }
            half4 frag(V i) : SV_Target { return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * (i.a * smoothstep(0, max(_Edge, 0.0001), 1 - i.uv.x)); }
            ENDHLSL
        }
    }
}
