#ifndef OUTBREAK_FACILITY
#define OUTBREAK_FACILITY
// The way the facility is shaded. The same arithmetic as Tools/Viewer/look.glsl.js: what the viewer shows is what the headset shows.
// Pictures hold square roots of light, so they are read raw and squared here. Colours are worked out as a film print would show them and turned back
// into linear light at the very end, because the headset's picture is one that the graphics card encodes itself.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

TEXTURE2D_ARRAY(_ObAlbedo); SAMPLER(sampler_ObAlbedo); TEXTURE2D_ARRAY(_ObSurface); SAMPLER(sampler_ObSurface); TEXTURE2D_ARRAY(_ObLight); SAMPLER(sampler_ObLight);
TEXTURE2D(_ObReflectMains); SAMPLER(sampler_ObReflectMains); TEXTURE2D(_ObReflectEmergency); TEXTURE2D(_ObDecals); SAMPLER(sampler_ObDecals);
float _ObTime, _ObFog, _ObExposure, _ObPages; int _ObLamps; float4 _ObFogColor, _ObLampAt[6], _ObLampColor[6]; int _ObShades, _ObSpots; float4 _ObShadeAt[5], _ObShadeTo[5], _ObSpotAt[8], _ObSpotIs[8];

static const half METAL[16] = { 0, 0, 0, 1, .3, .85, .85, 0, 0, 0, 0, 0, 0, 0, 0, .2 };
half Lum(half3 c) { return dot(c, half3(.2126, .7152, .0722)); }
float2 Octa(float3 d) { d /= abs(d.x) + abs(d.y) + abs(d.z); float2 p = d.xz; if (d.y < 0) p = (1 - abs(p.yx)) * float2(p.x >= 0 ? 1 : -1, p.y >= 0 ? 1 : -1); return p * (126.0 / 128.0) * .5 + .5; }

// What a room looks like from its middle, in four degrees of blur: a sheet of 16 by 16 tiles, read like a page, for the mains and one for
// the emergency lamps. The tiles repeat their neighbours' texels at the edge, so they can lie side by side.
float2 Tile(float2 p, float n) { float row = floor(n / 16); return (float2(n - row * 16, 15 - row) + p) / 16; }
half3 SeenIn(float2 p, float layer, half mix, half power)
{
    half3 a = 0, c = 0; float2 u = Tile(p, layer), v = Tile(p, layer + 1);
    UNITY_BRANCH if (power > .004) { half3 m = SAMPLE_TEXTURE2D_LOD(_ObReflectMains, sampler_ObReflectMains, u, 0).rgb, n = SAMPLE_TEXTURE2D_LOD(_ObReflectMains, sampler_ObReflectMains, v, 0).rgb; m = lerp(m, n, mix); a = m * m; }
    UNITY_BRANCH if (power < .996) { half3 m = SAMPLE_TEXTURE2D_LOD(_ObReflectEmergency, sampler_ObReflectMains, u, 0).rgb, n = SAMPLE_TEXTURE2D_LOD(_ObReflectEmergency, sampler_ObReflectMains, v, 0).rgb; m = lerp(m, n, mix); c = m * m; }
    return lerp(c, a, power) * 4;
}
half3 Seen(float3 d, half blur, float room, half power) { half b = clamp(blur, 0, 3), f = floor(min(b, 2)); return SeenIn(Octa(d), room * 4 + f, b - f, power); }

struct Place { float room; half power; float3 lo, hi, eye; };
half3 Reflection(Place o, float3 pos, float3 r, half blur) { r += 1e-5; float3 t = max((o.hi - pos) / r, (o.lo - pos) / r); float k = min(t.x, min(t.y, t.z)); return Seen(normalize(pos + r * max(k, 0) - o.eye), blur, o.room, o.power); }
half3 Baked(float2 uv, float page, half power)
{
    half3 a = 0, b = 0;
    UNITY_BRANCH if (power > .004) { a = SAMPLE_TEXTURE2D_ARRAY_LOD(_ObLight, sampler_ObLight, uv, page, 0).rgb; a *= a; }
    UNITY_BRANCH if (power < .996) { b = SAMPLE_TEXTURE2D_ARRAY_LOD(_ObLight, sampler_ObLight, uv, page + _ObPages, 0).rgb; b *= b; }
    return lerp(b, a, power) * 4;
}
// Which circuit a lamp hangs on: 0 the game's own, 1 mains, 2 emergency, 3 always; times sixteen, plus how strongly it burns.
half Glowing(float g, half power) { float k = floor(g / 16); return (g - k * 16) * (k < .5 ? 0 : k < 1.5 ? power : k < 2.5 ? 1 - power : 1); }

half3 Film(float3 c) { float3 x = max(c * _ObExposure, 0); c = mul(float3x3(.59719, .35458, .04823, .07600, .90834, .01566, .02840, .13383, .83777), x) * 2; c = (c * (c + .0245786) - .000090537) / (c * (.983729 * c + .4329510) + .238081); c = saturate(mul(float3x3(1.60475, -.53108, -.07367, -.10208, 1.10813, -.00605, -.00327, -.07276, 1.07602), c)); return max(1.055 * pow(c, 1 / 2.4) - .055, 0); }      // ACES: the reference print (Hill's fit), as a screen shows it
half3 Encoded(half3 c) { return c * (c * (c * .305306011 + .682171111) + .012522878); }      // display values to linear ones
half Grain(float2 px) { return (frac(52.9829189 * frac(dot(px, float2(.06711056, .00583715)))) - .5) / 255; }
// Light that hangs in the air round the nearest lamp that moves: what the haze sends to the eye on the whole way to what lies behind.
half3 Beams(float3 v, float d)
{
#if defined(OB_CHEAP)
    return 0;
#else
    float3 c = 0; for (int i = 0; i < min(_ObLamps, 1); i++) { float3 q = _ObLampAt[i].xyz - GetCameraPositionWS(); float r = _ObLampAt[i].w, b = dot(q, v), h = max(dot(q, q) - b * b, 0); UNITY_BRANCH if (h < r * r && b > -r) { float s = rsqrt(h + .02), k = 1 - h / (r * r); c += _ObLampColor[i].rgb * (k * k * s * (atan((d - b) * s) + atan(b * s))); } } return c * _ObFog * .16;
#endif
}
half3 Air(half3 c, Place o, float3 pos) { float3 v = pos - GetCameraPositionWS(); float d = length(v); v /= max(d, 1e-4); half3 air = Seen(v, 3, o.room, o.power > .5 ? 1 : 0) * .55 + _ObFogColor.rgb; return lerp(air, c, exp(-d * _ObFog)) + Beams(v, d); }
half3 Shown(half3 c, Place o, float3 pos, float2 px) { return saturate(Film(Air(c, o, pos)) + Grain(px)); }
half4 Finish(half3 c, Place o, float3 pos, float2 px) { return half4(Encoded(Shown(c, o, pos, px)), 1); }
// Something half transparent, blended in linear light so that it looks as if it had been blended on the screen.
half4 Over(half3 shown, half a) { return half4(Encoded(shown), 1 - pow(max(1 - a, 1e-4), 2.2 - 1.2 * Lum(shown))); }

half3 Lit(Place o, float3 pos, float3 V, float3 N, float3 Ng, half3 base, half rough, half metal, half3 lm)
{
    half3 F0 = lerp(half3(.04, .04, .04), base, metal); float3 R = reflect(-V, N); half nv = saturate(dot(N, V)), g = 1 - rough; half3 F = F0 + (max(g.xxx, F0) - F0) * pow(1 - nv, 5);
    lm *= 1 + .8 * (N.y - Ng.y) * (1 - abs(Ng.y)); half3 far = Reflection(o, pos, R, rough * 4.2 - .6);
#if defined(OB_CHEAP)
    half open = clamp(Lum(lm) * 12, .15, 1.1);
#else
    half open = clamp(Lum(lm) / (Lum(Reflection(o, pos, N, 3)) * .8 + .004), .15, 1.3);
#endif
    UNITY_BRANCH if (rough < .22) { half w = 1 - smoothstep(.06, .22, rough); far = lerp(far, far + lm * half3(.92, 1, 1.05) * (.07 + .40 * smoothstep(-.02, .10, R.y - .22 + N.x * .6)), w); open = lerp(open, 3, w); }      // standing water shows the room, however dark its floor is
    half3 c = base * (1 - metal) * lm + far * F * open * (1 - .35 * rough);
    for (int i = 0; i < _ObLamps; i++)
    {
        float3 L = _ObLampAt[i].xyz - pos; float r = _ObLampAt[i].w, d2 = dot(L, L), w = saturate(1 - d2 * d2 / (r * r * r * r));
        UNITY_BRANCH if (w > 0) { float d = sqrt(d2); L /= d; half nl = saturate(dot(N, L)); float3 H = normalize(L + V); float a = rough * rough + .02, nh = saturate(dot(N, H)), q = nh * nh * (a * a - 1) + 1; c += _ObLampColor[i].rgb * (w * w * nl / (d2 + .05)) * (base * (1 - metal) + F0 * min(a * a / (q * q) * .25, 8)); }
    }
    return c;
}
// How much of the baked light a body lets through on its way here. A body is an egg: L is scaled so that it becomes a ball.
half Shaded(float3 pos)
{
    half open = 1; for (int i = 0; i < _ObShades; i++)
    {
        float4 a = _ObShadeAt[i], b = _ObShadeTo[i]; float3 q = a.xyz - pos; q.y *= b.w; float dark = length(b.xyz); float3 L = normalize(float3(b.x, b.y * b.w, b.z)); float t = dot(q, L);
        UNITY_BRANCH if (t > -.1 && t < 4) { float d = length(q - L * t), r0 = a.w * (1.1 + t * .30), r1 = a.w * .35, k = saturate((r0 - d) / (r0 - r1)); open *= 1 - dark * k * k * (3 - 2 * k) * smoothstep(-.1, .15, t) * (1 - t * .25); }
    }
    return open;
}
float3 Bumped(half2 s, float3 Ng, float4 tangent, half least) { half2 n = s * 2 - 1; float3 T = normalize(tangent.xyz - Ng * dot(Ng, tangent.xyz)), B = cross(Ng, T) * tangent.w; return normalize(Ng * sqrt(max(least, 1 - dot(n, n))) + T * n.x + B * n.y); }

// Light for things that move: six colours, from -x, +x, -y, +y, -z, +z.
#define CUBE(n, six) ((n.x < 0 ? six[0].rgb : six[1].rgb) * (n.x * n.x) + (n.y < 0 ? six[2].rgb : six[3].rgb) * (n.y * n.y) + (n.z < 0 ? six[4].rgb : six[5].rgb) * (n.z * n.z))
float Hash(float3 p) { p = frac(p * float3(.1031, .1030, .0973)); p += dot(p, p.yxz + 33.33); return frac((p.x + p.y) * p.z); }
float Soft(float3 p)
{
    float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y), lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z) * 2 - 1;
}
// What a room has taken on: water that lies on its floor and ripples, and growth that creeps out of its nodes. See Show/Traces.cs.
float3 Trace(float3 pos, float3 Ng, inout float3 N, inout half3 base, inout half rough)
{
    float3 burn = 0; for (int i = 0; i < _ObSpots; i++)
    {
        float4 a = _ObSpotAt[i], w = _ObSpotIs[i]; float3 v = pos - a.xyz; float d = length(v) / a.w; UNITY_BRANCH if (d > 1) continue; float n = Soft(pos * 3.1 + w.w) * .6 + Soft(pos * 8.3) * .3;
        UNITY_BRANCH if (w.x < 1.5)
        {
            if (Ng.y < .6 || abs(v.y) > .25) continue; float k = 1 - smoothstep(.80, 1, d + n * .30 + (1 - w.y) * .8); base *= .58 + .42 * smoothstep(.6, 1, d + n * .3 + (1 - w.y) * .6); rough = lerp(rough, .05, k);
            float q = length(v.xz), f = q - w.z * .55, r = sin(f * 70) * exp(-w.z * 1.8 - abs(f) * 16) * .35 * k; N = normalize(lerp(N, Ng, k * .92) + float3(Soft(pos * 5 + _ObTime * .25), 0, Soft(pos * 5 + 40 - _ObTime * .22)) * .035 * k + float3(v.x, 0, v.z) / max(q, .01) * r);
        }
        else
        {
            float m = w.y * 1.35 - d + n * .62, c = smoothstep(.10, .30, m), e = Soft(pos * 5.2 + 7) + .5 * Soft(pos * 12), vein = (1 - smoothstep(.02, .20, abs(e))) * smoothstep(-.30, .05, m), k = max(c * .93, vein * .85); if (k < .01) continue;
#if !defined(OB_CHEAP)
            N = normalize(N + float3(Soft(pos * 9), Soft(pos * 9 + 31), Soft(pos * 9 + 67)) * .55 * k);
#endif
            base = lerp(base, lerp(lerp(half3(.060, .030, .022), half3(.20, .062, .055), saturate(.5 + e)), half3(.095, .012, .018), vein), k); rough = lerp(rough, .30 + .25 * abs(e), k); burn += float3(.16, .020, .022) * vein * k * (.25 + .75 * pow(saturate(.5 + .5 * sin(w.z - d * 7)), 3)) * w.y;
        }
    }
    return burn;
}
#endif
