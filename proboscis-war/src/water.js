// Rivers, lakes and the sea: one flat sheet that knows how deep it is everywhere.
import * as THREE from 'three';
import { AIR, T } from './surfaces.js';

export function makeWater(map, terrain) {
  const N = 256, d = new Uint8Array(N * N * 4), size = map.size; for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) { const x = ((i + 0.5) / N - 0.5) * size, z = ((j + 0.5) / N - 0.5) * size, deep = map.water - terrain.heightAt(x, z), k = (j * N + i) * 4; d[k] = Math.min(255, Math.max(0, 128 + deep * 24)); d[k + 3] = 255; }
  const depth = new THREE.DataTexture(d, N, N); depth.minFilter = depth.magFilter = THREE.LinearFilter; depth.needsUpdate = true; const sea = !!map.sea, geo = new THREE.PlaneGeometry(sea ? 1800 : size, sea ? 1800 : size, 1, 1).rotateX(-Math.PI / 2);
  const m = new THREE.ShaderMaterial({ transparent: true, depthWrite: false, fog: true, uniforms: { ...THREE.UniformsUtils.clone(THREE.UniformsLib.fog), tDepth: { value: depth }, tNoise: { value: T.noise }, uSize: { value: size }, uDeep: { value: new THREE.Color(sea ? '#0c5a78' : '#2b3a26') }, uShallow: { value: new THREE.Color(sea ? '#4fc6c4' : '#6d7a4c') }, uTime: AIR.uTime, uWet: AIR.uWet, uSunWorld: AIR.uSunWorld, uSunColor: AIR.uSunColor, uFogSun: AIR.uFogSun, uLight: { value: new THREE.Color(1, 1, 1) }, uNight: { value: 0 } },
    vertexShader: 'varying vec3 vW;\n#include <fog_pars_vertex>\nvoid main() { vW = position; vec4 mvPosition = modelViewMatrix * vec4(position, 1.); gl_Position = projectionMatrix * mvPosition;\n#include <fog_vertex>\n}',
    fragmentShader: `uniform sampler2D tDepth, tNoise; uniform float uSize, uTime, uWet, uNight; uniform vec3 uDeep, uShallow, uSunColor, uLight; varying vec3 vW;
#include <fog_pars_fragment>
void main() { vec2 q = vW.xz / uSize + .5; float deep = all(lessThan(abs(q - .5), vec2(.5))) ? (texture2D(tDepth, q).r * 255. - 128.) / 24. : ${sea ? '6.' : '0.'}; if (deep < -.12) discard; vec3 to = normalize(cameraPosition - vW); float far = length(cameraPosition - vW);
  vec2 p = vW.xz * .07; vec2 w = texture2D(tNoise, p + uTime * vec2(.016, .009)).rg + texture2D(tNoise, p * 2.3 - uTime * vec2(.013, .021)).gb * .7 + texture2D(tNoise, p * 6. + uTime * .05).br * .35 * (1. + uWet) - 1.03; vec3 n = normalize(vec3(w.x, 2.6 + far * .035, w.y));
  float f = .03 + .97 * pow(1. - max(dot(n, to), 0.), 5.); vec3 r = reflect(-to, n); /* the fog is mixed in as it is seen, the water before that */ vec3 air = pow(fogColor, vec3(1.9)), sky = mix(air, air * vec3(.62, .78, 1.02), smoothstep(0., .7, r.y)); vec3 body = mix(uShallow, uDeep, 1. - exp(-max(deep, 0.) * ${sea ? '.45' : '.9'})) * uLight; body = mix(body, vec3(.8, 1., 1.15) * dot(body, vec3(.333)), uNight * .75) * (1. - .4 * uNight); float foam = smoothstep(.35 + .2 * sin(uTime * 1.1 + vW.x * .2), .02, deep) * smoothstep(.45, .75, texture2D(tNoise, vW.xz * .16 + uTime * .02).a + .18);
  vec3 c = mix(body, sky, min(f, .8)); c += uSunColor * pow(max(dot(r, uSunWorld), 0.), 180.) * 2.2; c = mix(c, uLight * .8, foam * ${sea ? '.7' : '.1'}); float a = clamp(1. - exp(-max(deep, 0.) * 2.4) * .92 + f * .6, 0., .97); a = max(a * smoothstep(-.1, .06, deep), foam * ${sea ? '.7' : '.05'}); gl_FragColor = vec4(c, a);
#include <tonemapping_fragment>
#include <colorspace_fragment>
#include <fog_fragment>
}` }); m.toneMapped = true; const mesh = new THREE.Mesh(geo, m); mesh.position.y = map.water; mesh.renderOrder = 2; mesh.matrixAutoUpdate = false; mesh.updateMatrix(); const sun = new THREE.Color(); mesh.light = (fill, night = 0) => { m.uniforms.uNight.value = night; m.uniforms.uLight.value.copy(fill.color).multiplyScalar(fill.intensity * 0.42).add(sun.copy(AIR.uSunColor.value).multiplyScalar(0.35)); }; return mesh;
}
