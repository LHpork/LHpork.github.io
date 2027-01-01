// Living things: light from six directions, colour and relief from two pictures. The faces of the subjects are drawn here, behind their visors.
Shader "Outbreak/Figure"
{
    Properties { [NoScaleOffset] _A ("Colour", 2D) = "grey" {} [NoScaleOffset] _B ("Relief", 2D) = "bump" {} _Mask ("Wears a suit", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry-10" }
        Pass
        {
            Name "Figure" Tags { "LightMode" = "UniversalForward" } Cull Back ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ OB_CHEAP
            #pragma multi_compile_local_fragment _ OB_FADES
            #include "Facility.hlsl"
            TEXTURE2D(_A); SAMPLER(sampler_A); TEXTURE2D(_B); SAMPLER(sampler_B);
            CBUFFER_START(UnityPerMaterial) float4 _RoomMin, _RoomMax, _RoomEye, _Cube[6], _Suit, _Trim, _Glow, _GloveL, _GloveR, _Face, _Face2, _Inner, _Smear, _Wound[8], _Bone[120]; float _Room, _Power, _Mask, _Pulse, _Infected, _Pattern, _Flash, _Solid; CBUFFER_END
            struct In { float3 position : POSITION; float3 normal : NORMAL; float4 tangent : TANGENT; float2 uv : TEXCOORD0; float4 bones : TEXCOORD1; float4 weights : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Mid { float4 clip : SV_POSITION; float3 pos : TEXCOORD0; float3 normal : TEXCOORD1; float4 tangent : TEXCOORD2; float2 uv : TEXCOORD3; float3 rest : TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };
            Mid Vert(In i)
            {
                Mid o = (Mid)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); int4 b = (int4)(i.bones * 255 + .5) * 3; float4 w = i.weights; float4 x = _Bone[b.x] * w.x + _Bone[b.y] * w.y + _Bone[b.z] * w.z + _Bone[b.w] * w.w, y = _Bone[b.x + 1] * w.x + _Bone[b.y + 1] * w.y + _Bone[b.z + 1] * w.z + _Bone[b.w + 1] * w.w, z = _Bone[b.x + 2] * w.x + _Bone[b.y + 2] * w.y + _Bone[b.z + 2] * w.z + _Bone[b.w + 2] * w.w;
                float4 p = float4(i.position, 1); o.pos = float3(dot(x, p), dot(y, p), dot(z, p)); o.clip = TransformWorldToHClip(o.pos); o.normal = float3(dot(x.xyz, i.normal), dot(y.xyz, i.normal), dot(z.xyz, i.normal)); o.tangent = float4(dot(x.xyz, i.tangent.xyz), dot(y.xyz, i.tangent.xyz), dot(z.xyz, i.tangent.xyz), i.tangent.w); o.uv = i.uv; o.rest = i.position; return o;
            }
            // Where the skin is torn: x how deep, y how wet around it.
            float2 Torn(float3 r)
            {
                if (_Inner.w < .5 && _Smear.w < .01) return 0; float n = Soft(r * 34) * .6 + Soft(r * 83) * .3; float2 t = 0; UNITY_BRANCH if (_Inner.w > .5) for (int i = 0; i < 8; i++) { float4 w = _Wound[i]; if (w.w <= 0) continue; float d = length(r - w.xyz) / w.w + n * .42; t = max(t, float2(1 - smoothstep(.70, .92, d), 1 - smoothstep(.75, 1.9, d))); }
                if (_Smear.w > .01) { float where = _Mask > .5 ? smoothstep(.36, .62, abs(r.x)) : 1; t.y = max(t.y, .92 * where * smoothstep(-.10, .12, _Smear.w * 1.7 - 1.05 + Soft(r * 11) * .55 + n * .35)); } return t;
            }
            float Oval(float2 q, float2 r) { return length(q / r) - 1; }
            float Eye(float2 q, float s, float k)       // below 0 inside. q.x grows away from the nose
            {
                if (k < .5) return Oval(q, float2(.20, .25)); if (k < 1.5) return max(Oval(q, float2(.21, .22)), (q.y - .02 + q.x * .25) * 5); if (k < 2.5) return max(abs(q.x) / .18, abs(q.y) / .20) - 1; if (k < 3.5) return Oval(q, float2(.25, .075));
                if (k < 4.5) return abs(Oval(q, float2(.20, .24)) + .15) - .17; if (k < 5.5) return s > 0 ? Oval(q, float2(.24, .28)) : Oval(q, float2(.12, .13)); if (k < 6.5) return max(min(abs(q.x + q.y), abs(q.x - q.y)) / .05, max(abs(q.x), abs(q.y)) / .19) - 1; return Oval(q, float2(.20, .25));
            }
            // What the lamps behind the visor show: x = light, y = the soft halo. p: -1..1 across the glass.
            half2 Visor(float2 p)
            {
                float open = _Face.x, wide = _Face.y, k = _Face2.z, d = 9, row = floor(p.y * 14), bad = _Face2.y; p.x += bad * step(.62, Hash(float3(row, floor(_ObTime * 11), 3))) * (Hash(float3(row, floor(_ObTime * 17), 7)) - .5) * .5; float2 at = _Face.zw * float2(.17, .13) + float2(0, .04);
                for (int i = 0; i < 2; i++) { float s = i == 0 ? -1 : 1; float2 q = p - at - float2(s * (k > 6.5 && k < 7.5 ? 0 : .43), 0); q.x *= s; float t = _Face2.x * .55; q = float2(q.x + q.y * t, q.y - q.x * t) / (1 + .28 * wide); q.y /= max(open, .07); d = min(d, Eye(q, s, k)); if (k > 7.5) { float2 u = p - at - float2(s * .17, .42); u.y /= max(open, .1); d = min(d, Oval(u, float2(.075, .085))); } }
                if (_Face2.w > .02) { float m = abs(p.y + .50 - sin(p.x * 26 + _ObTime * 31) * .10 * _Face2.w * (1 - p.x * p.x * 9)) / .03; if (abs(p.x) < .30) d = min(d, m - 1); }
                float px = fwidth(d) + .02, dots = lerp(.72 + .28 * sin(p.y * 88), 1, saturate(fwidth(p.y) * 40)); return half2((1 - smoothstep(-px, px, d)) * dots, exp(-max(d, 0) * 2.6) * .16);
            }
            // Light goes a little way into skin: it reaches round the edge of the shadow, red, and shines through where a body is thin.
            half3 Through(float3 pos, float3 V, float3 N, half thin)
            {
            #if defined(OB_CHEAP)
                return 0;
            #else
                half3 c = CUBE(-V, _Cube) * thin * half3(.50, .11, .06);
                for (int i = 0; i < _ObLamps; i++) { float3 L = _ObLampAt[i].xyz - pos; float r = _ObLampAt[i].w, d2 = dot(L, L), w = saturate(1 - d2 * d2 / (r * r * r * r)); UNITY_BRANCH if (w > 0) { L /= sqrt(d2); float n = dot(N, L), wrap = saturate((n + .45) / 1.45) - saturate(n), back = pow(saturate(-dot(V, normalize(L + N * .35))), 4) * (thin + .10); c += _ObLampColor[i].rgb * (w * w / (d2 + .05)) * (wrap * half3(.80, .22, .13) + back * half3(1.1, .20, .10)); } }
                return c;
            #endif
            }
            half3 Printed(float3 p, half3 suit, half3 trim)       // patterns on the suit
            {
                float k = _Pattern, m = 0; UNITY_BRANCH if (k < .5) return suit;
                if (k < 1.5) m = smoothstep(-.02, .02, sin((p.x + p.y) * 42)) * step(abs(p.y - .47), .075); else if (k < 2.5) m = smoothstep(-.002, .002, p.x); else if (k < 3.5) m = max(smoothstep(.93, .97, cos(p.x * 90)), smoothstep(.93, .97, cos(p.y * 90))) * .8; else if (k < 4.5) m = smoothstep(.30, .36, Soft(p * 11) + .4 * Soft(p * 29)); else if (k < 5.5) m = step(.66, Hash(floor(p * 9 + .5) + 5)) * .75;
                else if (k < 6.5) m = (1 - smoothstep(.02, .10, abs(frac(Soft(p * 5) * 4) - .5))) * .9; else if (k < 7.5) m = step(.62, Hash(floor(p * 70))) * .7;
                else if (k < 8.5) { float2 c = floor(p.xy * float2(6, 6.5) + .5), q = frac(p.xy * float2(6, 6.5) + .5) - .5; float d = Oval(q + float2(0, .08), float2(.15, .17)); for (int i = 0; i < 4; i++) { float x = (i - 1.5) * .09; d = min(d, Oval(q - float2(x, .16 - abs(x) * .35), float2(.04, .13))); } m = step(.55, Hash(float3(c, 2))) * (1 - smoothstep(-.1, .1, d)); }
                else { float2 q = p.xy * float2(26, 10); m = step(.35, Hash(float3(floor(q.x / 6), floor(q.y), 1))) * step(abs(frac(q.y) - .5), .34) * step(abs(frac(q.x) - .5), .16) * step(.5, q.x - 6 * floor(q.x / 6)); }
                return lerp(suit, trim * .9 + .02, m);
            }
            #if defined(OB_FADES)
            #define OB_GONE(x) clip((x) ? -1 : 1);
            #else
            #define OB_GONE(x)
            #endif
            // What magic calls. _Pattern says how its skin burns or shines, _Glow.rgb in which colour. Nothing on it stands still, and its edges come apart like mist.
            half4 Called(Place o, half4 a, half4 b, float3 r, float3 pos, float3 N, float3 Ng, float3 V, float2 at) {
              float k = _Pattern, t = _ObTime, rim = pow(1 - clamp(dot(N, V), 0., 1.), 2.6), edge = pow(1 - clamp(dot(Ng, V), 0., 1.), 2.), flow = Soft(r * float3(5., 5., 3.5) + float3(0., -t * .8, t * 1.7)), fine = Soft(r * 21. + float3(0., -t * 2.4, t * 3.3)); float3 skin = a.rgb * a.rgb * _Suit.rgb, light = (float3)0.;
              float seam = 0; if (_Solid < .995) { float n = Soft(r * 11) * .33 + Soft(r * 29) * .17 + .5, left = _Solid * 1.16 - .08 - n; OB_GONE(left < 0) seam = 1 - smoothstep(0, .07, left); }
              if (k < 19.5) light = _Glow.rgb * edge * .10;
              else if (k < 20.5) { float heat = a.a * a.a * clamp(.62 + .5 * flow + .28 * fine, 0., 1.4); skin = lerp(skin, skin * .12, clamp(a.a * 1.5, 0., 1.)) * .8; light = lerp(_Glow.rgb * float3(1., .55, .4), float3(1., .78, .36), heat * heat) * heat * 4.2 + _Glow.rgb * rim * (.07 + .06 * fine); }
              else if (k < 21.5) { float ice = smoothstep(.15, .75, Soft(r * 9.) * .5 + .5 - (r.y - .5) * .5), h = Hash(floor(r * 170.)); skin = lerp(skin, float3(.80, .86, .92), ice * .16) * (.35 + .65 * b.w); light = skin * lerp((float3)1., _Glow.rgb, .35) * (.10 + .55 * pow(clamp(dot(N, normalize(float3(.25, .9, .30))) * .5 + .5, 0., 1.), 2.)) + _Glow.rgb * (rim * .10 + edge * .03) + float3(.8, .93, 1.) * step(.994, h) * pow(max(sin(t * 2.2 + h * 900.), 0.), 12.) * 1.3; }
              else if (k < 22.5) { float low = smoothstep(0., .62, r.y), gone = Soft(r * float3(9., 6., 9.) + float3(0., -t * .7, t * 1.1)) * .5 + .5; OB_GONE(gone > .36 + low * 1.1) float n = Soft(r * float3(6., 3.5, 6.) + float3(0., -t * .45, t * 1.0)) + .35 * fine, thread = pow(1 - clamp(abs(n), 0., 1.), 11.), form = pow(clamp(dot(N, normalize(float3(.25, .9, .30))) * .5 + .5, 0., 1.), 3.); light = skin * lerp((float3)1., _Glow.rgb, .45) * (.22 + 1.5 * form) * b.w + _Glow.rgb * (.02 + form * .07 * b.w + thread * .05) + lerp(_Glow.rgb, (float3)1., .6) * (rim * .75 + edge * .10) + float3(.9, .97, 1.) * (1. - smoothstep(0., .08, .36 + low * 1.1 - gone)) * 1.1; }
              else if (k < 23.5) { float n = Soft(r * float3(19., 7., 19.)) + .5 * Soft(r * 47.); OB_GONE(n > lerp(.18, 1.15, smoothstep(.10, .95, r.y))) light = _Glow.rgb * (edge * .085 + rim * .05); }
              else if (k < 24.5) { float heat = a.a * clamp(.72 + .45 * flow + .25 * fine, 0., 1.5); skin *= .55 + .45 * b.w; light = skin * (.05 + heat * heat * 1.5) * b.w + float3(1., .66, .24) * heat * heat * heat * .9 + _Glow.rgb * rim * (.22 + .2 * fine); }
              else { float n = Soft(r * 8. + floor(t * 13.) * 7.3), vein = pow(1 - clamp(abs(n), 0., 1.), 26.) * step(.35, Hash(float3(floor(t * 13.), 3., 5.))); light = _Glow.rgb * (vein * 1.6 + rim * .50 + edge * .10 + a.a * .25); }
              float3 six = CUBE(N, _Cube), c = Lit(o, pos, V, N, Ng, skin, b.z, 0., six * b.w) + six * rim * .25 * skin + light + _Glow.rgb * seam * 1.6; if (k > 20.5 && k < 21.5) c += Through(pos, V, N, b.w * edge) * float3(.5, .8, 1.) * .25; return Finish(c, o, pos, at); }
            half4 Frag(Mid i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
            #if defined(OB_FADES)
                if (_Mask > .5 || _Pattern < 18.5) clip(_Solid - frac(52.9829189 * frac(dot(floor(i.clip.xy), float2(.06711056, .00583715)))) * .99 - .005);
            #endif
                Place o; o.room = _Room; o.power = _Power; o.lo = _RoomMin.xyz; o.hi = _RoomMax.xyz; o.eye = _RoomEye.xyz; half4 a = SAMPLE_TEXTURE2D(_A, sampler_A, i.uv), b = SAMPLE_TEXTURE2D(_B, sampler_B, i.uv); float3 Ng = normalize(i.normal), N = Bumped(b.xy, Ng, i.tangent, .04), V = normalize(GetCameraPositionWS() - i.pos);
                UNITY_BRANCH if (_Mask < .5 && _Pattern > 18.5) return Called(o, a, b, i.rest, i.pos, N, Ng, V, i.clip.xy);
                UNITY_BRANCH if (_Mask > .5)
                {
                    half rest = max(0, 1 - max(a.r, max(a.g, a.b)) * 1.4), grow = 0; half3 base = (Printed(i.rest, _Suit.rgb, _Trim.rgb) * a.r + _Trim.rgb * a.g + (i.rest.x < 0 ? _GloveL.rgb : _GloveR.rgb) * a.b) * 1.05 + half3(.012, .014, .016) * rest, light = a.a > .3 ? _Glow.rgb * a.a * a.a * 1.6 : 0;
                    UNITY_BRANCH if (_Infected > .01) { float3 q = i.rest * 9; grow = smoothstep(-.06, .06, _Infected * 1.5 - .62 - .5 * (Soft(q) + .5 * Soft(q * 2.3 + 5) + .3 * Soft(q * 5.1)) - (b.a - .7) * .3); base = lerp(base, half3(.20, .055, .06), grow * .85); }
                    float2 hole = Torn(i.rest); base = lerp(base, _Smear.w > .01 && abs(i.rest.x) > .36 ? _Smear.rgb : half3(.16, .006, .006), hole.y * .86); base = lerp(base, _Inner.rgb, hole.x); b.z = lerp(b.z, .16, hole.y);
                    float2 f = (i.rest.xy - float2(0, .796)) / float2(.108, .083); float ff = dot(f, f); if (i.rest.z > .10 && ff < 1) { half2 e = Visor(f); base = lerp(half3(.009, .011, .013), base, smoothstep(.86, 1, ff)); b.z = .08; N = Ng; light += lerp(_Glow.rgb, half3(1, .16, .05), saturate(_Infected * 1.6 - .3)) * (e.x * 1.5 + e.y); grow = 0; }
                    return Finish(Lit(o, i.pos, V, N, Ng, base, lerp(b.z, .3, grow), 0, CUBE(N, _Cube) * b.w) + light + base * _Flash, o, i.pos, i.clip.xy);
                }
                half3 skin = a.rgb * a.rgb * _Suit.rgb; float2 hole = Torn(i.rest); half strands = .72 + .40 * Soft(i.rest * float3(150, 38, 150)) + .18 * Soft(i.rest * 95); skin = lerp(skin, _Smear.rgb * 1.5, hole.y * .8); skin = lerp(skin, _Inner.rgb * strands, hole.x) * (1 - 2.6 * hole.x * (1 - hole.x)); b.z = lerp(b.z, .14, hole.y); a.a *= 1 - hole.x; half3 raw = _Inner.rgb * hole.x * strands * strands * (.030 + _Pulse * .09); half3 six = CUBE(N, _Cube), c = Lit(o, i.pos, V, N, Ng, skin, b.z, 0, six * b.w); half rim = pow(1 - saturate(dot(N, V)), 3); c += six * rim * .25 * skin + skin * a.a * (1.6 + _Pulse * 3) * 2.2 + skin * _Flash + raw + Through(i.pos, V, N, b.w * pow(1 - saturate(dot(Ng, V)), 2)) * (skin * .9 + .012) * (1 - hole.x); return Finish(c, o, i.pos, i.clip.xy);
            }
            ENDHLSL
        }
    }
}
