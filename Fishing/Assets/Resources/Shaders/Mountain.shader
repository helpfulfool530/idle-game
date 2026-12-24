// The mountains around the lake. Their colours and slopes come from true heights: Tools/art/mountains.py.
Shader "Fishing/Mountain"
{
    Properties { _MainTex ("Forest, rock and snow", 2D) = "gray" {} _Slopes ("Which way the ground faces", 2D) = "gray" {} _Clear ("How much of the haze lies on them", Range(0,1)) = 0.5 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Common.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_Slopes); SAMPLER(sampler_Slopes);
            CBUFFER_START(UnityPerMaterial)
                float _Clear;
            CBUFFER_END
            struct V { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float3 pos : TEXCOORD1; };
            V vert(float4 p : POSITION, float2 uv : TEXCOORD0) { V o; o.pos = TransformObjectToWorld(p.xyz); o.clip = TransformWorldToHClip(o.pos); o.uv = uv; return o; }
            half4 frag(V i) : SV_Target
            {
                float3 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb, n = normalize(SAMPLE_TEXTURE2D(_Slopes, sampler_Slopes, i.uv).rgb * 2 - 1);
                // Single trees, streaks of rock and drifts of snow, finer than the picture holds.
                float2 q = float2(i.uv.x * 6.2831853 * length(i.pos.xz), i.pos.y); float g1 = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, q / float2(150, 330)).a, g2 = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, q / float2(47, 95) + 0.3).a; float woods = smoothstep(0.075, 0.035, c.r);
                c *= lerp(0.78 + 0.44 * g1, 0.30 + 1.0 * g1 * g1 + 0.75 * g2, woods);
                float white = saturate((c.r - 0.3) * 2.5); float nl = dot(n, _SunDir.xyz);
                // Snow throws light into its own shade.
                float3 light = GetMainLight().color * (saturate(nl) * 0.95 + white * 0.10) + SkyLight(n) * 1.15 + _GroundLight.rgb * 0.3;
                float3 eye = _WorldSpaceCameraPos; return half4(InAir(c * light, eye + (i.pos - eye) * _Clear), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Common.hlsl"
            float4 vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
