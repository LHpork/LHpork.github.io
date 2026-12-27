// What is painted or stuck on things that move.
Shader "Outbreak/ThingDecal"
{
    Properties { _Room ("Room", Float) = 0 _Power ("Mains", Range(0,1)) = 1 _Own ("Lamp", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-90" }
        Pass
        {
            Name "Decals" Tags { "LightMode" = "UniversalForward" } Cull Back ZWrite Off Offset -1, -1 Blend SrcAlpha OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ OB_CHEAP
            #include "Thing.hlsl"
            half4 Frag(Mid i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); half4 t = SAMPLE_TEXTURE2D(_ObDecals, sampler_ObDecals, i.kind.xy); half3 base = t.rgb * t.rgb; Place o = Where(); float3 N = normalize(i.normal), V = normalize(GetCameraPositionWS() - i.pos);
                half3 c = Lit(o, i.pos, V, N, N, base, i.kind.z, 0, CUBE(N, _Cube)) + base * Burning(1, i.kind.w); return Over(Shown(c, o, i.pos, i.clip.xy), t.a);
            }
            ENDHLSL
        }
    }
}
