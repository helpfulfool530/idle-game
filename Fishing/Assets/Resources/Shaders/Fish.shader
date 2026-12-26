// A swimming fish. The mesh lies along z, head at +0.5 and tail at -0.5, and the shader bends it.
Shader "Fishing/Fish"
{
    Properties
    {
        _MainTex ("Skin, with fins cut out by alpha", 2D) = "white" {}
        _BumpMap ("Scales: slopes toward the head and the back in red and green, silver in blue", 2D) = "gray" {}
        _Bump ("Strength of the scales, 0 without that picture", Float) = 0
        _Beat ("Phase of the tail, how wide it beats, the bend of a turn, how far the gills open", Vector) = (0,0.06,0,0)
        _Own ("This one: how fat, how light, how warm, a number of its own", Vector) = (1,1,0,0)
        _Shine ("Shine", Range(0,2)) = 1
        _Held ("In the hands: up to where they hold it still, toward the tail; 1 when it swims", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        HLSLINCLUDE
        #include "Common.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST, _MainTex_TexelSize, _Beat, _Own; float _Shine, _Bump, _Held;
        CBUFFER_END
        struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 more : TEXCOORD1; float3 fold : TEXCOORD2; };   // more: fin, eye, gill cover (and its side), lower jaw; fold: the way of the fins under the belly when hands press them flat
        float3 Swim(float3 p, float4 more, float3 fold)
        {
            if (_Held < 0.9) p += fold;
            // The belly and the back are what gets fat, the head and the tail hardly. FishBody.Fat in FishView.cs does the same.
            float fat = 1 + (_Own.x - 1) * lerp(0.30, 1.25, smoothstep(-0.38, -0.12, p.z) * smoothstep(0.42, 0.16, p.z));
            p.x *= fat; p.y *= p.y < 0 ? 1 + (fat - 1) * 1.35 : fat;
            float breath = _Beat.w * (0.5 + 0.5 * sin(_WindNow.w * 2.4 + _Own.w * 40)); p.x += more.z * (0.0015 + 0.0085 * breath); p.y -= more.w * 0.013 * breath; p.z -= abs(more.w) * 0.003 * breath;
            float back = saturate(0.35 - p.z);
            p.x += (sin(_Beat.x + p.z * 5.5) * _Beat.y * back * back * 1.6 + _Beat.z * back * back) * (_Held < 0.9 ? smoothstep(_Held, _Held - 0.16, p.z) : 1);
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
            struct V { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float3 pos : TEXCOORD1; float3 n : TEXCOORD2; float2 kind : TEXCOORD3; float side : TEXCOORD4; };
            V vert(A i) { V o; o.pos = TransformObjectToWorld(Swim(i.pos.xyz, i.more, i.fold)); o.n = TransformObjectToWorldNormal(i.n); o.clip = TransformWorldToHClip(o.pos); o.uv = i.uv; o.kind = i.more.xy; o.side = i.pos.x; return o; }
            // Old scratches: a few short lines on one flank, of some fish only.
            float Scars(float2 uv, float side)
            {
                float own = _Own.w, all = 0; if (own < 0.45) return 0; float2 shape = float2(1, _MainTex_TexelSize.x / _MainTex_TexelSize.y);
                for (int k = 0; k < 3; k++)
                {
                    float4 r = frac(own * float4(91.7, 57.3, 133.1, 211.9) + k * float4(0.37, 0.61, 0.23, 0.83)); if ((r.w > 0.5) != (side > 0) || r.w > own * 1.2) continue;
                    float2 at = float2(lerp(0.24, 0.66, r.x), lerp(0.42, 0.62, r.y)), way = float2(cos((r.z - 0.5) * 2.2), sin((r.z - 0.5) * 2.2)); float2 d = (uv - at) * shape; float along = clamp(dot(d, way), 0, 0.02 + 0.045 * r.w);
                    float far = length(d - way * along) + 0.0016 * (SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, uv * 9, 0).a - 0.5); all = max(all, smoothstep(0.0034, 0.0012, far));
                }
                return all;
            }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                clip(c.a - 0.35);
                float3 n = normalize(i.n), view = normalize(_WorldSpaceCameraPos - i.pos), ahead = normalize(TransformObjectToWorldDir(float3(0, 0, 1))), up = normalize(TransformObjectToWorldDir(float3(0, 1, 0)));
                if (!front) n = -n;
                float eye = i.kind.y, silver = 0.55, fin = (_Bump > 0 ? i.kind.x : max(i.kind.x, step(c.a, 0.9))) * (1 - eye); float3 film = n;
                if (_Bump > 0)
                {
                    float3 b = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv).rgb; float2 s = (b.rg - 0.5) * 2 * _Bump * (1 - eye);
                    n = normalize(n + ahead * s.x + up * s.y); film = normalize(film + (ahead * s.x + up * s.y) * 0.22);
                    silver = b.b * (1 - 0.7 * i.kind.x) * (1 - eye);
                }
                // This one is a little lighter or darker, warmer or colder than the next, and may carry scars.
                float scar = Scars(i.uv, i.side) * (1 - fin) * (1 - eye); float3 tone = _Own.y * float3(1 + _Own.z, 1, 1 - _Own.z); c.rgb = lerp(c.rgb * lerp(tone, 1, eye), float3(0.42, 0.33, 0.29), scar * 0.55); silver *= 1 - scar;
                float air = step(0, i.pos.y);
                float3 col = LitBy(i.pos, n, view, c.rgb, 0.40, 1, fin * float3(1.5, 1.25, 0.85));
                // Light from behind shines through the skin between the rays of the fins.
                col += c.rgb * fin * SkyLight(-n) * 0.55;
                // Scales mirror what is around them.
                float3 r = reflect(-view, n);
                col += (air > 0 ? SkyAt(normalize(float3(r.x, abs(r.y) + 0.05, r.z)), false) : SkyLight(r) * 0.25 * Sunken(i.pos)) * c.rgb * silver * (1 - 0.8 * fin) * _Shine;
                if (air > 0)
                {
                    // Out of the water a film of it lies over everything, smoother than the scales, and the eye is wetter still.
                    float2 q = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.uv * float2(5, 2.4)).ga - 0.5; film = normalize(film + (ahead * q.x + up * q.y) * 0.30 * (1 - eye));
                    // What points down mirrors hands and dark water, not the sky.
                    float3 m = reflect(-view, film); float edge = pow(1 - saturate(dot(film, view)), 5), coat = (0.028 + 0.42 * edge) * (1 - 0.5 * fin) * lerp(0.10, 1, smoothstep(-0.30, 0.12, m.y)); m.y = abs(m.y) + 0.02;
                    Light sun = GetMainLight(TransformWorldToShadowCoord(i.pos), i.pos, half4(1, 1, 1, 1)); float3 h = normalize(sun.direction + view); float nh = saturate(dot(film, h)), sharp = lerp(420, 1400, eye);
                    col += (SkyAt(normalize(m), false) * coat + sun.color * sun.shadowAttenuation * saturate(dot(film, sun.direction) * 4) * pow(nh, sharp) * (0.55 + eye)) * _Shine;
                    // The wet lamp of the sky in the eye.
                    col += eye * SkyLight(float3(0, 1, 0)) * smoothstep(0.90, 0.965, dot(film, normalize(view + float3(0, 0.75, 0)))) * 0.35;
                }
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
            float4 vert(A i) : SV_POSITION { return ShadowClip(TransformObjectToWorld(Swim(i.pos.xyz, i.more, i.fold)), TransformObjectToWorldNormal(i.n)); }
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
            float4 vert(A i) : SV_POSITION { return TransformObjectToHClip(Swim(i.pos.xyz, i.more, i.fold)); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
