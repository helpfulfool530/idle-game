// The skin of the player's own arms, seen from a hand's breadth away: light that goes in and comes out again reddened a little further on, and the faint double shine of skin.
Shader "Fishing/Skin"
{
    Properties
    {
        _MainTex ("Colour", 2D) = "grey" {}
        [Normal] _BumpMap ("Relief", 2D) = "bump" {}
        _MaskTex ("Shelter, roughness, thinness", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Rough ("Roughness", Range(0,1)) = 1
        _Soft ("How far light spreads under the skin", Range(0,1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Common.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_MaskTex); SAMPLER(sampler_MaskTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST, _Tint; float _Rough, _Soft;
        CBUFFER_END
        struct A { float4 pos : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 uv : TEXCOORD0; };
        // One lobe of shine: how the light of one side comes back to the eye from a surface of this roughness.
        float Shine(float nh, float nl, float nv, float vh, float rough)
        {
            float a = rough * rough, a2 = a * a, d = nh * nh * (a2 - 1) + 1, k = a * 0.5 + 0.0001;
            return a2 / (3.14159 * d * d) * (0.028 + 0.972 * pow(1 - vh, 5)) / (4 * lerp(k, 1, nl) * lerp(k, 1, nv)) * nl;
        }
        ENDHLSL

        Pass
        {
            Name "Lit" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            struct V { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float3 pos : TEXCOORD1; float3 n : TEXCOORD2; float4 t : TEXCOORD3; };
            V vert(A i) { V o; o.pos = TransformObjectToWorld(i.pos.xyz); o.n = TransformObjectToWorldNormal(i.n); o.t = float4(TransformObjectToWorldDir(i.t.xyz), i.t.w * GetOddNegativeScale()); o.clip = TransformWorldToHClip(o.pos); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                float3 albedo = (SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Tint).rgb, mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, i.uv).rgb;
                float3 smooth = normalize(i.n), view = normalize(_WorldSpaceCameraPos - i.pos), t = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), 1); float4 along = float4(normalize(i.t.xyz + 1e-5), i.t.w);
                float3 n = BumpFrom(t, smooth, along), blur = normalize(lerp(smooth, n, 0.35));
                float wet = _Air.w * saturate(smooth.y + 0.4), rough = saturate(_Rough * mask.g * (1 - 0.45 * wet)); albedo *= 1 - 0.18 * wet;
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.pos), i.pos, half4(1, 1, 1, 1)); float3 water = Sunken(i.pos), light = sun.color * CloudShade(i.pos) * water; float open = sun.shadowAttenuation;
                // Red light goes furthest under the skin, so it bends furthest round into the shade, and the relief shows least in it.
                float3 spread = float3(0.17, 0.09, 0.06) * _Soft * 2, facing = float3(dot(lerp(n, blur, 0.75), sun.direction), dot(lerp(n, blur, 0.35), sun.direction), dot(n, sun.direction));
                float3 lit = saturate((facing + spread) / (1 + spread)); lit = lit * lit * (3 - 2 * lit) * 0.35 + lit * 0.65; float3 shade = lerp(open, pow(max(open, 0.0001), float3(0.88, 0.98, 1)), _Soft);
                float3 c = albedo * light * lit * shade;
                // Where it is thin, at the webs and the edges of fingers, the sun behind it glows through.
                c += albedo * float3(1, 0.28, 0.14) * light * saturate(dot(-smooth, sun.direction) * 0.7 + 0.3) * (1 - mask.b) * 0.35 * open;
                float3 h = normalize(sun.direction + view); float nl = saturate(dot(n, sun.direction)), nh = saturate(dot(n, h)), nv = saturate(dot(n, view)), vh = saturate(dot(view, h));
                c += light * open * (0.75 * Shine(nh, nl, nv, vh, rough) + 0.25 * Shine(nh, nl, nv, vh, rough * 0.62)) * 3.14159 * 0.55 * mask.r;
                float3 around = SkyLight(blur) * 1.2 + _GroundLight.rgb * 0.35; around = lerp(around, dot(around, float3(0.3, 0.5, 0.2)), 0.15);
                // In folds the light goes to and fro between skin and skin, and is redder each time.
                float3 deep = pow(max(mask.r, 0.02), float3(0.72, 1.06, 1.16)); c += albedo * around * deep * lerp(1, 0.55 + 0.45 * water, step(i.pos.y, 0));
                float3 r = reflect(-view, n); c += SkyLight(r) * (0.022 + 0.30 * pow(1 - nv, 5) * (1 - rough)) * (1.1 - rough) * mask.r * 1.3;
                c += albedo * Lamp(i.pos, n, 0.2) * mask.r;
                return half4(InAir(c, i.pos), 1);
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
            float4 vert(A i) : SV_POSITION { return ShadowClip(TransformObjectToWorld(i.pos.xyz), TransformObjectToWorldNormal(i.n)); }
            half4 frag() : SV_Target { return 0; }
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
            float4 vert(A i) : SV_POSITION { return TransformObjectToHClip(i.pos.xyz); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
