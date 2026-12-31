// Spells: one mesh of light, added to the picture. The numbers of each face say what is drawn on it: a seal, a dome, a trail, a whirl, a ghost, a rune,
// a star. The same arithmetic as "magic" in play/src/look.js.
Shader "Outbreak/Magic"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+5" }
        Pass
        {
            Name "Magic" Tags { "LightMode" = "UniversalForward" } Cull Off ZWrite Off Blend One One, Zero One
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Facility.hlsl"
            struct In { float3 position : POSITION; float2 uv : TEXCOORD0; float4 how : TEXCOORD1; half4 tint : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Mid { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float4 how : TEXCOORD1; half4 tint : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            Mid Vert(In i) { Mid o = (Mid)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float3 p = i.position; o.clip = TransformWorldToHClip(p); o.uv = i.uv; o.how = i.how; o.tint = half4(i.tint.bgr * exp(-distance(p, GetCameraPositionWS()) * _ObFog * .6), i.tint.a); return o; }
            float Dice(float3 p) { p = frac(p * .3183099 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float grain(float3 p) { float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(lerp(Dice(i), Dice(i + float3(1, 0, 0)), f.x), lerp(Dice(i + float3(0, 1, 0)), Dice(i + float3(1, 1, 0)), f.x), f.y), lerp(lerp(Dice(i + float3(0, 0, 1)), Dice(i + float3(1, 0, 1)), f.x), lerp(Dice(i + float3(0, 1, 1)), Dice(i + float3(1, 1, 1)), f.x), f.y), f.z); }
            float Line(float d, float w, float px) { float k = w; w = max(w, px * .8); k = min(1., k / w * 1.25); return k * smoothstep(w + px, w * .4, abs(d)) + k * .22 * exp(-abs(d) * 26.); }
            float number(float n) { return frac(sin(n * 12.9898 + 4.1) * 43758.547); }
            float stroke(float2 p, float2 a, float2 b) { float2 v = b - a, q = p - a; return length(q - v * clamp(dot(q, v) / max(dot(v, v), 1e-4), 0., 1.)); }
            float2 knot(float n) { n = floor(n * 9.); return float2(fmod(n, 3.) - 1., floor(n / 3.) - 1.) * float2(.46, .72); }
            float glyph(float2 p, float seed) { float d = stroke(p, float2((number(seed) - .5) * .5, -.72), float2((number(seed) - .5) * .5, .72)); for (int i = 0; i < 3; i++) { float s = seed * 3.7 + float(i) * 5.3; d = min(d, stroke(p, knot(number(s)), knot(number(s + 1.7)))); } if (number(seed + 9.) > .6) d = min(d, abs(length(p - float2(0., .3)) - .24)); return d; }
            float sides(float2 p, float n, float turn) { float a = atan2(p.y, p.x) + turn, s = 6.2831853 / n; return cos(floor(.5 + a / s) * s - a) * length(p); }
            // A seal: rings, a band of runes, two triangles and a square that turn against each other, and small circles at the points. It is drawn about once when it opens.
            float seal(float2 p, float seed, float drawn, float t) {
              float r = length(p), a = atan2(p.y, p.x), px = fwidth(p.x) + fwidth(p.y); if (r > 1.) return 0.; float k = Line(r - .965, .010, px) + Line(r - .925, .004, px) + Line(r - .735, .006, px) + .7 * Line(r - .30, .006, px);
              float n = 16., turn = a / 6.2831853 * n + t * .35, id = floor(turn); float2 q = float2((frac(turn) - .5) * 6.2831853 * r / n, r - .83) / .078; if (abs(q.y) < 1.2 && px < .12) k += smoothstep(.20 + px * 6., .04, glyph(q, fmod(id, n) + seed * 7.));
              if (r < .75) { float s = seed * .7 + t * .12; k += Line(sides(p, 3., s) - .3675, .007, px) + Line(sides(p, 3., s + 3.14159) - .3675, .007, px) + .6 * Line(sides(p, 4., -s * 1.6) - .40, .004, px); for (int i = 0; i < 6; i++) { float w = float(i) * 1.0471976 - s; float2 c = float2(cos(w), sin(w)) * .60; float d = length(p - c); if (d < .16) k += Line(d - .075, .006, px) + .8 * smoothstep(.03, .0, d); } }
              k += .06 * (1. - r) + .02; float about = frac(a / 6.2831853 + .25); return k * smoothstep(0., .12, drawn * 1.15 - about) * smoothstep(1., .985, r);
            }
            // Circles through each other's middle, for ever: everything else in the dome follows from them.
            float flower(float2 p, float w, float px) { float2 q = float2(p.x - p.y * .57735, p.y * 1.1547), c = floor(q + .5); float k = 0.; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 g = c + float2(x, y), m = float2(g.x + g.y * .5, g.y * .8660254); k = max(k, Line(length(p - m) - 1., w, px)); } return k; }
            float dome(float2 p, float come, float t) { float r = length(p), px = fwidth(p.x) + fwidth(p.y), k = .62 * flower(p * 3.2, .020, px * 3.2) + .5 * Line(sides(p, 6., .5236 + t * .05) - .52, .006, px) + .5 * Line(sides(p, 6., -t * .05) - .52, .006, px) + .8 * Line(r - .30, .006, px) + .8 * Line(r - .60, .005, px);
              float n = 40., turn = atan2(p.y, p.x) / 6.2831853 * n - t * .5; float2 q = float2((frac(turn) - .5) * 6.2831853 * r / n, r - .905) / .062; if (abs(q.y) < 1.2) k += smoothstep(.26 + px * 8., .05, glyph(q, fmod(floor(turn), n) + 3.)); k += Line(r - .985, .008, px) + Line(r - .83, .004, px); float wave = frac(t * .28); k *= .75 + 1.6 * exp(-abs(r - wave * 1.1) * 12.) * (1. - wave); return (k + .09) * smoothstep(0., .15, come * 1.2 - (1. - r)); }
            float3 whirl(float2 p, float shell, float t) {
              float a = p.x * 6.2831853, h = p.y, w = a + h * 4.4 - t * (shell > .5 ? 5.2 : 3.6); float2 c = float2(cos(w), sin(w)); float n = grain(float3(c * 1.7, h * 2.6 - t * 1.9)) * .62 + grain(float3(c * 4.1, h * 6. - t * 3.4 + 7.)) * .38, arm = sin(a * 2. + h * 7. - t * 4.6), strand = pow(clamp(1. - abs(frac(w * .9549 + n * .8) - .5) * 2.6, 0., 1.), 2.), k = smoothstep(.42, .86, n) + strand * .55;
              float3 fire = lerp(float3(1., .13, .012), float3(1., .62, .16), clamp(k * .9, 0., 1.)), ice = lerp(float3(.03, .22, .9), float3(.5, .9, 1.), clamp(k * .9, 0., 1.)); return lerp(ice, fire, smoothstep(-.35, .35, arm)) * k * smoothstep(0., .08, h) * smoothstep(1., .72, h) * (.65 + .5 * abs(arm)); }
            float3 magic(float2 p, float4 how, float4 tint, float t) {
              how.w = floor(how.w + .5); float k; if (how.x < .5) k = seal(p, how.w, how.z, t); else if (how.x < 1.5) k = dome(p, how.z, t) * .36; else if (how.x < 2.5) { float v = abs(p.y), n = grain(float3(p.x * 9. - t * 14., how.w, p.y * 2.)); k = (exp(-v * v * 26.) * 1.3 + exp(-v * v * 4.) * .38 * (.5 + n)) * smoothstep(1., .7, v); } else if (how.x < 3.5) return whirl(p, how.z, t) * tint.a * how.y * .30;
              else if (how.x < 4.5) k = .55 + 1.1 * grain(float3(p * float2(3., 7.) - float2(0., t * 1.6), 2.)); else if (how.x < 5.5) { float d = glyph(p * 1.05, how.w); k = smoothstep(.13, .03, d) + .42 * exp(-d * 6.5) * smoothstep(1., .6, max(abs(p.x), abs(p.y))); }
              else { float r = length(p), a = atan2(p.y, p.x); if (r > 1.) return float3(0, 0, 0); float f = (1. - r) * (1. - r); k = f * (.016 / (r * r + .012)) + f * .55 * pow(abs(cos(a * 2. + how.w + t * .7)), 26.) + f * .3 * pow(abs(cos(a * 3. - how.w - t * .5)), 40.); }
              float3 c = tint.rgb * k; return (c + float3(1, 1, 1) * max(k - 1., 0.) * .22 * max(tint.r, max(tint.g, tint.b))) * tint.a * how.y * .55; }
            half4 Frag(Mid i) : SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); return half4(Encoded(saturate(Film(magic(i.uv, i.how, i.tint, _ObTime) / max(_ObExposure, .7)))), 0); }
            ENDHLSL
        }
    }
}
