// The rooms: baked light in two states, reflections, and lamps that move.
Shader "Outbreak/Facility"
{
    Properties { _RoomMin ("Low corner", Vector) = (0,0,0,0) _RoomMax ("High corner", Vector) = (1,1,1,0) _RoomEye ("Seen from", Vector) = (0,1,0,0) _Room ("Room", Float) = 0 _Power ("Mains", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "Facility" Tags { "LightMode" = "UniversalForward" } Cull Back ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ OB_CHEAP
            #include "Facility.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _RoomMin, _RoomMax, _RoomEye; float _Room, _Power; CBUFFER_END
            struct In { float3 position : POSITION; float3 normal : NORMAL; float4 tangent : TANGENT; half4 tint : COLOR; float4 kind : TEXCOORD0; float2 light : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Mid { float4 clip : SV_POSITION; float3 pos : TEXCOORD0; float3 normal : TEXCOORD1; float4 tangent : TEXCOORD2; float4 kind : TEXCOORD3; float3 light : TEXCOORD4; half3 tint : TEXCOORD5; UNITY_VERTEX_OUTPUT_STEREO };
            Mid Vert(In i) { Mid o = (Mid)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.pos = TransformObjectToWorld(i.position); o.clip = TransformWorldToHClip(o.pos); o.normal = i.normal; o.tangent = i.tangent; o.kind = i.kind; o.light = float3(i.light, floor(i.tint.a * 3 + .5)); o.tint = i.tint.rgb * i.tint.rgb; return o; }
            half4 Frag(Mid i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); Place o; o.room = _Room; o.power = _Power; o.lo = _RoomMin.xyz; o.hi = _RoomMax.xyz; o.eye = _RoomEye.xyz; int k = (int)(i.kind.z + .5); half3 base = SAMPLE_TEXTURE2D_ARRAY(_ObAlbedo, sampler_ObAlbedo, i.kind.xy, k).rgb; base = base * base * i.tint * 2.05; half3 s = SAMPLE_TEXTURE2D_ARRAY(_ObSurface, sampler_ObSurface, i.kind.xy, k).rgb;
                float3 Ng = normalize(i.normal), N = Bumped(s.xy, Ng, i.tangent, .05), V = normalize(GetCameraPositionWS() - i.pos); half rough = s.z; float3 burn = Trace(i.pos, Ng, N, base, rough); half3 c = Lit(o, i.pos, V, N, Ng, base, rough, METAL[k & 15], Baked(i.light.xy, i.light.z, _Power) * Shaded(i.pos)) + burn; c += i.tint * Glowing(i.kind.w, _Power) * .5; return Finish(c, o, i.pos, i.clip.xy);
            }
            ENDHLSL
        }
    }
}
