// ============================================================
//  Deniz: derinliğe göre renk (Karadeniz koyu lacivert, Ege/Akdeniz
//  turkuaz-safir), kıyı köpüğü, dalga normalleri, güneş parıltısı
//  ve stratejik yükseklikte hafif kartografik pusula/kerteriz çizgileri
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
  uniform vec3 uDeepMed;
  uniform vec3 uDeepBlack;
  uniform vec3 uShallow;
  uniform vec3 uSkyTop;
  uniform vec3 uSkyHorizon;
  uniform vec2 uMap;
  varying vec3 vWorld;

  void main() {
    vec2 uv = (vWorld.xz + uMap * 0.5) / uMap;
    bool inMap = uv.x >= 0.0 && uv.x <= 1.0 && uv.y >= 0.0 && uv.y <= 1.0;
    float h = inMap ? (texture2D(uDepth, clamp(uv, 0.0, 1.0)).r * 6.0 - 4.5) : -4.2;
    float depth = clamp(-h, 0.0, 4.5);

    vec2 p = vWorld.xz;
    vec3 n1 = texture2D(uNormal, p * 0.028 + vec2(uTime * 0.009, uTime * 0.005)).xyz * 2.0 - 1.0;
    vec3 n2 = texture2D(uNormal, p * 0.075 + vec2(-uTime * 0.014, uTime * 0.011)).xyz * 2.0 - 1.0;
    vec3 n3 = texture2D(uNormal, p * 0.240 + vec2(uTime * 0.026, -uTime * 0.019)).xyz * 2.0 - 1.0;
    vec3 nt = normalize(n1 + n2 * 0.72 + n3 * 0.36);
    vec3 N = normalize(vec3(nt.x * 0.48, nt.z, -nt.y * 0.48));

    vec3 V = normalize(cameraPosition - vWorld);
    float fres = 0.03 + 0.97 * pow(1.0 - max(dot(N, V), 0.0), 4.6);
    vec3 R = reflect(-V, N);
    vec3 sky = mix(uSkyHorizon, uSkyTop, clamp(R.y * 1.5, 0.0, 1.0));

    // Bölgesel deniz rengi: Karadeniz (kuzeydoğu) daha koyu çivit, Ege/Akdeniz safir-turkuaz
    float northSea = smoothstep(-50.0, -95.0, vWorld.z) * smoothstep(40.0, 95.0, vWorld.x);
    vec3 deepCol = mix(uDeepMed, uDeepBlack, northSea * 0.85);
    float tDepth = smoothstep(0.0, 2.8, depth);
    vec3 water = mix(uShallow, deepCol, tDepth);

    // Sığ sularda hafif güneş kaustik parıltısı
    float caustic = pow(max(0.0, n2.x * n3.y + 0.5), 3.0) * (1.0 - smoothstep(0.1, 1.8, depth));
    water += vec3(0.14, 0.26, 0.24) * caustic * 0.55;

    float lambert = max(dot(N, uSunDir), 0.0) * 0.28 + 0.72;
    vec3 col = mix(water * lambert, sky, fres * 0.72);

    // Güneş parıltısı
    vec3 H = normalize(uSunDir + V);
    float nh = max(dot(N, H), 0.0);
    col += uSunColor * (pow(nh, 460.0) * 6.5 + pow(nh, 65.0) * 0.22);

    // Kıyı dalgası ve köpüğü (iki katmanlı nazik kıyı şeridi)
    float fn = texture2D(uNormal, p * 0.45 + uTime * 0.012).r;
    float waveBand = sin(depth * 17.0 - uTime * 1.6 + fn * 4.5) * 0.5 + 0.5;
    float shore = 1.0 - smoothstep(0.0, 0.65, depth);
    float foam = shore * smoothstep(0.54, 0.94, waveBand * 0.72 + fn * 0.42);
    foam += (1.0 - smoothstep(0.0, 0.10, depth)) * 0.78;
    foam = clamp(foam, 0.0, 1.0);
    col = mix(col, vec3(0.95, 0.96, 0.94), foam * 0.72);

    // Uzak stratejik kamerada açık denizde hafif antik harita kerteriz çizgileri
    // (fwidth her zaman dal dışında ve sıfıra bölünmeye karşı korumalı hesaplanır)
    vec2 fwGrid = max(fwidth(p / 34.0), vec2(0.0005));
    float camAlt = smoothstep(55.0, 125.0, cameraPosition.y);
    float openSea = smoothstep(1.2, 3.4, depth);
    if (camAlt > 0.01 && openSea > 0.01 && inMap) {
      vec2 grid = abs(fract(p / 34.0 - 0.5) - 0.5) / fwGrid;
      float gLine = 1.0 - clamp(min(grid.x, grid.y), 0.0, 1.0);
      // Ege ve İyonya/Akdeniz'de iki antik pusula gülü merkezinden ışınsal çizgiler
      vec2 d1 = p - vec2(4.0, 24.0);
      vec2 d2 = p - vec2(-88.0, 74.0);
      float r1 = length(d1), r2 = length(d2);
      float a1 = abs(fract(atan(d1.y, d1.x) / (3.14159265 / 8.0) - 0.5) - 0.5);
      float a2 = abs(fract(atan(d2.y, d2.x) / (3.14159265 / 8.0) - 0.5) - 0.5);
      float ray1 = (1.0 - smoothstep(0.0, 0.012, a1)) * smoothstep(3.0, 8.0, r1) * (1.0 - smoothstep(42.0, 58.0, r1));
      float ray2 = (1.0 - smoothstep(0.0, 0.012, a2)) * smoothstep(3.0, 8.0, r2) * (1.0 - smoothstep(42.0, 58.0, r2));
      float ring1 = (1.0 - smoothstep(0.0, 0.45, abs(r1 - 12.0))) + (1.0 - smoothstep(0.0, 0.35, abs(r1 - 3.5)));
      float ring2 = (1.0 - smoothstep(0.0, 0.45, abs(r2 - 12.0))) + (1.0 - smoothstep(0.0, 0.35, abs(r2 - 3.5)));
      float ink = clamp(gLine * 0.25 + (ray1 + ray2) * 0.55 + (ring1 + ring2) * 0.65, 0.0, 1.0);
      col = mix(col, vec3(0.76, 0.72, 0.58), ink * 0.14 * camAlt * openSea);
    }

    float alpha = mix(0.45, 0.96, smoothstep(0.0, 2.0, depth));
    alpha = max(alpha, fres * 0.88);
    alpha = max(alpha, foam * 0.88);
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
    uSunColor: { value: new THREE.Color('#ffebc6') },
    uDeepMed: { value: new THREE.Color('#0c3b5c') },
    uDeepBlack: { value: new THREE.Color('#08273b') },
    uShallow: { value: new THREE.Color('#2ca39e') },
    uSkyTop: { value: new THREE.Color(sky.top) },
    uSkyHorizon: { value: new THREE.Color(sky.horizon) },
    uMap: { value: new THREE.Vector2(MAP_W, MAP_H) },
  }]);
  uniforms.uDepth.value = depthTexture();
  uniforms.uNormal.value = waterNormals();
  uniforms.uSunDir.value.copy(sunDir).normalize();

  const mat = new THREE.ShaderMaterial({
    uniforms,
    vertexShader: vert,
    fragmentShader: frag,
    transparent: true,
    fog: true,
    depthWrite: false,
  });
  const geo = new THREE.PlaneGeometry(MAP_W * 4, MAP_H * 4, 1, 1);
  geo.rotateX(-Math.PI / 2);
  const mesh = new THREE.Mesh(geo, mat);
  mesh.position.y = 0.0;
  mesh.renderOrder = 1;
  mesh.userData.update = (t) => { uniforms.uTime.value = t; };
  return mesh;
}
