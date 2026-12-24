// Draws the clouds of the whole sky into one picture: around the compass from left to right, and upward by the root of the
// height, so that most of it goes to the clouds above the trees. SkyView draws a few columns each frame. The picture holds,
// for each direction, the sunlight that the cloud sends to the eye, the light it has from the sky, how much of it still
// comes through the haze, and how much of the sky it covers. SkyAt in Common.hlsl gives it its colours.
Shader "Fishing/Clouds"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Common.hlsl"
            TEXTURE3D(_CloudBody); SAMPLER(sampler_CloudBody);
            float4 _CloudSize;   // width and height of the picture
            float4 vert(uint i : SV_VertexID) : SV_POSITION { return float4(i == 1 ? 3 : -1, i == 2 ? 3 : -1, 0.5, 1); }

            static const float Base = 1.05, Top = 2.75, Round = 1500;   // kilometres; the earth is a little smaller than it is
            float Cover(float2 p)
            {
                float2 uv = p * 0.043 + _Clouds.yz * 0.9;
                float n = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, uv, 0).r * 0.6 + SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, uv * 2.3 + 0.37, 0).g * 0.4;
                float open = 0.62 - 0.50 * _Clouds.x; return saturate((n - open) / 0.24);
            }
            float Thick(float3 p, float h, bool fine)
            {
                float local = Cover(p.xz); if (local <= 0.01) return 0;
                // Flat below, and the more cloud there is, the higher its towers, until a grey sky is one flat sheet.
                float tall = lerp(lerp(0.22, 1, local * local), 0.42, smoothstep(0.75, 1, _Clouds.x));
                float shape = smoothstep(0, 0.07, h) * smoothstep(tall, tall * 0.35, h);
                float3 q = (p + float3(_Clouds.y, 0, _Clouds.z) * 21) * float3(0.34, 0.42, 0.34);
                float body = SAMPLE_TEXTURE3D_LOD(_CloudBody, sampler_CloudBody, q, 0).r;
                float d = saturate(body * shape - 0.62 * (1 - local) - 0.12 * (1 - smoothstep(0.75, 1, _Clouds.x))); if (!fine || d <= 0) return d;
                float curl = SAMPLE_TEXTURE3D_LOD(_CloudBody, sampler_CloudBody, q * 3.7 + 0.21, 0).g * 0.65 + SAMPLE_TEXTURE3D_LOD(_CloudBody, sampler_CloudBody, q * 9.3, 0).g * 0.35;
                return saturate(d - (1 - curl) * 0.20 * (1 - d * 1.6));
            }
            float Reach(float up, float height) { return sqrt(Round * Round * up * up + 2 * Round * height + height * height) - Round * up; }

            float4 frag(float4 at : SV_POSITION) : SV_Target
            {
                float2 uv = at.xy / _CloudSize.xy; float a = uv.x * 6.2831853, up = uv.y * uv.y; float level = sqrt(1 - up * up);
                float3 d = float3(cos(a) * level, up, sin(a) * level), sun = _SunDir.xyz;
                float from = Reach(up, Base), till = min(Reach(up, Top), from + 26); const int steps = 72; float one = (till - from) / steps;
                float s = dot(d, sun), hg1 = 0.75, hg2 = -0.2;
                float phase = 0.55 * (1 - hg1 * hg1) / pow(abs(1 + hg1 * hg1 - 2 * hg1 * s), 1.5) * 0.35 + 0.65 * (1 - hg2 * hg2) / pow(abs(1 + hg2 * hg2 - 2 * hg2 * s), 1.5);
                float4 sum = 0; float left = 1, jitter = frac(52.9829189 * frac(dot(at.xy, float2(0.06711056, 0.00583715))));
                for (int i = 0; i < steps; i++)
                {
                    float t = from + (i + jitter) * one; float3 p = d * t; float h = (length(p + float3(0, Round, 0)) - Round - Base) / (Top - Base);
                    float k = Thick(p, h, true); if (k <= 0.001) continue;
                    // How much cloud lies toward the sun.
                    float deep = 0; float3 q = p; float step = 0.055;
                    for (int j = 0; j < 5; j++) { q += sun * step; deep += Thick(q, h + (q.y - p.y) / (Top - Base), j < 2) * step; step *= 1.7; }
                    deep *= 26; float lit = max(exp(-deep), 0.30 * exp(-deep * 0.22)) * (1 - 0.6 * exp(-k * 16 - deep * 1.4));
                    float gone = 1 - exp(-k * one * 26), clear = exp(-t / 34);
                    sum += left * gone * float4(lit * phase, 0.35 + 0.65 * saturate(h * 1.5), clear, 0); left *= 1 - gone; if (left < 0.01) { left = 0; break; }
                }
                return float4(sum.rgb, 1 - left);
            }
            ENDHLSL
        }
    }
}
