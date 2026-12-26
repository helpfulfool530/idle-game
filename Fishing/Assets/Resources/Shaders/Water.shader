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
            // The ways of a swimming animal and of two boats, sixteen points each, the newest first: xy place, z seconds since, w strength. The box around each: xy its middle, zw half its size.
            float4 _Trail[64], _TrailBox[4], _TrailCount;
            // The boats: x and z of the middle, the bearing of the bow, metres above the calm water. And the sine and cosine of roll and pitch.
            float4 _Hulls[4], _Tilts[4]; int _HullCount;

            // Half the width of a hull where the water meets it: the lines of Core/Boat.cs. Below 0 where the water passes under it.
            float Half(float z, float y)
            {
                float t = saturate(z / 3.9 + 0.5), a = max(0, (0.42 - t) / 0.42), b = max(0, (t - 0.42) / 0.58), c = max(0, (t - 0.78) / 0.22), d = max(0, (0.25 - t) / 0.25);
                float rail = 0.37 + 0.19 * b * b + 0.06 * a * a, keel = -0.17 + 0.62 * pow(c, 2.6) + 0.09 * d * d, q = (rail - y) / (rail - keel);
                return q >= 1 ? -0.05 : 0.71 * (1 - 0.27 * a * a - pow(b, 2.5)) * (1 - 0.16 * saturate(q)) * pow(1 - pow(saturate(q), 2.4), 0.55);
            }
            // Metres from the nearest hull, below 0 inside of it.
            float Beside(float2 p)
            {
                float least = 9;
                for (int i = 0; i < _HullCount; i++)
                {
                    float2 d = p - _Hulls[i].xy; if (dot(d, d) > 9) continue; float s, c; sincos(_Hulls[i].z, s, c); float4 k = _Tilts[i];
                    float x = d.x * c - d.y * s, z = d.x * s + d.y * c, y = -_Hulls[i].w, y1 = y * k.w - z * k.z; z = z * k.w + y * k.z; float x1 = x * k.y - y1 * k.x; y = y1 * k.y + x * k.x;
                    least = min(least, max(abs(x1) - Half(clamp(z, -1.94, 1.94), y), abs(z + 0.01) - 1.945));
                }
                return least;
            }

            // The current of a river: xy metres a second, z how white the water is, w how deep. The box: xy the corner, zw one over the size, or nothing at a lake.
            TEXTURE2D(_Flow); SAMPLER(sampler_Flow);
            float4 Flow(float2 p) { float2 uv = (p - _FlowBox.xy) * _FlowBox.zw; return SAMPLE_TEXTURE2D_LOD(_Flow, sampler_Flow, float2(uv.x, uv.y), 0); }
            // Ripples that go with the water. Two layers take turns: each is carried along for a while, and fades out before it is torn apart.
            void Carried(float2 p, float2 v, out float2 one, out float2 two, out float k)
            {
                const float turn = 2.4; float t = _WindNow.w / turn + SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, p * 0.021, 0).g * 2; float a = frac(t), b = frac(t + 0.5);
                one = p - v * (a - 0.5) * turn + floor(t) * float2(0.37, 0.61); two = p - v * (b - 0.5) * turn + floor(t + 0.5) * float2(0.23, 0.79) + 0.5; k = abs(1 - 2 * a);
            }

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
                // In wind small steep waves cover the water. Far away they are only a roughness, near the eye one sees each of them. Two tiles that never meet the same way hide that they repeat.
                float brisk = s * s * ruffled * pow(1 - far, 3); if (brisk > 0.01)
                {
                    float2 q = float2(p.x * 0.84 - p.y * 0.54, p.x * 0.54 + p.y * 0.84), v = float2(w.x * 0.84 - w.y * 0.54, w.x * 0.54 + w.y * 0.84);
                    float2 d = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, q * 0.93 + v * t * 0.19).xy * 2 - 1, e = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, p.yx * 1.71 + w.yx * t * 0.31).yx * 2 - 1;
                    d = float2(d.x * 0.84 + d.y * 0.54, d.y * 0.84 - d.x * 0.54); n += (c * 0.08 + d * 0.24 + e * 0.18) * brisk;
                }
                n += _Air.w * (SAMPLE_TEXTURE2D(_Waves, sampler_Waves, p * 1.9 + frac(floor(t * 14) * float2(0.37, 0.71))).xy * 2 - 1) * 0.06 * (1 - far);
                if (_FlowBox.z > 0)
                {
                    float4 f = Flow(p); float v = length(f.xy), much = saturate(v * 0.9), near = 1 - 0.75 * far; float2 one, two; float k; Carried(p, f.xy, one, two, k);
                    float2 wide = lerp(SAMPLE_TEXTURE2D(_Waves, sampler_Waves, one * 0.19).xy, SAMPLE_TEXTURE2D(_Waves, sampler_Waves, two * 0.19).xy, k) * 2 - 1, fine = lerp(SAMPLE_TEXTURE2D(_Waves, sampler_Waves, one * 0.71).xy, SAMPLE_TEXTURE2D(_Waves, sampler_Waves, two * 0.71).xy, k) * 2 - 1;
                    // Waves that stand where the bed makes them, while the water runs through.
                    float2 stands = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, p * 0.13 + 0.02 * sin(t * 1.7 + p.yx)).xy * 2 - 1;
                    n += (wide * (0.04 + 0.11 * much) + fine * (0.02 + 0.08 * much) + stands * (0.05 * much + 0.45 * f.z)) * near; churned = max(churned, f.z);
                }
                for (int i = 0; i < _RingCount; i++)
                {
                    float2 d = p - _Rings[i].xy; float k = max(1, _Rings[i].w), r = length(d) / k, front = _Rings[i].z * 0.42;
                    if (r > front + 0.4) continue;
                    float ring = sin((r - front) * 21) * exp(-abs(r - front) * 3.2) * exp(-_Rings[i].z * 0.9 / k) / (1 + r * 0.7);
                    n += d / max(r * k, 0.02) * ring * min(1, _Rings[i].w) * 0.35;
                }
                // Two waves run away from the way of a swimmer to both sides, so that behind it they open like a V.
                for (int k = 0; k < 4; k++) if (_TrailCount[k] > 1 && all(abs(p - _TrailBox[k].xy) < _TrailBox[k].zw))
                {
                    bool boat = k == 1 || k == 2; float least = 1e6, age = 0, much = 0; float2 off = 0; int last = k * 16 + (int)_TrailCount[k] - 1;
                    for (int j = k * 16; j < last; j++)
                    {
                        float2 a1 = _Trail[j].xy, ab = _Trail[j + 1].xy - a1; float h = saturate(dot(p - a1, ab) / max(dot(ab, ab), 1e-5)); float2 q = p - a1 - ab * h; float q2 = dot(q, q);
                        if (q2 < least) { least = q2; age = lerp(_Trail[j].z, _Trail[j + 1].z, h); much = lerp(_Trail[j].w, _Trail[j + 1].w, h); off = q; }
                    }
                    float away = sqrt(least), front2 = (boat ? 0.30 : 0.06) + age * 0.40, w2 = away - front2;
                    float wave = boat ? sin(w2 * 13 + 0.6) * exp(-abs(w2) * (w2 > 0 ? 8 : 2.6)) * exp(-age * 0.20) : sin(w2 * 17 + 0.6) * exp(-abs(w2) * (w2 > 0 ? 9 : 3.6)) * exp(-age * 0.42);   // A boat's are longer and last longer.
                    // The water between them is stirred in small, so that no large smooth piece of it mirrors the sun.
                    float2 fine = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, p * 1.3 + age * 0.05).xy * 2 - 1; float inside = smoothstep(0.1, -0.15, w2) * exp(-age * 0.7); churned = max(churned, saturate((abs(wave) + inside) * 2) * much);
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
                // A boat keeps the water out: the edge of the hole lies inside its planks. Close to it the mirror picture may not come loose from it.
                float hull = _HullCount > 0 ? Beside(i.pos.xz) : 9; clip(hull + 0.004); float near = 0.12 + 0.88 * saturate(hull * (1.4 + 2.8 * _WindNow.z));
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

                float even = 0.6 + 0.4 * _WindNow.z; float3 up = float3(slope.x * even, 1, slope.y * even);
                float fresnel = 0.02 + 0.98 * pow(1 - saturate(dot(normalize(up), view)), 5);
                // The mirror picture was taken left for right.
                float2 shift = Held(slope * (0.5 + 0.6 * far) * near, uv); float2 m = float2(1 - uv.x - shift.x, uv.y + shift.y);
                float3 above = SAMPLE_TEXTURE2D(_Mirror, sampler_Mirror, 1 - abs(1 - abs(m))).rgb;   // Beyond its edge the picture goes on turned over, instead of in streaks.

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.pos), i.pos, half4(1, 1, 1, 1));
                float3 h = normalize(sun.direction + view);
                float3 glint = sun.color * sun.shadowAttenuation * pow(saturate(dot(n, h)), 900) * 26 * (1 - _Clouds.x * 0.8) * (1 - 0.8 * churned);
                glint += _LampLight.rgb * pow(saturate(dot(n, normalize(normalize(_LampPos.xyz - i.pos) + view))), 400) * 0.4;

                float3 c = lerp(below, above, fresnel) + glint * (0.05 + fresnel);
                if (_FlowBox.z > 0)
                {
                    // White water where it breaks, and thin lines of foam that show how the current goes.
                    float4 f = Flow(i.pos.xz); float2 one, two; float k; Carried(i.pos.xz, f.xy, one, two, k);
                    float a = lerp(SAMPLE_TEXTURE2D(_Noise, sampler_Noise, one * 0.11).a, SAMPLE_TEXTURE2D(_Noise, sampler_Noise, two * 0.11).a, k), b = lerp(SAMPLE_TEXTURE2D(_Noise, sampler_Noise, one.yx * 0.093).a, SAMPLE_TEXTURE2D(_Noise, sampler_Noise, two.yx * 0.093).a, k), d = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.pos.xz * 0.012).r;
                    float mix = a * 0.55 + b * 0.45, grain = lerp(SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(one.x * 0.8 - one.y * 0.6, one.x * 0.6 + one.y * 0.8) * 0.77).a, SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(two.x * 0.8 - two.y * 0.6, two.x * 0.6 + two.y * 0.8) * 0.77).a, k), foam = smoothstep(0.74 - 0.36 * f.z, 1.02 - 0.30 * f.z, mix + 0.35 * (grain - 0.5)) * saturate(f.z * 1.5), lines = smoothstep(0.60, 0.78, b + 0.5 * (grain - 0.5)) * smoothstep(0.52, 0.68, d) * smoothstep(0.15, 0.7, length(f.xy)) * 0.16 * (1 - 0.8 * far);
                    // Foam is made of bubbles: seen from close by it is full of holes.
                    float fizz = lerp(SAMPLE_TEXTURE2D(_Noise, sampler_Noise, one * 2.3).b, SAMPLE_TEXTURE2D(_Noise, sampler_Noise, two * 2.3).b, k); float holes = lerp(smoothstep(0.42, 0.62, fizz), 0.6, far); foam *= 0.25 + 0.75 * holes; lines *= holes;
                    float3 white = (SkyLight(float3(0, 1, 0)) * 0.75 + sunny * 0.55 * saturate(_SunDir.y + 0.1) + Lamp(i.pos, float3(0, 1, 0), 1)) * 0.75; c = lerp(c, white, saturate(foam * 0.7 + lines));
                }
                // The edge fades into the bank.
                c = lerp(SampleSceneColor(uv), InAir(c, i.pos), saturate(path * 9));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
