// The way the facility is shaded: the same arithmetic as Assets/OUTBREAK/Resources/Shaders, written for a browser. Places are in the game's own left
// handed space (z goes ahead); only the matrix at the very end knows that a browser looks the other way. Colours end as display values.
const head = (o, stage) => `#version 300 es
${o.both ? '#extension GL_OVR_multiview2 : require\n' + (stage === 'v' ? 'layout(num_views = 2) in;\n#define VIEW gl_ViewID_OVR\n' : '') : '#define VIEW 0u\n'}precision highp float; precision highp int; precision mediump sampler2DArray; precision mediump sampler2D;
#define half mediump float
#define half2 mediump vec2
#define half3 mediump vec3
#define half4 mediump vec4
${o.cheap ? '#define CHEAP\n' : ''}`;
const corner = `uniform mat4 uView[2]; uniform vec3 uEye[2]; flat out vec3 vEye; vec4 place(vec3 p) { vEye = uEye[VIEW]; return uView[VIEW] * vec4(p, 1.); }\n`;

const facility = `
uniform sampler2DArray uAlbedo, uSurface, uLight; uniform sampler2D uMains, uEmergency, uDecals; uniform float uTime, uFog, uExposure, uPages; uniform vec3 uFogColor; uniform int uLamps; uniform vec4 uLamp[6]; uniform vec3 uLampColor[6];
uniform float uRoom, uPower; uniform vec3 uRoomMin, uRoomMax, uRoomEye; uniform int uShades; uniform vec4 uShadeAt[5], uShadeTo[5]; flat in vec3 vEye; out vec4 result;
const half METAL[16] = float[16](0.,0.,0.,1.,.3,.85,.85,0.,0.,0.,0.,0.,0.,0.,0.,.2);
half lum(half3 c) { return dot(c, vec3(.2126, .7152, .0722)); }
vec2 octa(vec3 d) { d /= abs(d.x) + abs(d.y) + abs(d.z); vec2 p = d.xz; if (d.y < 0.) p = (1. - abs(p.yx)) * vec2(p.x >= 0. ? 1. : -1., p.y >= 0. ? 1. : -1.); return p * (126. / 128.) * .5 + .5; }
vec2 tile(vec2 p, float n) { float row = floor(n / 16.); return (vec2(n - row * 16., 15. - row) + p) / 16.; }
half3 seenIn(vec2 p, float layer, half mixed, half power) {
  half3 a = vec3(0.), c = vec3(0.); vec2 u = tile(p, layer), v = tile(p, layer + 1.);
  if (power > .004) { half3 m = mix(textureLod(uMains, u, 0.).rgb, textureLod(uMains, v, 0.).rgb, mixed); a = m * m; }
  if (power < .996) { half3 m = mix(textureLod(uEmergency, u, 0.).rgb, textureLod(uEmergency, v, 0.).rgb, mixed); c = m * m; }
  return mix(c, a, power) * 4.; }
half3 seen(vec3 d, half blur, half power) { half b = clamp(blur, 0., 3.), f = floor(min(b, 2.)); return seenIn(octa(d), uRoom * 4. + f, b - f, power); }
half3 reflection(vec3 pos, vec3 r, half blur) { r += 1e-5; vec3 t = max((uRoomMax - pos) / r, (uRoomMin - pos) / r); float k = min(t.x, min(t.y, t.z)); return seen(normalize(pos + r * max(k, 0.) - uRoomEye), blur, uPower); }
half3 baked(vec2 uv, float page) { half3 a = vec3(0.), b = vec3(0.); if (uPower > .004) { a = textureLod(uLight, vec3(uv, page), 0.).rgb; a *= a; } if (uPower < .996) { b = textureLod(uLight, vec3(uv, page + uPages), 0.).rgb; b *= b; } return mix(b, a, uPower) * 4.; }
half glowing(float g) { float k = floor(g / 16.); return (g - k * 16.) * (k < .5 ? 0. : k < 1.5 ? uPower : k < 2.5 ? 1. - uPower : 1.); }
half3 film(vec3 c) { c *= uExposure; vec3 x = max(c - .002, 0.); c = (x * (6.2 * x + .5)) / (x * (6.2 * x + 1.7) + .06); float l = dot(c, vec3(.2126, .7152, .0722)); return max(mix(vec3(l), c, 1.02), 0.); }
half3 shown(vec3 c, vec3 pos) { vec3 v = pos - vEye; float d = length(v); vec3 air = seen(v / max(d, 1e-4), 3., uPower > .5 ? 1. : 0.) * .55 + uFogColor; c = mix(air, c, exp(-d * uFog)); return clamp(film(c) + (fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(.06711056, .00583715)))) - .5) / 255., 0., 1.); }
vec3 lit(vec3 pos, vec3 V, vec3 N, vec3 Ng, half3 base, half rough, half metal, half3 lm) {
  half3 F0 = mix(vec3(.04), base, metal); vec3 R = reflect(-V, N); half nv = clamp(dot(N, V), 0., 1.), g = 1. - rough; half3 F = F0 + (max(vec3(g), F0) - F0) * pow(1. - nv, 5.);
  lm *= 1. + .8 * (N.y - Ng.y) * (1. - abs(Ng.y)); half3 far = reflection(pos, R, rough * 4.2 - .6);
#ifdef CHEAP
  half open = clamp(lum(lm) * 12., .15, 1.1);
#else
  half open = clamp(lum(lm) / (lum(reflection(pos, N, 3.)) * .8 + .004), .15, 1.3);
#endif
  if (rough < .22) { half w = 1. - smoothstep(.06, .22, rough); far = mix(far, far + lm * vec3(.92, 1., 1.05) * (.07 + .40 * smoothstep(-.02, .10, R.y - .22 + N.x * .6)), w); open = mix(open, 3., w); }      // standing water shows the room, however dark its floor is
  vec3 c = base * (1. - metal) * lm + far * F * open * (1. - .35 * rough);
  for (int i = 0; i < uLamps; i++) { vec3 L = uLamp[i].xyz - pos; float r = uLamp[i].w, d2 = dot(L, L), w = clamp(1. - d2 * d2 / (r * r * r * r), 0., 1.); if (w > 0.) { float d = sqrt(d2); L /= d; float nl = clamp(dot(N, L), 0., 1.); vec3 H = normalize(L + V); float a = rough * rough + .02, nh = clamp(dot(N, H), 0., 1.), q = nh * nh * (a * a - 1.) + 1.; c += uLampColor[i] * (w * w * nl / (d2 + .05)) * (base * (1. - metal) + F0 * min(a * a / (q * q) * .25, 8.)); } }
  return c; }
// How much of the baked light a body lets through on its way here. A body is an egg: L is scaled so that it becomes a ball.
half shaded(vec3 pos) { half open = 1.; for (int i = 0; i < uShades; i++) { vec4 a = uShadeAt[i], b = uShadeTo[i]; vec3 q = a.xyz - pos; q.y *= b.w; float dark = length(b.xyz); vec3 L = normalize(vec3(b.x, b.y * b.w, b.z)); float t = dot(q, L); if (t < -.1 || t > 4.) continue; float d = length(q - L * t); open *= 1. - dark * (1. - smoothstep(a.w * .35, a.w * (1.1 + t * .30), d)) * smoothstep(-.1, .15, t) * (1. - t * .25); } return open; }
vec3 bumped(half2 s, vec3 Ng, vec4 t, half least) { vec2 n = s * 2. - 1.; vec3 T = normalize(t.xyz - Ng * dot(Ng, t.xyz)), B = cross(Ng, T) * t.w; return normalize(Ng * sqrt(max(least, 1. - dot(n, n))) + T * n.x + B * n.y); }
`;
const noise = `
float hash(vec3 p) { p = fract(p * vec3(.1031, .1030, .0973)); p += dot(p, p.yxz + 33.33); return fract((p.x + p.y) * p.z); }
float soft(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3. - 2. * f); return mix(mix(mix(hash(i), hash(i + vec3(1, 0, 0)), f.x), mix(hash(i + vec3(0, 1, 0)), hash(i + vec3(1, 1, 0)), f.x), f.y), mix(mix(hash(i + vec3(0, 0, 1)), hash(i + vec3(1, 0, 1)), f.x), mix(hash(i + vec3(0, 1, 1)), hash(i + vec3(1, 1, 1)), f.x), f.y), f.z) * 2. - 1.; }\n`;
const cube = `uniform vec3 uCube[6]; half3 cube(vec3 n) { vec3 q = n * n; return (n.x < 0. ? uCube[0] : uCube[1]) * q.x + (n.y < 0. ? uCube[2] : uCube[3]) * q.y + (n.z < 0. ? uCube[4] : uCube[5]) * q.z; }\n` + noise;
// What a room has taken on: water that lies on its floor and ripples, and growth that creeps out of its nodes. See Show/Traces.cs.
const traces = noise + `uniform int uSpots; uniform vec4 uSpotAt[8], uSpotIs[8];
vec3 trace(vec3 pos, vec3 Ng, inout vec3 N, inout vec3 base, inout half rough) { vec3 burn = vec3(0.); for (int i = 0; i < uSpots; i++) { vec4 a = uSpotAt[i], w = uSpotIs[i]; vec3 v = pos - a.xyz; float d = length(v) / a.w; if (d > 1.) continue; float n = soft(pos * 3.1 + w.w) * .6 + soft(pos * 8.3) * .3;
  if (w.x < 1.5) { if (Ng.y < .6 || abs(v.y) > .25) continue; float k = 1. - smoothstep(.80, 1., d + n * .30 + (1. - w.y) * .8); base *= .58 + .42 * smoothstep(.6, 1., d + n * .3 + (1. - w.y) * .6); rough = mix(rough, .05, k); float q = length(v.xz), f = q - w.z * .55, r = sin(f * 70.) * exp(-w.z * 1.8 - abs(f) * 16.) * .35 * k; N = normalize(mix(N, Ng, k * .92) + vec3(soft(pos * 5. + uTime * .25), 0., soft(pos * 5. + 40. - uTime * .22)) * .035 * k + vec3(v.x, 0., v.z) / max(q, .01) * r); }
  else { float m = w.y * 1.35 - d + n * .62, c = smoothstep(.10, .30, m), e = soft(pos * 5.2 + 7.) + .5 * soft(pos * 12.), vein = (1. - smoothstep(.02, .20, abs(e))) * smoothstep(-.30, .05, m); float k = max(c * .93, vein * .85); if (k < .01) continue;
#ifndef CHEAP
    N = normalize(N + vec3(soft(pos * 9.), soft(pos * 9. + 31.), soft(pos * 9. + 67.)) * .55 * k);
#endif
    base = mix(base, mix(mix(vec3(.060, .030, .022), vec3(.20, .062, .055), clamp(.5 + e, 0., 1.)), vec3(.095, .012, .018), vein), k); rough = mix(rough, .30 + .25 * abs(e), k); burn += vec3(.16, .020, .022) * vein * k * (.25 + .75 * pow(.5 + .5 * sin(w.z - d * 7.), 3.)) * w.y; } }
  return burn; }\n`;
const own = `uniform vec3 uOwn; half3 burning(half3 col) { return vKind.w > .5 && vKind.w < 16. ? uOwn * vKind.w * .5 : col * glowing(vKind.w) * .5; }\n`;
const model = `layout(location = 0) in vec3 position; layout(location = 1) in vec3 normal; layout(location = 2) in vec4 tang; layout(location = 3) in vec4 tint; layout(location = 4) in vec4 kind; layout(location = 5) in vec2 light;\n`;
const veins = `vec3 base = texture(uAlbedo, vec3(vKind.xy, float(k))).rgb; base = base * base * vTint * 2.05; half3 s = texture(uSurface, vec3(vKind.xy, float(k))).rgb; vec3 Ng = normalize(vNormal), N = bumped(s.xy, Ng, vTang, .05), V = normalize(vEye - vPos);`;

/** name: [corners, dots]. o.both: both eyes at once; o.cheap: one look at the walls less. */
export const programs = {
  facility: [model + corner + `out vec3 vPos, vNormal, vTint; out vec4 vTang, vKind; out vec3 vLight; void main() { vPos = position; vNormal = normal; vTang = tang; vTint = tint.rgb * tint.rgb; vKind = kind; vLight = vec3(light, floor(tint.a * 3. + .5)); gl_Position = place(position); }`,
    facility + traces + `in vec3 vPos, vNormal, vTint, vLight; in vec4 vTang, vKind; void main() { int k = int(vKind.z + .5); ${veins} half rough = s.z; vec3 burn = trace(vPos, Ng, N, base, rough); vec3 c = lit(vPos, V, N, Ng, base, rough, METAL[k & 15], baked(vLight.xy, vLight.z) * shaded(vPos)) + burn + vTint * glowing(vKind.w) * .5; result = vec4(shown(c, vPos), 1.); }`],
  marks: [model + corner + `out vec3 vPos, vNormal; out vec4 vKind; out vec3 vLight; void main() { vPos = position; vNormal = normal; vKind = kind; vLight = vec3(light, floor(tint.a * 3. + .5)); gl_Position = place(position); }`,
    facility + `in vec3 vPos, vNormal, vLight; in vec4 vKind; void main() { half4 t = texture(uDecals, vKind.xy); if (t.a < .01) discard; vec3 base = t.rgb * t.rgb, N = normalize(vNormal), V = normalize(vEye - vPos); vec3 c = lit(vPos, V, N, N, base, vKind.z, 0., baked(vLight.xy, vLight.z) * shaded(vPos)) + base * glowing(vKind.w); result = vec4(shown(c, vPos), t.a); }`],
  thing: [model + corner + `uniform mat4 uModel; out vec3 vPos, vNormal, vTint; out vec4 vTang, vKind; void main() { vPos = (uModel * vec4(position, 1.)).xyz; mat3 m = mat3(uModel); vNormal = m * normal; vTang = vec4(m * tang.xyz, tang.w); vTint = tint.rgb * tint.rgb; vKind = kind; gl_Position = place(vPos); }`,
    facility + cube + `in vec3 vPos, vNormal, vTint; in vec4 vTang, vKind; ${own} void main() { int k = int(vKind.z + .5); ${veins} vec3 c = lit(vPos, V, N, Ng, base, s.z, METAL[k & 15], cube(N) * shaded(vPos)) + burning(vTint); result = vec4(shown(c, vPos), 1.); }`],
  thingMarks: [model + corner + `uniform mat4 uModel; out vec3 vPos, vNormal; out vec4 vKind; void main() { vPos = (uModel * vec4(position, 1.)).xyz; vNormal = mat3(uModel) * normal; vKind = kind; gl_Position = place(vPos); }`,
    facility + cube + `in vec3 vPos, vNormal; in vec4 vKind; ${own} void main() { half4 t = texture(uDecals, vKind.xy); if (t.a < .01) discard; vec3 base = t.rgb * t.rgb, N = normalize(vNormal), V = normalize(vEye - vPos); vec3 c = lit(vPos, V, N, N, base, vKind.z, 0., cube(N)) + base * burning(vec3(1.)); result = vec4(shown(c, vPos), t.a); }`],
  // Living things: light comes from six directions, colour and relief from two pictures. The faces of the subjects are drawn here, behind their visors.
  figure: [`layout(location = 0) in vec3 position; layout(location = 1) in vec3 normal; layout(location = 2) in vec4 tang; layout(location = 3) in vec2 uv; layout(location = 4) in uvec4 joint; layout(location = 5) in vec4 weight; uniform vec4 uBone[120];\n` + corner + `out vec3 vPos, vNormal, vRest; out vec4 vTang; out vec2 vUV; void main() { ivec4 b = ivec4(joint) * 3; vec4 w = weight, p = vec4(position, 1.), x = uBone[b.x] * w.x + uBone[b.y] * w.y + uBone[b.z] * w.z + uBone[b.w] * w.w, y = uBone[b.x + 1] * w.x + uBone[b.y + 1] * w.y + uBone[b.z + 1] * w.z + uBone[b.w + 1] * w.w, z = uBone[b.x + 2] * w.x + uBone[b.y + 2] * w.y + uBone[b.z + 2] * w.z + uBone[b.w + 2] * w.w;
      vPos = vec3(dot(x, p), dot(y, p), dot(z, p)); vNormal = vec3(dot(x.xyz, normal), dot(y.xyz, normal), dot(z.xyz, normal)); vTang = vec4(dot(x.xyz, tang.xyz), dot(y.xyz, tang.xyz), dot(z.xyz, tang.xyz), tang.w); vUV = uv; vRest = position; gl_Position = place(vPos); }`,
    facility + cube + `uniform sampler2D uA, uB; uniform vec3 uSuit, uTrim, uGlow, uGloveL, uGloveR; uniform vec4 uFace, uFace2, uInner, uSmear, uWound[8]; uniform float uMask, uPulse, uInfected, uPattern, uFlash, uSolid; in vec3 vPos, vNormal, vRest; in vec4 vTang; in vec2 vUV;
// Where the skin is torn: x how deep, y how wet around it.
vec2 torn() { if (uInner.w < .5 && uSmear.w < .01) return vec2(0.); float n = soft(vRest * 34.) * .6 + soft(vRest * 83.) * .3; vec2 t = vec2(0.); if (uInner.w > .5) for (int i = 0; i < 8; i++) { vec4 w = uWound[i]; if (w.w <= 0.) continue; float d = length(vRest - w.xyz) / w.w + n * .42; t = max(t, vec2(1. - smoothstep(.70, .92, d), 1. - smoothstep(.75, 1.9, d))); }
  if (uSmear.w > .01) { float where = uMask > .5 ? smoothstep(.36, .62, abs(vRest.x)) : 1.; t.y = max(t.y, .92 * where * smoothstep(-.10, .12, uSmear.w * 1.7 - 1.05 + soft(vRest * 11.) * .55 + n * .35)); } return t; }
float oval(vec2 q, vec2 r) { return length(q / r) - 1.; }
float eye(vec2 q, float s, float k) {
  if (k < .5) return oval(q, vec2(.20, .25)); if (k < 1.5) return max(oval(q, vec2(.21, .22)), (q.y - .02 + q.x * .25) * 5.); if (k < 2.5) return max(abs(q.x) / .18, abs(q.y) / .20) - 1.; if (k < 3.5) return oval(q, vec2(.25, .075));
  if (k < 4.5) return abs(oval(q, vec2(.20, .24)) + .15) - .17; if (k < 5.5) return s > 0. ? oval(q, vec2(.24, .28)) : oval(q, vec2(.12, .13)); if (k < 6.5) return max(min(abs(q.x + q.y), abs(q.x - q.y)) / .05, max(abs(q.x), abs(q.y)) / .19) - 1.; return oval(q, vec2(.20, .25)); }
vec2 visor(vec2 p) {
  float open = uFace.x, wide = uFace.y, k = uFace2.z, d = 9., row = floor(p.y * 14.), bad = uFace2.y; p.x += bad * step(.62, hash(vec3(row, floor(uTime * 11.), 3.))) * (hash(vec3(row, floor(uTime * 17.), 7.)) - .5) * .5; vec2 at = uFace.zw * vec2(.17, .13) + vec2(0., .04);
  for (int i = 0; i < 2; i++) { float s = i == 0 ? -1. : 1.; vec2 q = p - at - vec2(s * (k > 6.5 && k < 7.5 ? 0. : .43), 0.); q.x *= s; float t = uFace2.x * .55; q = vec2(q.x + q.y * t, q.y - q.x * t) / (1. + .28 * wide); q.y /= max(open, .07); d = min(d, eye(q, s, k)); if (k > 7.5) { vec2 u = p - at - vec2(s * .17, .42); u.y /= max(open, .1); d = min(d, oval(u, vec2(.075, .085))); } }
  if (uFace2.w > .02) { float m = abs(p.y + .50 - sin(p.x * 26. + uTime * 31.) * .10 * uFace2.w * (1. - p.x * p.x * 9.)) / .03; if (abs(p.x) < .30) d = min(d, m - 1.); }
  float px = fwidth(d) + .02, dots = mix(.72 + .28 * sin(p.y * 88.), 1., clamp(fwidth(p.y) * 40., 0., 1.)); return vec2((1. - smoothstep(-px, px, d)) * dots, exp(-max(d, 0.) * 2.6) * .16); }
vec3 printed(vec3 p, vec3 suit, vec3 trim) {
  float k = uPattern, m = 0.; if (k < .5) return suit; if (k < 1.5) m = smoothstep(-.02, .02, sin((p.x + p.y) * 42.)) * step(abs(p.y - .47), .075); else if (k < 2.5) m = smoothstep(-.002, .002, p.x); else if (k < 3.5) m = max(smoothstep(.93, .97, cos(p.x * 90.)), smoothstep(.93, .97, cos(p.y * 90.))) * .8; else if (k < 4.5) m = smoothstep(.30, .36, soft(p * 11.) + .4 * soft(p * 29.)); else if (k < 5.5) m = step(.66, hash(floor(p * 9. + .5) + 5.)) * .75;
  else if (k < 6.5) m = (1. - smoothstep(.02, .10, abs(fract(soft(p * 5.) * 4.) - .5))) * .9; else if (k < 7.5) m = step(.62, hash(floor(p * 70.))) * .7;
  else if (k < 8.5) { vec2 c = floor(p.xy * vec2(6., 6.5) + .5), q = fract(p.xy * vec2(6., 6.5) + .5) - .5; float d = oval(q + vec2(0., .08), vec2(.15, .17)); for (int i = 0; i < 4; i++) { float x = (float(i) - 1.5) * .09; d = min(d, oval(q - vec2(x, .16 - abs(x) * .35), vec2(.04, .13))); } m = step(.55, hash(vec3(c, 2.))) * (1. - smoothstep(-.1, .1, d)); }
  else { vec2 q = p.xy * vec2(26., 10.); m = step(.35, hash(vec3(floor(q.x / 6.), floor(q.y), 1.))) * step(abs(fract(q.y) - .5), .34) * step(abs(fract(q.x) - .5), .16) * step(.5, mod(q.x, 6.)); }
  return mix(suit, trim * .9 + .02, m); }
void main() { if (uSolid < .995 && uSolid - fract(52.9829189 * fract(dot(floor(gl_FragCoord.xy), vec2(.06711056, .00583715)))) * .99 - .005 < 0.) discard;
  vec4 a = texture(uA, vUV), b = texture(uB, vUV); vec3 Ng = normalize(vNormal), N = bumped(b.xy, Ng, vTang, .04), V = normalize(vEye - vPos); vec2 f = (vRest.xy - vec2(0., .796)) / vec2(.108, .083), e = uMask > .5 ? visor(f) : vec2(0.);
  if (uMask > .5) { float rest = max(0., 1. - max(a.r, max(a.g, a.b)) * 1.4), grow = 0.; vec3 base = (printed(vRest, uSuit, uTrim) * a.r + uTrim * a.g + (vRest.x < 0. ? uGloveL : uGloveR) * a.b) * 1.05 + vec3(.012, .014, .016) * rest, light = a.a > .3 ? uGlow * a.a * a.a * 1.6 : vec3(0.);
    if (uInfected > .01) { vec3 q = vRest * 9.; grow = smoothstep(-.06, .06, uInfected * 1.5 - .62 - .5 * (soft(q) + .5 * soft(q * 2.3 + 5.) + .3 * soft(q * 5.1)) - (b.a - .7) * .3); base = mix(base, vec3(.20, .055, .06), grow * .85); }
    vec2 hole = torn(); base = mix(base, uSmear.w > .01 && abs(vRest.x) > .36 ? uSmear.rgb : vec3(.16, .006, .006), hole.y * .86); base = mix(base, uInner.rgb, hole.x); b.z = mix(b.z, .16, hole.y);
    float ff = dot(f, f); if (vRest.z > .10 && ff < 1.) { base = mix(vec3(.009, .011, .013), base, smoothstep(.86, 1., ff)); b.z = .08; N = Ng; light += mix(uGlow, vec3(1., .16, .05), clamp(uInfected * 1.6 - .3, 0., 1.)) * (e.x * 1.5 + e.y); grow = 0.; }
    result = vec4(shown(lit(vPos, V, N, Ng, base, mix(b.z, .3, grow), 0., cube(N) * b.w) + light + base * uFlash, vPos), 1.); return; }
  vec3 skin = a.rgb * a.rgb * uSuit; vec2 hole = torn(); float strands = .72 + .40 * soft(vRest * vec3(150., 38., 150.)) + .18 * soft(vRest * 95.); skin = mix(skin, uSmear.rgb * 1.5, hole.y * .8); skin = mix(skin, uInner.rgb * strands, hole.x) * (1. - 2.6 * hole.x * (1. - hole.x)); b.z = mix(b.z, .14, hole.y); a.a *= 1. - hole.x; vec3 raw = uInner.rgb * hole.x * strands * strands * (.030 + uPulse * .09); vec3 six = cube(N), c = lit(vPos, V, N, Ng, skin, b.z, 0., six * b.w); float rim = pow(1. - clamp(dot(N, V), 0., 1.), 3.); c += six * rim * .25 * skin + skin * a.a * (1.6 + uPulse * 3.) * 2.2 + skin * uFlash + raw; result = vec4(shown(c, vPos), 1.); }`],
  glass: [`layout(location = 0) in vec3 position; uniform mat4 uModel; uniform vec3 uSize;\n` + corner + `out vec3 vPos, vNormal; out vec2 vUV; void main() { vPos = (uModel * vec4(position, 1.)).xyz; vNormal = mat3(uModel) * vec3(0., 0., 1.); vUV = position.xy * uSize.xy; gl_Position = place(vPos); }`,
    facility + cube + `in vec3 vPos, vNormal; in vec2 vUV; void main() { vec3 V = normalize(vEye - vPos), N = normalize(vNormal); if (dot(N, V) < 0.) N = -N; float nv = clamp(dot(N, V), 0., 1.), F = .05 + .95 * pow(1. - nv, 5.), dirt = clamp(soft(vec3(vUV * 1.3, 1.)) * .5 + .35 * soft(vec3(vUV * vec2(9., 2.5), 4.)) + .1, 0., 1.) * .10; vec3 c = reflection(vPos, reflect(-V, N), .4) * F + cube(N) * dirt * .35; float a = clamp(F * .55 + dirt * .6 + .05, 0., 1.); result = vec4(shown(c / max(a, .02), vPos), a); }`],
  // Smoke, sparks, spores: drawn over the picture (1 - cover) or added to it (cover 0), in one go.
  puff: [`layout(location = 0) in vec3 position; layout(location = 1) in vec2 uv; layout(location = 2) in vec4 tint; layout(location = 3) in float glow; uniform float uFog;\n` + corner + `out vec2 vUV; out vec4 vTint; void main() { gl_Position = place(position); vUV = uv; vTint = vec4(tint.bgr * glow * exp(-distance(position, vEye) * uFog), tint.a); }`,
    facility + `uniform sampler2D uPuffs; in vec2 vUV; in vec4 vTint; void main() { vec4 t = texture(uPuffs, vec2(vUV.x, 1. - vUV.y)); result = vec4(film(vTint.rgb * t.rgb * t.a), vTint.a * t.a); }`],
  // Screens and glass: letters from their distance field, boxes, outlines and rings from arithmetic.
  panel: [`layout(location = 0) in vec3 position; layout(location = 1) in vec2 uv; layout(location = 2) in vec4 shape; layout(location = 3) in vec4 tint; uniform mat4 uModel;\n` + corner + `out vec2 vUV; flat out vec4 vShape; out vec4 vTint; void main() { gl_Position = place((uModel * vec4(position, 1.)).xyz); vUV = uv; vShape = shape; vTint = tint.bgra; }`,
    `uniform sampler2D uLetters; uniform float uBright; in vec2 vUV; flat in vec4 vShape; in vec4 vTint; out vec4 result; void main() { float mode = vShape.w, r = vShape.z, k; vec2 s = vShape.xy, w = fwidth(vUV); float field = texture(uLetters, vec2(vUV.x, 1. - vUV.y)).r, d = length(vUV), px = max(fwidth(d), 1e-4);
      if (mode < .5) { vec2 size = w * 1024.; k = clamp((field - .5) * 12. / max(max(size.x, size.y), 1e-4) + .5, 0., 1.); }
      else if (mode < 3.5) { vec2 q = abs(vUV) - s + r; float e = length(max(q, 0.)) + min(max(q.x, q.y), 0.) - r; if (mode >= 2.) { float h = (mode - 2.) * 50.; e = abs(e + h) - h; } k = clamp(.5 - e / max(w.x + w.y, 1e-4) * 1.4, 0., 1.); }
      else { k = clamp(.5 + (s.x - d) / px, 0., 1.); if (s.y > 0.) k *= clamp(.5 + (d - s.y) / px, 0., 1.); float turn = atan(vUV.x, -vUV.y) / 6.2831853; turn = turn < 0. ? turn + 1. : turn; if (r < .999 && turn > r) k = 0.; }
      result = vec4(vTint.rgb, vTint.a * k * uBright); }`],
  // The dark at the edge of the view while one moves fast, and the blink between two places.
  veil: [`layout(location = 0) in vec3 position; uniform mat4 uProject[2]; out vec3 vWay; void main() { gl_Position = uProject[VIEW] * vec4(position.xy, -position.z, 1.); vWay = position; }`,
    `uniform float uEdge, uDark, uHurt; in vec3 vWay; out vec4 result; void main() { float a = max(uDark, smoothstep(0., 1., clamp((uEdge - normalize(vWay).z) / .14, 0., 1.)) * .985), z = normalize(vWay).z, h = uHurt * .82 * smoothstep(0., 1., clamp((.93 - z) / .3, 0., 1.)); float both = 1. - (1. - a) * (1. - h); result = vec4(mix(vec3(.0104, .0142, .0155), vec3(.21, .012, .008), h * (1. - a) / max(both, .001)), both); }`],
};

export function build(gl, name, o) {
  const p = gl.createProgram(), [v, f] = programs[name], parts = [[gl.VERTEX_SHADER, head(o, 'v') + v], [gl.FRAGMENT_SHADER, head(o, 'f') + f]].map(([kind, text]) => { const s = gl.createShader(kind); gl.shaderSource(s, text); gl.compileShader(s); gl.attachShader(p, s); return s; }); gl.linkProgram(p);
  return { p, name, parts, at: null, ready(wait) { if (this.at) return true; const quick = gl.getExtension('KHR_parallel_shader_compile'); if (!wait && quick && !gl.getProgramParameter(p, quick.COMPLETION_STATUS_KHR)) return false; if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error(name + ': ' + (gl.getProgramInfoLog(p) || '') + parts.map((s) => gl.getShaderInfoLog(s) || '').join('\n')); this.at = {}; for (let i = gl.getProgramParameter(p, gl.ACTIVE_UNIFORMS) - 1; i >= 0; i--) { const u = gl.getActiveUniform(p, i), n = u.name.replace('[0]', ''); this.at[n] = gl.getUniformLocation(p, u.name); } return true; } };
}
