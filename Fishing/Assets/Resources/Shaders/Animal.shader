// The coat of an animal: fur in fine streaks that lie the way it grows, with a few thin layers above it when it is near;
// feathers with their bars; wet eyes, claws and noses. The mesh brings the colours (see Mould.cs and Wildlife.cs).
Shader "Fishing/Animal"
{
    Properties
    {
        _Hair ("Grain of the fur", 3D) = "gray" {}
        _Shell ("Which layer of the fur, 0 for the skin and 1 for the tips", Range(0,1)) = 0
        _Fur ("Length of the fur in metres", Float) = 0.012
        _Wet ("How wet it is", Range(0,1)) = 0
        _Gone ("0 there, 1 not there", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        HLSLINCLUDE
        #include "Common.hlsl"
        TEXTURE3D(_Hair); SAMPLER(sampler_Hair);
        CBUFFER_START(UnityPerMaterial)
            float _Shell, _Fur, _Wet, _Gone;
        CBUFFER_END
        // more: smooth and wet as an eye, open to the sky, thin, and the kind: 0 fur, 1 a feather. A feather keeps in rest its place across and along, and which one it is.
        struct A { float4 pos : POSITION; float3 n : NORMAL; float4 flow : TANGENT; float4 c : COLOR; float3 rest : TEXCOORD0; float4 more : TEXCOORD1; float3 lie : TEXCOORD2; };
        float3 Out(A i) { float up = _Shell * _Fur * i.c.a * (1 - 0.75 * _Wet); return i.pos.xyz + i.n * up * 0.8 + i.flow.xyz * up * _Shell * 0.9; }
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
            struct V { float4 clip : SV_POSITION; float3 pos : TEXCOORD0; float3 n : TEXCOORD1; float3 flow : TEXCOORD2; float4 c : TEXCOORD3; float3 rest : TEXCOORD4; float4 more : TEXCOORD5; float3 lie : TEXCOORD6; };
            V vert(A i) { V o; o.pos = TransformObjectToWorld(Out(i)); o.n = TransformObjectToWorldNormal(i.n); o.flow = TransformObjectToWorldDir(i.flow.xyz); o.clip = TransformWorldToHClip(o.pos); o.c = i.c; o.rest = i.rest; o.more = i.more; o.lie = i.lie; return o; }
            float Hair(float3 p) { return SAMPLE_TEXTURE3D(_Hair, sampler_Hair, p).r; }

            // A feather: what is above its shaft and below, dark bars across it, pale edges.
            float3 Feather(V i, bool top, out float edge)
            {
                float across = i.rest.x, along = i.rest.y, kind = i.rest.z; float bar = smoothstep(0.35, 0.5, abs(frac(along * (kind < 2 ? 6.5 : 7.5) + 0.12 * abs(across)) - 0.5) * 2) * smoothstep(0.02, 0.2, along);
                float3 dark = float3(0.040, 0.027, 0.018), pale = float3(0.52, 0.49, 0.43); float3 c; edge = smoothstep(1.0, 0.82, abs(across));
                if (top) { c = dark * (1.15 + 0.35 * i.c.g); if (kind > 1.5) c = lerp(c, float3(0.20, 0.15, 0.10), bar * 0.75); c = lerp(c * 1.7, c, edge * smoothstep(1, 0.93, along)); }
                else if (kind > 1.5) { c = lerp(float3(0.10, 0.075, 0.055), pale, bar); c = lerp(c, dark * 1.6, smoothstep(0.80, 0.86, along) * smoothstep(0.99, 0.95, along)); }
                else if (kind > 0.5) { c = lerp(float3(0.12, 0.10, 0.085), pale * 0.72, bar * 0.8); c = lerp(c, dark * 2, smoothstep(0.78, 0.9, along) * 0.85); }                      // on the arm
                else { c = lerp(float3(0.17, 0.15, 0.13), pale, bar); c = lerp(c, dark * 1.5, smoothstep(lerp(0.86, 0.42, i.c.r), lerp(0.98, 0.62, i.c.r), along)); }                       // on the hand
                // The shaft.
                c = lerp(c, c * 0.55 + 0.02, smoothstep(0.10, 0.03, abs(across))); return c;
            }

            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                clip(Grain(i.clip.xy) - _Gone * 1.001 + 0.0005 * step(_Gone, 0));
                float3 view = normalize(_WorldSpaceCameraPos - i.pos), n = i.n / max(1e-3, length(i.n)), f = normalize(i.flow + 1e-4); float smooth_ = saturate(i.more.x), far = distance(_WorldSpaceCameraPos, i.pos), alpha = 1; float3 c = max(0, i.c.rgb); float rough = 0.78;
                if (i.more.w > 0.5) { float edge; c = Feather(i, front, edge); if (!front) n = -n; rough = 0.62; c *= 0.85 + 0.3 * Hair(float3(i.rest.x * 0.5, i.rest.y * 0.15 + i.rest.x * 0.3, i.c.b * 7)); }
                else
                {
                    if (dot(n, view) < 0) n = normalize(n + view * (0.02 - dot(n, view)));
                    // Streaks: the grain, smeared along the way the hair lies.
                    float3 p = i.rest * 9, along = normalize(i.lie + 1e-4); float s = 0; [unroll] for (int k = -3; k <= 3; k++) s += Hair(p + along * (k * 0.030)) * (4 - abs(k)); s /= 16;
                    float clump = Hair(i.rest * 1.7 + 0.31), patch_ = Hair(i.rest * 0.55 + 0.7), fur = saturate(i.c.a * 1.5) * (1 - smooth_);
                    if (_Shell > 0) { float strand = Hair(i.rest * 21); float cut = strand * 1.25 + (clump - 0.5) * 0.5 - _Shell * 0.95; clip(min(cut, i.c.a - 0.08)); alpha = saturate(cut * 5 + 0.35); }
                    float deep = lerp(0.70, 1.12, _Shell); c *= lerp(1, (0.55 + 0.95 * smoothstep(0.30, 0.70, s)) * (0.82 + 0.36 * patch_) * (_Shell > 0 ? deep : 0.96), fur);
                    float3 side = cross(n, f); n = normalize(n + side * (s - 0.5) * 1.5 * fur * saturate(1.6 - far * 0.05) + f * 0.18 * fur);
                    c = lerp(c, c * c * 1.2 + c * 0.42, _Wet * (1 - smooth_)); rough = lerp(lerp(0.80, 0.42, _Wet), 0.12, smooth_);
                }
                float3 col = LitBy(i.pos, n, view, c, rough, i.more.y, i.more.z * float3(1.5, 0.8, 0.55));
                // Hair against the light shines at its edge, wet hair and eyes mirror the sky.
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.pos), i.pos, half4(1, 1, 1, 1)); float rim = pow(1 - saturate(dot(n, view)), 3); float gloss = saturate(smooth_ + _Wet * 0.30);
                if (i.more.w < 0.5) col += c * (sun.color * sun.shadowAttenuation * pow(saturate(dot(-view, sun.direction)), 3) * 0.9 + SkyLight(n) * 0.35) * rim * i.more.y;
                float3 m = reflect(-view, n); m.y = abs(m.y) + 0.02; float edge2 = 0.03 + 0.6 * pow(1 - saturate(dot(n, view)), 5); if (gloss > 0.01 && i.pos.y > -0.02) { float3 h = normalize(sun.direction + view); col += gloss * (SkyAt(normalize(m), false) * edge2 + sun.color * sun.shadowAttenuation * pow(saturate(dot(n, h)), lerp(36, 900, smooth_)) * lerp(0.13, 3, smooth_ * smooth_ * smooth_)); }
                // At the edge of a thin thing, as a whisker, the numbers between its corners can go astray. One such point would shine as a star.
                return half4(InAir(min(max(col, 0), 24), i.pos), alpha);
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
            half4 frag(float4 p : SV_POSITION) : SV_Target { clip(0.999 - _Gone); return 0; }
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
            half4 frag(float4 p : SV_POSITION) : SV_Target { clip(Grain(p.xy) - _Gone * 1.001 + 0.0005 * step(_Gone, 0)); return p.z; }
            ENDHLSL
        }
    }
}
