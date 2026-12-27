// The dark at the edge of the view while one moves fast, and the blink between two places. A bowl around the eyes that never moves the picture.
Shader "Outbreak/Veil"
{
    Properties { _Edge ("Clear up to (cosine)", Float) = .5 _Dark ("Dark", Range(0,1)) = 0 _Hurt ("Hurt", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Overlay" }
        Pass
        {
            Name "Veil" Tags { "LightMode" = "UniversalForward" } Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float _Edge, _Dark, _Hurt; CBUFFER_END
            struct In { float3 position : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct Mid { float4 clip : SV_POSITION; float3 way : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Mid Vert(In i) { Mid o = (Mid)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.clip = TransformWorldToHClip(TransformObjectToWorld(i.position)); o.way = i.position; return o; }
            half4 Frag(Mid i) : SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); half a = max(_Dark, smoothstep(0, 1, saturate((_Edge - normalize(i.way).z) / .14)) * .985); half h = _Hurt * .82 * smoothstep(0, 1, saturate((.93 - normalize(i.way).z) / .3)), both = 1 - (1 - a) * (1 - h); return half4(lerp(half3(.0008, .0011, .0012), half3(.036, .0009, .0006), h * (1 - a) / max(both, .001)), 1 - pow(max(1 - both, 0), 2.2)); }
            ENDHLSL
        }
    }
}
