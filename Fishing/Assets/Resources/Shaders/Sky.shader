Shader "Fishing/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Common.hlsl"
            struct V { float4 clip : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.clip = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d);
                float3 c = SkyAt(d, true);
                return half4(lerp(c, lerp(_Horizon.rgb, _Zenith.rgb, 0.12), saturate(-d.y * 12)), 1);
            }
            ENDHLSL
        }
    }
}
