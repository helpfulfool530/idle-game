Shader "Fishing/Water"
{
    Properties { _Mirror ("Reflection", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-50" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Lit" Tags { "LightMode"="UniversalForward" }
            ZWrite On Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Common.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            TEXTURE2D(_Mirror); SAMPLER(sampler_Mirror);
            // Rings from floats, feet and fish: xy place, z seconds since, w strength. Above 1 they do not grow steeper, but wider, and last longer.
            float4 _Rings[24]; int _RingCount;
            // Where floats stand in the water.
            float4 _Floats[4]; int _FloatCount;
            // The way of a swimming animal, the newest point first: xy place, z seconds since, w strength. And the box around it: xy its middle, zw half its size.
            float4 _Trail[16], _TrailBox; int _TrailCount;

            struct V { float4 clip : SV_POSITION; float3 pos : TEXCOORD0; float4 screen : TEXCOORD1; };
            V vert(float4 p : POSITION)
            {
                V o; o.pos = TransformObjectToWorld(p.xyz); o.clip = TransformWorldToHClip(o.pos); o.screen = ComputeScreenPos(o.clip); return o;
            }

            float2 Slope(float2 p, float far, out float churned)
            {
                churned = 0;
                float t = _WindNow.w; float2 w = _WindNow.xy; float s = _WindNow.z;
                // Calm streaks lie between the ruffled water.
                float ruffled = smoothstep(0.32, 0.72, SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p * 0.006 + w * t * 0.002).r + s * 0.55 - 0.12);
                float2 a = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, p * 0.045 + w * t * 0.012).xy * 2 - 1;
                float2 b = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, p.yx * 0.17 + float2(w.y, w.x) * t * 0.035).yx * 2 - 1;
                float2 c = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, p * 0.61 + w * t * 0.11).xy * 2 - 1;
                float2 n = (a * 0.045 + b * 0.07 * ruffled + c * 0.055 * ruffled * (1 - far)) * (0.10 + 1.35 * s);
                n += _Air.w * (SAMPLE_TEXTURE2D(_Waves, sampler_Waves, p * 1.9 + frac(floor(t * 14) * float2(0.37, 0.71))).xy * 2 - 1) * 0.06 * (1 - far);
                for (int i = 0; i < _RingCount; i++)
                {
                    float2 d = p - _Rings[i].xy; float k = max(1, _Rings[i].w), r = length(d) / k, front = _Rings[i].z * 0.42;
                    if (r > front + 0.4) continue;
                    float ring = sin((r - front) * 21) * exp(-abs(r - front) * 3.2) * exp(-_Rings[i].z * 0.9 / k) / (1 + r * 0.7);
                    n += d / max(r * k, 0.02) * ring * min(1, _Rings[i].w) * 0.35;
                }
                // Two waves run away from the way of a swimmer to both sides, so that behind it they open like a V.
                if (_TrailCount > 1 && all(abs(p - _TrailBox.xy) < _TrailBox.zw))
                {
                    float least = 1e6, age = 0, much = 0; float2 off = 0;
                    for (int j = 0; j < _TrailCount - 1; j++)
                    {
                        float2 a1 = _Trail[j].xy, ab = _Trail[j + 1].xy - a1; float h = saturate(dot(p - a1, ab) / max(dot(ab, ab), 1e-5)); float2 q = p - a1 - ab * h; float q2 = dot(q, q);
                        if (q2 < least) { least = q2; age = lerp(_Trail[j].z, _Trail[j + 1].z, h); much = lerp(_Trail[j].w, _Trail[j + 1].w, h); off = q; }
                    }
                    float away = sqrt(least), front2 = 0.06 + age * 0.40, w2 = away - front2;
                    float wave = sin(w2 * 17 + 0.6) * exp(-abs(w2) * (w2 > 0 ? 9 : 3.6)) * exp(-age * 0.42);
                    // The water between them is stirred in small, so that no large smooth piece of it mirrors the sun.
                    float2 fine = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, p * 1.3 + age * 0.05).xy * 2 - 1; float inside = smoothstep(0.1, -0.15, w2) * exp(-age * 0.7); churned = saturate((abs(wave) + inside) * 2) * much;
                    n += (off / max(away, 0.03) * wave * 0.20 * (0.75 + 0.5 * fine.x) + fine * 0.10 * (abs(wave) + inside)) * much;
                }
                return n;
            }

            // Ripples move a mirror picture the less the nearer the mirrored thing is to the water. The picture knows nothing of that, so close to a float the shift is held to a part of the way to it.
            float2 Held(float2 shift, float2 uv)
            {
                float2 wide = float2(_ScreenParams.x / _ScreenParams.y, 1);
                for (int i = 0; i < _FloatCount; i++)
                {
                    float4 s = ComputeScreenPos(TransformWorldToHClip(float3(_Floats[i].x, 0, _Floats[i].y)));
                    if (s.w > 0) shift *= min(1, 0.25 * length((uv - s.xy / s.w) * wide) / max(1e-5, length(shift * wide)));
                }
                return shift;
            }

            half4 frag(V i) : SV_Target
            {
                float3 toEye = _WorldSpaceCameraPos - i.pos; float dist = length(toEye); float3 view = toEye / dist;
                float far = smoothstep(15, 90, dist);
                float churned; float2 slope = Slope(i.pos.xz, far, churned);
                float3 n = normalize(float3(slope.x, 1, slope.y));
                float2 uv = i.screen.xy / i.screen.w; float here = i.screen.w;

                // What lies below, bent by the surface and dimmed by the water on the way.
                float2 bent = uv + Held(slope * 0.35 / max(1, here * 0.35), uv);
                float eye = LinearEyeDepth(SampleSceneDepth(bent), _ZBufferParams);
                if (eye < here) { bent = uv; eye = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }
                float path = max(0, eye - here) * dist / here * _Murk;
                float3 below = SampleSceneColor(bent) * exp(-path * float3(0.34, 0.135, 0.17));
                float3 sunny = GetMainLight(TransformWorldToShadowCoord(i.pos), i.pos, half4(1, 1, 1, 1)).color;
                float3 glow = (SkyLight(float3(0, 1, 0)) * 0.8 + sunny * 0.35 * saturate(_SunDir.y)) * float3(0.018, 0.046, 0.030);
                below += glow * (1 - exp(-path * 0.5));
                below += Lamp(i.pos, float3(0, 1, 0), 1) * float3(0.02, 0.05, 0.04) * (1 - exp(-path * 0.5));

                float3 up = float3(slope.x * 0.6, 1, slope.y * 0.6);
                float fresnel = 0.02 + 0.98 * pow(1 - saturate(dot(normalize(up), view)), 5);
                // The mirror picture was taken left for right.
                float2 shift = Held(slope * (0.5 + 0.6 * far), uv); float2 m = float2(1 - uv.x - shift.x, uv.y + shift.y);
                float3 above = SAMPLE_TEXTURE2D(_Mirror, sampler_Mirror, 1 - abs(1 - abs(m))).rgb;   // Beyond its edge the picture goes on turned over, instead of in streaks.

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.pos), i.pos, half4(1, 1, 1, 1));
                float3 h = normalize(sun.direction + view);
                float3 glint = sun.color * sun.shadowAttenuation * pow(saturate(dot(n, h)), 900) * 26 * (1 - _Clouds.x * 0.8) * (1 - 0.8 * churned);
                glint += _LampLight.rgb * pow(saturate(dot(n, normalize(normalize(_LampPos.xyz - i.pos) + view))), 400) * 0.4;

                float3 c = lerp(below, above, fresnel) + glint * (0.05 + fresnel);
                // The edge fades into the bank.
                c = lerp(SampleSceneColor(uv), InAir(c, i.pos), saturate(path * 9));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
