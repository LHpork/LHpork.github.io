// Signs, stains and scratches on the walls of the rooms.
Shader "Outbreak/FacilityDecal"
{
    Properties { _RoomMin ("Low corner", Vector) = (0,0,0,0) _RoomMax ("High corner", Vector) = (1,1,1,0) _RoomEye ("Seen from", Vector) = (0,1,0,0) _Room ("Room", Float) = 0 _Power ("Mains", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-100" }
        Pass
        {
            Name "Decals" Tags { "LightMode" = "UniversalForward" } Cull Back ZWrite Off Offset -1, -1 Blend SrcAlpha OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ OB_CHEAP
            #include "Facility.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _RoomMin, _RoomMax, _RoomEye; float _Room, _Power; CBUFFER_END
            struct In { float3 position : POSITION; float3 normal : NORMAL; half4 tint : COLOR; float4 kind : TEXCOORD0; float2 light : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Mid { float4 clip : SV_POSITION; float3 pos : TEXCOORD0; float3 normal : TEXCOORD1; float4 kind : TEXCOORD2; float3 light : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            Mid Vert(In i) { Mid o = (Mid)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.pos = TransformObjectToWorld(i.position); o.clip = TransformWorldToHClip(o.pos); o.normal = i.normal; o.kind = i.kind; o.light = float3(i.light, floor(i.tint.a * 3 + .5)); return o; }
            half4 Frag(Mid i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); half4 t = SAMPLE_TEXTURE2D(_ObDecals, sampler_ObDecals, i.kind.xy); Place o; o.room = _Room; o.power = _Power; o.lo = _RoomMin.xyz; o.hi = _RoomMax.xyz; o.eye = _RoomEye.xyz; half3 base = t.rgb * t.rgb; float3 N = normalize(i.normal), V = normalize(GetCameraPositionWS() - i.pos);
                half3 c = Lit(o, i.pos, V, N, N, base, i.kind.z, 0, Baked(i.light.xy, i.light.z, _Power) * Shaded(i.pos)) + base * Glowing(i.kind.w, _Power); return Over(Shown(c, o, i.pos, i.clip.xy), t.a);
            }
            ENDHLSL
        }
    }
}
