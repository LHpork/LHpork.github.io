// Smoke, sparks, spores: drawn over the picture (1 - cover) or added to it (cover 0), in one go.
Shader "Outbreak/Puff"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Name "Puffs" Tags { "LightMode" = "UniversalForward" } Cull Off ZWrite Off Blend One OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Facility.hlsl"
            TEXTURE2D(_ObPuffs); SAMPLER(sampler_ObPuffs);
            struct In { float3 position : POSITION; float2 uv : TEXCOORD0; half4 tint : TEXCOORD1; float glow : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Mid { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; half4 tint : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Mid Vert(In i) { Mid o = (Mid)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float3 p = i.position; float thin = exp(-distance(p, GetCameraPositionWS()) * _ObFog); o.clip = TransformWorldToHClip(p); o.uv = i.uv; o.tint = half4(i.tint.bgr * i.glow * thin, i.tint.a); return o; }
            half4 Frag(Mid i) : SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); half4 t = SAMPLE_TEXTURE2D(_ObPuffs, sampler_ObPuffs, float2(i.uv.x, 1 - i.uv.y)); /* the sheet is counted from its top */ return half4(Encoded(saturate(Film(i.tint.rgb * t.rgb * t.a))), i.tint.a * t.a); }
            ENDHLSL
        }
    }
}
