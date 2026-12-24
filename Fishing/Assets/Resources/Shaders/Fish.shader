// A swimming fish. The mesh lies along z, head at +0.5 and tail at -0.5, and the shader bends it.
Shader "Fishing/Fish"
{
    Properties
    {
        _MainTex ("Skin, with fins cut out by alpha", 2D) = "white" {}
        _Beat ("Phase of the tail, how wide it beats, the bend of a turn", Vector) = (0,0.06,0,0)
        _Shine ("Shine", Range(0,2)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        HLSLINCLUDE
        #include "Common.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST, _Beat; float _Shine;
        CBUFFER_END
        struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
        float3 Swim(float3 p)
        {
            float back = saturate(0.35 - p.z);
            p.x += sin(_Beat.x + p.z * 5.5) * _Beat.y * back * back * 1.6 + _Beat.z * back * back;
            return p;
        }
        ENDHLSL
        Pass
        {
            Name "Lit" Tags { "LightMode"="UniversalForward" }
            AlphaToMask On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            struct V { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float3 pos : TEXCOORD1; float3 n : TEXCOORD2; };
            V vert(A i) { V o; o.pos = TransformObjectToWorld(Swim(i.pos.xyz)); o.n = TransformObjectToWorldNormal(i.n); o.clip = TransformWorldToHClip(o.pos); o.uv = i.uv; return o; }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                clip(c.a - 0.35);
                float3 n = normalize(i.n), view = normalize(_WorldSpaceCameraPos - i.pos);
                if (!front) n = -n;
                float3 col = LitBy(i.pos, n, view, c.rgb, 0.38, 1, c.a < 0.9 ? 0.8 : 0);
                // Scales mirror what is around them.
                float3 r = reflect(-view, n);
                col += (i.pos.y > 0 ? SkyAt(normalize(float3(r.x, abs(r.y) + 0.05, r.z)), false) : SkyLight(r) * 0.25 * Sunken(i.pos)) * c.rgb * _Shine * 0.55 * step(0.9, c.a);
                return half4(InAir(col, i.pos), saturate((c.a - 0.35) * 6));
            }
            ENDHLSL
        }
        Pass
        {
            Name "Shadow" Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(A i) : SV_POSITION { return ShadowClip(TransformObjectToWorld(Swim(i.pos.xyz)), TransformObjectToWorldNormal(i.n)); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "Depth" Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(A i) : SV_POSITION { return TransformObjectToHClip(Swim(i.pos.xyz)); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
