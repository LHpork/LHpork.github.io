// A pane: hardly there from the front, a mirror from the side, with a little dirt so that nobody runs into it.
Shader "Outbreak/Glass"
{
    Properties { _Room ("Room", Float) = 0 _Power ("Mains", Range(0,1)) = 1 _Size ("Size", Vector) = (1,1,1,0) }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-50" }
        Pass
        {
            Name "Glass" Tags { "LightMode" = "UniversalForward" } Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Pane
            #pragma fragment Frag
            #include "Thing.hlsl"
            struct Flat { float4 clip : SV_POSITION; float3 pos : TEXCOORD0; float3 normal : TEXCOORD1; float2 uv : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            struct Corner { float3 position : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            Flat Pane(Corner i) { Flat o = (Flat)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.pos = TransformObjectToWorld(i.position); o.clip = TransformWorldToHClip(o.pos); o.normal = mul((float3x3)GetObjectToWorldMatrix(), float3(0, 0, 1)); o.uv = i.position.xy * _Size.xy; return o; }
            half4 Frag(Flat i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); Place o = Where(); float3 V = normalize(GetCameraPositionWS() - i.pos), N = normalize(i.normal); if (dot(N, V) < 0) N = -N; half nv = saturate(dot(N, V)), F = .05 + .95 * pow(1 - nv, 5), dirt = saturate(Soft(float3(i.uv * 1.3, 1)) * .5 + .35 * Soft(float3(i.uv * float2(9, 2.5), 4)) + .1) * .10;
                half3 c = Reflection(o, i.pos, reflect(-V, N), .4) * F + CUBE(N, _Cube) * dirt * .35; half a = saturate(F * .55 + dirt * .6 + .05); return Over(Shown(c / max(a, .02), o, i.pos, i.clip.xy), a);
            }
            ENDHLSL
        }
    }
}
