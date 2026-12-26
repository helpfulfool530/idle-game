// Trees too far away to be shapes: each is one picture that turns to the eye, lit as if it were round.
// A vertex lies at the foot of its tree. The second coordinates say where it belongs: metres to the side, metres up, a
// number of its own, and how open the tree stands (1 at the water's edge, 0 deep in the forest).
Shader "Fishing/Tree"
{
    Properties { _MainTex ("Sheet of trees", 2D) = "white" {} _Tint ("Tint", Color) = (1,1,1,1) _From ("Metres from which the pictures stand in, 0 for always", Float) = 0 _Low ("Low plants, not trees", Range(0,1)) = 0 _Clear ("How much of the haze lies on them", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        HLSLINCLUDE
        #include "Common.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST, _MainTex_TexelSize, _Tint; float _From, _Low, _Clear;
        CBUFFER_END
        struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; float4 at : TEXCOORD1; float2 rel : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
        void Stand(A i, out float3 pos, out float3 right, out float3 foot, out float own)
        {
            foot = TransformObjectToWorld(i.pos.xyz); float3 to = _WorldSpaceCameraPos - foot; to.y = 0; to = normalize(to + float3(1e-4, 0, 0)); right = float3(-to.z, 0, to.x);
            float2 size = float2(length(float3(UNITY_MATRIX_M[0][0], UNITY_MATRIX_M[1][0], UNITY_MATRIX_M[2][0])), length(float3(UNITY_MATRIX_M[0][1], UNITY_MATRIX_M[1][1], UNITY_MATRIX_M[2][1])));
            own = frac(sin(dot(floor(foot.xz * 10), float2(12.9898, 78.233))) * 43758.5453); float flip = own > 0.5 ? 1 : -1;
            pos = foot + right * (i.at.x * size.x * flip) + float3(0, i.at.y * size.y, 0);
            if (_From > 0 && distance(foot.xz, _WorldSpaceCameraPos.xz) < _From * 0.96) pos = foot;
            // The tops sway a little.
            float up = i.rel.y; pos.xz += _WindNow.xy * up * up * _WindNow.z * 0.35 * (0.6 + 0.4 * sin(_WindNow.w * 0.9 + own * 40));
        }
        float Alpha(float2 uv) { float a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a; float2 d = fwidth(uv * _MainTex_TexelSize.zw); return a * (1 + saturate(log2(max(max(d.x, d.y), 1)) * 0.25) * 0.9); }
        void Leave(float3 foot, float2 pixel) { if (_From > 0) clip(Handed(foot, _From) - Grain(pixel) - 0.001); }
        ENDHLSL
        Pass
        {
            Name "Lit" Tags { "LightMode"="UniversalForward" }
            AlphaToMask On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct V { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float3 pos : TEXCOORD1; float3 right : TEXCOORD2; float4 rel : TEXCOORD3; float3 foot : TEXCOORD4; };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); float own; Stand(i, o.pos, o.right, o.foot, own); o.clip = TransformWorldToHClip(o.pos); o.uv = i.uv; o.rel = float4(i.rel.x * (own > 0.5 ? 1 : -1), i.rel.y, own, i.at.w); return o; }
            half4 frag(V i) : SV_Target
            {
                Leave(i.foot, i.clip.xy); float a = Alpha(i.uv); a = saturate((a - 0.42) / max(fwidth(a), 0.0001) + 0.5); clip(a - 0.02);
                float3 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb * _Tint.rgb; float own = i.rel.z, own2 = frac(own * 57.3);
                // Some are darker, some bluer, some a little yellow.
                c *= lerp(0.60, 1.0, own) * lerp(float3(1.14, 1.05, 0.72), float3(0.92, 1, 0.98), own2);
                float3 view = _WorldSpaceCameraPos - i.pos; view = normalize(view); float3 to = normalize(float3(view.x, 0, view.z)); float s = i.rel.x, up = i.rel.y;
                float3 n = normalize(i.right * s * 1.05 + to * 0.55 + float3(0, 0.30, 0));
                // Only the crowns stand in the light, the lower branches in the shade of the neighbours. At the water's edge light reaches further down.
                float open = lerp(smoothstep(lerp(0.30, -0.25, i.rel.w), lerp(0.95, 0.45, i.rel.w), up + 0.18 * (own2 - 0.5)), i.rel.w * (0.45 + 0.55 * up), _Low); float inner = 1 - 0.45 * saturate(1 - abs(s) * 1.6) * (1 - up);
                float nl = dot(n, _SunDir.xyz); float3 sun = GetMainLight().color * CloudShade(i.foot);
                float3 col = c * sun * (saturate(nl * 0.85 + 0.15) * 0.9) * lerp(0.10, 1, open) * inner;
                col += c * float3(1.1, 1.15, 0.5) * sun * pow(saturate(dot(-view, _SunDir.xyz)), 5) * 0.55 * open * smoothstep(0.1, 0.8, abs(s) + up * 0.4);
                col += c * (SkyLight(n) * 1.2 + _GroundLight.rgb * 0.35) * lerp(0.34, 1, open) * inner;
                return half4(InAir(col, _WorldSpaceCameraPos + (i.pos - _WorldSpaceCameraPos) * _Clear), a);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Depth" Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct S { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float3 foot : TEXCOORD1; };
            S vert(A i) { S o; UNITY_SETUP_INSTANCE_ID(i); float3 p, r; float own; Stand(i, p, r, o.foot, own); o.clip = TransformWorldToHClip(p); o.uv = i.uv; return o; }
            half4 frag(S i) : SV_Target { Leave(i.foot, i.clip.xy); clip(Alpha(i.uv) - 0.42); return i.clip.z; }
            ENDHLSL
        }
    }
}
