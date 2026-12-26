#ifndef FISHING_COMMON
#define FISHING_COMMON
// What every shader of the game shares: the light of sun, sky and lamp, the air, the wind and the lake's own light.
// SkyView.cs sets all of these once a frame.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float4 _Zenith, _Horizon, _GroundLight, _SunDir, _SunDisc, _SunGlow;   // colours in linear space
float _Murk;        // how strongly the water swallows light: 1 in the lake, less in the clear tarn
float4 _FlowBox;    // where the picture of a river's current lies: xy its corner, zw one over its size; nothing at a lake
float4 _Air;        // x fog per metre, y mist per metre near the water, z height of the mist, w wetness from rain
float4 _WindNow;    // xy direction, z strength 0..1, w seconds
float4 _LampPos, _LampDir, _LampLight;
float4 _Clouds;     // x cover, yz drift, w brightness
float4 _Stars;      // x brightness
TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
TEXTURE2D(_Waves); SAMPLER(sampler_Waves);
TEXTURE2D(_CloudMap); SAMPLER(sampler_CloudMap);

float3 SkyAt(float3 d, bool withSun)
{
    float up = saturate(d.y);
    float3 c = lerp(_Horizon.rgb, _Zenith.rgb, 1 - pow(1 - up, 2.6));
    float s = saturate(dot(d, _SunDir.xyz));
    c += _SunGlow.rgb * (pow(s, 6) * 0.35 + pow(s, 48) * 0.7) * (1 - 0.7 * _Clouds.x);
    if (d.y > 0)
    {
        // The clouds come from the picture that Clouds.shader draws.
        float2 at = float2(atan2(d.z, d.x) * 0.15915494, sqrt(d.y)), one = float2(1 / 4096.0, 1 / 1024.0) * 0.8;
        float4 m = 0.25 * (SAMPLE_TEXTURE2D_LOD(_CloudMap, sampler_CloudMap, at + one * float2(0.4, 1), 0) + SAMPLE_TEXTURE2D_LOD(_CloudMap, sampler_CloudMap, at + one * float2(-1, 0.4), 0) + SAMPLE_TEXTURE2D_LOD(_CloudMap, sampler_CloudMap, at + one * float2(-0.4, -1), 0) + SAMPLE_TEXTURE2D_LOD(_CloudMap, sampler_CloudMap, at + one * float2(1, -0.4), 0)); float thick = m.a;
        float3 lit = m.r * _SunDisc.rgb * 0.36 + m.g * (_Zenith.rgb * 0.75 + _Horizon.rgb * 0.45) + m.r * _SunGlow.rgb * 0.5;
        float seen = m.b / max(thick, 0.001);
        c = c * (1 - thick) + lit * seen * _Clouds.w + _Horizon.rgb * (thick - m.b);
        if (_Stars.x > 0.001 && thick < 0.9)
        {
            float2 g = d.xz / (1 + d.y) * 190; float2 cell = floor(g); float r = frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453);
            float2 off = frac(g) - 0.5 - 0.35 * (float2(frac(r * 57), frac(r * 91)) - 0.5);
            c += (1 - thick) * _Stars.x * step(0.972, r) * smoothstep(0.16, 0, length(off)) * (0.3 + 1.7 * frac(r * 37)) * smoothstep(0.02, 0.2, d.y);
        }
        if (withSun) c += _SunDisc.rgb * 22 * smoothstep(0.99993, 0.99998, dot(d, _SunDir.xyz)) * (1 - thick);
    }
    return c;
}

float3 SkyLight(float3 n)
{
    float3 side = lerp(_Horizon.rgb, _Zenith.rgb, 0.35);
    return n.y > 0 ? lerp(side * 0.8, lerp(_Zenith.rgb, _Horizon.rgb, 0.35), n.y) : lerp(side * 0.8, _GroundLight.rgb, -n.y);
}

float3 Lamp(float3 pos, float3 n, float wrap)
{
    float3 d = _LampPos.xyz - pos; float far = length(d); d /= max(far, 0.01);
    float cone = smoothstep(0.80, 0.97, dot(-d, _LampDir.xyz));
    return _LampLight.rgb * cone * saturate((dot(n, d) + wrap) / (1 + wrap)) / (1 + far * far * 0.045);
}

// Light from the sun that has come down through the water, with the moving net of bright lines it draws on the bed.
float3 Sunken(float3 pos)
{
    float down = max(0, -pos.y);
    if (down <= 0) return 1;
    float deep = down * _Murk; float2 p = pos.xz * 0.34; float t = _WindNow.w * 0.045;
    float a = SAMPLE_TEXTURE2D_LOD(_Waves, sampler_Waves, p * 0.31 + t, 0).a, b = SAMPLE_TEXTURE2D_LOD(_Waves, sampler_Waves, p * 0.37 - t * 0.8 + 0.4, 0).a;
    float lines = pow(saturate(1 - abs(a - b) * 3.2), 6) * 2.2;
    return exp(-deep * (_FlowBox.z > 0 ? float3(0.36, 0.25, 0.33) : float3(0.40, 0.20, 0.26))) * lerp(1, 0.62 + lines, saturate(down * 2) * exp(-down * 0.35));
}

// Between two distances a tree gives way to its picture, grain by grain: what one leaves out the other fills in.
float Grain(float2 pixel) { return frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715)))); }
float Handed(float3 foot, float until) { return saturate((distance(foot.xz, _WorldSpaceCameraPos.xz) - until * 0.97) / (until * 0.03)); }

// The shadows of clouds that drift over the land.
float CloudShade(float3 pos)
{
    float2 p = (pos.xz - _SunDir.xz / max(_SunDir.y, 0.15) * pos.y) * 0.00085 + _Clouds.yz * 2.2; float open = 0.66 - 0.36 * _Clouds.x;
    return 1 - 0.62 * smoothstep(open, open + 0.12, SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, p, 0).r) * (1 - smoothstep(0.6, 0.9, _Clouds.x)) * smoothstep(0.08, 0.2, _Clouds.x);
}

float3 LitBy(float3 pos, float3 n, float3 view, float3 albedo, float rough, float occ, float3 thin)
{
    Light sun = GetMainLight(TransformWorldToShadowCoord(pos), pos, half4(1, 1, 1, 1));
    float3 water = Sunken(pos);
    float3 light = sun.color * sun.shadowAttenuation * CloudShade(pos) * water;
    float nl = dot(n, sun.direction);
    float3 c = albedo * light * saturate(nl);
    // Thin leaves let some of the light behind them through.
    c += albedo * thin * light * saturate(-nl * 0.8 + 0.2) * (0.5 + 0.9 * pow(saturate(dot(-view, sun.direction)), 4));
    float3 h = normalize(sun.direction + view); float g = exp2(10 * (1 - rough) + 1);
    c += light * saturate(nl) * pow(saturate(dot(n, h)), g) * (g + 8) * 0.02 * (0.04 + 0.5 * pow(1 - saturate(dot(h, view)), 5)) * (1 - rough * 0.6);
    c += albedo * (SkyLight(n) * 1.2 + _GroundLight.rgb * 0.35) * occ * lerp(1, 0.55 + 0.45 * water, step(pos.y, 0));
    c += albedo * Lamp(pos, n, 0.15) * occ;
    return c;
}

float3 InAir(float3 c, float3 pos)
{
    float3 d = pos - _WorldSpaceCameraPos; float far = length(d); d /= max(far, 0.001);
    // The mirror's eye is under water: of its way only the part above the water counts, the surface adds the rest.
    float eye = _WorldSpaceCameraPos.y; if (eye < 0) { far *= saturate(pos.y / max(pos.y - eye, 0.01)); eye = 0; }
    float low = max(0, min(pos.y, eye)), high = max(0.01, max(pos.y, eye)), z = _Air.z;
    // The mean thickness of a mist that thins out upward, along the way, and drifting in banks.
    float layer = high - low < 0.02 ? exp(-low / z) : z * (exp(-low / z) - exp(-high / z)) / (high - low);
    float2 where = lerp(_WorldSpaceCameraPos.xz, pos.xz, 0.7) * 0.006; float bank = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, where + _WindNow.w * 0.0009 * (_WindNow.xy + 0.2), 0).r;
    float f = 1 - exp(-far * _Air.x - far * _Air.y * layer * lerp(0.35, 1.65, smoothstep(0.3, 0.7, bank)));
    float3 air = lerp(_Horizon.rgb, _Zenith.rgb, 0.12) * 0.95; air = lerp(air, dot(air, float3(0.3, 0.5, 0.2)), 0.2) + _SunGlow.rgb * pow(saturate(dot(d, _SunDir.xyz)), 5) * 0.4;
    return lerp(c, air, f);
}

// Leaning with the gusts, and leaves that flutter. The same in every pass, or the shadows would come loose.
float3 Blown(float3 pos, float3 foot, float sway, float flutter)
{
    float t = _WindNow.w, up = max(0, pos.y - foot.y);
    float gust = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, foot.xz * 0.006 - _WindNow.xy * t * 0.03, 0).g;
    float phase = dot(foot.xz, float2(0.7, 1.3));
    float lean = sway * up * up * _WindNow.z * (0.25 + gust * 1.1 + 0.28 * sin(t * 1.7 + phase) * gust);
    pos.xz += _WindNow.xy * lean;
    float3 q = pos * 2.3 + phase;
    pos += flutter * (0.15 + _WindNow.z) * float3(sin(t * 5.1 + q.x + q.y), 0.6 * sin(t * 6.3 + q.z), sin(t * 4.4 + q.y + q.z)) * saturate(up);
    return pos;
}

float3 _LightDirection;
float4 ShadowClip(float3 pos, float3 n)
{
    float4 c = TransformWorldToHClip(ApplyShadowBias(pos, n, _LightDirection));
#if UNITY_REVERSED_Z
    c.z = min(c.z, UNITY_NEAR_CLIP_VALUE * c.w);
#else
    c.z = max(c.z, UNITY_NEAR_CLIP_VALUE * c.w);
#endif
    return c;
}

float3 BumpFrom(float3 t, float3 n, float4 tangent)
{
    float3 b = cross(n, tangent.xyz) * tangent.w;
    return normalize(t.x * tangent.xyz + t.y * b + t.z * n);
}
#endif
