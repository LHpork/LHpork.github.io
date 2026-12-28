// Doors, levers, tools and everything else that can be moved.
Shader "Outbreak/Thing"
{
    Properties { _Room ("Room", Float) = 0 _Power ("Mains", Range(0,1)) = 1 _Own ("Lamp", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "Thing" Tags { "LightMode" = "UniversalForward" } Cull Back ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ OB_CHEAP
            #include "Thing.hlsl"
            half4 Frag(Mid i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); int k = (int)(i.kind.z + .5); half3 base = SAMPLE_TEXTURE2D_ARRAY(_ObAlbedo, sampler_ObAlbedo, i.kind.xy, k).rgb; base = base * base * i.tint * 2.05; half3 s = SAMPLE_TEXTURE2D_ARRAY(_ObSurface, sampler_ObSurface, i.kind.xy, k).rgb; Place o = Where();
                float3 Ng = normalize(i.normal), N = Bumped(s.xy, Ng, i.tangent, .05), V = normalize(GetCameraPositionWS() - i.pos); half3 c = Lit(o, i.pos, V, N, Ng, base, s.z, METAL[k & 15], CUBE(N, _Cube) * Shaded(i.pos)) + Burning(i.tint, i.kind.w); return Finish(c, o, i.pos, i.clip.xy);
            }
            ENDHLSL
        }
    }
}
