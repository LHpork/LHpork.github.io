// Screens and glass: letters from their distance field, boxes, outlines and rings from arithmetic. The same as Tools/Art/pages.py.
Shader "Outbreak/Panel"
{
    Properties { _Bright ("Bright", Range(0,1)) = 1 [Enum(UnityEngine.Rendering.CompareFunction)] _Test ("Depth", Float) = 4 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+50" }
        Pass
        {
            Name "Panel" Tags { "LightMode" = "UniversalForward" } Cull Off ZWrite Off ZTest [_Test] Blend SrcAlpha OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Facility.hlsl"
            TEXTURE2D(_ObLetters); SAMPLER(sampler_ObLetters);
            CBUFFER_START(UnityPerMaterial) float _Bright, _Test; CBUFFER_END
            struct In { float3 position : POSITION; float2 uv : TEXCOORD0; float4 shape : TEXCOORD1; half4 tint : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Mid { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; nointerpolation float4 shape : TEXCOORD1; half4 tint : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            Mid Vert(In i) { Mid o = (Mid)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.clip = TransformWorldToHClip(TransformObjectToWorld(i.position)); o.uv = i.uv; o.shape = i.shape; o.tint = i.tint.bgra; return o; }
            half4 Frag(Mid i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float mode = i.shape.w, r = i.shape.z, k; float2 s = i.shape.xy;
                float field = SAMPLE_TEXTURE2D(_ObLetters, sampler_ObLetters, float2(i.uv.x, 1 - i.uv.y)).r;      // the sheet is counted from its top
                if (mode < .5) { float2 size = fwidth(i.uv) * float2(1024, 2048); k = saturate((field - .5) * 12 / max(max(size.x, size.y), 1e-4) + .5); }      // the field reaches 6 texels to each side
                else if (mode < 3.5) { float2 d = abs(i.uv) - s + r; float e = length(max(d, 0)) + min(max(d.x, d.y), 0) - r; if (mode >= 2) { float half_ = (mode - 2) * 50; e = abs(e + half_) - half_; } k = saturate(.5 - e / max(fwidth(i.uv.x) + fwidth(i.uv.y), 1e-4) * 1.4); }
                else { float d = length(i.uv), px = max(fwidth(d), 1e-4); k = saturate(.5 + (s.x - d) / px); if (s.y > 0) k *= saturate(.5 + (d - s.y) / px); float turn = atan2(i.uv.x, -i.uv.y) / 6.2831853; turn = turn < 0 ? turn + 1 : turn; if (r < .999 && turn > r) k = 0; }
                return Over(i.tint.rgb, i.tint.a * k * _Bright);
            }
            ENDHLSL
        }
    }
}
