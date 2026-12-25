// What everything is made of. Two tall pictures (tools/surfaces.py) become texture arrays: 24 scanned materials that any
// triangle in the game can wear without a draw call of its own. Plants use one cut-out picture (tools/leaves.py).
import * as THREE from 'three';

export const LAYER = Object.fromEntries(['jungle', 'moss', 'dirt', 'mud', 'sand', 'snow', 'asphalt', 'concrete', 'grass', 'canyon', 'rock', 'gravel', 'wall', 'corrugated', 'metal', 'rust', 'planks', 'brick', 'plaster', 'cloth', 'bark', 'palmbark', 'thatch', 'tiles'].map((k, i) => [k, i]));
/** Layers that are not a picture: paint takes the colours of the vehicle's skin, glass and glow are made in the shader. */
export const PAINT = 200, GLASS = 210, GLOW = 220, RUBBER = 230, PLAIN = 240;
const LAYERS = 24, SIDE = 512;
export const T = { surf: null, slope: null, leaves: null, noise: null };
/** Things every material looks at: wind, wetness, snow cover, time. */
export const AIR = { uTime: { value: 0 }, uWind: { value: 1 }, uWet: { value: 0 }, uSnow: { value: 0 }, uSunView: { value: new THREE.Vector3(0, 1, 0) }, uSunColor: { value: new THREE.Color(1, 1, 1) }, uFogSun: { value: new THREE.Color(1, 0.8, 0.5) }, uSunWorld: { value: new THREE.Vector3(0, 1, 0) }, uNight: { value: 0 } };

const load = (url) => new Promise((ok, no) => { const i = new Image(); i.onload = () => ok(i); i.onerror = () => no(new Error(url + ' is missing')); i.src = url; });
async function stack(url, srgb) {
  const img = await load(url), c = document.createElement('canvas'); c.width = SIDE; c.height = SIDE * LAYERS; const g = c.getContext('2d', { willReadFrequently: true }); g.drawImage(img, 0, 0);
  const t = new THREE.DataArrayTexture(new Uint8Array(g.getImageData(0, 0, c.width, c.height).data.buffer), SIDE, SIDE, LAYERS); t.format = THREE.RGBAFormat; if (srgb) t.colorSpace = THREE.SRGBColorSpace;
  t.wrapS = t.wrapT = THREE.RepeatWrapping; t.minFilter = THREE.LinearMipmapLinearFilter; t.magFilter = THREE.LinearFilter; t.generateMipmaps = true; t.anisotropy = 4; t.needsUpdate = true; c.width = 0; return t;
}
export async function loadSurfaces(folder = 'assets/') {
  const [surf, slope, leaf] = await Promise.all([stack(folder + 'surf.webp', true), stack(folder + 'surf_n.webp', false), load(folder + 'foliage.webp')]);
  T.surf = surf; T.slope = slope; const l = T.leaves = new THREE.Texture(leaf); l.colorSpace = THREE.SRGBColorSpace; l.anisotropy = 2; l.generateMipmaps = true; l.minFilter = THREE.LinearMipmapLinearFilter; l.needsUpdate = true;
  T.noise = cloudNoise(); return T;
}
/** Soft noise that repeats: for clouds, water, dust and camouflage. */
function cloudNoise(n = 256) {
  const d = new Uint8Array(n * n * 4), rnd = (x, y, s) => { let h = Math.imul(x, 374761393) + Math.imul(y, 668265263) + Math.imul(s, 982451653); h = Math.imul(h ^ (h >>> 13), 1274126177); return ((h ^ (h >>> 16)) >>> 0) / 4294967296; };
  const at = (x, y, f, s) => { x = x / n * f; y = y / n * f; const i = Math.floor(x), j = Math.floor(y); let u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); const q = (a, b) => rnd((i + a) % f, (j + b) % f, s); return (q(0, 0) * (1 - u) + q(1, 0) * u) * (1 - v) + (q(0, 1) * (1 - u) + q(1, 1) * u) * v; };
  for (let y = 0; y < n; y++) for (let x = 0; x < n; x++) for (let c = 0; c < 4; c++) { let s = 0, k = 0.5, f = c === 3 ? 32 : 4; for (let o = 0; o < 5; o++) { s += at(x, y, f, c * 17 + o) * k; k *= 0.5; f *= 2; } d[(y * n + x) * 4 + c] = Math.min(255, s * 262); }
  const t = new THREE.DataTexture(d, n, n); t.wrapS = t.wrapT = THREE.RepeatWrapping; t.minFilter = THREE.LinearMipmapLinearFilter; t.magFilter = THREE.LinearFilter; t.generateMipmaps = true; t.needsUpdate = true; return t;
}

// ---- fog that glows round the sun ------------------------------------------------------
// Every built-in material gets it, because the chunks themselves are changed before the first program is made.
let fogged = false;
export function betterFog() {
  if (fogged) return; fogged = true; const C = THREE.ShaderChunk;
  C.fog_pars_vertex = '#ifdef USE_FOG\n varying vec3 vFogPos;\n#endif'; C.fog_vertex = '#ifdef USE_FOG\n vFogPos = (vec4(mvPosition.xyz, 0.) * viewMatrix).xyz;\n#endif';      // world direction from the eye, times distance
  C.fog_pars_fragment = '#ifdef USE_FOG\n uniform vec3 fogColor; varying vec3 vFogPos; uniform float fogDensity; uniform vec3 uFogSun, uSunWorld;\n#endif';
  C.fog_fragment = `#ifdef USE_FOG
    float fogD = length(vFogPos); vec3 fogV = vFogPos / max(fogD, .001); float fogK = fogD * fogDensity; float fogFactor = 1. - exp(-fogK * fogK - fogK * .22); fogFactor *= 1. - .55 * smoothstep(.05, .5, fogV.y);
    float toSun = max(0., dot(fogV, uSunWorld)); gl_FragColor.rgb = mix(gl_FragColor.rgb, mix(fogColor, uFogSun, pow(toSun, 6.) * .65), fogFactor);
  #endif`;
}
const airy = (s) => { s.uniforms.uFogSun = AIR.uFogSun; s.uniforms.uSunWorld = AIR.uSunWorld; };

const SURF = 'precision highp sampler2DArray; uniform sampler2DArray tSurf, tSlope;\n';
const FRAME = `mat3 frameOf(vec3 p, vec3 n, vec2 q) { vec3 a = dFdx(p), b = dFdy(p); vec2 c = dFdx(q), d = dFdy(q); vec3 s = cross(b, n), t = cross(n, a), T_ = s * c.x + t * d.x, B_ = s * c.y + t * d.y; float k = inversesqrt(max(max(dot(T_, T_), dot(B_, B_)), 1e-12)); return mat3(T_ * k, B_ * k, n); }\n`;
/** A soft highlight, for wet ground, metal and glass. Goes in after the lights. */
const SHINE = `{ vec3 v_ = normalize(vViewPosition), h_ = normalize(v_ + uSunView); float e_ = mix(90., 6., rough_), g_ = 1. - rough_, s_ = pow(max(0., dot(normal, h_)), e_) * (e_ + 2.) * .05 * g_ * g_; float f_ = pow(1. - max(0., dot(normal, v_)), 5.);
  vec3 r_ = reflect(-v_, normal); float up_ = (viewMatrix * vec4(0., 1., 0., 0.)).x * r_.x + (viewMatrix * vec4(0., 1., 0., 0.)).y * r_.y + (viewMatrix * vec4(0., 1., 0., 0.)).z * r_.z; vec3 sky_ = mix(fogColor * .25, fogColor * 1.15, smoothstep(-.15, .35, up_));
  float shade_ = shadowed_; vec3 tint_ = mix(vec3(1.), diffuseColor.rgb * 1.6, metal_); outgoingLight = mix(outgoingLight, outgoingLight * .45, metal_ * (1. - rough_)); outgoingLight += tint_ * (uSunColor * s_ * shade_ + sky_ * g_ * g_ * mix(.04 + .5 * f_, .75, metal_)); }`;
const put = (t, a, b) => { if (!t.includes(a)) throw new Error('The shader has changed: ' + a.slice(0, 50)); return t.replace(a, () => b); };
// how much sun reaches this spot, taken from three's own shadow sums
const SHADOWED = (f) => f.replace('void main() {', 'float shadowed_ = 1.;\nvoid main() {');

// ---- buildings, props, vehicles ----------------------------------------------------------------
/** One material for everything that people have made. aTint: colour, and which layer in alpha. */
export function solidMaterial({ paint = null, instanced = false } = {}) {
  const m = new THREE.MeshLambertMaterial({ vertexColors: false }); m.userData.paint = paint;
  m.onBeforeCompile = (s) => {
    Object.assign(s.uniforms, { tSurf: { value: T.surf }, tSlope: { value: T.slope }, tNoise: { value: T.noise } }, AIR, { uCamo: { value: [0, 1, 2].map(() => new THREE.Color('#5a6040')) }, uCamoSize: { value: 1 }, uTeam: { value: new THREE.Color('#888') }, uHurt: { value: 0 }, uGlow: { value: 1 } }, paint || {}); airy(s);
    s.vertexShader = 'attribute vec4 aTint; varying vec4 vTint; varying vec2 vQ; varying vec3 vObj, vWorldN;\n' + put(put(s.vertexShader, '#include <begin_vertex>', '#include <begin_vertex>\nvTint = aTint; vQ = uv; vObj = position;'), '#include <defaultnormal_vertex>', `#include <defaultnormal_vertex>\n#ifdef USE_INSTANCING\n vWorldN = mat3(modelMatrix) * mat3(instanceMatrix) * objectNormal;\n#else\n vWorldN = mat3(modelMatrix) * objectNormal;\n#endif`);
    let f = SURF + `uniform sampler2D tNoise; uniform vec3 uCamo[3], uTeam, uSunView, uSunColor; uniform float uCamoSize, uHurt, uGlow, uWet, uSnow, uTime, uNight; varying vec4 vTint; varying vec2 vQ; varying vec3 vObj, vWorldN; float rough_ = .8, metal_ = 0.; vec3 glow_ = vec3(0.), slope_ = vec3(.5, .5, .8);\n` + FRAME + SHADOWED(s.fragmentShader);
    f = put(f, '#include <map_fragment>', `float id = floor(vTint.a * 255. + .5); vec3 tone = vTint.rgb * vTint.rgb; vec2 gx = dFdx(vQ), gy = dFdy(vQ);
      if (id < 100.) { bool steel = id > 12.5 && id < 14.5; diffuseColor.rgb = textureGrad(tSurf, vec3(vQ, id), gx, gy).rgb * tone * (steel ? 1.25 : 2.); slope_ = textureGrad(tSlope, vec3(vQ, id), gx, gy).xyz; rough_ = steel ? max(slope_.z, .55) : slope_.z; metal_ = steel ? .12 : 0.; }
      else if (id < 209.) {                               // painted steel: three colours of camouflage, scratches down to the metal, dirt low down
        vec2 q = (abs(vWorldN.y) > .6 ? vObj.xz : vObj.zy + vObj.x * .35) * uCamoSize; float a = texture2D(tNoise, q * .083).r, b = texture2D(tNoise, q * .061 + .37).g; vec3 c = mix(uCamo[0], uCamo[1], smoothstep(.5, .515, a)); c = mix(c, uCamo[2], smoothstep(.545, .56, b)); if (id > 204.5) c = uTeam; else if (id > 202.5) c = uCamo[0];
        slope_ = textureGrad(tSlope, vec3(vQ, 14.), gx, gy).xyz; float grain = textureGrad(tSurf, vec3(vQ, 14.), gx, gy).r, wear = texture2D(tNoise, vQ * .9).a; float chip = smoothstep(.62, .68, wear + vTint.r * .10 - .06 + uHurt * .14); c *= tone * (.62 + .75 * grain); c = mix(c, vec3(.16, .15, .14), chip * .6);
        float soot = uHurt * smoothstep(.35, .7, texture2D(tNoise, q * .21).b + uHurt * .3); c = mix(c, vec3(.018), soot * .85); diffuseColor.rgb = c; rough_ = mix(.52 + .25 * (1. - grain), .35, chip); metal_ = chip * .8; }
      else if (id < 215.) { diffuseColor.rgb = tone * vec3(.05, .08, .09); rough_ = .04; metal_ = .0; slope_.xy = vec2(.5); }
      else if (id < 225.) { diffuseColor.rgb = tone * .2; glow_ = tone * 2.6 * uGlow; rough_ = .4; slope_.xy = vec2(.5); }
      else if (id < 235.) { diffuseColor.rgb = tone * .13; slope_ = textureGrad(tSlope, vec3(vQ * 1.7, 19.), gx * 1.7, gy * 1.7).xyz; rough_ = .85; }
      else { diffuseColor.rgb = tone; rough_ = .7; slope_.xy = vec2(.5); }
      float up = normalize(vWorldN).y; float wet = uWet * smoothstep(-.2, .7, up); diffuseColor.rgb *= 1. - .35 * wet; rough_ = mix(rough_, .22, wet * .8); if (uSnow > 0. && id < 209.) { float snow = uSnow * smoothstep(.55, .85, up + (texture2D(tNoise, vObj.xz * .2).a - .5) * .5); diffuseColor.rgb = mix(diffuseColor.rgb, vec3(.78, .82, .88), snow); rough_ = mix(rough_, .75, snow); }`);
    f = put(f, '#include <normal_fragment_maps>', 'if (id < 209.) { vec2 b_ = slope_.xy * 2. - 1.; normal = normalize(frameOf(-vViewPosition, normal, vQ) * vec3(b_ * 1.1, sqrt(max(.05, 1. - dot(b_, b_))))); }');
    f = put(f, '#include <emissivemap_fragment>', 'totalEmissiveRadiance += glow_;'); f = shine(f);
    if (instanced === 'painted') {          // many vehicles in one go, each in its own colours
      s.vertexShader = 'attribute vec3 aCamoA, aCamoB, aCamoC, aTeam, aMark; flat varying vec3 vCamoA, vCamoB, vCamoC, vTeam, vMark;\n' + put(s.vertexShader, '#include <begin_vertex>', '#include <begin_vertex>\nvCamoA = aCamoA; vCamoB = aCamoB; vCamoC = aCamoC; vTeam = aTeam; vMark = aMark;');
      f = f.replace('uniform vec3 uCamo[3], uTeam, uSunView, uSunColor; uniform float uCamoSize, uHurt, uGlow,', 'flat varying vec3 vCamoA, vCamoB, vCamoC, vTeam, vMark; uniform vec3 uSunView, uSunColor; uniform float').replaceAll('uCamo[0]', 'vCamoA').replaceAll('uCamo[1]', 'vCamoB').replaceAll('uCamo[2]', 'vCamoC').replaceAll('uTeam', 'vTeam').replaceAll('uCamoSize', 'vMark.x').replaceAll('uHurt', 'vMark.y').replaceAll('uGlow', 'vMark.z');
    }
    s.fragmentShader = f;
  };
  m.customProgramCacheKey = () => 'solid' + instanced; return m;
}
function shine(f) {
  if (!f.includes('#include <opaque_fragment>')) throw new Error('The shader has changed: opaque_fragment');
  f = f.replace('#include <lights_fragment_begin>', '#include <lights_fragment_begin>\n#if defined( USE_SHADOWMAP ) && ( NUM_DIR_LIGHT_SHADOWS > 0 )\n shadowed_ = receiveShadow ? clamp(dot(directLight.color, vec3(1.)) / max(dot(directionalLights[0].color, vec3(1.)), .001), 0., 1.) : 1.;\n#endif');
  return f.replace('#include <opaque_fragment>', `#ifndef USE_FOG\n const vec3 fogColor = vec3(.5);\n#endif\n${SHINE}\n#include <opaque_fragment>`).replace('#include <fog_pars_fragment>', '#include <fog_pars_fragment>');
}

const BROWN = new THREE.Color(0.62, 1.12, 1.25), ONE = new THREE.Color(1, 1, 1);      // the scan of bare earth is redder than most places are
// ---- the ground ----------------------------------------------------------------------------------
/** Four layers laid over each other by a plan (red, green, blue: how much of the second, third and fourth; alpha: shade). Steep places turn to rock. */
export function groundMaterial(map, plan) {
  const g = map.ground, L = g.layers.map((k) => LAYER[k]), m = new THREE.MeshLambertMaterial(), tints = g.tints.map((c, i) => new THREE.Color(c).multiply(g.layers[i] === 'dirt' ? BROWN : ONE));
  m.onBeforeCompile = (s) => {
    Object.assign(s.uniforms, { tSurf: { value: T.surf }, tSlope: { value: T.slope }, tPlan: { value: plan }, tNoise: { value: T.noise }, uTints: { value: tints }, uSpan: { value: 1 / map.size }, uTile: { value: new THREE.Vector4(...g.tile) } }, AIR); airy(s);
    s.vertexShader = 'varying vec3 vW, vWN;\n' + put(s.vertexShader, '#include <begin_vertex>', '#include <begin_vertex>\nvW = position; vWN = normal;');
    let f = SURF + `uniform sampler2D tPlan, tNoise; uniform vec3 uTints[4], uSunView, uSunColor; uniform vec4 uTile; uniform float uSpan, uWet, uSnow, uTime; varying vec3 vW, vWN; float rough_ = .9; const float metal_ = 0.; vec2 bump_ = vec2(0.); vec3 rockN_ = vec3(0.); float rockK_ = 0.;\n` + SHADOWED(s.fragmentShader);
    const rock = L[3];
    f = put(f, '#include <map_fragment>', `vec4 plan = texture2D(tPlan, vW.xz * uSpan + .5); float grain = texture2D(tNoise, vW.xz * .043).g, fine = texture2D(tNoise, vW.xz * .31).a; vec3 N = normalize(vWN); float steep = smoothstep(.86, .70, N.y + (fine - .5) * .16);
      vec4 w = vec4(max(0., 1. - plan.r - plan.g - plan.b), plan.rgb); w.w = max(w.w, steep); w *= vec4(.6) + .8 * vec4(grain, 1. - grain, fine, .5); float top = max(max(w.x, w.y), max(w.z, w.w)); w = max(w - top + .22, 0.); w /= dot(w, vec4(1.));
      vec2 p = vW.xz, dx = dFdx(p), dy = dFdy(p); vec3 c = vec3(0.), n; rough_ = 0.;
      ${[0, 1, 2].map((i) => `if (w.${'xyz'[i]} > .02) { float t = uTile.${'xyz'[i]}; c += w.${'xyz'[i]} * textureGrad(tSurf, vec3(p * t, ${L[i]}.), dx * t, dy * t).rgb * uTints[${i}]; n = textureGrad(tSlope, vec3(p * t, ${L[i]}.), dx * t, dy * t).xyz; bump_ += w.${'xyz'[i]} * (n.xy * 2. - 1.); rough_ += w.${'xyz'[i]} * n.z; }`).join('\n')}
      if (w.w > .02) { float t = uTile.w; vec3 q = vW * t; vec2 k = steep > .3 ? vec2(abs(N.x), abs(N.z)) : vec2(0., 0.); vec3 r; vec3 hn; if (steep > .3) { k *= k; k *= k; k /= k.x + k.y + 1e-5; r = k.x * textureGrad(tSurf, vec3(q.zy, ${rock}.), dFdx(q.zy), dFdy(q.zy)).rgb + k.y * textureGrad(tSurf, vec3(q.xy, ${rock}.), dFdx(q.xy), dFdy(q.xy)).rgb; vec3 a = textureGrad(tSlope, vec3(q.zy, ${rock}.), dFdx(q.zy), dFdy(q.zy)).xyz, b = textureGrad(tSlope, vec3(q.xy, ${rock}.), dFdx(q.xy), dFdy(q.xy)).xyz; hn = k.x * vec3(0., a.y * 2. - 1., a.x * 2. - 1.) + k.y * vec3(b.x * 2. - 1., b.y * 2. - 1., 0.); rough_ += w.w * mix(b.z, a.z, k.x); }
        else { r = textureGrad(tSurf, vec3(q.xz, ${rock}.), dFdx(q.xz), dFdy(q.xz)).rgb; vec3 a = textureGrad(tSlope, vec3(q.xz, ${rock}.), dFdx(q.xz), dFdy(q.xz)).xyz; hn = vec3(a.x * 2. - 1., 0., a.y * 2. - 1.); rough_ += w.w * a.z; } c += w.w * r * uTints[3]; rockN_ = hn; rockK_ = w.w; }
      c *= .78 + .44 * grain; float wet = uWet * smoothstep(.45, .75, texture2D(tNoise, vW.xz * .017).r + .22 * uWet) * smoothstep(.93, .985, N.y); c *= (1. - .30 * uWet) * (1. - .45 * wet); rough_ = mix(rough_, .5, uWet * .5); rough_ = mix(rough_, .03, wet * .9); bump_ *= 1. - wet * .85;
      if (uSnow > 0. && uSnow < .99) { float sn = uSnow * smoothstep(.6, .9, N.y); c = mix(c, vec3(.75, .79, .86), sn * smoothstep(.2, .6, fine + uSnow * .5)); }
      diffuseColor.rgb = c * plan.a;`);
    f = put(f, '#include <normal_fragment_maps>', 'normal = normalize((viewMatrix * vec4(normalize(vWN) + vec3(bump_.x, 0., -bump_.y) * .9 * (1. - rockK_) + rockN_ * rockK_ * .9, 0.)).xyz);'); s.fragmentShader = shine(f);
  };
  m.customProgramCacheKey = () => 'ground' + L.join(); return m;
}

// ---- plants --------------------------------------------------------------------------------------
/** Trunks and leaves in one go. aTint.a: 1 is a leaf, anything else a bark layer. aSway: how far the wind moves it, and how. */
export function plantMaterial({ cut = false } = {}) {
  const m = new THREE.MeshLambertMaterial({ side: THREE.DoubleSide, alphaToCoverage: !cut });
  m.onBeforeCompile = (s) => {
    Object.assign(s.uniforms, { tSurf: { value: T.surf }, tSlope: { value: T.slope }, tLeaf: { value: T.leaves } }, AIR); airy(s);
    s.vertexShader = SWAY + 'attribute vec4 aTint; varying vec4 vTint; varying vec2 vQ;\n' + put(put(s.vertexShader, '#include <begin_vertex>', '#include <begin_vertex>\nvTint = aTint; vQ = uv; ' + SWAYS), '#include <defaultnormal_vertex>', '#include <defaultnormal_vertex>\n');
    let f = SURF + 'uniform sampler2D tLeaf; uniform vec3 uSunView, uSunColor; uniform float uSnow, uWet; varying vec4 vTint; varying vec2 vQ; float through_ = 0.;\n' + s.fragmentShader;
    f = put(f, '#include <map_fragment>', `vec2 gx = dFdx(vQ), gy = dFdy(vQ); vec3 tone = vTint.rgb * vTint.rgb * 2.; if (vTint.a > .98) { vec4 l = textureGrad(tLeaf, vQ, gx * .8, gy * .8); float lod = max(0., .5 * log2(max(dot(gx, gx), dot(gy, gy)) * 4194304.)); float a = l.a * (1. + lod * .22); a = clamp((a - .5) / max(fwidth(a), .0001) + .5, 0., 1.); if (a < ${cut ? '.5' : '.06'}) discard; diffuseColor = vec4(l.rgb * tone, a); through_ = 1.; }
      else { float id = floor(vTint.a * 255. + .5); diffuseColor.rgb = textureGrad(tSurf, vec3(vQ, id), gx, gy).rgb * tone; }
      #ifdef USE_INSTANCING_COLOR
        diffuseColor.rgb *= vColor;
      #endif
      `); f = f.replace('#include <color_fragment>', '');
    f = put(f, '#include <normal_fragment_begin>', '#include <normal_fragment_begin>\nif (through_ > .5) normal = normalize(vNormal);');      // both sides of a leaf are lit as the crown is, not as the card is
    f = put(f, '#include <lights_fragment_end>', '#include <lights_fragment_end>\n{ float back = pow(max(0., dot(normalize(-vViewPosition), uSunView)), 3.) * .55 + .12; float sh = 1.;\n#if defined( USE_SHADOWMAP ) && ( NUM_DIR_LIGHT_SHADOWS > 0 )\n sh = clamp(dot(directLight.color, vec3(1.)) / max(dot(directionalLights[0].color, vec3(1.)), .001), 0., 1.);\n#endif\n reflectedLight.directDiffuse += through_ * back * sh * uSunColor * diffuseColor.rgb * vec3(1.05, 1.15, .45) * .34; }');
    f = put(f, '#include <opaque_fragment>', 'if (uSnow > .3) outgoingLight = mix(outgoingLight, vec3(.62, .68, .78) * (dot(outgoingLight, vec3(1.2)) + .10), uSnow * smoothstep(.15, .75, (viewMatrix * vec4(0., 1., 0., 0.)).x * normal.x + (viewMatrix * vec4(0., 1., 0., 0.)).y * normal.y + (viewMatrix * vec4(0., 1., 0., 0.)).z * normal.z) * .85);\n#include <opaque_fragment>'); s.fragmentShader = f;
  };
  m.customProgramCacheKey = () => 'plant' + cut; return m;
}
const SWAY = 'attribute vec2 aSway; uniform float uTime, uWind;\n';
const SWAYS = `{ vec3 at_ = vec3(0.);\n#ifdef USE_INSTANCING\n at_ = instanceMatrix[3].xyz;\n#endif\n float w_ = aSway.x * uWind, t_ = uTime * 1.15 + at_.x * .13 + at_.z * .17; transformed.x += w_ * (sin(t_) * .55 + sin(t_ * 2.3 + aSway.y) * .22); transformed.z += w_ * (cos(t_ * .8) * .4 + sin(t_ * 2.9 + aSway.y * 2.) * .2); transformed.y += w_ * sin(t_ * 3.1 + aSway.y * 3.) * .12; }`;
/** Leaves throw leaf-shaped shadows. */
export function plantShadow() {
  const m = new THREE.MeshDepthMaterial({ depthPacking: THREE.BasicDepthPacking, side: THREE.DoubleSide });
  m.onBeforeCompile = (s) => { Object.assign(s.uniforms, { tLeaf: { value: T.leaves } }, AIR); s.vertexShader = SWAY + 'attribute vec4 aTint; varying float vLeaf; varying vec2 vQ;\n' + s.vertexShader.replace('#include <begin_vertex>', '#include <begin_vertex>\nvLeaf = aTint.a; vQ = uv; ' + SWAYS); s.fragmentShader = 'uniform sampler2D tLeaf; varying float vLeaf; varying vec2 vQ;\n' + s.fragmentShader.replace('#include <map_fragment>', 'if (vLeaf > .98 && texture2D(tLeaf, vQ).a < .4) discard;'); };
  return m;
}
