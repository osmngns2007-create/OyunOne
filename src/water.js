// ============================================================
//  Deniz: derinliğe göre renk, kıyı köpüğü, dalga normalleri,
//  gökyüzü yansıması (Fresnel) ve güneş parıltısı
// ============================================================
import * as THREE from 'three';
import { MAP_W, MAP_H, depthTexture } from './terrain.js';
import { waterNormals } from './textures.js';

const vert = /* glsl */`
  #include <common>
  #include <fog_pars_vertex>
  varying vec3 vWorld;
  void main() {
    vec4 wp = modelMatrix * vec4(position, 1.0);
    vWorld = wp.xyz;
    vec4 mvPosition = viewMatrix * wp;
    gl_Position = projectionMatrix * mvPosition;
    #include <fog_vertex>
  }
`;

const frag = /* glsl */`
  #include <common>
  #include <fog_pars_fragment>
  uniform float uTime;
  uniform sampler2D uDepth;
  uniform sampler2D uNormal;
  uniform vec3 uSunDir;
  uniform vec3 uSunColor;
  uniform vec3 uDeep;
  uniform vec3 uShallow;
  uniform vec3 uSkyTop;
  uniform vec3 uSkyHorizon;
  uniform vec2 uMap;
  varying vec3 vWorld;

  void main() {
    vec2 uv = (vWorld.xz + uMap * 0.5) / uMap;
    float h = texture2D(uDepth, clamp(uv, 0.0, 1.0)).r * 6.0 - 4.5;
    float depth = clamp(-h, 0.0, 4.5);

    vec2 p = vWorld.xz;
    vec3 n1 = texture2D(uNormal, p * 0.035 + vec2(uTime * 0.010, uTime * 0.006)).xyz * 2.0 - 1.0;
    vec3 n2 = texture2D(uNormal, p * 0.090 + vec2(-uTime * 0.016, uTime * 0.012)).xyz * 2.0 - 1.0;
    vec3 n3 = texture2D(uNormal, p * 0.320 + vec2(uTime * 0.030, -uTime * 0.022)).xyz * 2.0 - 1.0;
    vec3 nt = normalize(n1 + n2 * 0.7 + n3 * 0.35);
    vec3 N = normalize(vec3(nt.x * 0.55, nt.z, -nt.y * 0.55));

    vec3 V = normalize(cameraPosition - vWorld);
    float fres = 0.02 + 0.98 * pow(1.0 - max(dot(N, V), 0.0), 5.0);
    vec3 R = reflect(-V, N);
    vec3 sky = mix(uSkyHorizon, uSkyTop, clamp(R.y * 1.6, 0.0, 1.0));

    float t = smoothstep(0.0, 3.2, depth);
    vec3 water = mix(uShallow, uDeep, t);
    float lambert = max(dot(N, uSunDir), 0.0) * 0.25 + 0.75;
    vec3 col = mix(water * lambert, sky, fres * 0.8);

    vec3 H = normalize(uSunDir + V);
    float nh = max(dot(N, H), 0.0);
    col += uSunColor * (pow(nh, 420.0) * 7.0 + pow(nh, 60.0) * 0.18);

    // Kıyı köpüğü
    float fn = texture2D(uNormal, p * 0.5 + uTime * 0.015).r;
    float waves = sin(depth * 20.0 - uTime * 1.5 + fn * 5.0) * 0.5 + 0.5;
    float shore = 1.0 - smoothstep(0.0, 0.45, depth);
    float foam = shore * smoothstep(0.55, 0.95, waves * 0.75 + fn * 0.4) + (1.0 - smoothstep(0.0, 0.07, depth)) * 0.7;
    foam = clamp(foam, 0.0, 1.0);
    col = mix(col, vec3(0.93, 0.95, 0.94), foam * 0.7);

    float alpha = mix(0.4, 0.95, smoothstep(0.0, 2.2, depth));
    alpha = max(alpha, fres * 0.9);
    alpha = max(alpha, foam * 0.85);
    gl_FragColor = vec4(col, alpha);
    #include <tonemapping_fragment>
    #include <colorspace_fragment>
    #include <fog_fragment>
  }
`;

export function createWater(sunDir, sky) {
  const uniforms = THREE.UniformsUtils.merge([THREE.UniformsLib.fog, {
    uTime: { value: 0 },
    uDepth: { value: null },
    uNormal: { value: null },
    uSunDir: { value: new THREE.Vector3() },
    uSunColor: { value: new THREE.Color('#ffe9c4') },
    uDeep: { value: new THREE.Color('#0b3a50') },
    uShallow: { value: new THREE.Color('#2a9c94') },
    uSkyTop: { value: new THREE.Color(sky.top) },
    uSkyHorizon: { value: new THREE.Color(sky.horizon) },
    uMap: { value: new THREE.Vector2(MAP_W, MAP_H) },
  }]);
  uniforms.uDepth.value = depthTexture();
  uniforms.uNormal.value = waterNormals();
  uniforms.uSunDir.value.copy(sunDir).normalize();

  const mat = new THREE.ShaderMaterial({
    uniforms, vertexShader: vert, fragmentShader: frag,
    transparent: true, fog: true, depthWrite: false,
  });
  const geo = new THREE.PlaneGeometry(MAP_W * 4, MAP_H * 4, 1, 1);
  geo.rotateX(-Math.PI / 2);
  const mesh = new THREE.Mesh(geo, mat);
  mesh.position.y = 0.0;
  mesh.renderOrder = 1;
  mesh.userData.update = (t) => { uniforms.uTime.value = t; };
  return mesh;
}
