// Things that move but do not live: the materials of the facility in the light of six colours. _Own is the lamp that the game controls.
#include "Facility.hlsl"
CBUFFER_START(UnityPerMaterial) float4 _RoomMin, _RoomMax, _RoomEye, _Own, _Cube[6], _Size; float _Room, _Power; CBUFFER_END
struct In { float3 position : POSITION; float3 normal : NORMAL; float4 tangent : TANGENT; half4 tint : COLOR; float4 kind : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct Mid { float4 clip : SV_POSITION; float3 pos : TEXCOORD0; float3 normal : TEXCOORD1; float4 tangent : TEXCOORD2; float4 kind : TEXCOORD3; half3 tint : TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };
Mid Vert(In i) { Mid o = (Mid)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.pos = TransformObjectToWorld(i.position); o.clip = TransformWorldToHClip(o.pos); o.normal = mul((float3x3)GetObjectToWorldMatrix(), i.normal); o.tangent = float4(mul((float3x3)GetObjectToWorldMatrix(), i.tangent.xyz), i.tangent.w); o.kind = i.kind; o.tint = i.tint.rgb * i.tint.rgb; return o; }
Place Where() { Place o; o.room = _Room; o.power = _Power; o.lo = _RoomMin.xyz; o.hi = _RoomMax.xyz; o.eye = _RoomEye.xyz; return o; }
half3 Burning(half3 tint, float glow) { return glow > .5 && glow < 16 ? _Own.rgb * glow * .5 : tint * Glowing(glow, _Power) * .5; }
