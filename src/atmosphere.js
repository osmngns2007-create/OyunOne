// ============================================================
//  Atmosfer: gökyüzü kubbesi, ortam ışığı (PMREM), bulutlar, martılar
// ============================================================
import * as THREE from 'three';
import { cloudTex } from './textures.js';
import { MAP_W, MAP_H, fromPx } from './geography.js';

export const SKY = { top: '#3c74b8', horizon: '#e6e5d8', haze: '#cfd6cf', sun: '#ffeed0' };

export function createSky(sunDir) {
  const mat = new THREE.ShaderMaterial({
    side: THREE.BackSide, depthWrite: false, fog: false,
    uniforms: {
      uTop: { value: new THREE.Color(SKY.top) },
      uHorizon: { value: new THREE.Color(SKY.horizon) },
      uHaze: { value: new THREE.Color(SKY.haze) },
      uSun: { value: new THREE.Color(SKY.sun) },
      uSunDir: { value: sunDir.clone().normalize() },
    },
    vertexShader: /* glsl */`
      varying vec3 vDir;
      void main() {
        vDir = normalize(position);
        vec4 p = projectionMatrix * modelViewMatrix * vec4(position, 1.0);
        gl_Position = p.xyww;
      }`,
    fragmentShader: /* glsl */`
      uniform vec3 uTop, uHorizon, uHaze, uSun, uSunDir;
      varying vec3 vDir;
      void main() {
        vec3 d = normalize(vDir);
        float y = d.y;
        vec3 col = mix(uHorizon, uTop, pow(smoothstep(0.0, 1.0, y), 0.55));
        col = mix(col, uHaze, smoothstep(0.02, -0.25, y));
        float s = max(dot(d, uSunDir), 0.0);
        col += uSun * (pow(s, 900.0) * 18.0 + pow(s, 10.0) * 0.28 + pow(s, 3.0) * 0.08);
        gl_FragColor = vec4(col, 1.0);
        #include <tonemapping_fragment>
        #include <colorspace_fragment>
      }`,
  });
  const mesh = new THREE.Mesh(new THREE.SphereGeometry(900, 32, 16), mat);
  mesh.renderOrder = -10;
  mesh.frustumCulled = false;
  return mesh;
}

/** Gökyüzünden ortam (yansıma) haritası üretir */
export function skyEnvironment(renderer, sunDir) {
  const pm = new THREE.PMREMGenerator(renderer);
  const s = new THREE.Scene();
  const sky = createSky(sunDir);
  sky.scale.setScalar(0.1);
  s.add(sky);
  const ground = new THREE.Mesh(new THREE.CircleGeometry(60, 24), new THREE.MeshBasicMaterial({ color: '#6b7350' }));
  ground.rotation.x = -Math.PI / 2;
  ground.position.y = -5;
  s.add(ground);
  const env = pm.fromScene(s, 0, 0.1, 500).texture;
  pm.dispose();
  return env;
}

// ---- Bulutlar ----
export function createClouds() {
  const group = new THREE.Group();
  const tex = cloudTex();
  const clouds = [];
  for (let i = 0; i < 42; i++) {
    const mat = new THREE.SpriteMaterial({ map: tex, transparent: true, depthWrite: false, opacity: 0, color: '#fffdf8', fog: true });
    const sp = new THREE.Sprite(mat);
    const edge = i < 28;
    let x, z;
    if (edge) {
      const a = Math.random() * Math.PI * 2;
      x = Math.cos(a) * (MAP_W * 0.5 + 24 + Math.random() * 85);
      z = Math.sin(a) * (MAP_H * 0.5 + 24 + Math.random() * 65);
    } else {
      x = (Math.random() - 0.5) * MAP_W;
      z = (Math.random() - 0.5) * MAP_H;
    }
    const s = 28 + Math.random() * 44;
    sp.scale.set(s, s * 0.45, 1);
    sp.position.set(x, 42 + Math.random() * 20, z);
    sp.userData = { baseOpacity: edge ? 0.85 : 0.42, speed: 0.55 + Math.random() * 0.75 };
    group.add(sp);
    clouds.push(sp);
  }
  group.userData.update = (dt, camera) => {
    for (const c of clouds) {
      c.position.x += c.userData.speed * dt;
      if (c.position.x > MAP_W * 0.5 + 130) c.position.x = -MAP_W * 0.5 - 130;
      const d = c.position.distanceTo(camera.position);
      const fade = THREE.MathUtils.smoothstep(d, 28, 76);
      const over = Math.abs(c.position.x) < MAP_W * 0.46 && Math.abs(c.position.z) < MAP_H * 0.46;
      const cam = over ? (1 - THREE.MathUtils.smoothstep(camera.position.y, 35, 75)) * 0.55 + 0.35 : 1;
      c.material.opacity = c.userData.baseOpacity * fade * cam;
    }
  };
  return group;
}

// ---- Martılar (Marmara, Boğaz, Çanakkale ve Ege üzerinde) ----
export function createBirds() {
  const group = new THREE.Group();
  const wingGeo = new THREE.BufferGeometry();
  wingGeo.setAttribute('position', new THREE.Float32BufferAttribute([0, 0, -0.06, 0, 0, 0.06, 0.32, 0.02, 0], 3));
  wingGeo.computeVertexNormals();
  const mat = new THREE.MeshBasicMaterial({ color: '#f6f3eb', side: THREE.DoubleSide, fog: true });
  const flocks = [
    { c: fromPx(760, 260), r: 7, y: 7 },   // Marmara
    { c: fromPx(858, 210), r: 5, y: 6.5 }, // Boğaz & Haliç
    { c: fromPx(672, 290), r: 6, y: 6.5 }, // Çanakkale
    { c: fromPx(515, 455), r: 11, y: 8 },  // Ege
    { c: fromPx(525, 785), r: 10, y: 7.5 },// Girit Denizi
  ];
  const birds = [];
  flocks.forEach((f, fi) => {
    for (let i = 0; i < 6; i++) {
      const b = new THREE.Group();
      const l = new THREE.Mesh(wingGeo, mat);
      const r = new THREE.Mesh(wingGeo, mat);
      r.scale.x = -1;
      b.add(l, r);
      b.userData = {
        f, l, r,
        phase: Math.random() * 10,
        off: [(Math.random() - 0.5) * 3, (Math.random() - 0.5) * 1.5, (Math.random() - 0.5) * 3],
        speed: 0.24 + fi * 0.03,
      };
      b.scale.setScalar(1.3);
      group.add(b);
      birds.push(b);
    }
  });
  group.userData.update = (dt, camera, t) => {
    for (const b of birds) {
      const { f, l, r, phase, off, speed } = b.userData;
      const a = t * speed + phase * 0.1;
      b.position.set(
        f.c[0] + Math.cos(a) * f.r + off[0],
        f.y + off[1] + Math.sin(t + phase) * 0.3,
        f.c[1] + Math.sin(a) * f.r + off[2],
      );
      b.rotation.y = -a;
      const flap = Math.sin(t * 9 + phase) * 0.6;
      l.rotation.z = flap;
      r.rotation.z = -flap;
    }
  };
  return group;
}
