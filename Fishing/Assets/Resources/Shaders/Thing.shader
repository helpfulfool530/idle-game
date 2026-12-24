// Trees, plants, rocks, wood and tackle: anything with a colour map, drawn in crowds.
Shader "Fishing/Thing"
{
    Properties
    {
        _MainTex ("Colour, with its shape in alpha", 2D) = "white" {}
        [Normal] _BumpMap ("Normals", 2D) = "bump" {}
        _MaskTex ("Occlusion, roughness, metal", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Bump ("Strength of the normals", Float) = 1
        _Rough ("Roughness", Range(0,1)) = 0.85
        _Cut ("Alpha that is cut away", Range(0,1)) = 0
        _Thin ("Light through the leaves", Range(0,2)) = 0
        _Sway ("Leaning with the wind, for a metre of height", Float) = 0
        _Flutter ("Fluttering of leaves, metres", Float) = 0
        _Vary ("Difference in colour from one to the next", Range(0,1)) = 0.15
        _Fade ("Metres at which it has shrunk away, 0 for never", Float) = 0
        _Round ("Normals of a round crown", Range(0,1)) = 0
        _Fuller ("Fuller leaves with distance, 0 where the small pictures keep their cover", Range(0,1)) = 0.22
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
        Cull [_Cull]
        HLSLINCLUDE
        #include "Common.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_MaskTex); SAMPLER(sampler_MaskTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST, _Tint;
            float _Bump, _Rough, _Cut, _Thin, _Sway, _Flutter, _Vary, _Fade, _Round, _Fuller;
        CBUFFER_END
        struct A { float4 pos : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float3 pos : TEXCOORD1; float3 n : TEXCOORD2; float4 t : TEXCOORD3; float vary : TEXCOORD4; };

        void Place(A i, out float3 pos, out float3 n, out float3 foot)
        {
            foot = TransformObjectToWorld(float3(0, 0, 0));
            float3 p = i.pos.xyz;
            if (_Fade > 0) p *= 1 - smoothstep(_Fade * 0.7, _Fade, distance(foot, _WorldSpaceCameraPos));
            pos = TransformObjectToWorld(p); n = TransformObjectToWorldNormal(i.n);
            if (_Round > 0) n = normalize(lerp(n, normalize(pos - foot - float3(0, 0.35 * (pos.y - foot.y), 0) + float3(0, 0.3, 0)), _Round));
            if (_Sway + _Flutter > 0) pos = Blown(pos, foot, _Sway, _Flutter);
        }
        // Keeps leaves from thinning out with distance.
        float Alpha(float2 uv)
        {
            float a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a;
            float2 d = fwidth(uv * 1024); return a * (1 + saturate(log2(max(max(d.x, d.y), 1)) * _Fuller));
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
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); float3 foot;
                Place(i, o.pos, o.n, foot);
                o.t = float4(TransformObjectToWorldDir(i.t.xyz), i.t.w * GetOddNegativeScale());
                o.clip = TransformWorldToHClip(o.pos); o.uv = TRANSFORM_TEX(i.uv, _MainTex);
                o.vary = frac(sin(dot(floor(foot.xz * 10), float2(12.9898, 78.233))) * 43758.5453) - 0.5;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Tint; float a = 1;
                if (_Cut > 0) { a = saturate((Alpha(i.uv) - _Cut) / max(fwidth(c.a), 0.0001) + 0.5); clip(a - 0.02); }
                c.rgb *= 1 + _Vary * i.vary * float3(1.5, 1, 0.6);
                float3 n = normalize(i.n), view = normalize(_WorldSpaceCameraPos - i.pos);
                if (_Bump > 0) { float3 t = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _Bump); n = BumpFrom(t, n, float4(normalize(i.t.xyz + 1e-5), i.t.w)); }
                float3 mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, i.uv).rgb;
                float wet = _Air.w * saturate(n.y + 0.4);
                float3 col = LitBy(i.pos, n, view, c.rgb * (1 - 0.3 * wet), _Rough * mask.g * (1 - 0.5 * wet), mask.r, _Thin);
                return half4(InAir(col, i.pos), a);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Shadow" Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct S { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };
            S vert(A i) { S o; UNITY_SETUP_INSTANCE_ID(i); float3 p, n, f; Place(i, p, n, f); o.clip = ShadowClip(p, n); o.uv = TRANSFORM_TEX(i.uv, _MainTex); return o; }
            half4 frag(S i) : SV_Target { if (_Cut > 0) clip(Alpha(i.uv) - _Cut); return 0; }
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
            struct S { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };
            S vert(A i) { S o; UNITY_SETUP_INSTANCE_ID(i); float3 p, n, f; Place(i, p, n, f); o.clip = TransformWorldToHClip(p); o.uv = TRANSFORM_TEX(i.uv, _MainTex); return o; }
            half4 frag(S i) : SV_Target { if (_Cut > 0) clip(Alpha(i.uv) - _Cut); return i.clip.z; }
            ENDHLSL
        }
    }
}
