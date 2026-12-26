// The land and the lake bed. Six materials lie in texture arrays, and each corner of the mesh says how much of each it has:
// needles, moss, gravel, mud in the colour, rock and bare earth in the second texture coordinate.
Shader "Fishing/Ground"
{
    Properties
    {
        _Albedo ("Colours", 2DArray) = "" {}
        _Normals ("Normals", 2DArray) = "" {}
        _Metres ("Metres that one tile covers", Float) = 2.4
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Common.hlsl"
        TEXTURE2D_ARRAY(_Albedo); SAMPLER(sampler_Albedo);
        TEXTURE2D_ARRAY(_Normals); SAMPLER(sampler_Normals);
        CBUFFER_START(UnityPerMaterial)
            float _Metres;
        CBUFFER_END
        struct A { float4 pos : POSITION; float3 n : NORMAL; float4 c : COLOR; float2 more : TEXCOORD0; };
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
            struct V { float4 clip : SV_POSITION; float3 pos : TEXCOORD0; float3 n : TEXCOORD1; float4 w : TEXCOORD2; float2 w2 : TEXCOORD3; };
            V vert(A i) { V o; o.pos = TransformObjectToWorld(i.pos.xyz); o.n = TransformObjectToWorldNormal(i.n); o.clip = TransformWorldToHClip(o.pos); o.w = i.c; o.w2 = i.more; return o; }

            void Add(float2 uv, float far, int layer, float w, inout float4 c, inout float3 n, inout float sum)
            {
                if (w < 0.01) return;
                float4 a = SAMPLE_TEXTURE2D_ARRAY(_Albedo, sampler_Albedo, uv, layer);
                // A second, larger tile hides the pattern in the distance.
                float4 b = SAMPLE_TEXTURE2D_ARRAY(_Albedo, sampler_Albedo, uv.yx * 0.173 + 0.37, layer);
                a = lerp(a, a * 0.4 + b * 0.6, far);
                float3 t = UnpackNormal(SAMPLE_TEXTURE2D_ARRAY(_Normals, sampler_Normals, uv, layer));
                // Higher parts of one material come through the lower parts of the next.
                float k = w * (0.25 + dot(a.rgb, float3(0.5, 1, 0.5))); k *= k;
                c += a * k; n += t * k; sum += k;
            }
            half4 frag(V i) : SV_Target
            {
                float3 view = _WorldSpaceCameraPos - i.pos; float dist = length(view); view /= dist;
                float far = smoothstep(6, 40, dist); float3 n = normalize(i.n);
                float2 uv = i.pos.xz / _Metres; float4 c = 0; float3 t = 0; float sum = 1e-5;
                Add(uv, far, 0, i.w.r, c, t, sum); Add(uv, far, 1, i.w.g, c, t, sum); Add(uv * 1.3, far, 2, i.w.b, c, t, sum); Add(uv, far, 3, i.w.a, c, t, sum); Add(uv, far, 5, i.w2.y, c, t, sum);
                if (i.w2.x > 0.01)
                {
                    // Rock is laid on from the sides as well, so that steep faces are not smeared.
                    float2 side = abs(n.x) > abs(n.z) ? i.pos.zy : i.pos.xy;
                    float steep = smoothstep(0.75, 0.5, n.y);
                    Add(uv * 0.5, far, 4, i.w2.x * (1 - steep), c, t, sum); Add(side / _Metres * 0.5, far, 4, i.w2.x * steep, c, t, sum);
                }
                // Fir needles are darker and redder than the leaves of the scan, and moss creeps over them.
                c /= sum; float floor = saturate(i.w.r * 1.2); float creep = smoothstep(0.50, 0.68, SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.pos.xz * 0.09).g) * floor; c.rgb *= lerp(1, float3(0.66, 0.58, 0.52), floor); c.rgb = lerp(c.rgb, dot(c.rgb, 0.34) * float3(0.82, 1.18, 0.34), creep * 0.7);
                c.rgb *= lerp(1, 0.74, saturate(i.w.b)); t = normalize(t / sum);
                n = normalize(n + float3(t.x, 0, t.y) * 0.9 * (1 - 0.6 * far));
                float patch = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.pos.xz * 0.021).r;
                c.rgb *= 0.72 + 0.56 * patch;
                // The bank is dark and shining where the water has reached it.
                float wet = max(_Air.w * 0.8, smoothstep(0.26 + 0.12 * patch, 0.06, i.pos.y));
                c.rgb *= lerp(1, 0.5, wet);
                if (i.pos.y < 0) c.rgb = lerp(c.rgb, c.rgb * float3(0.75, 0.9, 0.55) + float3(0.008, 0.012, 0.003), smoothstep(0, -0.8, i.pos.y) * (_FlowBox.z > 0 ? 0.4 : 1));
                if (i.pos.y < 0 && _FlowBox.z > 0) c.rgb *= lerp(1, 1.25, smoothstep(0, -0.15, i.pos.y));   // A river keeps its stones clean.
                // Beyond the reach of the shadows the forest still shades its floor, and ferns and shrubs cover it.
                float canopy = saturate((i.w.r + i.w.g) * 1.3) * smoothstep(50, 100, dist); float4 dapple = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.pos.xz * 0.11);
                c.rgb = lerp(c.rgb, float3(0.045, 0.066, 0.028) * (0.5 + dapple.g), canopy * 0.75);
                float3 col = LitBy(i.pos, n, view, c.rgb, lerp(0.93, 0.7, wet), 1, 0) * lerp(1, 0.30 + 0.75 * smoothstep(0.55, 0.8, dapple.r), canopy);
                return half4(InAir(col, i.pos), 1);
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
            float4 vert(A i) : SV_POSITION { return ShadowClip(TransformObjectToWorld(i.pos.xyz), TransformObjectToWorldNormal(i.n)); }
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
            float4 vert(A i) : SV_POSITION { return TransformObjectToHClip(i.pos.xyz); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
